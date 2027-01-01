using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DigimonWorld.Frontend.Common.CheatSheet;
using DigimonWorld.Frontend.Handheld.Controls;
using DigimonWorld.Frontend.Handheld.Conversion;
using DigimonWorld.Frontend.Handheld.Inputs;
using MemoryAccess.MemoryValues.World;
using NUnit.Framework;
using Shouldly;

namespace Frontend.Handheld.Tests;

[TestFixture]
public sealed class InputTests
{
    [AvaloniaTest]
    public void Inputs_ShouldLockAndSwitch_WhenTheirButtonsAreTapped()
    {
        // Arrange
        int number = 5;
        bool isRecruited = false;
        NumericMemoryValueViewModel stat = new("HP", () => number, value => number = value);
        MemoryValueViewModel recruit = new("Agumon", () => isRecruited, value => isRecruited = value);
        InputGroups groups = new() { Groups = [new InputGroup("Test", [new NumberInput("HP", "", 1, 9, stat), recruit])] };
        Window window = new() { Width = 600, Height = 300, Content = groups };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        List<Button> buttons = window.GetVisualDescendants().OfType<Button>().Where(button => button.Classes.Contains("value") || button.Classes.Contains("check")).ToList();
        buttons.Count.ShouldBe(3);

        // Act & Assert: without the main page there is no number pad.
        Tap(buttons[0]);
        stat.Value.ShouldBe(5);

        Tap(buttons[1]);
        stat.IsLocked.ShouldBeTrue();
        buttons[1].Classes.ShouldContain("selected");
        Tap(buttons[1]);
        stat.IsLocked.ShouldBeFalse();

        Tap(buttons[2]);
        isRecruited.ShouldBeTrue();
        buttons[2].GetVisualDescendants().OfType<Rectangle>().ShouldHaveSingleItem().IsVisible.ShouldBeTrue();
        Tap(buttons[2]);
        isRecruited.ShouldBeFalse();
        buttons[2].GetVisualDescendants().OfType<Rectangle>().ShouldHaveSingleItem().IsVisible.ShouldBeFalse();
        window.Close();

        void Tap(Control control)
        {
            Point place = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;
            window.MouseDown(place, MouseButton.Left);
            window.MouseUp(place, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
        }
    }

    [Test]
    public void NumberInput_ShouldFollowItsValue_AndTellWhatChanged()
    {
        // Arrange
        long bits = 5;
        LongMemoryValueViewModel value = new("Bits", () => bits, changed => bits = changed);
        NumberInput sut = new("Bits", "From 0 to 10", 0, 10, value);
        List<string?> changes = [];
        sut.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        // Act
        sut.Value = 8;

        // Assert
        (bits, sut.Text, sut.Minimum, sut.Maximum, sut.Label, sut.Hint, sut.CanBeLocked).ShouldBe((8, "8", 0, 10, "Bits", "From 0 to 10", true));
        changes.ShouldContain(nameof(NumberInput.Text));

        // Act & Assert: the game changes it, and the lock is of the value itself.
        bits = 9;
        changes.Clear();
        value.Refresh();
        changes.ShouldBe([nameof(NumberInput.Value), nameof(NumberInput.Text), nameof(NumberInput.IsLocked)]);
        sut.IsLocked = true;
        value.IsLocked.ShouldBeTrue();
        sut.IsLocked.ShouldBeTrue();
    }

    [Test]
    public void NumberInput_ShouldNotBeLocked_WhenItIsNotAValueOfTheGame()
    {
        // Act
        NumberInput sut = new("HP", "", 1, 9, () => 1, _ => { }) { IsLocked = true };

        // Assert
        (sut.CanBeLocked, sut.IsLocked).ShouldBe((false, false));
    }

    [AvaloniaTest]
    public void Page_ShouldScroll_WhenTheSwipeStartsNextToTheContent()
    {
        // Arrange
        Window window = new() { Width = 300, Height = 200, Content = new ScrollViewer { Content = new StackPanel { Height = 1000 } } };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();

        // Act
        Visual? touched = window.InputHitTest(new Point(150, 100)) as Visual;

        // Assert
        touched.ShouldNotBeNull();
        touched.GetSelfAndVisualAncestors().OfType<ScrollContentPresenter>().ShouldNotBeEmpty();

        window.Close();
    }

    [AvaloniaTest]
    public void Narrator_ShouldShowParagraphs_AndTurnAround()
    {
        // Arrange
        int taps = 0;
        Narrator sut = new() { Digimon = "Jijimon", Picture = "", PortraitWidth = 50, TapCommand = new DigimonWorld.Frontend.Common.ViewModelComponents.CommandHandler(() => taps++) };
        Window window = new() { Width = 400, Height = 200, Content = sut };
        window.Show();

        // Act
        sut.Text = "One\nTwo\n\n\nThree";
        sut.IsFlipped = true;
        Dispatcher.UIThread.RunJobs();
        window.MouseDown(new Point(200, 50), MouseButton.Left);

        // Assert
        sut.GetVisualDescendants().OfType<TextBlock>().Select(block => block.Text).ShouldBe(["Jijimon", "One\nTwo", "Three"]);
        sut.GetVisualDescendants().OfType<Control>().ShouldContain(control => control.RenderTransform is ScaleTransform && ((ScaleTransform)control.RenderTransform).ScaleX == -1);
        taps.ShouldBe(1);
        sut.IsFlipped = false;
        sut.GetVisualDescendants().OfType<Control>().ShouldNotContain(control => control.RenderTransform is ScaleTransform && ((ScaleTransform)control.RenderTransform).ScaleX == -1);
        window.Close();
    }

    [Test]
    public void MoveText_ShouldTellWhatThePartnerCanDoWithIt()
    {
        // Act & Assert
        ToText(new EnemyMove("Agumon", "Spit Fire", MoveStatus.CanLearn, 12)).ShouldBe("Spit Fire 12%");
        ToText(new EnemyMove("Agumon", "Spit Fire", MoveStatus.Learned, 0)).ShouldBe("Spit Fire");
        ToText(new EnemyMove("Agumon", "Spit Fire", MoveStatus.CannotLearn, 0)).ShouldBe("Spit Fire");
        ToText(null).ShouldBe("");

        static object? ToText(EnemyMove? move) => DigimonWorld.Frontend.Handheld.Conversion.Convert.MoveText.Convert(move, typeof(string), null, System.Globalization.CultureInfo.InvariantCulture);
    }
}