using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace MemoryAccess.Core;

/// <summary>
/// The memory of the game in RetroArch, through its network commands. An offset in the memory is also the address.
/// </summary>
/// <remarks>
/// One answer takes about a frame, however large it is, so reading every value on its own would take seconds. This keeps a copy, and one thread refreshes the pages of it that are being read.
/// </remarks>
public sealed class RetroArchMemory : ProcessMemory, IDisposable
{
    private const int MEMORY_SIZE = 0x200000;
    private const int PAGE_SIZE = 0x400;

    // RetroArch refuses more than this in one answer.
    private const int MAXIMUM_PAGES_PER_REQUEST = 0x4000 / PAGE_SIZE;
    // Answers get lost when it has to send more than about 48 KB at once.
    private const int MAXIMUM_PAGES_PER_ROUND = 0x8000 / PAGE_SIZE;

    private const int ANSWER_TIMEOUT_IN_MS = 150;
    private const int READ_TIMEOUT_IN_MS = 1000;
    private const int PAUSE_IN_MS = 8;

    // What is read many times per second, like the positions, is refreshed that often. The rest is read once per second.
    private const int FAST_READING_IN_MS = 150;
    private const int FAST_REFRESH_IN_MS = 15;
    private const int SLOW_REFRESH_IN_MS = 400;
    private const int FORGET_AFTER_IN_MS = 3000;
    // What was not read for a while can be older, so that is read again first.
    private const int MAXIMUM_AGE_IN_MS = 700;

    private const string READ_COMMAND = "READ_CORE_MEMORY";
    private const string WRITE_COMMAND = "WRITE_CORE_MEMORY";

    private readonly Lock _lock = new();
    private readonly ManualResetEventSlim _roundIsDone = new();
    private readonly byte[] _memory = new byte[MEMORY_SIZE];
    private readonly Page[] _pages = Enumerable.Range(0, MEMORY_SIZE / PAGE_SIZE).Select(_ => new Page()).ToArray();
    private readonly UdpClient _client = new();

    // Nobody waits for an emulator that does not answer.
    private volatile bool _answers = true;
    private volatile bool _isDisposed;

    public RetroArchMemory(int port)
    {
        _client.Client.ReceiveBufferSize = 1 << 20;
        _client.Client.ReceiveTimeout = ANSWER_TIMEOUT_IN_MS;
        _client.Connect(IPAddress.Loopback, port);

        new Thread(Refresh) { IsBackground = true, Name = nameof(RetroArchMemory) }.Start();
    }

    public override byte ReadByte(IntPtr addr) => ReadBytes(addr, 1)[0];

    public override short ReadInt16(IntPtr addr) => BitConverter.ToInt16(ReadBytes(addr, 2));

    public override int ReadInt32(IntPtr addr) => BitConverter.ToInt32(ReadBytes(addr, 4));

