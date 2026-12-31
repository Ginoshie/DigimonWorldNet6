using System.Windows.Media;
using System.Windows.Media.Imaging;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiWiki.UserControls.Topics.AreaPreferenceTopic;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.DigiWiki;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class AreaPreferenceTopicViewModelTests
{
    [SetUp]
    public void SetUp() => UiThread.Initialize();

    [TearDown]
    public void TearDown() => SynchronizationContext.SetSynchronizationContext(null);

    [Test]
    public void ToggleAnimation_ShouldSwapEveryImageBackAndForthUntilStopped()
    {
        // Arrange
        AreaPreferenceTopicViewModel sut = new((_, _) => { }, (_, _) => { }, () => { });
        string[] first = GetImages(sut);
        string[] second = first.Select(path => path.Replace("-1.jpg", "-2.jpg")).ToArray();

        // Act & Assert
        sut.ShouldTellEveryChange(() => sut.ToggleAnimationCommand.Execute(null));
        sut.IsRunning.ShouldBeTrue();
        sut.AnimationToolTipText.ShouldBe("Stop animation");
        sut.ShouldTellEveryChange(() => UiThread.WaitUntil(() => GetImages(sut).SequenceEqual(second), "the second images show"));
        UiThread.WaitUntil(() => GetImages(sut).SequenceEqual(first), "the first images show again");

        sut.ToggleAnimationCommand.Execute(null);
        sut.IsRunning.ShouldBeFalse();
        sut.AnimationToolTipText.ShouldBe("Start animation");
        UiThread.ProcessQueue();
        string[] stopped = GetImages(sut);
        UiThread.TryWaitUntil(() => !GetImages(sut).SequenceEqual(stopped), timeoutSeconds: 1).ShouldBeFalse();
    }

    private static string[] GetImages(AreaPreferenceTopicViewModel viewModel) =>
        new[] { viewModel.NegativeDislikedImageSource, viewModel.NegativeLikedImageSource, viewModel.PositiveDislikedImageSource, viewModel.PositiveLikedImageSource }
            .Select((ImageSource image) => ((BitmapImage)image).UriSource.OriginalString)
            .ToArray();
}