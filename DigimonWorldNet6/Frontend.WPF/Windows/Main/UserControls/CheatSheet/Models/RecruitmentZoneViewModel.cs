using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using DigimonWorld.Frontend.Common.CheatSheet;
using DigimonWorld.Frontend.WPF.ViewModelComponents;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.CheatSheet.Models;

public sealed class RecruitmentZoneViewModel(string name, IReadOnlyList<MemoryValueViewModel> recruitments)
{
    public string Name { get; } = name;

    public IReadOnlyList<MemoryValueViewModel> Recruitments { get; } = recruitments;

    public ICommand ToggleCommand { get; } = new CommandHandler(() => Toggle(recruitments));

    public string ToggleTooltip { get; } = $"Click to recruit or clear everyone in {name}.";

    private static void Toggle(IReadOnlyList<MemoryValueViewModel> recruitments)
    {
        bool recruited = !recruitments.All(recruitment => recruitment.Value);

        foreach (MemoryValueViewModel recruitment in recruitments)
        {
            recruitment.Value = recruited;
        }
    }
}
