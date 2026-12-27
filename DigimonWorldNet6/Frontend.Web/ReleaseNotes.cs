namespace DigimonWorld.Frontend.Web;

public sealed record Release(string Version, IReadOnlyList<string> Changes)
{
    /// <summary>Without dots: the development server takes an address with a dot for a file.</summary>
    public string Slug => Version.Replace('.', '-');
}

/// <summary>The releases of the website, newest first. Add one on top before a release with "Website CD": its version is the version of the site,
/// apart from the one of the desktop app in Version.props.</summary>
public static class ReleaseNotes
{
    public const string TITLE = "Release notes";

    public static IReadOnlyList<Release> Releases { get; } =
    [
        new("1.0.2",
        [
            "The text on the menu buttons is bigger."
        ]),
        new("1.0.1",
        [
            "Plain text is no longer bold, so it is easier to read."
        ]),
        new("1.0.0",
        [
            "The first version of the website.",
            "Evolution Calculator: fill in your stats and see which Digimon you will get.",
            "Evolution Tree: see what every evolution of your Digimon needs, and what you already have.",
            "Digi-Wiki: Shellmon explains how the game works, in 20 topics.",
            "Works for the original game and for Vice with its patches.",
            "Your input is saved in your browser.",
            "You can install the website on your computer, phone or tablet, and use it offline."
        ])
    ];

    public static string CurrentVersion => Releases[0].Version;
}