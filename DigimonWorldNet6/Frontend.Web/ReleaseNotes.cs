namespace DigimonWorld.Frontend.Web;

/// <summary>The same style as the release notes of the desktop app.</summary>
/// <param name="Discussion">The number of its discussion on GitHub.</param>
public sealed record Release(string Version, int Discussion, string? Introduction, string Title, IReadOnlyList<ReleaseSection> Sections);

public sealed record ReleaseSection(string? Title, string? Introduction, IReadOnlyList<ReleaseChange> Changes);

public sealed record ReleaseChange(string? Name, string Text);

/// <summary>The releases of the website, newest first. The version on top is the version of the site, apart from the one of the desktop app in
/// Version.props. Only add one when the owner asks for a new version, not for every release with "Website CD".</summary>
public static class ReleaseNotes
{
    public const string TITLE = "Release notes";
    public const string DISCUSSIONS_ADDRESS = "https://github.com/Ginoshie/DigimonWorldNet6/discussions/";
    public const int IDEAS_DISCUSSION = 4;

    public static IReadOnlyList<Release> Releases { get; } =
    [
        new("1.1.1", 33, null, "Changes",
        [
            new("Offline", null,
            [
                new(null, "The installed website now works completely offline, with every page and every picture. Open it once with internet, so it can download everything.")
            ]),
            new("Training", null,
            [
                new(null, "The total tiredness no longer has the number that told how many times it makes your Digimon tired.")
            ])
        ]),
        new("1.1.0", 30, null, "Changes",
        [
            new("Training", "A new page where Kabuterimon helps you plan your trainings:",
            [
                new("Trainings", "what every training in the Green Gym gives your Digimon, with its type, upgrades and food counted in. Green means your Digimon gets more from it, red means less."),
                new("Goals", "type a goal for a stat and see how many trainings you need, and how much time, energy and food that takes."),
                new("Move learning", "the next move your Digimon can learn from training Brains, and the chance to learn it.")
            ]),
            new("Other changes", null,
            [
                new(null, "When a Digimon tells you something new, a button shows its first text again."),
                new(null, "Shellmon explains the finisher in clearer words.")
            ])
        ]),
        new("1.0.1", 29, null, "Changes",
        [
            new("Digi-Wiki", "Shellmon's facts are checked against the code of the US version of the game, and the ones that were wrong are corrected. The biggest changes:",
            [
                new("Finisher", "the bar only adds damage once it is more than half full, and a full bar doubles it. A finisher ignores the defense of the enemy."),
                new("Sleep", "In-Training Digimon sleep 3 hours after being awake for 7 hours."),
                new("Injury and sickness", "the clinic of Centarumon cures your Digimon, not Punimon. It costs 300 bits, or what you have if that is less."),
                new("Tiredness and training", "what training does to a tired Digimon, and how much energy it costs."),
                new("Golden Acorn", "sells for 4000 bits, not 8000.")
            ]),
            new("Fixes", null,
            [
                new(null, "Corrected typos in the texts of the Digimon and in the tooltips.")
            ])
        ]),
        new("1.0.0", 24, "The first version of the website.", "Features",
        [
            new(null, null,
            [
                new("Evolution Calculator", "fill in your stats and see which Digimon you will get."),
                new("Evolution Tree", "see what every evolution of your Digimon needs, and what you already have."),
                new("Digi-Wiki", "Shellmon explains how the game works, in 20 topics.")
            ]),
            new("Good to know", null,
            [
                new(null, "Works for the original game and for Vice with its patches."),
                new(null, "Your input is saved in your browser."),
                new(null, "You can install the website on your computer, phone or tablet, and use it offline.")
            ])
        ])
    ];

    public static string CurrentVersion => Releases[0].Version;
}