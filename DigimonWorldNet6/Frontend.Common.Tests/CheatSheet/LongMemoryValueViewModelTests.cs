using DigimonWorld.Frontend.Common.CheatSheet;
using NUnit.Framework;
using Shouldly;

namespace Frontend.Common.Tests.CheatSheet;

[TestFixture]
public sealed class LongMemoryValueViewModelTests
{
    private long _ram;

    [Test]
    public void ReassertLock_ShouldWriteHeldValue_WhenLocked()
    {
        // Arrange
        _ram = 5;
        LongMemoryValueViewModel sut = new("RNG", () => _ram, v => _ram = v) { Value = 10 };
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
        LongMemoryValueViewModel sut = new("RNG", () => _ram, v => _ram = v) { Value = 10 };
        _ram = 99;

        // Act
        sut.PushLockedValueToMemory();

        // Assert
        _ram.ShouldBe(99);
    }

    [Test]
    public void Refresh_ShouldNotAdoptGameValueAsHeld_WhenLocked()
    {
        // Arrange
        _ram = 10;
        LongMemoryValueViewModel sut = new("RNG", () => _ram, v => _ram = v) { Value = 10, IsLocked = true };

        // Act
        _ram = 99;
        sut.Refresh();
        sut.PushLockedValueToMemory();

        // Assert
        _ram.ShouldBe(10);
    }

    [Test]
    public void Refresh_ShouldOnlyNotify_WhenTheGameValueChangedAndTheFieldIsNotEdited()
    {
        // Arrange
        _ram = 10;
        LongMemoryValueViewModel sut = new("RNG", () => _ram, v => _ram = v);
        sut.Refresh();
        List<string?> notifications = [];
        sut.PropertyChanged += (_, e) => notifications.Add(e.PropertyName);

        // Act & Assert
        sut.Refresh();
        notifications.ShouldBeEmpty();

        _ram = 11;
        sut.IsEditing = true;
        notifications.Clear();
        sut.Refresh();
        notifications.ShouldBeEmpty();

        sut.IsEditing = false;
        notifications.Clear();
        sut.Refresh();
        notifications.ShouldBe([nameof(LongMemoryValueViewModel.Value)]);
        sut.Value.ShouldBe(11);
    }
}