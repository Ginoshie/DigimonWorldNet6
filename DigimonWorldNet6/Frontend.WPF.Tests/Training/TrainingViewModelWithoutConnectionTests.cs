using DigimonWorld.Evolution.Calculator.Core.Training;
using DigimonWorld.Frontend.Common.Constants;
using DigimonWorld.Frontend.Common.Training;
using NUnit.Framework;
using Shared.Enums;
using Shared.Services;
using Shouldly;

namespace Frontend.WPF.Tests.Training;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class TrainingViewModelWithoutConnectionTests
{
    private TrainingViewModel _sut = null!;

    [SetUp]
    public void SetUp()
    {
        UiThread.Initialize();
        _sut = new TrainingViewModel();
        UiThread.ProcessQueue();
    }

    [TearDown]
    public void TearDown()
    {
        _sut.Dispose();
        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Original);
        SynchronizationContext.SetSynchronizationContext(null);
    }

    [Test]
    public void Gains_ShouldFollowWhatTheUserFillsIn()
    {
        // Arrange
        _sut.CanEdit.ShouldBeTrue();
        _sut.Rows[0].Gain.ShouldBe("+80");

        // Act & Assert
        _sut.SelectedDigimon = DigimonName.Betamon;
        _sut.Rows[0].Gain.ShouldBe("+88");
        _sut.KabuterimonIsRecruited = true;
        _sut.Rows[0].Gain.ShouldBe("+104");
        _sut.Rows[0].UpgradeProgress.ShouldBe("0/10");
        _sut.Rows[0].IsUpgraded = true;
        _sut.Rows[0].UpgradeProgress.ShouldBe("10/10");
        _sut.Rows[0].Gain.ShouldBe("+120");
        _sut.HasTrainingManual = true;
        _sut.Rows[0].Gain.ShouldBe("+136");
        _sut.SelectedFood = FoodBoost.All[2];
        _sut.Rows[0].Gain.ShouldBe("+163");
    }

    [TestCase(DigimonName.Birdramon)]
    [TestCase(DigimonName.Etemon)]
    public void KnownMovesInColumns_ShouldBeInOrderFromTopToBottom(DigimonName digimon)
    {
        // Act
        _sut.SelectedDigimon = digimon;

        // Assert
        IReadOnlyList<KnownMoveViewModel> moves = _sut.KnownMovesInColumns;
        moves.Where((_, index) => index % 2 == 0).Concat(moves.Where((_, index) => index % 2 == 1)).ShouldBe(_sut.KnownMoves);
    }

    [Test]
    public void NextMove_ShouldFollowTheKnownMovesAndBrains()
    {
        // Arrange: of the first specialty the first move has no chance, so the third one is better.
        (_sut.NextMoveWithChance, _sut.MoveBrains, _sut.KnownMoveCount).ShouldBe(("Sonic Jab (10%)", "0/150 (19 trainings)", "0/7"));

        // Act & Assert
        _sut.KnownMoves[0].Name.ShouldBe("Spit Fire");
        _sut.KnownMoves[0].ToggleCommand.Execute(null);
        _sut.Rows[5].Current = 145;
        (_sut.NextMoveWithChance, _sut.MoveBrains, _sut.KnownMoveCount).ShouldBe(("Heat Laser (25%)", "145/150 (1 training)", "1/7"));

        // A Digimon keeps its moves when it evolves.
        _sut.SelectedDigimon = DigimonName.Meramon;
        (_sut.NextMove, _sut.KnownMoveCount).ShouldBe(("Heat Laser", "1/10"));

        _sut.SelectedDigimon = DigimonName.Koromon;
        (_sut.HasMoves, _sut.NextMoveWithChance, _sut.MoveBrains, _sut.KnownMoveCount).ShouldBe((false, "None", "-", "None"));

        _sut.SelectedDigimon = DigimonName.Agumon;
        _sut.KnownMoves.Single(move => move.IsKnown).ToggleCommand.Execute(null);
        _sut.NextMove.ShouldBe("Sonic Jab");

        foreach (KnownMoveViewModel move in _sut.KnownMoves)
        {
            move.IsKnown = true;
        }

        (_sut.NextMove, _sut.KnownMoveCount).ShouldBe(("None", "7/7"));
    }

    [Test]
    public void NextMove_ShouldUseTheSpecialtiesOfVice()
    {
        // Act
        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Vice);
        UiThread.ProcessQueue();

        // Assert: Battle is the second specialty of Agumon there.
        _sut.NextMoveWithChance.ShouldBe("Sonic Jab (15%)");
    }

    [Test]
    public void Plan_ShouldCountTheTrainingsForAllGoals()
    {
        // Arrange: Agumon uses 5 energy in an hour.
        (_sut.Rows[2].Current, _sut.Rows[2].Goal) = (100, 180);
        (_sut.Rows[4].Current, _sut.Rows[4].Goal) = (80, 116);

        // Act & Assert: 10 trainings of offense also give 20 speed.
        _sut.Rows.Select(row => row.Trainings).ShouldBe([0, 0, 10, 0, 2, 0]);
        (_sut.PlanTrainings, _sut.PlanTime, _sut.PlanEnergy, _sut.PlanTiredness, _sut.PlanFood).ShouldBe(("12 trainings", "12h", "72 energy", "106 tiredness (1.5x)", "6x"));

        _sut.SelectedEnergyFood = _sut.EnergyFoods[1];
        _sut.PlanFood.ShouldBe("3x");

        // Better trainings, so fewer are needed.
        _sut.KuwagamonIsRecruited = true;
        _sut.Rows[2].Trainings.ShouldBe(9);

        _sut.Rows[2].Goal = 0;
        _sut.Rows[4].Goal = 81;
        (_sut.PlanTrainings, _sut.PlanTime).ShouldBe(("1 training", "1h"));
    }

    [Test]
    public void Goal_ShouldNotBeHigherThanTheStatCanBe()
    {
        // Act
        _sut.Rows[0].Goal = 9999;
        _sut.Rows[2].Goal = 9999;

        // Assert
        _sut.Rows[0].Goal.ShouldBe(9999);
        _sut.Rows[2].Goal.ShouldBe(999);
    }

    [Test]
    public void Kabuterimon_ShouldTellWhatToDo_AndSayItAgain()
    {
        // Act & Assert
        _sut.InstantDisplayCommand.Execute(null);
        UiThread.WaitUntil(() => _sut.KabuterimonText == KabuterimonTrainingNarratorText.INTRO_TEXT, "Kabuterimon tells what the page is for");

        _sut.SpeakAgain();
        _sut.KabuterimonText.ShouldBeEmpty();
    }

    [TestCase(DigimonName.Betamon, 0, "Look at that, a natural! Your Digimon gets 10% more from training HP.")]
    [TestCase(DigimonName.Betamon, 2, "This one is hard work for your Digimon. It gets 10% less from training Offense.\n\nDon't let that stop you!")]
    [TestCase(DigimonName.Numemon, 5, "This one is hard work for your Digimon. It gets 20% less from training Brains.\n\nDon't let that stop you!")]
    public void Kabuterimon_ShouldTellAboutATraining_WhenClicked(DigimonName digimon, int row, string expected)
    {
        // Arrange
        _sut.SelectedDigimon = digimon;

        // Act & Assert
        _sut.Rows[row].ClickCommand.Execute(null);
        ShouldSay(expected);

        // The text is not about another Digimon, so then the introduction is back.
        _sut.SelectedDigimon = DigimonName.Agumon;
        ShouldSay(KabuterimonTrainingNarratorText.INTRO_TEXT);

        // Agumon is not good or bad at anything.
        _sut.Rows[row].ClickCommand.Execute(null);
        ShouldSay(KabuterimonTrainingNarratorText.INTRO_TEXT);
    }

    [Test]
    public void Kabuterimon_ShouldTellAboutAnUpgrade_WhenTicked()
    {
        (Action<bool> Tick, string Text)[] upgrades =
        [
            (value => _sut.KabuterimonIsRecruited = value, KabuterimonTrainingNarratorText.KABUTERIMON_TEXT),
            (value => _sut.KuwagamonIsRecruited = value, KabuterimonTrainingNarratorText.KUWAGAMON_TEXT),
            (value => _sut.HasTrainingManual = value, KabuterimonTrainingNarratorText.MANUAL_TEXT),
            (value => _sut.Rows[5].IsUpgraded = value, KabuterimonTrainingNarratorText.UPGRADED_TEXT)
        ];

        foreach ((Action<bool> tick, string text) in upgrades)
        {
            // Act & Assert
            tick(true);
            ShouldSay(text);
            tick(false);
            ShouldSay(KabuterimonTrainingNarratorText.INTRO_TEXT);
        }
    }

    [Test]
    public void Kabuterimon_ShouldSayNothingNew_WhenTheGameVersionChangesAnUpgrade()
    {
        // Arrange
        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Vice);
        UiThread.ProcessQueue();
        _sut.Rows[1].IsUpgraded = true;
        _sut.KabuterimonIsRecruited = true;
        _sut.Rows[5].IsUpgraded.ShouldBeFalse();

        // Act
        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Original);
        UiThread.WaitUntil(() => _sut.Rows[5].IsUpgraded, "Brains shares the upgrade of MP");

        // Assert
        ShouldSay(KabuterimonTrainingNarratorText.KABUTERIMON_TEXT);
    }

    private void ShouldSay(string text)
    {
        _sut.InstantDisplayCommand.Execute(null);
        UiThread.WaitUntil(() => _sut.KabuterimonText == text, text);
    }

    [Test]
    public void Talent_ShouldSayHowMuchTheDigimonGets()
    {
        // Act & Assert
        _sut.Rows[0].Talent.ShouldBe("Your Digimon gets the normal amount from training HP.");
        _sut.SelectedDigimon = DigimonName.Betamon;
        _sut.Rows.Select(row => (row.IsGood, row.IsBad)).ShouldBe([(true, false), (false, false), (false, true), (true, false), (false, true), (false, false)]);
        _sut.Rows[0].Talent.ShouldBe("Your Digimon gets 10% more from training HP.");
        _sut.SelectedDigimon = DigimonName.Numemon;
        _sut.Rows.ShouldAllBe(row => row.IsBad && row.Talent == $"Your Digimon gets 20% less from training {row.Name}.");
    }

    [Test]
    public void Tiredness_ShouldTellWhenTheDigimonIsTired_ForTheGameVersion()
    {
        // Act & Assert
        _sut.Rows[0].Goal = 800;
        _sut.Tiredness.ShouldBe("Tired at 70");
        _sut.PlanTiredness.ShouldBe("100 tiredness (1.4x)");

        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Vice);
        UiThread.WaitUntil(() => _sut.Tiredness == "Tired at 80", "Vice has another limit");
        _sut.PlanTiredness.ShouldBe("100 tiredness (1.3x)");
    }

    [Test]
    public void UpgradeOfMp_ShouldAlsoBeTheOneOfBrains_WhenNotVice()
    {
        // Act & Assert
        _sut.Rows[5].IsUpgraded = true;
        _sut.Rows[1].IsUpgraded.ShouldBeTrue();

        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Vice);
        UiThread.WaitUntil(() =>
        {
            _sut.Rows[5].IsUpgraded = true;
            _sut.Rows[1].IsUpgraded = false;
            return _sut.Rows[5].IsUpgraded;
        }, "in Vice, Brains has its own upgrade");
    }
}