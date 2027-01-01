namespace DigimonWorld.Frontend.Handheld.Inputs;

/// <summary>A setting, which can also be changed by something else than the user.</summary>
public interface ISetting
{
    string Label { get; }

    bool IsEnabled { get; }

    void Refresh();
}