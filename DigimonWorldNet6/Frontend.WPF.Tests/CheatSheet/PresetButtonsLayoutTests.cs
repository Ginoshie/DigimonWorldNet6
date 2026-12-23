using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DigimonWorld.Frontend.WPF.Windows.Main;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.CheatSheet;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.CheatSheet.Models;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.CheatSheet.UserControls;
using NUnit.Framework;
using Shared.Services.Events;
using Shouldly;

namespace Frontend.WPF.Tests.CheatSheet;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class PresetButtonsLayoutTests
{
    private const double SHEET_WIDTH = 1093;
    private const double SHEET_HEIGHT = 565;
    private const double TOLERANCE = 1;

    [SetUp]
    public void SetUp() => UiThread.Initialize();

    [TearDown]
    public void TearDown() => SynchronizationContext.SetSynchronizationContext(null);

    [Test]
    public void PresetPanel_ShouldSitAtTheBottomRightWithoutCoveringInputs_WhenSectionIsSelected(
        [Values("Recruitment", "Techniques", "Digimon", "Tamer")] string section,
        [Values(1, 1.25, 1.5, 1.75, 2)] double displayScale)
    {
        // Arrange
        FrameworkElement root = CreateRootWithSection(section, out CheatSheetUserControl sheet);
        VisualTreeHelper.SetRootDpi(root, new DpiScale(displayScale, displayScale));

        // Act
        Layout(root);

        // Assert
        Rect sheetBounds = Bounds(sheet, root);
        PresetButtonsUserControl presets = All<PresetButtonsUserControl>(sheet).First();
        Rect panel = Bounds(All<StackPanel>(presets).First(p => p.Width > 0 && !double.IsNaN(p.Width) && IsShown(p)), root);

        sheetBounds.Width.ShouldBe(SHEET_WIDTH, TOLERANCE);
        sheetBounds.Height.ShouldBe(SHEET_HEIGHT, TOLERANCE);
        panel.Right.ShouldBeGreaterThan(sheetBounds.Right - 40);
        panel.Bottom.ShouldBeGreaterThan(sheetBounds.Bottom - 40);

        IEnumerable<FrameworkElement> covered = All<FrameworkElement>(sheet)
            .Where(e => e is TextBox or TextBlock or Image or ComboBox or Label or Button)
            .Where(e => IsShown(e) && e.ActualWidth > 0 && !IsInside(e, presets))
            .Where(e =>
            {
                Rect overlap = Rect.Intersect(Bounds(e, root), new Rect(panel.X - 2, panel.Y, panel.Width + 2, panel.Height));

                return !overlap.IsEmpty && overlap.Width > 0.5 && overlap.Height > 0.5;
            });
        covered.Select(e => $"{e.GetType().Name} {Bounds(e, root)} in panel {panel}").ShouldBeEmpty();
    }

    [Test]
    public void Sections_ShouldBeDisabled_WhenEmulatorIsNotConnected()
    {
        // Arrange
        EmulatorLinkEventHub.SignalEmulatorConnected(false);
        FrameworkElement root = CreateRootWithSection("Techniques", out CheatSheetUserControl sheet);

        // Act
        Layout(root);
        bool whileDisconnected = All<Button>(All<PresetButtonsUserControl>(sheet).First()).Where(IsShown).All(button => !button.IsEnabled);
        EmulatorLinkEventHub.SignalEmulatorConnected(true);
        Layout(root);
        bool whileConnected = All<Button>(All<PresetButtonsUserControl>(sheet).First()).Where(IsShown).All(button => button.IsEnabled);
        EmulatorLinkEventHub.SignalEmulatorConnected(false);

        // Assert
        whileDisconnected.ShouldBeTrue();
        whileConnected.ShouldBeTrue();
    }

    [Test]
    public void OnlyTheInputs_ShouldBeDimmed_WhenEmulatorIsNotConnected()
    {
        // Arrange
        EmulatorLinkEventHub.SignalEmulatorConnected(false);
        FrameworkElement root = CreateRootWithSection("Techniques", out CheatSheetUserControl sheet);

        // Act
        Layout(root);

        // Assert
        List<CheckBox> checkBoxes = All<CheckBox>(sheet).Where(IsShown).ToList();
        checkBoxes.ShouldNotBeEmpty();
        checkBoxes.ShouldAllBe(checkBox => checkBox.Opacity < 1);
        All<TextBlock>(sheet).Where(IsShown).Where(text => !IsInside(text, All<PresetButtonsUserControl>(sheet).First()) && !IsInsideInput(text))
            .ShouldAllBe(text => EffectiveOpacity(text) >= 1);
        All<Image>(sheet).Where(IsShown).ShouldAllBe(image => EffectiveOpacity(image) >= 1);
    }

