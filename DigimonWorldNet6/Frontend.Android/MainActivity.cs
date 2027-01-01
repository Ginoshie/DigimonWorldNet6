using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using Avalonia.Android;
using DigimonWorld.Frontend.Handheld.Setup;
using DigimonWorld.Frontend.Handheld.Updates;

namespace DigimonWorld.Frontend.Android;

[Activity(
    Label = "DW1 Tool",
    Theme = "@style/AppTheme",
    MainLauncher = true,
    Exported = true,
    LaunchMode = LaunchMode.SingleTask,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.SmallestScreenSize | ConfigChanges.ScreenLayout | ConfigChanges.Density | ConfigChanges.UiMode)]
public sealed class MainActivity : AvaloniaMainActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        ((AndroidRetroArch)RetroArchDevice.Current!).Activity = this;
        ((AndroidUpdater)AppUpdater.Current!).Activity = this;

        base.OnCreate(savedInstanceState);
    }

    // RetroArch stops the game when another window takes the focus, also when that is on the other screen. So once the game has the focus, a touch on this app must not take it.
    // Android gives this app the focus when it opens, or when it comes back after a window of Android. Then it gives the focus back to the game, and until that is done it must take the buttons, or Android says that it does not respond.
    public override void OnTopResumedActivityChanged(bool isTopResumedActivity)
    {
        base.OnTopResumedActivityChanged(isTopResumedActivity);

        if (isTopResumedActivity)
        {
            Window!.ClearFlags(WindowManagerFlags.NotFocusable);
            RetroArchDevice.Current!.ReturnToGame();
        }
        else
        {
            Window!.AddFlags(WindowManagerFlags.NotFocusable);
        }
    }
}