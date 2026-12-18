using System.Collections;
using System.Reflection;
using System.Resources;
using DigimonWorld.Frontend.WPF;

namespace Frontend.WPF.Tests.Resources;

/// <summary>
/// The images, fonts and views compiled into the app.
/// </summary>
public static class AppResources
{
    private static readonly HashSet<string> _paths = Read();

    /// <param name="path">A path as used in the app, with or without the "/Frontend.WPF;component" prefix.</param>
    public static bool Contains(string path) => _paths.Contains(Uri.EscapeDataString(path.Replace("/Frontend.WPF;component", string.Empty).TrimStart('/').ToLowerInvariant()).Replace("%2F", "/"));

    private static HashSet<string> Read()
    {
        Assembly assembly = typeof(App).Assembly;
        using Stream stream = assembly.GetManifestResourceStream($"{assembly.GetName().Name}.g.resources")!;
        using ResourceReader reader = new(stream);

        return reader.Cast<DictionaryEntry>().Select(entry => (string)entry.Key).ToHashSet();
    }
}