    [Test]
    public void Labels_ShouldLookTheSame_WhenEmulatorIsNotConnected()
    {
        // Arrange
        EmulatorLinkEventHub.SignalEmulatorConnected(true);
        FrameworkElement root = CreateRootWithSection("Combat", out CheatSheetUserControl sheet);
        Layout(root);
        List<Label> labels = All<Label>(sheet).Where(IsShown).ToList();
        List<(Brush Foreground, double Opacity)> connected = labels.Select(label => (label.Foreground, EffectiveOpacity(label))).ToList();

        // Act
        EmulatorLinkEventHub.SignalEmulatorConnected(false);
        Layout(root);

        // Assert
        labels.ShouldNotBeEmpty();
        labels.Select(label => (label.Foreground, EffectiveOpacity(label))).ShouldBe(connected);
    }

    [Test]
    public void ZoneLabels_ShouldBeEnabledAndUndimmedOnlyWhenEmulatorIsConnected()
    {
        // Arrange
        EmulatorLinkEventHub.SignalEmulatorConnected(false);
        FrameworkElement root = CreateRootWithSection("Recruitment", out CheatSheetUserControl sheet);
        Layout(root);
        List<Button> labels = All<Button>(All<RecruitmentSectionUserControl>(sheet).First()).Where(IsShown).ToList();

        // Act
        bool whileDisconnected = labels.All(label => !label.IsEnabled);
        bool dimmedWhileDisconnected = labels.All(label => EffectiveOpacity(label) < 1);
        EmulatorLinkEventHub.SignalEmulatorConnected(true);
        Layout(root);
        bool whileConnected = labels.All(label => label.IsEnabled);
        bool undimmedWhileConnected = labels.All(label => EffectiveOpacity(label) >= 1);
        EmulatorLinkEventHub.SignalEmulatorConnected(false);

        // Assert
        labels.Count.ShouldBe(16);
        whileDisconnected.ShouldBeTrue();
        dimmedWhileDisconnected.ShouldBeTrue();
        whileConnected.ShouldBeTrue();
        undimmedWhileConnected.ShouldBeTrue();
    }

    [Test]
    public void TechniqueLabels_ShouldBeEnabledAndUndimmedOnlyWhenEmulatorIsConnected()
    {
        // Arrange
        EmulatorLinkEventHub.SignalEmulatorConnected(false);
        FrameworkElement root = CreateRootWithSection("Techniques", out CheatSheetUserControl sheet);
        Layout(root);
        List<Button> labels = All<Button>(All<TechniquesSectionUserControl>(sheet).First()).Where(IsShown).ToList();

        // Act
        bool whileDisconnected = labels.All(label => !label.IsEnabled);
        bool dimmedWhileDisconnected = labels.All(label => EffectiveOpacity(label) < 1);
        EmulatorLinkEventHub.SignalEmulatorConnected(true);
        Layout(root);
        bool whileConnected = labels.All(label => label.IsEnabled);
        bool undimmedWhileConnected = labels.All(label => EffectiveOpacity(label) >= 1);
        EmulatorLinkEventHub.SignalEmulatorConnected(false);

        // Assert
        labels.Count.ShouldBe(7);
        whileDisconnected.ShouldBeTrue();
        dimmedWhileDisconnected.ShouldBeTrue();
        whileConnected.ShouldBeTrue();
        undimmedWhileConnected.ShouldBeTrue();
    }

    [Test]
    public void TechniqueTypeButtons_ShouldShowAllAndNoPerType_WhenTechniquesIsSelected()
    {
        // Arrange
        FrameworkElement root = CreateRootWithSection("Techniques", out CheatSheetUserControl sheet);

        // Act
        Layout(root);

        // Assert
        List<string> labels = All<Button>(All<PresetButtonsUserControl>(sheet).First())
            .Where(IsShown)
            .Select(button => All<TextBlock>(button).First().Text)
            .ToList();
        labels.ShouldBe(
        [
            "All", "None",
            "All Fire", "No Fire", "All Battle", "No Battle", "All Air", "No Air", "All Earth", "No Earth",
            "All Ice", "No Ice", "All Mech", "No Mech", "All Filth", "No Filth"
        ]);
    }

