namespace DigimonWorld.Frontend.Common.DigiWiki;

public enum WikiChapter
{
    TamerMechanics,
    Conditions,
    Combat
}

public sealed record WikiChapterInfo(WikiChapter Chapter, string Title, string Icon);

/// <param name="Text">What Shellmon says when the image is clicked.</param>
/// <param name="SecondFrame">Alternates with <paramref name="Path"/> while the animation plays.</param>
/// <param name="IsWide">A formula, a table or a bar: too wide to read at the width of a photo.</param>
public sealed record WikiImage(string Path, string Alt, string Text, string? SecondFrame = null, bool IsWide = false);

public sealed record WikiLink(string Label, string Url);

public sealed record WikiTopic(string Slug, string Title, string Icon, WikiChapter Chapter, string WikiText, string ShellFacts, WikiImage[] Images, WikiLink[] Links);