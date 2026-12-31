using INotifyPropertyChanged = System.ComponentModel.INotifyPropertyChanged;
using DigimonWorld.Frontend.Common.CheatSheet;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.Emulator;

[TestFixture]
[Category("Emulator")]
public sealed class CheatSheetViewModelTests : ConnectedEmulatorTestBase
{
    private const byte AGUMON_BIT = 1 << 3;
    private const byte BETAMON_BIT = 1 << 4;
    private const int EVOLVE_TRIGGER = 0x00134E50;

    private CheatSheetViewModel _sut = null!;

    [SetUp]
    public void SetUp()
    {
        Emulator.WriteByte(FakeEmulatorProcess.RECRUITMENT, 0);
        Emulator.WriteInt16(FakeEmulatorProcess.OFFENSE, 101);
        UiThread.WaitUntil(() => !Reader.Recruitment.Agumon && Reader.ParameterStats.Offense == 101, "the default values are read");

        _sut = new CheatSheetViewModel();
    }

    [TearDown]
    public void TearDown() => _sut.Dispose();

    [Test]
    public void EditedValue_ShouldBeWrittenToGame_WhenChanged()
    {
        // Act
        _sut.StatOffense.Value = 250;

        // Assert
        Emulator.ReadByte(FakeEmulatorProcess.OFFENSE).ShouldBe((byte)250);
    }

    [Test]
    public void LockedValue_ShouldBeRestored_WhenGameChangesIt()
    {
        // Arrange
        _sut.StatOffense.Value = 200;
        _sut.StatOffense.IsLocked = true;

        // Act
        Emulator.WriteInt16(FakeEmulatorProcess.OFFENSE, 50);

        // Assert
        UiThread.TryWaitUntil(() => Emulator.ReadByte(FakeEmulatorProcess.OFFENSE) == 200).ShouldBeTrue();
    }

    [Test]
    public void UnlockedValue_ShouldFollowGame_WhenGameChangesIt()
    {
        // Act
        Emulator.WriteInt16(FakeEmulatorProcess.OFFENSE, 77);

        // Assert
        UiThread.TryWaitUntil(() => _sut.StatOffense.Value == 77).ShouldBeTrue();
    }

    [Test]
    public void LockedRecruit_ShouldNotUndoRecruitGainedInGame_WhenTheyShareAByte()
    {
        // Arrange
        MemoryValueViewModel agumon = _sut.RecruitmentZonesLeft.Concat(_sut.RecruitmentZonesRight).SelectMany(zone => zone.Recruitments).Single(recruit => recruit.Label == "Agumon");
        agumon.Value = true;
        agumon.IsLocked = true;

        // Act - the game recruits Betamon, then several lock writes pass
        Emulator.WriteByte(FakeEmulatorProcess.RECRUITMENT, AGUMON_BIT | BETAMON_BIT);
        UiThread.TryWaitUntil(() => Emulator.ReadByte(FakeEmulatorProcess.RECRUITMENT) != (AGUMON_BIT | BETAMON_BIT), timeoutSeconds: 1).ShouldBeFalse();

        // Assert
        Emulator.ReadByte(FakeEmulatorProcess.RECRUITMENT).ShouldBe((byte)(AGUMON_BIT | BETAMON_BIT));
    }

    [Test]
    public void SelectedEvolveTarget_ShouldBeWrittenToTheGame_WhenItIsChosen()
    {
        // Arrange
        EvolveTargetOption target = _sut.EvolveTargets[^1];

        // Act
        _sut.SelectedEvolveTarget = target;

        // Assert
        (Emulator.ReadByte(EVOLVE_TRIGGER) | Emulator.ReadByte(EVOLVE_TRIGGER + 1) << 8).ShouldBe(target.Value & 0xFFFF);
    }

