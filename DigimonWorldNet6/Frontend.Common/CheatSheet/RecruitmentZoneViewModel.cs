using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using DigimonWorld.Frontend.Common.ViewModelComponents;

namespace DigimonWorld.Frontend.Common.CheatSheet;

public sealed class RecruitmentZoneViewModel : BaseViewModel
{
    public RecruitmentZoneViewModel(string name, IReadOnlyList<MemoryValueViewModel> recruitments)
    {
        Name = name;
        Recruitments = recruitments;
        ToggleCommand = new CommandHandler(Toggle);

        foreach (MemoryValueViewModel recruitment in recruitments)
        {
            recruitment.PropertyChanged += (_, _) => Update();
        }
    }

    public string Name { get; }

    public IReadOnlyList<MemoryValueViewModel> Recruitments { get; }

    public ICommand ToggleCommand { get; }

    /// <summary>What the button does now.</summary>
    public string ToggleText => AllAreOn ? $"Clear all of {Name}" : $"Recruit all of {Name}";

    public string ToggleTooltip => AllAreOn ? $"Click to clear everyone in {Name}." : $"Click to recruit everyone in {Name}.";

    private bool AllAreOn => Recruitments.All(recruitment => recruitment.Value);

    private void Update()
    {
        OnPropertyChanged(nameof(ToggleText));
        OnPropertyChanged(nameof(ToggleTooltip));
    }

    private void Toggle()
    {
        bool recruited = !AllAreOn;

        foreach (MemoryValueViewModel recruitment in Recruitments)
        {
            recruitment.Value = recruited;
        }
    }
}
