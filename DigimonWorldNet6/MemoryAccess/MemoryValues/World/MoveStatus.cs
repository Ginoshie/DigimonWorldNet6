namespace MemoryAccess.MemoryValues.World;

public enum MoveStatus
{
    CanLearn,
    Learned,
    CannotLearn,

    /// <summary>There is no connection, so it is not known what the Digimon of the player can do with it.</summary>
    Unknown
}