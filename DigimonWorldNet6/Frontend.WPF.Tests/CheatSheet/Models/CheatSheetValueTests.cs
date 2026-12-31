using DigimonWorld.Frontend.Common.ViewModelComponents;
using DigimonWorld.Frontend.Common.CheatSheet;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.CheatSheet.Models;

[TestFixture]
public sealed class CheatSheetValueTests
{
    private long _inGame;
    private int _updates;

    [SetUp]
    public void SetUp()
    {
        _inGame = 0;
        _updates = 0;
    }

    [Test]
    public void OnOffValue_ShouldFollowTheGame_UnlessItIsLocked()
    {
        // Arrange
        MemoryValueViewModel sut = new("Sick", () => _inGame == 1, value => _inGame = value ? 1 : 0);

        // Act & Assert
        ShouldFollowTheGame(sut, () => sut.Value ? 1 : 0, value => sut.Value = value == 1, isLocked => sut.IsLocked = isLocked);
    }

    [Test]
    public void Number_ShouldFollowTheGame_UnlessItIsLocked()
    {
        // Arrange
        NumericMemoryValueViewModel sut = new("HP", () => (int)_inGame, value => _inGame = value);

        // Act & Assert
        ShouldFollowTheGame(sut, () => sut.Value, value => sut.Value = (int)value, isLocked => sut.IsLocked = isLocked);
        ShouldWaitWhileTheUserTypes(sut, isEditing => sut.IsEditing = isEditing);
    }

    [Test]
    public void LargeNumber_ShouldFollowTheGame_UnlessItIsLocked()
    {
        // Arrange
        LongMemoryValueViewModel sut = new("RNG", () => _inGame, value => _inGame = value);

        // Act & Assert
        ShouldFollowTheGame(sut, () => sut.Value, value => sut.Value = value, isLocked => sut.IsLocked = isLocked);
        ShouldWaitWhileTheUserTypes(sut, isEditing => sut.IsEditing = isEditing);
    }

    private void ShouldFollowTheGame<T>(T sut, Func<long> getValue, Action<long> setValue, Action<bool> setLocked) where T : BaseViewModel, IRefreshable, ILockableValue
    {
        sut.PropertyChanged += (_, args) => _updates += args.PropertyName == "Value" ? 1 : 0;

        // The view only hears about it when something changed.
        Refresh(sut, 0);
        _inGame = 1;
        Refresh(sut, 1);
        Refresh(sut, 0);

        // The user changes it, and the game changes it back.
        setValue(0);
        (_inGame, getValue()).ShouldBe((0, 0));
        Refresh(sut, 0);
        _inGame = 1;
        sut.PushLockedValueToMemory();
        _inGame.ShouldBe(1);
        Refresh(sut, 1);

        sut.ShouldTellEveryChange(() => setLocked(true));
        _inGame = 0;
        Refresh(sut, 0);
        sut.PushLockedValueToMemory();
        _inGame.ShouldBe(1);

        setLocked(false);
        _inGame = 0;
        Refresh(sut, 1);
    }

    private void ShouldWaitWhileTheUserTypes(IRefreshable sut, Action<bool> setEditing)
    {
        setEditing(true);
        _inGame = 1;
        Refresh(sut, 0);

        setEditing(false);
        Refresh(sut, 1);
    }

    private void Refresh(IRefreshable sut, int expectedUpdates)
    {
        _updates = 0;
        sut.Refresh();
        _updates.ShouldBe(expectedUpdates);
    }
}