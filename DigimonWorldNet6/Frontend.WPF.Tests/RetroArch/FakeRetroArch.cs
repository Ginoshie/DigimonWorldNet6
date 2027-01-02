using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Frontend.WPF.Tests.RetroArch;

/// <summary>Answers the network commands like RetroArch: once per frame, and with an error when a block is too large.</summary>
public sealed class FakeRetroArch : IDisposable
{
    private const int MAXIMUM_BLOCK = 16384;
    private const int FRAME_IN_MS = 16;

    private readonly UdpClient _server = new(new IPEndPoint(IPAddress.Loopback, 0));
    private volatile bool _isDisposed;

    public FakeRetroArch()
    {
        new Thread(Answer) { IsBackground = true }.Start();
    }

    public int Port => ((IPEndPoint)_server.Client.LocalEndPoint!).Port;

    public byte[] Memory { get; } = new byte[0x200000];

    /// <summary>Null for no game.</summary>
    public string? Game { get; set; } = "playstation,dw1";

    /// <summary>Like the game when another window has the focus.</summary>
    public bool IsFrozen { get; set; }

    /// <summary>Every so many answers get lost. Zero for none.</summary>
    public int LostAnswers { get; set; }

    public ConcurrentQueue<string> Commands { get; } = [];

    /// <summary>Whether it has PCSX ReARMed.</summary>
    public bool HasCore { get; set; }

    public bool HasBeetlePsx { get; set; }

    /// <summary>Whether its server can be reached.</summary>
    public bool CanDownload { get; set; } = true;

    /// <summary>How deep the core is in groups, which is different in every version.</summary>
    public int Groups { get; set; } = 1;

    /// <summary>The titles of the open menus, from the main menu.</summary>
    public List<string> Menu { get; } = ["Main Menu"];

    public string LoadCoreText { get; set; } = "Load Core";

    /// <summary>The same as the one above in some languages.</summary>
    public string DownloadCoreText { get; set; } = "Download a Core";

    private static readonly string[] _cores = ["Sony - PlayStation (Beetle PSX HW)", "Sony - PlayStation (Beetle PSX)", "Sony - PlayStation (PCSX ReARMed)"];

    private int _selected;

    /// <summary>The list of before, which it still gives for a moment while it makes the one with the cores.</summary>
    private string[]? _oldEntries;
    private int _oldAnswers;

    public void WriteInt16(int offset, short value) => BitConverter.GetBytes(value).CopyTo(Memory, offset);

    public void Dispose()
    {
        _isDisposed = true;
        _server.Dispose();
    }

    private void Answer()
    {
        int count = 0;

        while (!_isDisposed)
        {
            Thread.Sleep(FRAME_IN_MS);

            try
            {
                while (!IsFrozen && _server.Client is { Available: > 0 })
                {
                    IPEndPoint? sender = null;
                    string command = Encoding.UTF8.GetString(_server.Receive(ref sender));
                    Commands.Enqueue(command);
                    string answer = Execute(command.Split(' '));

                    if (LostAnswers == 0 || ++count % LostAnswers != 0)
                    {
                        _server.Send(Encoding.UTF8.GetBytes(answer + "\n"), sender);
                    }
                }
            }
            catch (Exception ex) when (ex is SocketException or ObjectDisposedException)
            {
                // The other side is gone, or the test is over.
            }
        }
    }

    private string Execute(string[] command)
    {
        if (command[0] == "GET_STATUS")
        {
            return Game == null ? "GET_STATUS CONTENTLESS" : $"GET_STATUS PLAYING {Game}";
        }

        switch (command[0])
        {
            case "LIST_CORES":
                string cores = (HasCore ? "\nSony - PlayStation (PCSX ReARMed)\t/cores/pcsx_rearmed_libretro_android.so" : string.Empty)
                               + (HasBeetlePsx ? "\nSony - PlayStation (Beetle PSX)\t/cores/mednafen_psx_libretro_android.so" : string.Empty);

                return cores.Length > 0 ? $"LIST_CORES{cores}" : "LIST_CORES none";
            case "MENU":
                return ExecuteMenu(command);
        }

        int address = int.Parse(command[1], NumberStyles.HexNumber);

        if (command[0] == "WRITE_CORE_MEMORY")
        {
            byte[] bytes = command.Skip(2).Select(value => byte.Parse(value, NumberStyles.HexNumber)).ToArray();
            bytes.CopyTo(Memory, address);

            return $"WRITE_CORE_MEMORY {address:x} {bytes.Length}";
        }

        int length = int.Parse(command[2]);

        return length > MAXIMUM_BLOCK
            ? $"READ_CORE_MEMORY {address:x} -1 too much"
            : $"READ_CORE_MEMORY {address:x} {string.Join(' ', Memory.AsSpan(address, length).ToArray().Select(value => value.ToString("X2")))}";
    }

    private string ExecuteMenu(string[] command)
    {
        const int PAGE = 100;

        if (command[1] == "b" && Menu.Count > 1)
        {
            Menu.RemoveAt(Menu.Count - 1);
        }

        string[] entries = GetEntries();

        if (command[1] == "select")
        {
            _selected = int.Parse(command[2]);
        } else if (command[1] == "a")
        {
            if (entries[_selected].Contains("PCSX"))
            {
                HasCore = true;
            } else if (entries[_selected].Contains("(Beetle PSX)"))
            {
                HasBeetlePsx = true;
            } else
            {
                Menu.Add(Menu.Count == 2 && entries[_selected] == DownloadCoreText ? "Core Downloader" : entries[_selected]);
                _selected = 0;
                _oldEntries = Menu[^1] == "Core Downloader" ? entries : null;
                _oldAnswers = 0;
                entries = _oldEntries ?? GetEntries();
            }
        }

        if (command[1] == "show" && _oldEntries != null)
        {
            const int OLD_ANSWERS = 8;
            entries = _oldEntries;
            _oldEntries = ++_oldAnswers < OLD_ANSWERS ? _oldEntries : null;
        }

        int first = command.Length > 3 ? int.Parse(command[3]) : 0;
        string path = Menu.Count > 1 ? $"PATH {string.Join(" > ", Menu)}\n" : string.Empty;

        return $"MENU {Menu[^1]}\n{path}{string.Concat(entries.Index().Skip(first).Take(PAGE).Select(entry => $"{entry.Index}\t{entry.Item}\t\n"))}SELECTED {_selected}\nCOUNT {entries.Length}";
    }

    private string[] GetEntries() => Menu[^1] switch
    {
        "Main Menu" => [LoadCoreText, "Load Content"],
        _ when Menu.Count == 2 && Menu[1] == LoadCoreText => [.. HasCore || HasBeetlePsx ? ["Emulator"] : Array.Empty<string>(), DownloadCoreText, "Install or Restore a Core"],
        "Core Downloader" when !CanDownload => [],
        "Core Downloader" when Groups == 2 => ["Computer", "Emulator", "Game"],
        "Core Downloader" when Groups == 0 => _cores,
        "Core Downloader" or "Emulator" => [.. Enumerable.Range(0, 149).Select(number => $"Console {number}"), "Sony - PlayStation 2", "Sony - PlayStation"],
        "Sony - PlayStation" => _cores,
        _ => []
    };
}