using MemoryAccess.Core;
using MemoryAccess;
using NUnit.Framework;
using Shared.Services;
using Shouldly;

namespace Frontend.WPF.Tests.MemoryValues;

[TestFixture]
public sealed class LiveMemoryReaderTests
{
    [Test]
    public void Constructor_ShouldLookForSavedEmulator_WhenAnotherEmulatorWasSelected()
    {
        // Arrange
        string original = UserConfigurationManager.EmulatorLinkConfig.SelectedProcessName;
        UserConfigurationManager.EmulatorLinkConfig.SelectedProcessName = "my-duckstation";

        try
        {
            // Act
            using LiveMemoryReader sut = (LiveMemoryReader)Activator.CreateInstance(typeof(LiveMemoryReader), nonPublic: true)!;

            // Assert
            sut.Source.ShouldBeOfType<WindowsEmulatorSource>().ProcessName.ShouldBe("my-duckstation");
        }
        finally
        {
            UserConfigurationManager.EmulatorLinkConfig.SelectedProcessName = original;
        }
    }
}