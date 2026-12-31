using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using DigimonWorld.Frontend.Handheld.Setup;

namespace DigimonWorld.Frontend.Handheld.Pages;

public sealed partial class MainView : UserControl
{
    public MainView()
    {
        InitializeComponent();

        // The whole screen is for the app. A swipe from the edge shows the bars of Android again.
        AttachedToVisualTree += (_, _) => TopLevel.GetTopLevel(this)?.InsetsManager?.IsSystemBarVisible = false;
        AttachedToVisualTree += (_, _) => DigiRadarPageViewModel.ChooseFile = async () =>
        {
            IReadOnlyList<IStorageFile> files = await TopLevel.GetTopLevel(this)!.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = "Choose your ROM" });

            // The window of Android to choose a file took the focus.
            RetroArchDevice.Current?.ReturnToGame();

            if (files.Count == 0)
            {
                return null;
            }

            // Keeps the permission for the next start.
            await files[0].SaveBookmarkAsync();

            // Not ToString, which changes the address of a file with a space in its name.
            return files[0].TryGetLocalPath() ?? files[0].Path.AbsoluteUri;
        };
    }
}