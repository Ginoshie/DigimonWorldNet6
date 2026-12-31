using Domain;
using MemoryAccess.MemoryValues.Digimon;
using NUnit.Framework;
using Shared.Enums;
using Shared.Services;
using Shared.Services.Events;
using Shouldly;

namespace Frontend.WPF.Tests.Emulator;

[TestFixture]
[Category("Emulator")]
public sealed class UserDigimonTests : ConnectedEmulatorTestBase
{
    private static UserDigimon Sut => Session.UserDigimon;

    [TearDown]
    public void RestoreVariant() => UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Original);

    [Test]
    public void Stats_ShouldBeTheOnesOfTheGame_WhenItIsRead()
    {
        // Arrange
        int parameterSignals = 0, conditionSignals = 0, profileSignals = 0;
        using IDisposable parameters = UserDigimonEventHub.ParameterStatsSynchronizedObservable.Subscribe(_ => Interlocked.Increment(ref parameterSignals));
        using IDisposable conditions = UserDigimonEventHub.ConditionStatsSynchronizedObservable.Subscribe(_ => Interlocked.Increment(ref conditionSignals));
        using IDisposable profile = UserDigimonEventHub.ProfileStatsSynchronizedObservable.Subscribe(_ => Interlocked.Increment(ref profileSignals));

        // Act: a value for every stat, and then the game is read.
        (Reader.ParameterStats.Hp, Reader.ParameterStats.Mp, Reader.ParameterStats.Offense, Reader.ParameterStats.Defense, Reader.ParameterStats.Speed, Reader.ParameterStats.Brains) = (1234, 2345, 111, 222, 333, 444);
        (Reader.ConditionStats.CareMistakes, Reader.ConditionStats.Happiness, Reader.ConditionStats.Discipline, Reader.ConditionStats.Battles) = (3, 55, 66, 77);
        Reader.ProfileStats.Weight = 28;
        Reader.TechniqueStats.FireTower = Reader.TechniqueStats.ProminenceBeam = true;
        Emulator.WriteByte(FakeEmulatorProcess.DIGIMON_TYPE, 5);

        // Assert
        UiThread.WaitUntil(() => Sut.DigimonName == DigimonName.Greymon && Sut.TechniqueCount == 2, "the game is read");
        UiThread.WaitUntil(() => parameterSignals > 0 && conditionSignals > 0 && profileSignals > 0, "everyone knows it");
        new[] { Sut.Hp, Sut.Mp, Sut.Off, Sut.Def, Sut.Speed, Sut.Brains }.ShouldBe([1234, 2345, 111, 222, 333, 444]);
        new[] { Sut.CareMistakes, Sut.Happiness, Sut.Discipline, Sut.Battles, Sut.Weight }.ShouldBe([3, 55, 66, 77, 28]);
        Sut.EvolutionStage.ShouldBe(EvolutionStage.Champion);
    }

    [Test]
    public void DigimonName_ShouldBeOfTheGameVersion_WhenModsUseTheSameId()
    {
        // Arrange
        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Vice);

        // Act
        Emulator.WriteByte(FakeEmulatorProcess.DIGIMON_TYPE, 62);

        // Assert
        UiThread.WaitUntil(() => Sut.DigimonName == DigimonName.Machinedramon, "the Digimon is the one of Vice");

        // Without a Digimon the last one stays, but the weight still follows the game.
        Emulator.WriteByte(FakeEmulatorProcess.DIGIMON_TYPE, 0);
        Reader.ProfileStats.Weight = 43;
        UiThread.WaitUntil(() => Reader.ProfileStats.DigimonType == 0 && Sut.Weight == 43, "there is no Digimon");
        UiThread.TryWaitUntil(() => Sut.DigimonName != DigimonName.Machinedramon, timeoutSeconds: 1).ShouldBeFalse();
    }
}