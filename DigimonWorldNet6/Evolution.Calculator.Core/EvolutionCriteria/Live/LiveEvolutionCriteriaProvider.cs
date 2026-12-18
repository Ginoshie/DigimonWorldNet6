using System;
using System.Collections.Generic;
using System.Linq;
using DigimonWorld.Evolution.Calculator.Core.DataObjects.EvolutionCriteria;
using DigimonWorld.Evolution.Calculator.Core.Interfaces.EvolutionCriteria;
using MemoryAccess;
using MemoryAccess.MemoryValues.Evolution;
using Shared;
using Shared.Enums;

namespace DigimonWorld.Evolution.Calculator.Core.EvolutionCriteria.Live;

/// <summary>
/// Evolutions as stored in the connected game. These lead over the criteria stored in this project, which are the base without a game.
/// </summary>
public static class LiveEvolutionCriteriaProvider
{
    private const int MAXIMUM_STAT = 999;

    /// <returns>Null when there is no connected game, or it has no usable evolutions for this Digimon.</returns>
    public static List<IEvolutionCriteria>? Get(DigimonName digimon)
    {
        LiveMemoryReader reader = LiveMemoryReader.Instance;

        return reader.Connected ? Create(reader.EvolutionData, digimon) : null;
    }

    public static List<IEvolutionCriteria>? Create(EvolutionData data, DigimonName digimon)
    {
        int digimonId = Enumerable.Range(0, EvolutionData.DIGIMON_COUNT).FirstOrDefault(id => GetDigimonName(data, id) == digimon, -1);

        if (digimonId == -1)
        {
            return null;
        }

        List<IEvolutionCriteria> result = [];

        foreach (int evolutionId in data.GetEvolutions(digimonId))
        {
            DigimonName? evolution = GetDigimonName(data, evolutionId);

            if (evolution is null)
            {
                return null;
            }

            EvolutionRequirement requirement = data.GetRequirement(evolutionId);

            if (!IsPlausible(requirement))
            {
                return null;
            }

            result.Add(CreateCriteria(data, evolution.Value, requirement));
        }

        return result.Count > 0 ? result : null;
    }

    private static LiveEvolutionCriteria CreateCriteria(EvolutionData data, DigimonName evolution, EvolutionRequirement requirement) => new()
    {
        EvolutionStage = EvolutionStageMapper.Get(evolution),
        EvolutionResult = Enum.Parse<EvolutionResult>(evolution.ToString()),
        Stats = new MainCriteriaStats(
            Math.Max(0, requirement.Hp), Math.Max(0, requirement.Mp), Math.Max(0, requirement.Offense),
            Math.Max(0, requirement.Defense), Math.Max(0, requirement.Speed), Math.Max(0, requirement.Brains)),
        CareMistakes = new MainCriteriaCareMistakes(requirement.CareMistakes, requirement.IsCareMistakesAMaximum),
        Weight = new MainCriteriaWeight(requirement.Weight),
        BonusCriteria = new BonusCriteria(
            requirement.Happiness, requirement.Discipline, requirement.Battles, requirement.IsBattlesAMaximum,
            requirement.TechniqueCount, GetDigimonName(data, requirement.PrecursorId))
    };

    /// <remarks>By name instead of ID, because mods reuse the same IDs for different Digimon.</remarks>
    private static DigimonName? GetDigimonName(EvolutionData data, int digimonId)
    {
        if (digimonId is < 0 or >= EvolutionData.DIGIMON_COUNT)
        {
            return null;
        }

        string name = data.GetName(digimonId);

        if (name == "H-Kabuterimon")
        {
            return DigimonName.HerculesKabuterimon;
        }

        return Enum.TryParse(name, ignoreCase: true, out DigimonName digimonName) && digimonName != DigimonName.None ? digimonName : null;
    }

    private static bool IsPlausible(EvolutionRequirement requirement) =>
        new[]
        {
            requirement.Hp / 10, requirement.Mp / 10, requirement.Offense, requirement.Defense, requirement.Speed, requirement.Brains,
            requirement.CareMistakes, requirement.Weight
        }.All(value => value is >= -1 and <= MAXIMUM_STAT);
}