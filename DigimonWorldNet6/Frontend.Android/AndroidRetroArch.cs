// The app works from Android 11, where the older ways are the only ones.
#pragma warning disable CA1416, CA1422

using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Hardware.Display;
using Android.Provider;
using Android.Systems;
using Android.Views;
using AndroidX.Core.Content;
using DigimonWorld.Frontend.Handheld.Setup;
using MemoryAccess.Core;
using AndroidUri = Android.Net.Uri;

namespace DigimonWorld.Frontend.Android;

/// <summary>RetroArch on this device.</summary>
public sealed class AndroidRetroArch(Context context) : RetroArchDevice
{
    private const string UNIVERSAL_PACKAGE = "com.retroarch";
    private const string ARM_PACKAGE = "com.retroarch.aarch64";
    private const string DOWNLOAD_FOLDER = "https://buildbot.libretro.com/nightly/android/";

    // Every file of RetroArch is signed with this key.
    private const string SIGNER = "D7A5EAB30902C9B2775AF6FB4EAC2D294A64634FB47DD1382BC3AC5BF669982E";

    // The nightly build of 29 December 2026. Version 1.22.2 has no network commands on Android.
    private const long FIRST_VERSION = 1798563785;

    private const string INSTALL_ACTION = "com.ginoshie.dw1tool.INSTALL";
    private const string ACTIVITY = "com.retroarch.browser.retroactivity.RetroActivityFuture";
    private const string FILES_ON_DEVICE = "com.android.externalstorage.documents";
    private const string INTERNAL_STORAGE = "primary";
    private const string MANAGE_FILES = "android:manage_external_storage";
    private const int BUFFER_SIZE = 1 << 17;

    private readonly PackageManager _packages = context.PackageManager!;

    /// <summary>The window of the app. Android can make it again.</summary>
    public Activity? Activity { get; set; }

    public override RetroArchState State => FindPackage() switch
    {
        null => RetroArchState.Missing,
        { } package when !IsSignedByRetroArch(package) => RetroArchState.FromOtherStore,
        { LongVersionCode: < FIRST_VERSION } => RetroArchState.Outdated,
        _ => RetroArchState.Ready
    };

    public override bool HasFileAccess
    {
        get
        {
            if (FindPackage() is not { ApplicationInfo: { } app, PackageName: { } name })
            {
                return false;
            }

            AppOpsManager operations = (AppOpsManager)context.GetSystemService(Context.AppOpsService)!;

            return operations.UnsafeCheckOpNoThrow(MANAGE_FILES, app.Uid, name) == AppOpsManagerMode.Allowed;
        }
    }

    public override async Task Install(IProgress<int> progress)
    {
        string name = FindPackage()?.PackageName ?? UNIVERSAL_PACKAGE;
        string file = Path.Combine(context.CacheDir!.AbsolutePath, "RetroArch.apk");
        Window? window = Activity?.Window;
        window?.AddFlags(WindowManagerFlags.KeepScreenOn);

        try
        {
            await Task.Run(async () =>
            {
                // It is still there when the user did not confirm the installation the last time.
                if (IsUsable(file, name))
                {
                    return;
                }

                await Download(DOWNLOAD_FOLDER + (name == ARM_PACKAGE ? "RetroArch_aarch64.apk" : "RetroArch.apk"), file, progress);

                if (!IsUsable(file, name))
                {
                    throw new IOException("The download is damaged. Try again.");
                }
            });
            progress.Report(100);
            await Install(file, name);
            File.Delete(file);
        }
        catch (Exception exception) when (exception is HttpRequestException or Java.Lang.Exception or OperationCanceledException)
        {
            throw new IOException("RetroArch could not be downloaded. Check your internet connection and free space, and try again.", exception);
        }
        finally
        {
            window?.ClearFlags(WindowManagerFlags.KeepScreenOn);
        }
    }

