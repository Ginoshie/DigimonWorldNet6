using System;
using MemoryAccess.MemoryValues.World;

namespace DigimonWorld.Frontend.Common.Services;

/// <summary>What every UI framework does in its own way. A frontend sets these before it makes its first page.</summary>
public static class UiPlatform
{
    /// <summary>What comes before "Images/..." in the path of an image.</summary>
    public static string ImageRoot { get; set; } = "/";

    public static Func<string, bool> ImageExists { get; set; } = _ => true;

    /// <summary>Makes something the frontend can show. It can be called from another thread than the one of the UI.</summary>
    public static Func<ScreenPicture, object> CreatePicture { get; set; } = picture => picture;

    /// <summary>The width of a bold text in the font of the game, for a text and a font size.</summary>
    public static Func<string, double, double> MeasureText { get; set; } = (text, fontSize) => text.Length * fontSize * 0.6;
}