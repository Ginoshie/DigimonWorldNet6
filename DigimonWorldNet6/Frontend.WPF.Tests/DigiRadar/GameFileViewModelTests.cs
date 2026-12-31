using System.Windows;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar.Dialogs;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.DigiRadar;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class GameFileViewModelTests
{
    private FakeDisc _disc = null!;
    private DigiRadarViewModel _digiRadar = null!;
    private Window _window = null!;
    private bool _isClosed;
    private GameFileViewModel _sut = null!;

    [SetUp]
    public void SetUp()
    {
        SynchronizationContext.SetSynchronizationContext(new SynchronizationContext());
        _disc = new FakeDisc();
        _digiRadar = new DigiRadarViewModel();
        _window = new Window();
        _isClosed = false;
        _window.Closed += (_, _) => _isClosed = true;
        _sut = new GameFileViewModel(_window, _digiRadar);
    }

    [TearDown]
    public void TearDown()
    {
        _digiRadar.UnloadDisc();
        _digiRadar.Dispose();
        _disc.Dispose();
    }

    [Test]
    public void Open_ShouldGoThroughTheFoldersToTheFile_WhenEachIsSelected()
    {
        // Arrange
        string folder = Directory.CreateTempSubdirectory("dw1 tool ").FullName;
        Directory.CreateDirectory(Path.Combine(folder, "Roms"));
        string file = Path.Combine(folder, "Roms", "Game [Vice].BIN");
        File.Copy(_disc.Path, file);
        File.WriteAllText(Path.Combine(folder, "Roms", "Game.cue"), "");
        _sut.ShowFolder(folder);

        // Act & Assert
        _sut.ShouldTellEveryChange(() => Open("Roms"));
        _sut.Folder.ShouldBe(Path.Combine(folder, "Roms"));
        _sut.Entries.ShouldHaveSingleItem().Kind.ShouldBe(FileEntryKind.GameFile);

        _sut.UpCommand.Execute(null);
        _sut.SelectedEntry!.Name.ShouldBe("Roms");

        _sut.OpenCommand.Execute(null);
        Open("Game [Vice].BIN");
        _isClosed.ShouldBeTrue();
        _digiRadar.DiscPath.ShouldBe(file);

        // The next time it starts at this file.
        new GameFileViewModel(new Window(), _digiRadar).SelectedEntry!.Path.ShouldBe(file);

        _digiRadar.UnloadDisc();
        Directory.Delete(folder, true);
    }

    [Test]
    public void Up_ShouldEndAtTheDrives_WhenAFolderIsOpen()
    {
        // Arrange
        string drive = Path.GetPathRoot(Path.GetTempPath())!;
        _sut.ShowFolder(drive);

        // Act
        _sut.UpCommand.Execute(null);

        // Assert
        (_sut.Folder, _sut.CanGoUp).ShouldBe((null, false));
        _sut.SelectedEntry!.Kind.ShouldBe(FileEntryKind.Drive);
        _sut.SelectedEntry.Path.ShouldBe(drive);
    }

    [Test]
    public void ShowFolder_ShouldStayWhereItIs_WhenTheFolderCannotBeOpened()
    {
        // Act
        _sut.ShowFolder(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()));

        // Assert
        _sut.Folder.ShouldBeNull();
        _sut.Entries.ShouldNotBeEmpty();
        _sut.Message.ShouldBe("This folder can't be opened, choose another folder.");
    }

    [Test]
    public void Open_ShouldTellWhatIsWrong_WhenTheFileCannotBeUsed()
    {
        // Arrange
        using FakeDisc europe = new(programName: "SLES_029.14");
        _sut.ShowFolder(Path.GetDirectoryName(europe.Path));

        // Act
        Open(Path.GetFileName(europe.Path));

        // Assert
        _isClosed.ShouldBeFalse();
        _sut.HasFile.ShouldBeFalse();
        _sut.Message.ShouldBe("This is the PAL version, choose a US version ROM.");
    }

    [Test]
    public void Open_ShouldStayOpenWithTheOldFile_WhenAnotherOneCannotBeUsed()
    {
        // Arrange
        using FakeDisc europe = new(programName: "SLES_029.14");
        _digiRadar.OpenDisc(_disc.Path);
        _sut.ShowFolder(Path.GetDirectoryName(europe.Path));

        // Act
        Open(Path.GetFileName(europe.Path));

        // Assert
        (_isClosed, _sut.HasFile).ShouldBe((false, true));
        _digiRadar.DiscPath.ShouldBe(_disc.Path);
        _sut.Message.ShouldBe("This is the PAL version, choose a US version ROM.");
    }

    [Test]
    public void Unload_ShouldForgetTheFileAndClose_WhenOneIsLoaded()
    {
        // Arrange
        _digiRadar.OpenDisc(_disc.Path);

        // Act
        _sut.UnloadCommand.Execute(null);

        // Assert
        (_digiRadar.HasDisc, _isClosed).ShouldBe((false, true));
    }

    [Test]
    public void Message_ShouldTellWhatToDo_WhenAFolderIsOpened()
    {
        // Arrange
        string folder = Directory.CreateTempSubdirectory("dw1 tool ").FullName;

        // Act & Assert: without and with a loaded file.
        _sut.Message.ShouldBe("Choose a US version ROM to read the map data from.");
        _sut.Location.ShouldBe("This computer");
        _sut.ShowFolder(folder);
        _sut.Entries.ShouldBeEmpty();
        _sut.Message.ShouldBe("No ROMs in this folder, choose another folder.");
        _sut.Location.ShouldBe(folder.Replace('\\', '/'));

        _digiRadar.OpenDisc(_disc.Path);
        _sut.ShowFolder(null);
        _sut.Message.ShouldBe($"Loaded: {_digiRadar.DiscVersion}. Choose another ROM to replace it.");

        Directory.Delete(folder);
    }

    [Test]
    public void Entries_ShouldHaveTheFoldersAndThenTheRoms_WhenAFolderHasMoreFiles()
    {
        // Arrange
        string folder = Directory.CreateTempSubdirectory("dw1 tool ").FullName;
        Directory.CreateDirectory(Path.Combine(folder, "z"));
        Directory.CreateDirectory(Path.Combine(folder, "A"));
        Directory.CreateDirectory(Path.Combine(folder, "hidden")).Attributes |= FileAttributes.Hidden;

        foreach ((string name, int megabytes) in new[] { ("c.iso", 1), ("B.bin", 3), ("a.img", 0), ("d.txt", 0) })
        {
            using FileStream file = File.Create(Path.Combine(folder, name));
            file.SetLength(megabytes * 1024 * 1024);
        }

        // Act
        _sut.ShowFolder(folder);

        // Assert
        _sut.Entries.Select(entry => (entry.Kind, entry.Name, entry.Details)).ShouldBe(
        [
            (FileEntryKind.Folder, "A", ""), (FileEntryKind.Folder, "z", ""),
            (FileEntryKind.GameFile, "a.img", "0 MB"), (FileEntryKind.GameFile, "B.bin", "3 MB"), (FileEntryKind.GameFile, "c.iso", "1 MB")
        ]);

        Directory.Delete(folder, true);
    }

    [Test]
    public void Commands_ShouldDoNothing_WhenNothingIsSelectedAndThereIsNoFolderAbove()
    {
        // Arrange
        IReadOnlyList<FileEntry> start = _sut.Entries;
        _sut.SelectedEntry = null;

        // Act
        _sut.OpenCommand.Execute(null);
        _sut.UpCommand.Execute(null);

        // Assert
        _sut.Entries.ShouldBeSameAs(start);
        start.Last().Name.ShouldStartWith("Drive ");
        start.Last().Name.ShouldEndWith(":");
        _isClosed.ShouldBeFalse();

        _sut.CancelCommand.Execute(null);
        _isClosed.ShouldBeTrue();
    }

    private void Open(string name)
    {
        _sut.SelectedEntry = _sut.Entries.Single(entry => entry.Name == name);
        _sut.OpenCommand.Execute(null);
    }
}