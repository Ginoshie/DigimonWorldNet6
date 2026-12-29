using System.Windows.Input;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar.Dialogs;

/// <summary>A row of the file browser.</summary>
/// <param name="Details">The size of a file.</param>
/// <param name="OpenCommand">Runs on a double click.</param>
public sealed record FileEntry(FileEntryKind Kind, string Name, string Path, string Details, ICommand OpenCommand);