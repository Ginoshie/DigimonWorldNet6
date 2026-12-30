using DigimonWorld.Frontend.Common.ViewModelComponents;
using System;
using System.Diagnostics;
using System.Reactive.Linq;
using System.Threading;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DigimonWorld.Frontend.Common.Constants;
using DigimonWorld.Frontend.WPF.ViewModelComponents;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiWiki.UserControls.Topics.AreaPreferenceTopic;

public class AreaPreferenceTopicViewModel : TopicViewModelBase
{
    private const string NEGATIVE_DISLIKED_IMAGE_1_PATH = "/Images/Wiki/AreaPreferenceTopic/happiness-bar-negative-disliked-1.jpg";
    private const string NEGATIVE_DISLIKED_IMAGE_2_PATH = "/Images/Wiki/AreaPreferenceTopic/happiness-bar-negative-disliked-2.jpg";
    private const string NEGATIVE_LIKED_IMAGE_1_PATH = "/Images/Wiki/AreaPreferenceTopic/happiness-bar-negative-liked-1.jpg";
    private const string NEGATIVE_LIKED_IMAGE_2_PATH = "/Images/Wiki/AreaPreferenceTopic/happiness-bar-negative-liked-2.jpg";
    private const string POSITIVE_DISLIKED_IMAGE_1_PATH = "/Images/Wiki/AreaPreferenceTopic/happiness-bar-positive-disliked-1.jpg";
    private const string POSITIVE_DISLIKED_IMAGE_2_PATH = "/Images/Wiki/AreaPreferenceTopic/happiness-bar-positive-disliked-2.jpg";
    private const string POSITIVE_LIKED_IMAGE_1_PATH = "/Images/Wiki/AreaPreferenceTopic/happiness-bar-positive-liked-1.jpg";
    private const string POSITIVE_LIKED_IMAGE_2_PATH = "/Images/Wiki/AreaPreferenceTopic/happiness-bar-positive-liked-2.jpg";

    private IDisposable? _swapImagesSubscription;

    private bool _showImage1;
    private bool _isRunning;

    public AreaPreferenceTopicViewModel(
        Action<string, Action<string>> speakShellmonTextShortDelayAction,
        Action<string, Action<string>> speakShellmonTextNoDelayAction,
        Action instantDisplay) :
        base(
            instantDisplay,
            speakShellmonTextNoDelayAction,
            ShellmonDigiWikiNarratorText.AreaPreferenceWiki.SHELL_FACTS,
            ShellmonDigiWikiNarratorText.AreaPreferenceWiki.WIKI_TEXT)
    {
        speakShellmonTextShortDelayAction(ShellmonDigiWikiNarratorText.AreaPreferenceWiki.WIKI_TEXT, SpeakShellmonTextAction);

        SpeakAreaPreferenceHappinessBarCommand = new CommandHandler(() => speakShellmonTextNoDelayAction(ShellmonDigiWikiNarratorText.AreaPreferenceWiki.HAPPINESS_BAR, SpeakShellmonTextAction));
        OpenGuideAreaPreferenceChapterCommand = new CommandHandler(() => Process.Start(new ProcessStartInfo { FileName = Url.GUIDE_AREA_PREFERENCE_CHAPTER, UseShellExecute = true }));

        ToggleAnimationCommand = new CommandHandler(ToggleAnimation);
    }

    public ICommand ToggleAnimationCommand { get; }
    public ICommand SpeakAreaPreferenceHappinessBarCommand { get; }
    public ICommand OpenGuideAreaPreferenceChapterCommand { get; }

    public bool IsRunning
    {
        get => _isRunning;
        private set
        {
            _isRunning = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(AnimationButtonIcon));
            OnPropertyChanged(nameof(AnimationToolTipText));
        }
    }

    public ImageSource NegativeDislikedImageSource
    {
        get;
        set
        {
            field = value;
            OnPropertyChanged();
        }
    } = new BitmapImage(new Uri(NEGATIVE_DISLIKED_IMAGE_1_PATH, UriKind.Relative));

    public ImageSource NegativeLikedImageSource
    {
        get;
        set
        {
            field = value;
            OnPropertyChanged();
        }
    } = new BitmapImage(new Uri(NEGATIVE_LIKED_IMAGE_1_PATH, UriKind.Relative));

    public ImageSource PositiveDislikedImageSource
    {
        get;
        set
        {
            field = value;
            OnPropertyChanged();
        }
    } = new BitmapImage(new Uri(POSITIVE_DISLIKED_IMAGE_1_PATH, UriKind.Relative));

    public ImageSource PositiveLikedImageSource
    {
        get;
        set
        {
            field = value;
            OnPropertyChanged();
        }
    } = new BitmapImage(new Uri(POSITIVE_LIKED_IMAGE_1_PATH, UriKind.Relative));

    public string AnimationButtonIcon =>
        IsRunning ? "||" : "▶️";

    public string AnimationToolTipText =>
        IsRunning ? "Stop animation" : "Start animation";

    private void ToggleAnimation()
    {
        if (_isRunning)
        {
            _swapImagesSubscription?.Dispose();
        }
        else
        {
            _swapImagesSubscription = Observable
                .Interval(TimeSpan.FromMilliseconds(500))
                .ObserveOn(SynchronizationContext.Current!)
                .Subscribe(_ => SwapImages());
        }

        IsRunning = !IsRunning;
    }

    private void SwapImages()
    {
        PositiveDislikedImageSource = new BitmapImage(
            new Uri(_showImage1
                    ? POSITIVE_DISLIKED_IMAGE_1_PATH
                    : POSITIVE_DISLIKED_IMAGE_2_PATH,
                UriKind.Relative));

        NegativeDislikedImageSource = new BitmapImage(
            new Uri(_showImage1
                    ? NEGATIVE_DISLIKED_IMAGE_1_PATH
                    : NEGATIVE_DISLIKED_IMAGE_2_PATH,
                UriKind.Relative));
        PositiveLikedImageSource = new BitmapImage(
            new Uri(_showImage1
                    ? POSITIVE_LIKED_IMAGE_1_PATH
                    : POSITIVE_LIKED_IMAGE_2_PATH,
                UriKind.Relative));
        NegativeLikedImageSource = new BitmapImage(
            new Uri(_showImage1
                    ? NEGATIVE_LIKED_IMAGE_1_PATH
                    : NEGATIVE_LIKED_IMAGE_2_PATH,
                UriKind.Relative));

        _showImage1 = !_showImage1;
    }
}