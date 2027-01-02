using System;

namespace DigimonWorld.Evolution.Calculator.Core.Training;

/// <summary>The stats that food boosts for a while. These are the numbers of the game.</summary>
[Flags]
public enum StatBoosts
{
    None = 0,
    Offense = 0x01,
    Defense = 0x02,
    Speed = 0x04,
    Brains = 0x08,
    Hp = 0x10,
    Mp = 0x20
}