using System;
using System.Threading.Tasks;

namespace DigimonWorld.Frontend.Handheld.Updates;

/// <summary>What the update of the app itself needs from Android.</summary>
public abstract class AppUpdater
{
    public const string RELEASES_ADDRESS = "https://github.com/Ginoshie/DW1Tool-Android/releases";

    /// <summary>Null where the app cannot update itself, like in the tests of the other screens.</summary>
    public static AppUpdater? Current { get; set; }

    /// <returns>The version of the latest release. Null when it is not known, for example without internet.</returns>
    public abstract Task<Version?> FindLatestVersion();

    /// <summary>Downloads the version, and asks the user to install it. Android closes the app when that is done.</summary>
    /// <param name="progress">The percentage that is downloaded.</param>
    /// <exception cref="System.IO.IOException">With a message for the user.</exception>
    public abstract Task Install(Version version, IProgress<int> progress);
}