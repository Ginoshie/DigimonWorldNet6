using Android.App;
using Android.OS;

namespace DigimonWorld.Frontend.Android;

/// <summary>Opens on the screen of the game and closes at once, without showing anything. Android then gives the focus to the game below it.</summary>
[Activity(Theme = "@android:style/Theme.Translucent.NoTitleBar", TaskAffinity = "", ExcludeFromRecents = true, NoHistory = true)]
public sealed class FocusActivity : Activity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        Finish();
    }
}