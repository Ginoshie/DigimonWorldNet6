using System.Collections.Generic;

namespace DigimonWorld.Frontend.Handheld.Inputs;

/// <summary>A row of buttons that do something at once.</summary>
public sealed record ActionsInput(IReadOnlyList<ActionButton> Buttons);