    /// <returns>Zeros for what is outside the memory, just like for a process.</returns>
    public override byte[] ReadBytes(IntPtr addr, int length)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);

        byte[] result = new byte[length];

        if (addr < 0 || addr + length > MEMORY_SIZE)
        {
            return result;
        }

        int first = (int)addr / PAGE_SIZE;
        int last = ((int)addr + length - 1) / PAGE_SIZE;
        long start = Environment.TickCount64;

        while (true)
        {
            lock (_lock)
            {
                long now = Environment.TickCount64;
                bool isFresh = true;

                for (int i = first; i <= last; i++)
                {
                    _pages[i].LastRead = now;
                    isFresh &= _pages[i].LastRefresh is { } refresh && now - refresh < MAXIMUM_AGE_IN_MS;
                }

                if (isFresh || !_answers || _isDisposed || now - start > READ_TIMEOUT_IN_MS)
                {
                    Array.Copy(_memory, (int)addr, result, 0, length);

                    return result;
                }

                _roundIsDone.Reset();
            }

            _roundIsDone.Wait(ANSWER_TIMEOUT_IN_MS);
        }
    }

    public override void WriteByte(IntPtr addr, byte value) => Write(addr, [value]);

    public override void WriteInt16(IntPtr addr, short value) => Write(addr, BitConverter.GetBytes(value));

    public override void WriteInt32(IntPtr addr, long value) => Write(addr, BitConverter.GetBytes(unchecked((int)value)));

    public void Dispose()
    {
        _isDisposed = true;
        _client.Dispose();
    }

    private void Write(IntPtr addr, byte[] bytes)
    {
        if (addr < 0 || addr + bytes.Length > MEMORY_SIZE || _isDisposed)
        {
            return;
        }

        lock (_lock)
        {
            bytes.CopyTo(_memory, (int)addr);

            for (int i = (int)addr / PAGE_SIZE; i <= ((int)addr + bytes.Length - 1) / PAGE_SIZE; i++)
            {
                _pages[i].Writes++;
            }
        }

        try
        {
            Send($"{WRITE_COMMAND} {addr:x} {string.Join(' ', bytes.Select(value => value.ToString("X2", CultureInfo.InvariantCulture)))}");
        }
        catch (Exception ex) when (ex is SocketException or ObjectDisposedException)
        {
            // The connection is lost, which the reader finds out by itself.
        }
    }

    private void Refresh()
    {
        while (!_isDisposed)
        {
            try
            {
                List<Request> requests = FindRequests();

                if (requests.Count > 0)
                {
                    _answers = Read(requests);
                    _roundIsDone.Set();
                }
            }
            catch (Exception ex) when (ex is SocketException or ObjectDisposedException)
            {
                // Nothing listens on the port.
                _answers = false;
                _roundIsDone.Set();
                Thread.Sleep(ANSWER_TIMEOUT_IN_MS);
            }

            Thread.Sleep(PAUSE_IN_MS);
        }
    }

    /// <summary>First what someone waits for, then what is the oldest.</summary>
    private List<Request> FindRequests()
    {
        lock (_lock)
        {
            long now = Environment.TickCount64;
            List<int> pages = Enumerable.Range(0, _pages.Length)
                .Where(index => IsDue(_pages[index], now))
                .OrderBy(index => _pages[index].LastRefresh ?? 0)
                .Take(MAXIMUM_PAGES_PER_ROUND)
                .Order()
                .ToList();
            List<Request> requests = [];

            foreach (int page in pages)
            {
                if (requests.Count > 0 && requests[^1] is var last && last.FirstPage + last.Writes.Count == page && last.Writes.Count < MAXIMUM_PAGES_PER_REQUEST)
                {
                    last.Writes.Add(_pages[page].Writes);
                } else
                {
                    requests.Add(new Request(page, [_pages[page].Writes]));
                }
            }

            return requests;
        }
    }

    private static bool IsDue(Page page, long now)
    {
        long sinceRead = now - page.LastRead;

        if (page.LastRead == 0 || sinceRead > FORGET_AFTER_IN_MS)
        {
            return false;
        }

        return page.LastRefresh is not { } refresh || now - refresh >= (sinceRead < FAST_READING_IN_MS ? FAST_REFRESH_IN_MS : SLOW_REFRESH_IN_MS);
    }

    /// <returns>Whether there was any answer. What is lost is asked again in the next round.</returns>
    private bool Read(List<Request> requests)
    {
        Dictionary<int, Request> open = requests.ToDictionary(request => request.FirstPage * PAGE_SIZE);

        foreach (Request request in requests)
        {
            Send($"{READ_COMMAND} {request.FirstPage * PAGE_SIZE:x} {request.Writes.Count * PAGE_SIZE}");
        }

        bool answers = false;

        while (open.Count > 0)
        {
            byte[] answer;

            try
            {
                IPEndPoint? sender = null;
                answer = _client.Receive(ref sender);
            }
            catch (SocketException ex) when (ex.SocketErrorCode is SocketError.TimedOut or SocketError.WouldBlock)
            {
                return answers;
            }

            answers = true;

            if (Parse(answer) is { } block && open.Remove(block.Address, out Request? request))
            {
                Store(request, block.Bytes);
            }
        }

        return true;
    }

    private void Store(Request request, byte[] bytes)
    {
        lock (_lock)
        {
            for (int i = 0; i < request.Writes.Count && (i + 1) * PAGE_SIZE <= bytes.Length; i++)
            {
                Page page = _pages[request.FirstPage + i];

                // The answer can be from before a value was written.
                if (page.Writes == request.Writes[i])
                {
                    Array.Copy(bytes, i * PAGE_SIZE, _memory, (request.FirstPage + i) * PAGE_SIZE, PAGE_SIZE);
                    page.LastRefresh = Environment.TickCount64;
                }
            }
        }
    }

    /// <summary>"READ_CORE_MEMORY 12cf50 41 67 75", or "READ_CORE_MEMORY 12cf50 -1 reason".</summary>
    private static (int Address, byte[] Bytes)? Parse(byte[] answer)
    {
        ReadOnlySpan<byte> text = answer.AsSpan().TrimEnd((byte)'\n');
        int addressStart = READ_COMMAND.Length + 1;

        if (text.Length <= addressStart || !text.StartsWith("READ_CORE_MEMORY "u8))
        {
            return null;
        }

        text = text[addressStart..];
        int space = text.IndexOf((byte)' ');

        if (space < 0 || !int.TryParse(text[..space], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int address))
        {
            return null;
        }

        text = text[(space + 1)..];
        byte[] bytes = new byte[(text.Length + 1) / 3];

        for (int i = 0; i < bytes.Length; i++)
        {
            if (!byte.TryParse(text.Slice(i * 3, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out bytes[i]))
            {
                return null;
            }
        }

        return (address, bytes);
    }

    private void Send(string command) => _client.Send(Encoding.ASCII.GetBytes(command));

    /// <param name="Writes">For every page, how often it was written to when it was asked.</param>
    private sealed record Request(int FirstPage, List<int> Writes);

    private sealed class Page
    {
        public long LastRead { get; set; }

        /// <summary>Null when it was never read.</summary>
        public long? LastRefresh { get; set; }

        public int Writes { get; set; }
    }
}