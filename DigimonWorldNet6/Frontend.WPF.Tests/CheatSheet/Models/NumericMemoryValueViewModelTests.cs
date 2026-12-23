using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.CheatSheet.Models;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.CheatSheet.Models;

[TestFixture]
public sealed class NumericMemoryValueViewModelTests
{
    private int _ram;

    [Test]
    public void ReassertLock_ShouldWriteHeldValue_WhenLocked()
    {
        // Arrange
        _ram = 5;
        NumericMemoryValueViewModel sut = new("Stat", () => _ram, v => _ram = v) { Value = 10 };
        _ram = 99;
        sut.IsLocked = true;

        // Act
        sut.PushLockedValueToMemory();

        // Assert
        _ram.ShouldBe(10);
    }

    [Test]
    public void ReassertLock_ShouldNotWrite_WhenUnlocked()
    {
        // Arrange
        _ram = 5;
        NumericMemoryValueViewModel sut = new("Stat", () => _ram, v => _ram = v) { Value = 10 };
        _ram = 99;

        // Act
        sut.PushLockedValueToMemory();

        // Assert
        _ram.ShouldBe(99);
    }

    [Test]
    public void ReassertLock_ShouldWriteHeldValue_WhenEditing()
    {
        // Arrange
        _ram = 5;
        NumericMemoryValueViewModel sut = new("Stat", () => _ram, v => _ram = v) { Value = 10, IsLocked = true, IsEditing = true };
        _ram = 99;

        // Act
        sut.PushLockedValueToMemory();

        // Assert
        _ram.ShouldBe(10);
    }

    [Test]
    public void Refresh_ShouldNotAdoptGameValueAsHeld_WhenLocked()
    {
        // Arrange
        _ram = 10;
        NumericMemoryValueViewModel sut = new("Stat", () => _ram, v => _ram = v) { Value = 10, IsLocked = true };

        // Act
        _ram = 99;
        sut.Refresh();
        sut.PushLockedValueToMemory();

        // Assert
        _ram.ShouldBe(10);
    }
}
