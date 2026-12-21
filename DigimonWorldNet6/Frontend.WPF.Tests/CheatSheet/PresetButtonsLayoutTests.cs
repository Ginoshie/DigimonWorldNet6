using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DigimonWorld.Frontend.WPF.Windows.Main;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.CheatSheet;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.CheatSheet.Models;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.CheatSheet.UserControls;
using NUnit.Framework;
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

    [TestCase("Recruitment")]
    [TestCase("Techniques")]
    [TestCase("Digimon")]
    [TestCase("Tamer")]
    public void PresetPanel_ShouldSitAtTheBottomRightWithoutCoveringInputs_WhenSectionIsSelected(string section)
    {
        // Arrange
        FrameworkElement root = CreateRootWithSection(section, out CheatSheetUserControl sheet);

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
            .Where(e => e is TextBox or TextBlock or Image or CheckBox or ComboBox or Label)
            .Where(e => IsShown(e) && e.ActualWidth > 0 && !IsInside(e, presets))
            .Where(e =>
            {
                Rect overlap = Rect.Intersect(Bounds(e, root), panel);

                return !overlap.IsEmpty && overlap.Width > 0.5 && overlap.Height > 0.5;
            });
        covered.Select(e => $"{e.GetType().Name} {Bounds(e, root)} in panel {panel}").ShouldBeEmpty();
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
            button.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        }

        // Assert
        buttons.ShouldNotBeEmpty();
        buttons.Where(button => button.DesiredSize.Width > widths[button] + 0.5)
            .Select(button => $"{button.Content} needs {button.DesiredSize.Width} but has {widths[button]}")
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
