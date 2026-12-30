using DigimonWorld.Frontend.Common.Models;
using Shared.Enums;

namespace DigimonWorld.Frontend.Common.Services;

public static class TypeIconFactory
{
    private const string BASE_PATH = "Images/Icons/Type/";

    public static TypeIcon Create(Type type) => new(type, IconPath(type));

    private static string IconPath(Type type) =>
        $"{UiPlatform.ImageRoot}{BASE_PATH}{type.ToString().ToLowerInvariant()}-type-icon.png";
}
