using System;
using System.Collections.Concurrent;
using System.IO;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using DigimonWorld.Frontend.Common.Services;
using MemoryAccess.MemoryValues.World;

namespace DigimonWorld.Frontend.Handheld;

/// <summary>What the shared view models need from Avalonia.</summary>
public static class HandheldPlatform
{
    private const string RESOURCES = "avares://Frontend.Handheld/";

    /// <summary>The version of the app itself. The tests have none.</summary>
    public static string Version { get; set; } = "?";

    private static readonly ConcurrentDictionary<string, Bitmap?> _images = new();

    public static void Initialize()
    {
        UiPlatform.ImageRoot = string.Empty;
        UiPlatform.ImageExists = path => FindImage(path) != null;
        UiPlatform.CreatePicture = CreatePicture;
        UiPlatform.MeasureText = MeasureText;
    }

    /// <param name="path">As the shared view models give it. Null when there is no such image.</param>
    public static Bitmap? GetImage(string path) => _images.GetOrAdd(path, _ => FindImage(path) is { } uri ? LoadImage(uri) : null);

    private static Bitmap LoadImage(Uri uri)
    {
        using Stream stream = AssetLoader.Open(uri);

        return new Bitmap(stream);
    }

    // Of the large images, the app only has a smaller copy in WebP.
    private static Uri? FindImage(string path)
    {
        path = path.TrimStart('/');

        foreach (string name in new[] { path, Path.ChangeExtension(path, ".webp") })
        {
            Uri uri = new(RESOURCES + Uri.EscapeDataString(name).Replace("%2F", "/"));

            if (AssetLoader.Exists(uri))
            {
                return uri;
            }
        }

        return null;
    }

    private static WriteableBitmap CreatePicture(ScreenPicture picture)
    {
        WriteableBitmap bitmap = new(new PixelSize(picture.Width, picture.Height), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Unpremul);
        using ILockedFramebuffer buffer = bitmap.Lock();

        for (int row = 0; row < picture.Height; row++)
        {
            Marshal.Copy(picture.Pixels, row * picture.Width, buffer.Address + row * buffer.RowBytes, picture.Width);
        }

        return bitmap;
    }

    private static double MeasureText(string text, double fontSize)
    {
        Typeface typeface = new((FontFamily)Application.Current!.Resources["Dw1Font"]!);

        return new FormattedText(text, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, fontSize, Brushes.White).Width;
    }
}