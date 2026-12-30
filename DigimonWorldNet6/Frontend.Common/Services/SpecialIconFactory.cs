using DigimonWorld.Frontend.Common.Models;
using Shared.Enums;

namespace DigimonWorld.Frontend.Common.Services;

public static class SpecialIconFactory
{
    private const string BASE_PATH = "Images/Icons/Techniques/";

    public static SpecialIcon Create(Special specialIcon) =>
        new(specialIcon, IconPath(specialIcon));

    private static string IconPath(Special special) =>
        $"{UiPlatform.ImageRoot}{BASE_PATH}{special.ToString().ToLowerInvariant()}-icon-1.png";
}