    public override void OpenFileAccess() => Activity?.StartActivity(new Intent(Settings.ActionManageAppAllFilesAccessPermission, AndroidUri.Parse($"package:{FindPackage()?.PackageName}")));

    public override void Open()
    {
        if (FindPackage()?.PackageName is not { } name || _packages.GetLaunchIntentForPackage(name) is not { } intent)
        {
            return;
        }

        MoveToSecondScreen();
        StartOn(intent, Display.DefaultDisplay);
    }

    public override string? FindPath(string address)
    {
        if (!address.StartsWith("content:", StringComparison.Ordinal))
        {
            return address;
        }

        AndroidUri uri = AndroidUri.Parse(address)!;

        try
        {
            // "primary:Games/dw1.bin", or the name of the SD card instead of "primary".
            if (uri.Authority == FILES_ON_DEVICE && DocumentsContract.GetDocumentId(uri)?.Split(':', 2) is [var storage, var path])
            {
                return $"/storage/{(storage == INTERNAL_STORAGE ? "emulated/0" : storage)}/{path}";
            }

            // The list of downloads only has a number, but an open file knows where it is.
            using global::Android.OS.ParcelFileDescriptor file = context.ContentResolver!.OpenFileDescriptor(uri, "r")!;

            return Os.Readlink($"/proc/self/fd/{file.Fd}") is { } target && target.StartsWith("/storage/", StringComparison.Ordinal) ? target : null;
        }
        catch (Exception exception) when (exception is Java.Lang.Exception or NullReferenceException)
        {
            return null;
        }
    }

    public override void Start(string gamePath)
    {
        if (FindPackage() is not { PackageName: { } name, ApplicationInfo.DataDir: { } folder })
        {
            return;
        }

        // Without CONFIGFILE, RetroArch uses the settings of the user.
        Intent intent = new Intent()
            .SetClassName(name, ACTIVITY)
            .AddFlags(ActivityFlags.NewTask)
            .PutExtra("ROM", gamePath)
            .PutExtra("LIBRETRO", $"{folder}/cores/{RetroArchCommands.CORE_FILE}");

        MoveToSecondScreen();
        StartOn(intent, Display.DefaultDisplay);
    }

    public override void ReturnToGame()
    {
        if (Activity?.Display is { } display && display.DisplayId != Display.DefaultDisplay)
        {
            StartOn(new Intent(context, typeof(FocusActivity)).AddFlags(ActivityFlags.NewTask), Display.DefaultDisplay);
        }
    }

    // The game is for the main screen. On a device with one screen, it just covers the app.
    private void MoveToSecondScreen()
    {
        DisplayManager displays = (DisplayManager)context.GetSystemService(Context.DisplayService)!;

        if (Activity?.Display?.DisplayId == Display.DefaultDisplay && displays.GetDisplays()!.FirstOrDefault(display => display.DisplayId != Display.DefaultDisplay) is { } second)
        {
            StartOn(new Intent(context, typeof(MainActivity)).AddFlags(ActivityFlags.NewTask), second.DisplayId);
        }
    }

    private void StartOn(Intent intent, int display)
    {
        try
        {
            context.StartActivity(intent, ActivityOptions.MakeBasic()!.SetLaunchDisplayId(display)!.ToBundle());
        }
        catch (Java.Lang.SecurityException)
        {
            // This screen is not for other apps.
            context.StartActivity(intent);
        }
    }

    private PackageInfo? FindPackage() => new[] { UNIVERSAL_PACKAGE, ARM_PACKAGE }.Select(FindPackage).OfType<PackageInfo>().OrderByDescending(package => package.LongVersionCode).FirstOrDefault();

    private PackageInfo? FindPackage(string name)
    {
        try
        {
            return _packages.GetPackageInfo(name, PackageInfoFlags.SigningCertificates);
        }
        catch (PackageManager.NameNotFoundException)
        {
            return null;
        }
    }

