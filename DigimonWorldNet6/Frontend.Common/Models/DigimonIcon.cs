using Shared.Enums;

namespace DigimonWorld.Frontend.Common.Models;

public readonly struct DigimonIcon(DigimonName digimonName, string iconPath)
{
    public DigimonName DigimonName { get; } = digimonName;
    public string IconPath { get; } = iconPath;
}