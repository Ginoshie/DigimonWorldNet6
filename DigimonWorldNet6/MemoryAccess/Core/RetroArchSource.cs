using System.Net;
using System.Net.Sockets;
using System.Text;

namespace MemoryAccess.Core;

/// <summary>RetroArch on the same device, with its setting "Network Commands" on.</summary>
public sealed class RetroArchSource(int port = RetroArchSource.DEFAULT_PORT) : EmulatorSource, IDisposable
{
    public const int DEFAULT_PORT = 55355;

    private const string STATUS_COMMAND = "GET_STATUS";
    private const int ANSWER_TIMEOUT_IN_MS = 400;
    // An answer can get lost, and a game that loads can be late.
    private const int TRIES = 3;

    private RetroArchMemory? _memory;

    /// <summary>Null without a game.</summary>
    public override object? Find()
    {
        using UdpClient client = new();
        client.Client.ReceiveTimeout = ANSWER_TIMEOUT_IN_MS;
        client.Connect(IPAddress.Loopback, port);

        for (int i = 0; i < TRIES; i++)
        {
            try
            {
                client.Send(Encoding.ASCII.GetBytes(STATUS_COMMAND));
                IPEndPoint? sender = null;
                // "GET_STATUS PLAYING playstation,name of the game", or "GET_STATUS CONTENTLESS".
                string[] answer = Encoding.UTF8.GetString(client.Receive(ref sender)).Trim().Split(' ', 3);

                return answer.Length == 3 ? answer[2] : null;
            }
            catch (SocketException)
            {
                // Not there, or too late.
            }
        }

        return null;
    }

    public override (ProcessMemory Memory, PsxRam Ram) Open(object emulator)
    {
        _memory?.Dispose();
        _memory = new RetroArchMemory(port);

        return (_memory, PsxRam.WithoutEmulator);
    }

    public void Dispose() => _memory?.Dispose();
}