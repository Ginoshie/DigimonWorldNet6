using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using Shared.Enums;

namespace MemoryAccess.Core;

/// <summary>Asks RetroArch what it has, and lets it install the core, through its network commands. Everything here waits for answers, so never use it on the thread of the screen.</summary>
public sealed partial class RetroArchCommands(int port = RetroArchSource.DEFAULT_PORT)
{
    private const string PATH = "PATH ";

    private const int ANSWER_TIMEOUT_IN_MS = 500;
    private const int TRIES = 4;
    private const int POLL_IN_MS = 300;
    private const int MENU_DEPTH = 20;
    private const int SCROLL_IN_MS = 1000;

    // The groups around the core. Every version of RetroArch has other ones: none, only the consoles, or both.
    private static readonly string[] _groups = ["Emulator", "Sony - PlayStation"];

    // It does not answer while it makes a long list.
    private static readonly TimeSpan _busyTimeout = TimeSpan.FromSeconds(10);

    // The list comes from the internet.
    private static readonly TimeSpan _listTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan _downloadTimeout = TimeSpan.FromSeconds(90);

    /// <returns>Null when RetroArch does not answer: it is not there, or another window has the focus.</returns>
    public bool? IsPlaying() => Ask("GET_STATUS") is { } status ? !status.Contains("CONTENTLESS", StringComparison.Ordinal) : null;

    /// <summary>The name of the core in the menu of RetroArch.</summary>
    public static string GetName(RetroArchCore core) => core == RetroArchCore.BeetlePsx ? "Beetle PSX" : "PCSX ReARMed";

    public static string GetFile(RetroArchCore core) => core == RetroArchCore.BeetlePsx ? "mednafen_psx_libretro_android.so" : "pcsx_rearmed_libretro_android.so";

    public IReadOnlyList<RetroArchCore> FindCores()
    {
        string cores = Ask("LIST_CORES") ?? string.Empty;

        return Enum.GetValues<RetroArchCore>().Where(core => cores.Contains(GetFile(core), StringComparison.Ordinal)).ToList();
    }

    /// <summary>Lets RetroArch download the core with its own menu, because it does not accept one of another app.</summary>
    /// <returns>Whether the core is there.</returns>
    public bool InstallCore(RetroArchCore core)
    {
        string name = GetName(core);

        if (HasCore())
        {
            return true;
        }

        if (Ask("MENU show") == null)
        {
            return false;
        }

        // RetroArch can also be in the middle of a list.
        for (int i = 0; i < MENU_DEPTH && !IsMainMenu(); i++)
        {
            Ask("MENU b");
        }

        if (!Open(RetroArchMenuText.LoadCore) || !Open(RetroArchMenuText.DownloadCore))
        {
            return false;
        }

        for (int i = 0; i < _groups.Length; i++)
        {
            string[] groups = _groups[i..];

            // The list of before can still be there for a moment. It can also have a group "Emulator", with the cores that are installed.
            if (!WaitUntil(() => !HasEntry(RetroArchMenuText.DownloadCore) && (HasCoreEntry() || HasEntry(groups)), _listTimeout))
            {
                return false;
            }

            if (!HasCoreEntry() && HasEntry(groups[0]) && !Open(groups[0]))
            {
                return false;
            }
        }

        return WaitUntil(HasCoreEntry, _busyTimeout) && Choose(IsCoreEntry) && WaitUntil(HasCore, _downloadTimeout);

        bool HasCore() => FindCores().Contains(core);

        bool HasCoreEntry() => FindEntry(IsCoreEntry) != null;

        // The core also has the name of the console: "Sony - PlayStation (Beetle PSX)". There is a "Beetle PSX HW" too.
        bool IsCoreEntry(string entry) => entry.EndsWith(name, StringComparison.Ordinal) || entry.Contains($"({name})", StringComparison.Ordinal);
    }

    /// <summary>Only the first menu of a tab has no path. In some languages the next menu has an entry with the same name.</summary>
    private bool IsMainMenu() => Ask("MENU show") is { } menu && !menu.Contains(PATH, StringComparison.Ordinal) && HasEntry(RetroArchMenuText.LoadCore);

    private bool HasEntry(params string[] text) => FindEntry(text.Contains) != null;

    private bool Choose(Func<string, bool> isEntry)
    {
        if (Select(isEntry) == null)
        {
            return false;
        }

        // No answer means that it is busy with it.
        Ask("MENU a");

        return true;
    }

    /// <summary>Between pictures, a press on another one only selects it, so that always comes first.</summary>
    /// <returns>The menu, or null when the entry is not there.</returns>
    private string? Select(Func<string, bool> isEntry)
    {
        if (FindEntry(isEntry) is not { } entry)
        {
            return null;
        }

        string? menu = Ask($"MENU select {entry}");

        // It ignores a press while the list still scrolls to the entry.
        Thread.Sleep(SCROLL_IN_MS);

        return menu;
    }

    private bool Open(params string[] text)
    {
        if (Select(text.Contains) is not { } menu)
        {
            return false;
        }

        string? path = GetPath(menu);
        Ask("MENU a");

        return WaitUntil(IsOpened, _busyTimeout);

        bool IsOpened() => GetPath(Ask("MENU show")) is { } current && current != path;
    }

    /// <summary>A long list comes in pages.</summary>
    private int? FindEntry(Func<string, bool> isEntry)
    {
        int next = 0;

        while (Ask($"MENU show from {next}") is { } page)
        {
            List<(int Index, string Text)> entries = EntryRegex().Matches(page).Select(match => (int.Parse(match.Groups[1].Value), match.Groups[2].Value.Trim())).ToList();

            foreach ((int index, string entry) in entries)
            {
                if (isEntry(entry))
                {
                    return index;
                }
            }

            if (entries.Count == 0 || entries[^1].Index < next)
            {
                return null;
            }

            next = entries[^1].Index + 1;
        }

        return null;
    }

    private static string? GetTitle(string? menu) => menu?.Split('\n')[0].Replace("MENU ", string.Empty).Trim();

    /// <summary>The main menu has no path.</summary>
    private static string? GetPath(string? menu) => menu?.Split('\n').FirstOrDefault(line => line.StartsWith(PATH, StringComparison.Ordinal)) ?? GetTitle(menu);

    private static bool WaitUntil(Func<bool> condition, TimeSpan timeout)
    {
        long end = Environment.TickCount64 + (long)timeout.TotalMilliseconds;

        while (!condition())
        {
            if (Environment.TickCount64 > end)
            {
                return false;
            }

            Thread.Sleep(POLL_IN_MS);
        }

        return true;
    }

    private string? Ask(string command)
    {
        // Sending one of these twice would do it twice, and the menu forgets the first question when there is a second one.
        bool isSentOnce = command.StartsWith("MENU", StringComparison.Ordinal);

        using UdpClient client = new();
        client.Client.ReceiveTimeout = isSentOnce ? (int)_busyTimeout.TotalMilliseconds : ANSWER_TIMEOUT_IN_MS;
        client.Connect(IPAddress.Loopback, port);

        for (int i = 0; i < (isSentOnce ? 1 : TRIES); i++)
        {
            try
            {
                client.Send(Encoding.UTF8.GetBytes(command));
                IPEndPoint? sender = null;

                return Encoding.UTF8.GetString(client.Receive(ref sender));
            }
            catch (SocketException)
            {
                // Not there, or too late.
            }
        }

        return null;
    }

    // "149	Sony - PlayStation	", with the number first.
    [GeneratedRegex(@"^\D{0,3}(\d+)\t([^\t\n]*)", RegexOptions.Multiline)]
    private static partial Regex EntryRegex();
}