    private bool IsUsable(string file, string name) => File.Exists(file) && _packages.GetPackageArchiveInfo(file, PackageInfoFlags.SigningCertificates) is { LongVersionCode: >= FIRST_VERSION } package && package.PackageName == name && IsSignedByRetroArch(package);

    private static bool IsSignedByRetroArch(PackageInfo package) => package.SigningInfo?.GetApkContentsSigners()?.Any(signer => Convert.ToHexString(SHA256.HashData(signer.ToByteArray()!)) == SIGNER) == true;

    private static async Task Download(string address, string file, IProgress<int> progress)
    {
        using HttpClient client = new();
        using HttpResponseMessage response = await client.GetAsync(address, HttpCompletionOption.ResponseHeadersRead);
        response.EnsureSuccessStatusCode();
        long size = response.Content.Headers.ContentLength ?? long.MaxValue;
        long done = 0;
        int percentage = -1;
        byte[] buffer = new byte[BUFFER_SIZE];

        await using Stream source = await response.Content.ReadAsStreamAsync();
        await using FileStream target = File.Create(file);

        while (await source.ReadAsync(buffer) is var count and > 0)
        {
            await target.WriteAsync(buffer.AsMemory(0, count));
            done += count;

            if ((int)(done * 100 / size) is var current && current != percentage)
            {
                percentage = current;
                progress.Report(percentage);
            }
        }
    }

    private async Task Install(string file, string name)
    {
        PackageInstaller installer = _packages.PackageInstaller;
        PackageInstaller.SessionParams parameters = new(PackageInstallMode.FullInstall);
        parameters.SetAppPackageName(name);
        int id = installer.CreateSession(parameters);
        using PackageInstaller.Session session = installer.OpenSession(id);

        await Task.Run(() =>
        {
            using FileStream source = File.OpenRead(file);
            using Stream target = session.OpenWrite(name, 0, source.Length);
            source.CopyTo(target, BUFFER_SIZE);
            session.Fsync(target);
        });

        InstallReceiver receiver = new(Activity ?? context);
        ContextCompat.RegisterReceiver(context, receiver, new IntentFilter(INSTALL_ACTION), ContextCompat.ReceiverNotExported);

        try
        {
            Intent intent = new Intent(INSTALL_ACTION).SetPackage(context.PackageName);
            session.Commit(PendingIntent.GetBroadcast(context, id, intent, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Mutable)!.IntentSender);

            if (await receiver.Result is { } problem)
            {
                throw new IOException(problem);
            }
        }
        finally
        {
            context.UnregisterReceiver(receiver);
        }
    }

    /// <summary>Shows the question of Android, and waits for the result.</summary>
    private sealed class InstallReceiver(Context window) : BroadcastReceiver
    {
        private readonly TaskCompletionSource<string?> _result = new();

        /// <summary>What went wrong, or null.</summary>
        public Task<string?> Result => _result.Task;

        public override void OnReceive(Context? context, Intent? intent)
        {
            switch ((PackageInstallStatus)intent!.GetIntExtra(PackageInstaller.ExtraStatus, (int)PackageInstallStatus.Failure))
            {
                case PackageInstallStatus.PendingUserAction:
                    Intent question = (Intent)intent.GetParcelableExtra(Intent.ExtraIntent)!;
                    window.StartActivity(question.AddFlags(ActivityFlags.NewTask));
                    break;
                case PackageInstallStatus.Success:
                    _result.TrySetResult(null);
                    break;
                case PackageInstallStatus.FailureAborted:
                    _result.TrySetResult("RetroArch was not installed. Try again and confirm the installation.");
                    break;
                case PackageInstallStatus.FailureStorage:
                    _result.TrySetResult("There is not enough free space for RetroArch.");
                    break;
                default:
                    _result.TrySetResult($"Android could not install RetroArch: {intent.GetStringExtra(PackageInstaller.ExtraStatusMessage)}");
                    break;
            }
        }
    }
}