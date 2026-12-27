using System.Collections.Generic;
using System.Linq;
using MemoryAccess.MemoryValues.World;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;

/// <param name="IconPath">Null when there is no icon.</param>
/// <param name="IsHere">Whether it is on the screen right now.</param>
/// <param name="Moves">Empty when it does not fight.</param>
public sealed record DigimonRow(string Name, string? IconPath, string Details, bool IsHere, IReadOnlyList<EnemyMove> Moves)
{
    // A record compares a list by reference, and this one is new on every update.
    public bool Equals(DigimonRow? other) => other != null
                                             && (Name, IconPath, Details, IsHere) == (other.Name, other.IconPath, other.Details, other.IsHere)
                                             && Moves.SequenceEqual(other.Moves);

    public override int GetHashCode() => (Name, IconPath, Details, IsHere, Moves.Count).GetHashCode();
}