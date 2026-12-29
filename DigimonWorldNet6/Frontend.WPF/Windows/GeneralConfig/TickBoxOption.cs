using System;
using DigimonWorld.Frontend.Common.ViewModelComponents;

namespace DigimonWorld.Frontend.WPF.Windows.GeneralConfig;

/// <summary>One of the boxes of a <see cref="TickBoxesOption"/>.</summary>
public sealed class TickBoxOption(string name, bool isTicked, Action<bool> apply) : BaseViewModel
{
    public string Name { get; } = name;

    public bool IsTicked
    {
        get;
        set => SetField(ref field, value);
    } = isTicked;

    public void Apply() => apply(IsTicked);
}