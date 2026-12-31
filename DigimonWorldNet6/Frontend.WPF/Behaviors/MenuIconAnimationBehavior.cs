using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace DigimonWorld.Frontend.WPF.Behaviors;

/// <summary>
/// Plays the frames of a menu icon while the mouse is over its button. The frames are in Images/Icons/Menu/Animations.
/// </summary>
public static class MenuIconAnimationBehavior
{
    public const int FRAME_COUNT = 24;

    private const int FRAMES_PER_SECOND = 10;

    public static readonly DependencyProperty IconProperty = DependencyProperty.RegisterAttached(
        "Icon", typeof(string), typeof(MenuIconAnimationBehavior), new PropertyMetadata(null, OnIconChanged));

    public static string? GetIcon(DependencyObject element)
        => (string?)element.GetValue(IconProperty);

    public static void SetIcon(DependencyObject element, string? value)
        => element.SetValue(IconProperty, value);

    public static string GetFramePath(string icon, int frame) => $"/Images/Icons/Menu/Animations/{icon}/{icon}-{frame:00}.png";

    private static void OnIconChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        Button button = (Button)d;

        button.MouseEnter -= OnMouseEnter;
        button.MouseLeave -= OnMouseLeave;

        if (e.NewValue is not null)
        {
            button.MouseEnter += OnMouseEnter;
            button.MouseLeave += OnMouseLeave;
        }
    }

    private static void OnMouseEnter(object sender, MouseEventArgs e)
    {
        Button button = (Button)sender;

        GetImage(button).BeginAnimation(Image.SourceProperty, CreateAnimation(GetIcon(button)!));
    }

    internal static ObjectAnimationUsingKeyFrames CreateAnimation(string icon)
    {
        ObjectAnimationUsingKeyFrames animation = new()
        {
            Duration = TimeSpan.FromSeconds((double)FRAME_COUNT / FRAMES_PER_SECOND),
            RepeatBehavior = RepeatBehavior.Forever
        };

        for (int frame = 0; frame < FRAME_COUNT; frame++)
        {
            BitmapImage image = new(new Uri($"pack://application:,,,/Frontend.WPF;component{GetFramePath(icon, frame + 1)}"));
            animation.KeyFrames.Add(new DiscreteObjectKeyFrame(image, TimeSpan.FromSeconds((double)frame / FRAMES_PER_SECOND)));
        }

        return animation;
    }

    private static void OnMouseLeave(object sender, MouseEventArgs e) => GetImage((Button)sender).BeginAnimation(Image.SourceProperty, null);

    private static Image GetImage(Button button) => (Image)button.Template.FindName("AnimatedImage", button);
}