using System;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MemoryAccess.Disc;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;

/// <summary>A screen the user can choose. The game has no name for most single screens, so the ones of an area have a number, and their versions a letter.</summary>
public sealed class ScreenOption(byte id, string name, string version, GameDisc disc)
{
    private readonly Lazy<BitmapSource?> _picture = new(() => ReadPicture(disc, id));

    public byte Id { get; } = id;

    public string Name { get; } = name;

    /// <summary>A letter, or empty when there is only one version of the screen.</summary>
    public string Version { get; } = version;

    /// <summary>Only read when it is shown. Null when there is none.</summary>
    public BitmapSource? Picture => _picture.Value;

    public override string ToString() => Name;

    private static BitmapSource? ReadPicture(GameDisc disc, byte id)
    {
        try
        {
            if (disc.ReadPicture(id) is not { Width: > 0 } picture)
            {
                return null;
            }

            BitmapSource bitmap = BitmapSource.Create(picture.Width, picture.Height, 96, 96, PixelFormats.Bgra32, null, picture.Pixels, picture.Width * 4);
            bitmap.Freeze();

            return bitmap;
        }
        catch (IOException)
        {
            return null;
        }
    }
}