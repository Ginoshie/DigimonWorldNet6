using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DigimonWorld.Frontend.WPF.Behaviors;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.Navigation.UserControls;
using Frontend.WPF.Tests.Resources;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.Behaviors;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class MenuIconAnimationBehaviorTests
{
    private static IEnumerable<TestCaseData> NavigationButtons =>
    [
        CreateCase(() => new EvolutionCalculatorNavigationButton()),
        CreateCase(() => new DigiWikiNavigationButton()),
        CreateCase(() => new TamerVisionNavigationButton()),
        CreateCase(() => new EvoTreeHelperNavigationButton()),
        CreateCase(() => new DigiRadarNavigationButton()),
        CreateCase(() => new DigiMapNavigationButton()),
        CreateCase(() => new CheatSheetNavigationButton())
    ];

    [TestCaseSource(nameof(NavigationButtons))]
    public void Icon_ShouldOnlyMove_WhileTheMouseIsOverTheButton(Func<UserControl> createNavigationButton)
    {
        // Arrange
        Button button = (Button)createNavigationButton().Content;
        button.ApplyTemplate();
        Image image = (Image)button.Template.FindName("AnimatedImage", button);
        ImageSource stillIcon = image.Source;

        // Act & Assert
        button.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = Mouse.MouseEnterEvent });
        image.HasAnimatedProperties.ShouldBeTrue();

        button.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = Mouse.MouseLeaveEvent });
        image.HasAnimatedProperties.ShouldBeFalse();
        image.Source.ShouldBe(stillIcon);
    }

    [TestCaseSource(nameof(NavigationButtons))]
    public void Frames_ShouldExist_ForEveryButton(Func<UserControl> createNavigationButton)
    {
        // Arrange
        string icon = MenuIconAnimationBehavior.GetIcon((Button)createNavigationButton().Content)!;

        // Act & Assert
        Enumerable.Range(1, MenuIconAnimationBehavior.FRAME_COUNT).ShouldAllBe(frame => AppResources.Contains(MenuIconAnimationBehavior.GetFramePath(icon, frame)));
    }

    private static TestCaseData CreateCase<T>(Func<T> create) where T : UserControl => new TestCaseData((Func<UserControl>)create).SetArgDisplayNames(typeof(T).Name);
}