using System.ComponentModel;
using System.Reflection;
using Shouldly;

namespace Frontend.WPF.Tests;

/// <summary>Checks that a view model tells the view about everything that changes, or the screen keeps showing the old value.</summary>
internal static class ViewUpdates
{
    public static void ShouldTellEveryChange(this INotifyPropertyChanged viewModel, Action act, string? when = null)
    {
        PropertyInfo[] properties = viewModel.GetType().GetProperties().Where(property => property.CanRead && property.GetIndexParameters().Length == 0).ToArray();
        object?[] before = Read();
        HashSet<string?> told = [];
        viewModel.PropertyChanged += Remember;

        act();

        viewModel.PropertyChanged -= Remember;
        properties.Zip(before.Zip(Read())).Where(property => !Equals(property.Second.First, property.Second.Second)).Select(property => property.First.Name).Except(told)
            .ShouldBeEmpty($"The view does not know about these changes{(when == null ? "" : " after " + when)}.");

        object?[] Read() => properties.Select(property => property.GetValue(viewModel)).ToArray();

        void Remember(object? sender, PropertyChangedEventArgs args) => told.Add(args.PropertyName);
    }
}