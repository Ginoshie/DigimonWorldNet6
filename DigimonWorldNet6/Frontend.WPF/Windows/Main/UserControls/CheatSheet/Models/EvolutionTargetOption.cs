using DigimonWorld.Evolution.Calculator.Core.Interfaces.EvolutionCriteria;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.CheatSheet.Models;

public sealed class EvolutionTargetOption(IEvolutionCriteria criteria)
{
    public IEvolutionCriteria Criteria { get; } = criteria;

    public string Name { get; } = criteria.EvolutionResult.ToString();

    public override string ToString() => Name;
}
