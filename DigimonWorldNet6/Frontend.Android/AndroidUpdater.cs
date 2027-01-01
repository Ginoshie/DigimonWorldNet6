// The app works from Android 11, where the older ways are the only ones.
#pragma warning disable CA1416, CA1422

using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Views;
using DigimonWorld.Frontend.Handheld.Updates;

namespace DigimonWorld.Frontend.Android;

/// <summary>Gets a new version of this app from its releases on GitHub.</summary>
public sealed class AndroidUpdater(Context context) : AppUpdater
{
    private const string LATEST_RELEASE = $"{RELEASES_ADDRESS}/latest";
    private const string FILE_NAME = "DW1Tool-Android.apk";

    private readonly string _file = Path.Combine(context.CacheDir!.AbsolutePath, FILE_NAME);

    /// <summary>The window of the app. Android can make it again.</summary>
    public Activity? Activity { get; set; }

    public override async Task<Version?> FindLatestVersion()
    {
        try
        {
            return await Task.Run(async () =>
            {
                // GitHub answers with the address of the latest release, which ends with its version.
                using HttpClient client = new(new HttpClientHandler { AllowAutoRedirect = false });
                using HttpResponseMessage response = await client.GetAsync(LATEST_RELEASE);

                return Version.TryParse(response.Headers.Location?.OriginalString.Split('/').Last(), out Version? version) ? version : null;
            });
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or Java.Lang.Exception or OperationCanceledException)
        {
            return null;
        }
    }

    public override async Task Install(Version version, IProgress<int> progress)
    {
        Window? window = Activity?.Window;
        window?.AddFlags(WindowManagerFlags.KeepScreenOn);

        try
        {
            await Task.Run(async () =>
            {
                // It is still there when the user did not confirm the update the last time.
                if (IsUsable(version))
                {
                    return;
                }

                await ApkInstaller.Download($"{RELEASES_ADDRESS}/download/{version}/{FILE_NAME}", _file, progress);

                if (!IsUsable(version))
                {
                    throw new IOException("The download is damaged. Try again.");
                }
            });
            progress.Report(100);
            await ApkInstaller.Install(Activity ?? context, _file, context.PackageName!, "The update");
        }
        catch (Exception exception) when (exception is HttpRequestException or Java.Lang.Exception or OperationCanceledException)
        {
            throw new IOException("The update could not be downloaded. Check your internet connection and free space, and try again.", exception);
        }
        finally
        {
            window?.ClearFlags(WindowManagerFlags.KeepScreenOn);
        }
    }

    // Android itself checks that it is signed with the same key as this app.
    private bool IsUsable(Version version) => File.Exists(_file) && context.PackageManager!.GetPackageArchiveInfo(_file, PackageInfoFlags.MatchAll) is { } package && package.PackageName == context.PackageName && package.VersionName == version.ToString();
}