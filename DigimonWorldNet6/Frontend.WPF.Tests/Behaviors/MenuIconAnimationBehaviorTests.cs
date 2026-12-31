using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;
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

    [Test]
    public void Icon_ShouldShowEveryFrameOnce_InTheRightOrder()
    {
        // Arrange
        Button button = (Button)new DigiWikiNavigationButton().Content;
        button.ApplyTemplate();
        Image image = (Image)button.Template.FindName("AnimatedImage", button);
        string icon = MenuIconAnimationBehavior.GetIcon(button)!;

        // Act
        ObjectAnimationUsingKeyFrames animation = MenuIconAnimationBehavior.CreateAnimation(icon);

        // Assert
        animation.Duration.TimeSpan.ShouldBe(TimeSpan.FromSeconds(2.4));
        animation.RepeatBehavior.ShouldBe(RepeatBehavior.Forever);
        animation.KeyFrames.Cast<ObjectKeyFrame>().Select(frame => frame.KeyTime.TimeSpan.TotalSeconds).ShouldBe(Enumerable.Range(0, 24).Select(frame => frame / 10d), 0.001);
        animation.KeyFrames.Cast<ObjectKeyFrame>().Select(frame => ((BitmapImage)frame.Value).UriSource.AbsolutePath).ShouldBe(Enumerable.Range(1, 24).Select(frame => "/Frontend.WPF;component" + MenuIconAnimationBehavior.GetFramePath(icon, frame)));

        // Without an icon it stops.
        MenuIconAnimationBehavior.SetIcon(button, null);
        button.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = Mouse.MouseEnterEvent });
        image.HasAnimatedProperties.ShouldBeFalse();
    }
}