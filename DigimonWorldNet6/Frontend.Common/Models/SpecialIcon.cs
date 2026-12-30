using Shared.Enums;

namespace DigimonWorld.Frontend.Common.Models;

public readonly struct SpecialIcon(Special special, string iconPath)
{
    public Special Special { get; } = special;
    public string IconPath { get; } = iconPath;
}