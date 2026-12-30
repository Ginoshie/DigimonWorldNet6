using System;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DigimonWorld.Frontend.Common.Services;
using MemoryAccess.MemoryValues.World;

namespace DigimonWorld.Frontend.WPF.Services;

/// <summary>What the shared view models need from WPF.</summary>
public static class WpfPlatform
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        UiPlatform.ImageRoot = "/Frontend.WPF;component/";
        UiPlatform.ImageExists = ImageExists;
        UiPlatform.CreatePicture = CreatePicture;
        UiPlatform.MeasureText = MeasureText;
    }

    private static bool ImageExists(string path)
    {
        try
        {
            using Stream stream = Application.GetResourceStream(new Uri(path, UriKind.Relative))!.Stream;

            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }

    private static BitmapSource CreatePicture(ScreenPicture picture)
    {
        BitmapSource bitmap = BitmapSource.Create(picture.Width, picture.Height, 96, 96, PixelFormats.Bgra32, null, picture.Pixels, picture.Width * 4);
        bitmap.Freeze();

        return bitmap;
    }

    private static double MeasureText(string text, double fontSize)
    {
        Typeface typeface = new((FontFamily)Application.Current.FindResource("Dw1Font"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);

        return new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, fontSize, Brushes.White, 1).Width;
    }
}