    [Test]
    public void IdealValues_ShouldBeTheOnesOfTheChosenEvolution_AndOnlyChangeWhatIsWrong()
    {
        // Arrange
        UiThread.WaitUntil(() => _sut.EvolutionTargetOptions.Count > 0, "the evolutions of Agumon are shown");
        EvolutionTargetOption maximum = _sut.EvolutionTargetOptions.First(option => option.Criteria.CareMistakes is { IsCareMistakesCriteriaAMaximum: true, CareMistakes: >= 0 });
        EvolutionTargetOption minimum = _sut.EvolutionTargetOptions.First(option => option.Criteria.CareMistakes is { IsCareMistakesCriteriaAMaximum: false, CareMistakes: > 0 });

        // Act & Assert
        SetIdealCareMistakes(maximum, maximum.Criteria.CareMistakes.CareMistakes + 5).ShouldBe(maximum.Criteria.CareMistakes.CareMistakes);
        SetIdealCareMistakes(maximum, 0).ShouldBe(0);
        SetIdealCareMistakes(minimum, 0).ShouldBe(minimum.Criteria.CareMistakes.CareMistakes);
        SetIdealCareMistakes(minimum, minimum.Criteria.CareMistakes.CareMistakes + 5).ShouldBe(minimum.Criteria.CareMistakes.CareMistakes + 5);

        _sut.IdealWeightCommand.Execute(null);
        _sut.ProfileWeight.Value.ShouldBe(minimum.Criteria.Weight.WeightTarget);

        // Without a choice nothing happens.
        _sut.SelectedEvolutionTarget = null;
        _sut.ProfileWeight.Value = 7;
        _sut.ConditionCareMistakes.Value = 50;
        _sut.IdealWeightCommand.Execute(null);
        _sut.IdealCareMistakesCommand.Execute(null);
        (_sut.ProfileWeight.Value, _sut.ConditionCareMistakes.Value).ShouldBe((7, 50));

        int SetIdealCareMistakes(EvolutionTargetOption option, int current)
        {
            _sut.SelectedEvolutionTarget = option;
            _sut.ConditionCareMistakes.Value = current;
            _sut.IdealCareMistakesCommand.Execute(null);

            return _sut.ConditionCareMistakes.Value;
        }
    }

    [Test]
    public void Numbers_ShouldEachChangeTheirOwnPlaceInTheGame_WhenTheyAreAllDifferent()
    {
        // Arrange
        NumericMemoryValueViewModel[] numbers = GetNumbers(_sut);
        numbers.Length.ShouldBeGreaterThan(90);

        // Act
        foreach ((int index, NumericMemoryValueViewModel number) in numbers.Index())
        {
            number.Value = index + 1;
        }

        _sut.TechnicalRng.Value = 0xFEDCBA98;

        // Assert
        numbers.Select(number => (number.Label, number.Value)).ShouldBe(numbers.Select((number, index) => (number.Label, index + 1)));
        _sut.TechnicalRng.Value.ShouldBe(0xFEDCBA98);
    }

    [Test]
    public void OnOffValues_ShouldEachChangeTheirOwnPlaceInTheGame_WhenOneIsTurnedOff()
    {
        // Arrange
        MemoryValueViewModel[] values = GetOnOffValues(_sut);
        SetAll(true);
        values.ShouldAllBe(value => value.Value);

        foreach (MemoryValueViewModel value in values)
        {
            // Act
            value.Value = false;

            // Assert
            values.Where(other => !other.Value).ShouldHaveSingleItem().ShouldBe(value);
            value.Value = true;
        }

        SetAll(false);
        values.ShouldAllBe(value => !value.Value);

        void SetAll(bool isOn)
        {
            foreach (MemoryValueViewModel value in values)
            {
                value.Value = isOn;
            }
        }
    }

    [Test]
    public void EveryValue_ShouldBeUpdatedOnTheScreen_WhenTheGameChangesIt()
    {
        // Arrange: another cheat sheet changes them, just like the game would.
        using CheatSheetViewModel other = new();
        List<string> updated = [];

        foreach ((INotifyPropertyChanged value, string label) in GetNumbers(_sut).Select(number => ((INotifyPropertyChanged)number, number.Label)).Concat(GetOnOffValues(_sut).Select(value => ((INotifyPropertyChanged)value, value.Label))).Append((_sut.TechnicalRng, _sut.TechnicalRng.Label)))
        {
            value.PropertyChanged += (_, _) => updated.Add(label);
        }

        // Act
        foreach (NumericMemoryValueViewModel number in GetNumbers(other))
        {
            number.Value = number.Value == 5 ? 6 : 5;
        }

        foreach (MemoryValueViewModel value in GetOnOffValues(other))
        {
            value.Value = !value.Value;
        }

        other.TechnicalRng.Value++;

        // Assert
        string[] all = [.. GetNumbers(_sut).Select(number => number.Label), .. GetOnOffValues(_sut).Select(value => value.Label), _sut.TechnicalRng.Label];
        UiThread.TryWaitUntil(() => updated.Count >= all.Length, timeoutSeconds: 4);
        all.Except(updated).ShouldBeEmpty();
    }

    [Test]
    public void TechniqueCommands_ShouldChangeAllOrOneType_WhenExecuted()
    {
        // Arrange
        TechniqueCategoryViewModel fire = _sut.TechniqueGroups[0];
        MemoryValueViewModel[] others = _sut.TechniqueGroups.Skip(1).SelectMany(group => group.Techniques).ToArray();

        // Act & Assert
        _sut.LearnAllTechniquesCommand.Execute(null);
        ShouldBe(true, true);
        _sut.ForgetTechniqueTypeCommand.Execute(fire);
        ShouldBe(false, true);
        _sut.ForgetAllTechniquesCommand.Execute(null);
        ShouldBe(false, false);
        _sut.LearnTechniqueTypeCommand.Execute(fire);
        ShouldBe(true, false);

        // A click on the icon learns them all when one is missing, and otherwise forgets them.
        fire.Techniques[0].Value = false;
        fire.ToggleCommand.Execute(null);
        ShouldBe(true, false);
        fire.ToggleCommand.Execute(null);
        ShouldBe(false, false);

        void ShouldBe(bool fireIsLearned, bool othersAreLearned)
        {
            fire.Techniques.ShouldAllBe(technique => technique.Value == fireIsLearned);
            others.ShouldAllBe(technique => technique.Value == othersAreLearned);
        }
    }

