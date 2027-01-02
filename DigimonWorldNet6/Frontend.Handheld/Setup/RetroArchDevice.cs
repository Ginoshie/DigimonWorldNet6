using System;
using System.Threading.Tasks;
using Shared.Enums;

namespace DigimonWorld.Frontend.Handheld.Setup;

/// <summary>What the setup needs from Android.</summary>
public abstract class RetroArchDevice
{
    /// <summary>Null where RetroArch cannot be set up by the app, like in the tests of the other screens.</summary>
    public static RetroArchDevice? Current { get; set; }

    public abstract RetroArchState State { get; }

    /// <summary>Whether RetroArch may read the files of the user. It needs that for the game.</summary>
    public abstract bool HasFileAccess { get; }

    /// <summary>Downloads RetroArch from its own website, and asks the user to install it.</summary>
    /// <param name="progress">The percentage that is downloaded.</param>
    /// <exception cref="System.IO.IOException">With a message for the user.</exception>
    public abstract Task Install(IProgress<int> progress);

    public abstract void OpenFileAccess();

    /// <summary>Opens RetroArch like its own icon does, so with the settings of the user.</summary>
    public abstract void Open();

    /// <returns>Null when the file is not on the device itself, so RetroArch cannot open it.</returns>
    public abstract string? FindPath(string address);

    /// <summary>Starts the game in RetroArch, with the settings of the user.</summary>
    public abstract void Start(string gamePath, RetroArchCore core);

    /// <summary>Gives the focus back to the game on the other screen, because RetroArch pauses without it.</summary>
    public abstract void ReturnToGame();
}