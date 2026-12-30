using Shared.Enums;

namespace DigimonWorld.Frontend.Common.Models;

public readonly struct TypeIcon(Type type, string iconPath)
{
    public Type Type { get; } = type;
    public string IconPath { get; } = iconPath;
}