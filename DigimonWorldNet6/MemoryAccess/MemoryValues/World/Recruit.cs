namespace MemoryAccess.MemoryValues.World;

/// <param name="IsRecruited">Whether it already lives in the city.</param>
/// <param name="Fights">Whether it can fight the player before it joins.</param>
public sealed record Recruit(string Name, bool IsRecruited, bool Fights);