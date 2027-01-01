// The app works from Android 11, where the older ways are the only ones.
#pragma warning disable CA1416, CA1422

using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using Android.App;
using Android.Content;
using Android.Content.PM;
using AndroidX.Core.Content;

namespace DigimonWorld.Frontend.Android;

/// <summary>Downloads an app and installs it.</summary>
public static class ApkInstaller
{
    private const string INSTALL_ACTION = "com.ginoshie.dw1tool.INSTALL";
    private const int BUFFER_SIZE = 1 << 17;

    public static async Task Download(string address, string file, IProgress<int> progress)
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

    /// <param name="window">Where Android asks the user to confirm.</param>
    /// <param name="name">The package that is in the file.</param>
    /// <param name="title">What the user calls it.</param>
    /// <exception cref="IOException">With a message for the user.</exception>
    public static async Task Install(Context window, string file, string name, string title)
    {
        Context context = window.ApplicationContext!;
        PackageInstaller installer = context.PackageManager!.PackageInstaller;
        PackageInstaller.SessionParams parameters = new(PackageInstallMode.FullInstall);
        parameters.SetAppPackageName(name);

        // Then Android does not ask to confirm an update of this app, or of an app that it installed. It can still decide to ask.
        if (OperatingSystem.IsAndroidVersionAtLeast(31))
        {
            parameters.SetRequireUserAction((int)PackageInstallUserAction.NotRequired);
        }

        int id = installer.CreateSession(parameters);
        using PackageInstaller.Session session = installer.OpenSession(id);

        await Task.Run(() =>
        {
            using FileStream source = File.OpenRead(file);
            using Stream target = session.OpenWrite(name, 0, source.Length);
            source.CopyTo(target, BUFFER_SIZE);
            session.Fsync(target);
        });

        InstallReceiver receiver = new(window, title);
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
    private sealed class InstallReceiver(Context window, string title) : BroadcastReceiver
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
                    _result.TrySetResult($"{title} was not installed. Try again and confirm the installation.");
                    break;
                case PackageInstallStatus.FailureStorage:
                    _result.TrySetResult($"There is not enough free space for {title}.");
                    break;
                default:
                    _result.TrySetResult($"Android could not install {title}: {intent.GetStringExtra(PackageInstaller.ExtraStatusMessage)}");
                    break;
            }
        }
    }
}