    [Test]
    public void RecruitCommands_ShouldChangeEveryoneOrOneZone_WhenExecuted()
    {
        // Arrange
        RecruitmentZoneViewModel zone = _sut.RecruitmentZonesRight[0];
        MemoryValueViewModel[] others = _sut.RecruitmentZonesLeft.Concat(_sut.RecruitmentZonesRight.Skip(1)).SelectMany(other => other.Recruitments).ToArray();

        // Act & Assert
        _sut.RecruitAllCommand.Execute(null);
        ShouldBe(true, true);
        zone.ToggleCommand.Execute(null);
        ShouldBe(false, true);
        zone.Recruitments[0].Value = true;
        zone.ToggleCommand.Execute(null);
        ShouldBe(true, true);
        _sut.ClearRecruitmentsCommand.Execute(null);
        ShouldBe(false, false);

        void ShouldBe(bool zoneIsRecruited, bool othersAreRecruited)
        {
            zone.Recruitments.ShouldAllBe(recruit => recruit.Value == zoneIsRecruited);
            others.ShouldAllBe(recruit => recruit.Value == othersAreRecruited);
        }
    }

    [TestCase(0, 0, 0, 0)]
    [TestCase(10, 4, 4, 2)]
    [TestCase(11, 4, 4, 3)]
    [TestCase(12, 4, 4, 4)]
    [TestCase(30, 10, 10, 10)]
    [TestCase(99, 10, 10, 10)]
    public void Inventory_ShouldBeDividedOverThreeColumns_WhenItsSizeChanges(int size, int first, int second, int third)
    {
        // Arrange
        _sut.InventorySize.Value = 7;

        // Act
        _sut.InventorySize.Value = size;

        // Assert
        (_sut.InventorySlotsColumn1.Count, _sut.InventorySlotsColumn2.Count, _sut.InventorySlotsColumn3.Count).ShouldBe((first, second, third));
        _sut.InventorySlotsColumn1.Concat(_sut.InventorySlotsColumn2).Concat(_sut.InventorySlotsColumn3).Select(slot => slot.SlotNumber).ShouldBe(Enumerable.Range(1, first + second + third));
        using CheatSheetViewModel reopened = new();
        reopened.InventorySlotsColumn1.Count.ShouldBe(first);
    }

    [TestCase(9, false)]
    [TestCase(10, true)]
    [TestCase(11, true)]
    public void Upgrades_ShouldBeOn_FromTenTrainings(int trainings, bool expected)
    {
        // Act
        Reader.Technical.UpgradeCounterHp = trainings;
        Reader.Technical.UpgradeCounterMp = trainings;
        Reader.Technical.UpgradeCounterOffense = trainings;
        Reader.Technical.UpgradeCounterDefense = trainings;
        Reader.Technical.UpgradeCounterSpeed = trainings;

        // Assert
        new[] { _sut.TechnicalUpgradeCounterHp, _sut.TechnicalUpgradeCounterMp, _sut.TechnicalUpgradeCounterOffense, _sut.TechnicalUpgradeCounterDefense, _sut.TechnicalUpgradeCounterSpeed }.ShouldAllBe(upgrade => upgrade.Value == expected);
    }

    private static NumericMemoryValueViewModel[] GetNumbers(CheatSheetViewModel sheet) =>
        [.. GetProperties<NumericMemoryValueViewModel>(sheet), .. sheet.InventorySlots.SelectMany(slot => new[] { slot.ItemType, slot.ItemAmount })];

    private static MemoryValueViewModel[] GetOnOffValues(CheatSheetViewModel sheet) =>
    [
        .. GetProperties<MemoryValueViewModel>(sheet), .. sheet.ConditionFlags, .. sheet.TechniqueGroups.SelectMany(group => group.Techniques),
        .. sheet.RecruitmentZonesLeft.Concat(sheet.RecruitmentZonesRight).SelectMany(zone => zone.Recruitments)
    ];

    private static IEnumerable<T> GetProperties<T>(CheatSheetViewModel sheet) =>
        typeof(CheatSheetViewModel).GetProperties().Where(property => property.PropertyType == typeof(T)).Select(property => (T)property.GetValue(sheet)!);
}