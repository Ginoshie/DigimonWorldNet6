using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using DigimonWorld.Evolution.Calculator.Core.Training;
using DigimonWorld.Frontend.Common.ViewModelComponents;
using MemoryAccess.MemoryValues.World;
using Shared.Enums;

namespace DigimonWorld.Frontend.Common.Training;

/// <summary>A move that the Digimon can learn from training its brains, and whether it knows it.</summary>
/// <param name="move">The number of the move in the game.</param>
/// <param name="changed">Called when the user ticks the box.</param>
public sealed class KnownMoveViewModel(byte move, Action changed) : BaseViewModel
{
    /// <summary>For every specialty of the Digimon the moves in the order in which it learns them.</summary>
    public static IReadOnlyList<KnownMoveViewModel> CreateAll(DigimonName digimon, bool isVice, Action changed) =>
        TrainingMoves.Get(digimon, isVice).Select(move => new KnownMoveViewModel(move, changed)).ToList();

    public byte Move { get; } = move;

    public string Name { get; } = TrainingMoves.GetName(move);

    /// <summary>The icon of its specialty.</summary>
    public string Icon { get; } = $"/Images/Icons/Techniques/{((Special)BrainTraining.GetSpecialty(move)).ToString().ToLowerInvariant()}-icon-1.png";

    public ICommand ToggleCommand => field ??= new CommandHandler(() => IsKnown = !IsKnown);

    public bool IsKnown
    {
        get;
        set
        {
            if (SetField(ref field, value))
            {
                changed();
            }
        }
    }
}