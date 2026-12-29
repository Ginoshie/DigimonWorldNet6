using System.Windows;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiMap;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiMap.Dialogs;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.DigiMap;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class GameFileViewModelTests
{
    private FakeDisc _disc = null!;
    private DigiMapViewModel _digiMap = null!;
    private Window _window = null!;
    private bool _isClosed;
    private GameFileViewModel _sut = null!;

    [SetUp]
    public void SetUp()
    {
        SynchronizationContext.SetSynchronizationContext(new SynchronizationContext());
        _disc = new FakeDisc();
        _digiMap = new DigiMapViewModel();
        _window = new Window();
        _isClosed = false;
        _window.Closed += (_, _) => _isClosed = true;
        _sut = new GameFileViewModel(_window, _digiMap);
    }

    [TearDown]
    public void TearDown()
    {
        _digiMap.UnloadDisc();
        _digiMap.Dispose();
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
        Open("Roms");
        _sut.Folder.ShouldBe(Path.Combine(folder, "Roms"));
        _sut.Entries.ShouldHaveSingleItem().Kind.ShouldBe(FileEntryKind.GameFile);

        _sut.UpCommand.Execute(null);
        _sut.SelectedEntry!.Name.ShouldBe("Roms");

        _sut.OpenCommand.Execute(null);
        Open("Game [Vice].BIN");
        _isClosed.ShouldBeTrue();
        _digiMap.DiscPath.ShouldBe(file);

        // The next time it starts at this file.
        new GameFileViewModel(new Window(), _digiMap).SelectedEntry!.Path.ShouldBe(file);

        _digiMap.UnloadDisc();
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
        _digiMap.OpenDisc(_disc.Path);
        _sut.ShowFolder(Path.GetDirectoryName(europe.Path));

        // Act
        Open(Path.GetFileName(europe.Path));

        // Assert
        (_isClosed, _sut.HasFile).ShouldBe((false, true));
        _digiMap.DiscPath.ShouldBe(_disc.Path);
        _sut.Message.ShouldBe("This is the PAL version, choose a US version ROM.");
    }

    [Test]
    public void Unload_ShouldForgetTheFile_WhenOneIsLoaded()
    {
        // Arrange
        _digiMap.OpenDisc(_disc.Path);

        // Act
        _sut.UnloadCommand.Execute(null);

        // Assert
        (_digiMap.HasDisc, _sut.HasFile, _isClosed).ShouldBe((false, false, false));
        _sut.Message.ShouldBe("Choose a US version ROM to read the map data from.");
    }

    private void Open(string name)
    {
        _sut.SelectedEntry = _sut.Entries.Single(entry => entry.Name == name);
        _sut.OpenCommand.Execute(null);
    }
}