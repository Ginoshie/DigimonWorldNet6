using System.Collections.Generic;

namespace DigimonWorld.Frontend.WPF.Windows.GeneralConfig;

/// <summary>A setting of which any number of choices can be on.</summary>
public sealed class TickBoxesOption(string name, IReadOnlyList<TickBoxOption> boxes) : IConfigurationOption
{
    public string Name { get; } = name;

    public IReadOnlyList<TickBoxOption> Boxes { get; } = boxes;

    public void Apply()
    {
        foreach (TickBoxOption box in Boxes)
        {
            box.Apply();
        }
    }
}