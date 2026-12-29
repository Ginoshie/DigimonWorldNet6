namespace DigimonWorld.Frontend.WPF.Windows.GeneralConfig;

/// <summary>A row in the settings window. Each kind has its own template.</summary>
public interface IConfigurationOption
{
    string Name { get; }

    /// <summary>Writes the choice to the configuration.</summary>
    void Apply();
}