    [TestCase("Recruitment")]
    [TestCase("Techniques")]
    [TestCase("Digimon")]
    [TestCase("Tamer")]
    public void PresetButtons_ShouldShowTheirFullLabel_WhenSectionIsSelected(string section)
    {
        // Arrange
        FrameworkElement root = CreateRootWithSection(section, out CheatSheetUserControl sheet);
        Layout(root);
        List<Button> buttons = All<Button>(All<PresetButtonsUserControl>(sheet).First()).Where(IsShown).ToList();
        Dictionary<Button, double> widths = buttons.ToDictionary(button => button, button => button.ActualWidth);

        // Act
        foreach (Button button in buttons)
        {
            button.Width = double.NaN;
            button.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        }

        // Assert
        buttons.ShouldNotBeEmpty();
        widths.Values.ShouldAllBe(width => Math.Abs(width - 96) < 0.5);
        StackPanel panel = All<StackPanel>(All<PresetButtonsUserControl>(sheet).First()).First(p => p.Width > 0 && !double.IsNaN(p.Width) && IsShown(p));
        buttons.Where(button => Bounds(button, root).Right > Bounds(panel, root).Right + 0.5 || Bounds(button, root).Left < Bounds(panel, root).Left - 0.5)
            .Select(button => button.Content.ToString())
            .ShouldBeEmpty();
        buttons.Where(button => button.DesiredSize.Width - button.Margin.Left - button.Margin.Right > widths[button] + 0.5)
            .Select(button => $"{button.Content} needs {button.DesiredSize.Width - button.Margin.Left - button.Margin.Right} but has {widths[button]}")
            .ShouldBeEmpty();
    }

    [Test]
    public void RecruitmentZoneNames_ShouldNotCutOffWords_WhenRecruitmentIsSelected()
    {
        // Arrange
        FrameworkElement root = CreateRootWithSection("Recruitment", out CheatSheetUserControl sheet);

        // Act
        Layout(root);

        // Assert
        List<TextBlock> names = All<TextBlock>(All<RecruitmentSectionUserControl>(sheet).First()).Where(IsShown).ToList();
        names.ShouldNotBeEmpty();
        names.SelectMany(name => name.Text.Split(' ').Select(word => (name, word)))
            .Where(entry =>
            {
                TextBlock probe = new() { Text = entry.word, FontFamily = entry.name.FontFamily, FontSize = entry.name.FontSize };
                probe.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

                return probe.DesiredSize.Width > entry.name.ActualWidth + 0.5;
            })
            .Select(entry => entry.word)
            .ShouldBeEmpty();
    }

    private static FrameworkElement CreateRootWithSection(string section, out CheatSheetUserControl sheet)
    {
        MainWindow window = new();
        FrameworkElement root = (FrameworkElement)window.Content;
        MainWindowViewModel viewModel = (MainWindowViewModel)window.DataContext;
        viewModel.LeftPaneViewModelComponent.ShowCheatSheetCommand.Execute(null);
        sheet = (CheatSheetUserControl)viewModel.CurrentSelectedMainWindowContent;
        ((CheatSheetViewModel)sheet.DataContext).SelectSectionCommand.Execute(section);

        return root;
    }

    private static void Layout(FrameworkElement root)
    {
        root.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        root.Arrange(new Rect(root.DesiredSize));
        root.UpdateLayout();
        UiThread.ProcessQueue();
        root.UpdateLayout();
    }

    private static Rect Bounds(FrameworkElement element, FrameworkElement root) =>
        element.TransformToAncestor(root).TransformBounds(new Rect(element.RenderSize));

    private static bool IsShown(FrameworkElement element)
    {
        for (DependencyObject? current = element; current is not null; current = VisualTreeHelper.GetParent(current))
        {
            if (current is UIElement { Visibility: not Visibility.Visible })
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsInsideInput(DependencyObject element)
    {
        for (DependencyObject? current = element; current is not null; current = VisualTreeHelper.GetParent(current))
        {
            if (current is CheckBox or Button or TextBox or ComboBox)
            {
                return true;
            }
        }

        return false;
    }

    private static double EffectiveOpacity(DependencyObject element)
    {
        double opacity = 1;

        for (DependencyObject? current = element; current is not null; current = VisualTreeHelper.GetParent(current))
        {
            opacity *= current is UIElement ui ? ui.Opacity : 1;
        }

        return opacity;
    }

    private static bool IsInside(DependencyObject element, DependencyObject ancestor)
    {
        for (DependencyObject? current = element; current is not null; current = VisualTreeHelper.GetParent(current))
        {
            if (current == ancestor)
            {
                return true;
            }
        }

        return false;
    }

    private static IEnumerable<T> All<T>(DependencyObject parent) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(parent, i);

            if (child is T match)
            {
                yield return match;
            }

            foreach (T nested in All<T>(child))
            {
                yield return nested;
            }
        }
    }
}
