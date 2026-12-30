using System.Collections.Generic;

namespace DigimonWorld.Frontend.Handheld.Inputs;

/// <summary>Inputs below one title. Each kind of input has its own template.</summary>
public sealed record InputGroup(string Title, IReadOnlyList<object> Inputs);