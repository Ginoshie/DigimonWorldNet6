using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using DigimonWorld.Frontend.Common.ViewModelComponents;
using DigimonWorld.Frontend.WPF.ViewModelComponents;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar.Dialogs;

/// <summary>Lets the user go through the folders of the computer to the game file for the Digi-Radar.</summary>
public sealed class GameFileViewModel : BaseViewModel
{
    private const string COMPUTER = "This computer";
    private const double BYTES_PER_MEGABYTE = 1024 * 1024;

    private static readonly string[] _extensions = [".bin", ".img", ".iso"];
    private static readonly EnumerationOptions _visibleOnly = new() { IgnoreInaccessible = false, AttributesToSkip = FileAttributes.Hidden | FileAttributes.System };

    private readonly Window _window;
    private readonly DigiRadarViewModel _digiRadar;

    public GameFileViewModel(Window window, DigiRadarViewModel digiRadar)
    {
        _window = window;
        _digiRadar = digiRadar;

        OpenCommand = new CommandHandler(Open);
        UpCommand = new CommandHandler(GoUp);
        UnloadCommand = new CommandHandler(Unload);
        CancelCommand = new CommandHandler(window.Close);

        string? folder = Path.GetDirectoryName(digiRadar.DiscPath);
        ShowFolder(Directory.Exists(folder) ? folder : null);
        SelectedEntry = Entries.FirstOrDefault(entry => entry.Path == digiRadar.DiscPath);
    }

    public ICommand OpenCommand { get; }

    public ICommand UpCommand { get; }

    public ICommand UnloadCommand { get; }

    public ICommand CancelCommand { get; }

    public IReadOnlyList<FileEntry> Entries
    {
        get;
        private set => SetField(ref field, value);
    } = [];

    public FileEntry? SelectedEntry
    {
        get;
        set => SetField(ref field, value);
    }

    /// <summary>The folder that is open. Null for the start, with the drives.</summary>
    public string? Folder
    {
        get;
        private set
        {
            SetField(ref field, value);

            OnPropertyChanged(nameof(Location));
            OnPropertyChanged(nameof(CanGoUp));
        }
    }

    /// <summary>With the slashes that the font of the game has.</summary>
    public string Location => Folder?.Replace('\\', '/') ?? COMPUTER;

    public bool CanGoUp => Folder != null;

    public bool HasFile => _digiRadar.HasDisc;

    /// <summary>What the user should know: what is loaded, or why something does not work.</summary>
    public string Message
    {
        get;
        private set => SetField(ref field, value);
    } = string.Empty;

    /// <param name="folder">Null for the start, with the drives.</param>
    internal void ShowFolder(string? folder)
    {
        try
        {
            Entries = folder == null ? GetStart() : GetContent(folder);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Message = "This folder can't be opened, choose another folder.";
            return;
        }

        Folder = folder;
        SelectedEntry = null;
        Message = Entries.Count == 0 ? "No ROMs in this folder, choose another folder." : GetLoadedFile();
    }

    private void Open()
    {
        if (SelectedEntry is not { } entry)
        {
            return;
        }

        if (entry.Kind == FileEntryKind.GameFile)
        {
            Use(entry.Path);
        } else
        {
            ShowFolder(entry.Path);
        }
    }

    /// <summary>Closes the window when the file is good, and otherwise tells why it is not.</summary>
    private void Use(string path)
    {
        bool isLoaded = _digiRadar.UseDisc(path);
        OnPropertyChanged(nameof(HasFile));

        if (isLoaded)
        {
            _window.Close();
        } else

        {
            Message = _digiRadar.DiscProblem;
        }
    }

    private void GoUp()
    {
        if (Folder is not { } previous)
        {
            return;
        }

        ShowFolder(Path.GetDirectoryName(previous));
        SelectedEntry = Entries.FirstOrDefault(entry => entry.Path == previous);
    }

    /// <summary>The page then has the choice between the emulator and a file.</summary>
    private void Unload()
    {
        _digiRadar.UnloadDisc();
        _window.Close();
    }

    private string GetLoadedFile() => HasFile ? $"Loaded: {_digiRadar.DiscVersion}. Choose another ROM to replace it." : "Choose a US version ROM to read the map data from.";

    /// <summary>The folders where a game file often is, and the drives.</summary>
    private List<FileEntry> GetStart()
    {
        string user = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string[] folders =
        [
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            Path.Combine(user, "Downloads"),
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
        ];

        // Asking a drive whether it is ready can take long, so a drive that is not says so when it is opened.
        return folders.Where(Directory.Exists).Select(folder => CreateEntry(FileEntryKind.Folder, Path.GetFileName(folder), folder))
            .Concat(DriveInfo.GetDrives().Select(drive => CreateEntry(FileEntryKind.Drive, $"Drive {drive.Name.TrimEnd('\\')}", drive.Name)))
            .ToList();
    }

    private List<FileEntry> GetContent(string folder)
    {
        DirectoryInfo directory = new(folder);
        IEnumerable<FileEntry> folders = directory.EnumerateDirectories("*", _visibleOnly)
            .OrderBy(child => child.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(child => CreateEntry(FileEntryKind.Folder, child.Name, child.FullName));
        IEnumerable<FileEntry> files = directory.EnumerateFiles("*", _visibleOnly)
            .Where(file => _extensions.Contains(file.Extension, StringComparer.OrdinalIgnoreCase))
            .OrderBy(file => file.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(file => CreateEntry(FileEntryKind.GameFile, file.Name, file.FullName, $"{file.Length / BYTES_PER_MEGABYTE:0} MB"));

        return folders.Concat(files).ToList();
    }

    private FileEntry CreateEntry(FileEntryKind kind, string name, string path, string details = "") => new(kind, name, path, details, OpenCommand);
}