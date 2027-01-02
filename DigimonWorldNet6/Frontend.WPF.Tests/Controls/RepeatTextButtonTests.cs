using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DigimonWorld.Frontend.WPF.Controls;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.CheatSheet;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiWiki;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.EvolutionCalculator;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.EvoTreeHelper;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.TamerVision;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.Training;
using DigimonWorld.Frontend.WPF.Windows.MusicPlayer.UserControls;
using NUnit.Framework;
using Shared.Enums;
using Shared.Services;
using Shouldly;

namespace Frontend.WPF.Tests.Controls;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class RepeatTextButtonTests
{
    private const double DISTANCE = 4;

    private NarratorMode _originalMode;

    private static IEnumerable<string> Topics => typeof(DigiWikiViewModel).GetProperties().Select(property => property.Name).Where(name => name.EndsWith("TopicCommand"));

    [SetUp]
    public void SetUp()
    {
        UiThread.Initialize();
        _originalMode = UserConfigurationManager.SpeakingSimulatorConfig.NarratorMode;
        UserConfigurationManager.SetNarratorMode(NarratorMode.Instant);
    }

    [TearDown]
    public void TearDown()
    {
        UserConfigurationManager.SetNarratorMode(_originalMode);
        SynchronizationContext.SetSynchronizationContext(null);
    }

    [TestCase(typeof(EvolutionCalculatorUserControl))]
    [TestCase(typeof(EvoTreeHelperUserControl))]
    [TestCase(typeof(TamerVisionUserControl))]
    [TestCase(typeof(DigiRadarUserControl))]
    [TestCase(typeof(CheatSheetUserControl))]
    [TestCase(typeof(TrainingUserControl))]
    [TestCase(typeof(DigiWikiUserControl))]
    [TestCase(typeof(GiromonNaratorTextDisplay))]
    public void Button_ShouldBeInTheCornerAndAboveTheText_OnEveryPage(System.Type page)
    {
        // Act & Assert
        Check((UserControl)Activator.CreateInstance(page)!);
    }

    [TestCaseSource(nameof(Topics))]
    public void Button_ShouldBeInTheCornerAndAboveTheText_OnEveryTopic(string command)
    {
        // Arrange
        DigiWikiUserControl page = new();
        DigiWikiViewModel wiki = (DigiWikiViewModel)page.DataContext;
        ((System.Windows.Input.ICommand)typeof(DigiWikiViewModel).GetProperty(command)!.GetValue(wiki)!).Execute(null);

        // Act & Assert
        Check(page);
    }

    private static void Check(UserControl page)
    {
        Size size = new(1093, 565);
        page.Measure(size);
        page.Arrange(new Rect(size));
        UiThread.ProcessQueue();
        page.InvalidateMeasure();
        page.Measure(size);
        page.Arrange(new Rect(size));
        page.UpdateLayout();

        RepeatTextButton sut = Find<RepeatTextButton>(page).Single();
        Button button = Find<Button>(sut).Single();
        Grid box = (Grid)VisualTreeHelper.GetParent(sut);
        StackPanel texts = box.Children.OfType<StackPanel>().Single();
        Rect place = button.TransformToAncestor(box).TransformBounds(new Rect(button.RenderSize));
        Rect text = texts.Children[1].TransformToAncestor(box).TransformBounds(new Rect(texts.Children[1].RenderSize));

        (Math.Round(place.Top, 3), Math.Round(box.ActualWidth - place.Right, 3)).ShouldBe((DISTANCE, DISTANCE));
        text.Top.ShouldBeGreaterThan(place.Bottom);
        text.Bottom.ShouldBeLessThanOrEqualTo(box.ActualHeight);
        (page.DataContext as IDisposable)?.Dispose();
    }

    private static IEnumerable<T> Find<T>(DependencyObject parent) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(parent, i);

            if (child is T match)
            {
                yield return match;
            }

            foreach (T descendant in Find<T>(child))
            {
                yield return descendant;
            }
        }
    }
}