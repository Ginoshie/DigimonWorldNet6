using Shared.Enums;

namespace Shared.Configuration;

public class EmulatorLinkConfig
{
    public string SelectedProcessName { get; set; } = "duckstation-qt-x64-ReleaseLTCG";

    public EmulatorLinkSyncMode EmulatorLinkSyncMode { get; set; } = EmulatorLinkSyncMode.Auto;

    /// <summary>RetroArch on the Android device accepted the network commands and had the core PCSX ReARMed.</summary>
    public bool RetroArchIsSetUp { get; set; }

    /// <summary>The same for the core Beetle PSX.</summary>
    public bool BeetlePsxIsSetUp { get; set; }

    /// <summary>The core that the Android app installs and starts the game with.</summary>
    public RetroArchCore Core { get; set; } = RetroArchCore.PcsxRearmed;

    /// <summary>The game that the Android app can start in RetroArch. The address that Android gave for the file, null until the user chooses one.</summary>
    public string? GamePath { get; set; }
}