using MemoryAccess.Core;
using NUnit.Framework;
using Shared.Enums;
using Shouldly;

namespace Frontend.WPF.Tests.RetroArch;

[TestFixture]
public sealed class RetroArchCommandsTests
{
    private FakeRetroArch _retroArch = null!;
    private RetroArchCommands _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _retroArch = new FakeRetroArch { Game = null };
        _sut = new RetroArchCommands(_retroArch.Port);
    }

    [TearDown]
    public void TearDown() => _retroArch.Dispose();

    [Test]
    public void IsPlaying_ShouldTellWhetherAGameRuns()
    {
        // Act & Assert
        _sut.IsPlaying().ShouldBe(false);
        _retroArch.Game = "playstation,dw1";
        _sut.IsPlaying().ShouldBe(true);
        _retroArch.IsFrozen = true;
        _sut.IsPlaying().ShouldBeNull();
    }

    [Test]
    public void InstallCore_ShouldFindTheCoreInTheMenu_WhenAnotherMenuIsOpen()
    {
        // Arrange
        _retroArch.Menu.AddRange(["Load Content", "sdcard"]);

        // Act
        bool result = _sut.InstallCore(RetroArchCore.PcsxRearmed);

        // Assert
        result.ShouldBeTrue();
        _retroArch.HasCore.ShouldBeTrue();
        _retroArch.Menu.ShouldBe(["Main Menu", "Load Core", "Core Downloader", "Sony - PlayStation"]);
    }

    [TestCase(0)]
    [TestCase(2)]
    public void InstallCore_ShouldFindTheCore_InTheMenuOfOtherVersions(int groups)
    {
        // Arrange
        _retroArch.Groups = groups;

        // Act & Assert
        _sut.InstallCore(RetroArchCore.PcsxRearmed).ShouldBeTrue();
        _retroArch.HasCore.ShouldBeTrue();
    }

    [Test]
    public void InstallCore_ShouldInstallBeetlePsx_AndNotTheOtherVersionOfIt()
    {
        // Act
        bool result = _sut.InstallCore(RetroArchCore.BeetlePsx);

        // Assert
        result.ShouldBeTrue();
        _sut.FindCores().ShouldBe([RetroArchCore.BeetlePsx]);
        _retroArch.Menu.ShouldBe(["Main Menu", "Load Core", "Core Downloader", "Sony - PlayStation"]);
    }

    [Test]
    public void InstallCore_ShouldNotUseTheListOfBefore_WhenAnotherCoreIsInstalled()
    {
        // Arrange
        _retroArch.HasCore = true;
        _retroArch.Groups = 2;

        // Act & Assert
        _sut.InstallCore(RetroArchCore.BeetlePsx).ShouldBeTrue();
        _sut.FindCores().ShouldBe([RetroArchCore.PcsxRearmed, RetroArchCore.BeetlePsx]);
    }

    [TestCase("Laad core", "Een Core Downloaden")]
    [TestCase("Lataa ydin", "Lataa ydin")]
    [TestCase("コアをロード", "コアをダウンロード...")]
    public void InstallCore_ShouldFindTheCore_InOtherLanguages(string loadCore, string downloadCore)
    {
        // Arrange
        _retroArch.LoadCoreText = loadCore;
        _retroArch.DownloadCoreText = downloadCore;
        _retroArch.Menu.Add(loadCore);

        // Act & Assert
        _sut.InstallCore(RetroArchCore.PcsxRearmed).ShouldBeTrue();
        _retroArch.HasCore.ShouldBeTrue();
    }

    [Test]
    public void InstallCore_ShouldLeaveTheMenuAlone_WhenTheCoreIsThere()
    {
        // Arrange
        _retroArch.HasCore = true;

        // Act
        bool result = _sut.InstallCore(RetroArchCore.PcsxRearmed);

        // Assert
        result.ShouldBeTrue();
        _retroArch.Commands.ShouldBe(["LIST_CORES"]);
    }

    [TestCase("Something else", "Download a Core")]
    [TestCase("Load Core", "Something else")]
    public void InstallCore_ShouldFail_WhenTheMenuIsDifferent(string loadCore, string downloadCore)
    {
        // Arrange
        _retroArch.LoadCoreText = loadCore;
        _retroArch.DownloadCoreText = downloadCore;

        // Act & Assert
        _sut.InstallCore(RetroArchCore.PcsxRearmed).ShouldBeFalse();
        _retroArch.HasCore.ShouldBeFalse();
    }

    [Test]
    public void InstallCore_ShouldFail_WhenRetroArchDoesNotAnswer()
    {
        // Arrange
        _retroArch.IsFrozen = true;

        // Act & Assert
        _sut.InstallCore(RetroArchCore.PcsxRearmed).ShouldBeFalse();
    }

    [Test]
    public void MenuTexts_ShouldHaveTheNameInEveryLanguage_WithoutMistakes()
    {
        // Act & Assert: an empty name would fit every entry of the menu.
        foreach (string[] texts in new[] { RetroArchMenuText.LoadCore, RetroArchMenuText.DownloadCore })
        {
            texts.Length.ShouldBeGreaterThan(30);
            texts.ShouldBeUnique();
            texts.ShouldAllBe(text => text.Length > 3 && text == text.Trim());
        }

        RetroArchMenuText.LoadCore[0].ShouldBe("Load Core");
        RetroArchMenuText.DownloadCore[0].ShouldBe("Download a Core");
    }
}