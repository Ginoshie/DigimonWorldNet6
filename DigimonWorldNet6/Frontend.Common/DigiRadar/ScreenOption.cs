using System;
using System.IO;
using DigimonWorld.Frontend.Common.Services;
using MemoryAccess.Disc;

namespace DigimonWorld.Frontend.Common.DigiRadar;

/// <summary>A screen the user can choose. The game has no name for most single screens, so the ones of an area have a number, and their versions a letter.</summary>
public sealed class ScreenOption(byte id, string name, string version, GameDisc disc)
{
    private readonly Lazy<object?> _picture = new(() => ReadPicture(disc, id));

    public byte Id { get; } = id;

    public string Name { get; } = name;

    /// <summary>A letter, or empty when there is only one version of the screen.</summary>
    public string Version { get; } = version;

    /// <summary>Only read when it is shown. Null when there is none.</summary>
    public object? Picture => _picture.Value;

    public override string ToString() => Name;

    private static object? ReadPicture(GameDisc disc, byte id)
    {
        try
        {
            if (disc.ReadPicture(id) is not { Width: > 0 } picture)
            {
                return null;
            }

            return UiPlatform.CreatePicture(picture);
        }
        catch (IOException)
        {
            return null;
        }
    }
}