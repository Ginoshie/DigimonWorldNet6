using System;
using System.IO;
using System.Threading;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Runtime;
using Avalonia.Android;
using DigimonWorld.Frontend.Handheld;
using DigimonWorld.Frontend.Handheld.Setup;
using DigimonWorld.Frontend.Handheld.Updates;
using MemoryAccess.Disc;
using Microsoft.Win32.SafeHandles;

namespace DigimonWorld.Frontend.Android;

[Application]
public sealed class MainApplication(nint javaReference, JniHandleOwnership transfer) : AvaloniaAndroidApplication<App>(javaReference, transfer)
{
    private readonly Lock _lock = new();
    private string? _openPath;
    private ParcelFileDescriptor? _openFile;

    public override void OnCreate()
    {
        DiscImage.OpenFile = OpenFile;
        HandheldPlatform.Version = PackageManager!.GetPackageInfo(PackageName!, PackageInfoFlags.MatchAll)!.VersionName!;
        RetroArchDevice.Current = new AndroidRetroArch(this);
        AppUpdater.Current = new AndroidUpdater(this);

        base.OnCreate();
    }

    // A file that the user chose has an address instead of a path.
    private Stream OpenFile(string path)
    {
        if (!path.StartsWith("content:", StringComparison.Ordinal))
        {
            return new FileStream(path, FileMode.Open, FileAccess.Read);
        }

        try
        {
            lock (_lock)
            {
                // Opening it takes long, and the Digi-Radar reads hundreds of parts. So it stays open until the user chooses another one.
                if (path != _openPath)
                {
                    _openFile = ContentResolver!.OpenFileDescriptor(global::Android.Net.Uri.Parse(path)!, "r")!;
                    _openPath = path;
                }

                return new FileStream(new SafeFileHandle(_openFile!.Fd, false), FileAccess.Read);
            }
        }
        catch (Exception exception) when (exception is Java.Lang.Exception or NullReferenceException)
        {
            throw new IOException("The file cannot be opened.", exception);
        }
    }
}