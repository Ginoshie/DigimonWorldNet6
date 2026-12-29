namespace MemoryAccess.MemoryValues.World;

/// <param name="IsRecruited">Whether it already lives in the city. Null when there is no connection to tell.</param>
/// <param name="Fights">Whether it can fight the player before it joins.</param>
/// <param name="IsAvailable">False when the game does not put it on the screen, with what the player has done until now.</param>
public sealed record Recruit(string Name, bool? IsRecruited, bool Fights, bool IsAvailable = true);