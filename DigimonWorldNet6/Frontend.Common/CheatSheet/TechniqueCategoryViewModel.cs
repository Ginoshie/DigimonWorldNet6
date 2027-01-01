using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using DigimonWorld.Frontend.Common.ViewModelComponents;

namespace DigimonWorld.Frontend.Common.CheatSheet;

public sealed class TechniqueCategoryViewModel : BaseViewModel
{
    public TechniqueCategoryViewModel(string name, IReadOnlyList<MemoryValueViewModel> techniques)
    {
        Name = name;
        Techniques = techniques;
        ToggleCommand = new CommandHandler(Toggle);

        foreach (MemoryValueViewModel technique in techniques)
        {
            technique.PropertyChanged += (_, _) => Update();
        }
    }

    public string Name { get; }

    public string IconPath => $"/Images/Icons/Techniques/{Name.ToLowerInvariant()}-icon-1.png";

    public IReadOnlyList<MemoryValueViewModel> Techniques { get; }

    public string LearnTooltip => $"Learns every {Name} technique.";

    public string ForgetTooltip => $"Forgets every {Name} technique.";

    public ICommand ToggleCommand { get; }

    /// <summary>What the button does now.</summary>
    public string ToggleText => AllAreOn ? $"Forget all {Name}" : $"Learn all {Name}";

    public string ToggleTooltip => AllAreOn ? $"Click to forget every {Name} technique." : $"Click to learn every {Name} technique.";

    private bool AllAreOn => Techniques.All(technique => technique.Value);

    private void Update()
    {
        OnPropertyChanged(nameof(ToggleText));
        OnPropertyChanged(nameof(ToggleTooltip));
    }

    private void Toggle()
    {
        bool learned = !AllAreOn;

        foreach (MemoryValueViewModel technique in Techniques)
        {
            technique.Value = learned;
        }
    }
}
