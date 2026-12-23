using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.CheatSheet.Models;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.CheatSheet.Models;

[TestFixture]
public sealed class MemoryValueViewModelTests
{
    private bool _ram;

    [Test]
    public void ReassertLock_ShouldWriteHeldValue_WhenLocked()
    {
        // Arrange
        _ram = false;
        MemoryValueViewModel sut = new("Flag", () => _ram, v => _ram = v) { Value = true };
        _ram = false;
        sut.IsLocked = true;

        // Act
        sut.PushLockedValueToMemory();

        // Assert
        _ram.ShouldBeTrue();
    }

    [Test]
    public void ReassertLock_ShouldNotWrite_WhenUnlocked()
    {
        // Arrange
        _ram = false;
        MemoryValueViewModel sut = new("Flag", () => _ram, v => _ram = v) { Value = true };
        _ram = false;

        // Act
        sut.PushLockedValueToMemory();

        // Assert
        _ram.ShouldBeFalse();
    }

    [Test]
    public void Refresh_ShouldNotAdoptGameValueAsHeld_WhenLocked()
    {
        // Arrange
        _ram = true;
        MemoryValueViewModel sut = new("Flag", () => _ram, v => _ram = v) { Value = true, IsLocked = true };

        // Act
        _ram = false;
        sut.Refresh();
        sut.PushLockedValueToMemory();

        // Assert
        _ram.ShouldBeTrue();
    }
}
