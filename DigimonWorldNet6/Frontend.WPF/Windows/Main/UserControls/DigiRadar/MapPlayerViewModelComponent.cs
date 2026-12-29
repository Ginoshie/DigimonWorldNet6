using System;
using System.Collections.Generic;
using System.Linq;
using DigimonWorld.Frontend.Common.ViewModelComponents;
using MemoryAccess.MemoryValues.World;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;

/// <summary>The icon of the player on the map of a screen.</summary>
public sealed class MapPlayerViewModelComponent : BaseViewModel
{
    public bool IsShown
    {
        get;
        set => SetField(ref field, value);
    }

    /// <summary>Lower when a Digimon stands behind the player.</summary>
    public double Opacity
    {
        get;
        private set => SetField(ref field, value);
    } = 1;

    public double Left
    {
        get;
        private set => SetField(ref field, value);
    }

    public double Top
    {
        get;
        private set => SetField(ref field, value);
    }

    public void Move(ScreenPicture picture, double mapWidth, double mapHeight, IReadOnlyList<DigimonMarker> digimon)
    {
        (double x, double y) = picture.GetPlayerPosition();
        Left = Math.Clamp(x * mapWidth / picture.Width, 0, mapWidth);
        Top = Math.Clamp(y * mapHeight / picture.Height, 0, mapHeight);
        Opacity = digimon.Any(marker => !marker.IsGone && Math.Abs(marker.Left - Left) < ScreenRows.DIGIMON_ICON_SIZE * 0.75 && Math.Abs(marker.Top - Top) < ScreenRows.DIGIMON_ICON_SIZE * 0.75) ? 0.5 : 1;
    }
}