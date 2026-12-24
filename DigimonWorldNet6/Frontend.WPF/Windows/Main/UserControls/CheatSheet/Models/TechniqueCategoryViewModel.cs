using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using DigimonWorld.Frontend.Common.CheatSheet;
using DigimonWorld.Frontend.WPF.ViewModelComponents;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.CheatSheet.Models;

public sealed class TechniqueCategoryViewModel(string name, IReadOnlyList<MemoryValueViewModel> techniques)
{
    public string Name { get; } = name;

    public string IconPath { get; } = $"/Images/Icons/Techniques/{name.ToLowerInvariant()}-icon-1.png";

    public IReadOnlyList<MemoryValueViewModel> Techniques { get; } = techniques;

    public string LearnTooltip { get; } = $"Learns every {name} technique.";

    public string ForgetTooltip { get; } = $"Forgets every {name} technique.";

    public ICommand ToggleCommand { get; } = new CommandHandler(() => Toggle(techniques));

    public string ToggleTooltip { get; } = $"Click to learn or forget every {name} technique.";

    private static void Toggle(IReadOnlyList<MemoryValueViewModel> techniques)
    {
        bool learned = !techniques.All(technique => technique.Value);

        foreach (MemoryValueViewModel technique in techniques)
        {
            technique.Value = learned;
        }
    }
}
