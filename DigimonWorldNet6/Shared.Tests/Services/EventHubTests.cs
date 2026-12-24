using System.Reflection;
using NUnit.Framework;
using Shared.Services.Events;
using Shouldly;

namespace Shared.Tests.Services;

[TestFixture]
public sealed class EventHubTests
{
    private static IEnumerable<TestCaseData> Signals() =>
        typeof(EmulatorLinkEventHub).Assembly.GetTypes()
            .Where(type => type.Name.EndsWith("EventHub"))
            .SelectMany(hub => hub.GetMethods(BindingFlags.Public | BindingFlags.Static).Where(method => method.Name.StartsWith("Signal")))
            .Select(signal => new TestCaseData(signal).SetArgDisplayNames(signal.DeclaringType!.Name, signal.Name));

    [TestCaseSource(nameof(Signals))]
    public void Signal_ShouldReachOnlyItsOwnObservable_ForEveryEventHub(MethodInfo signal)
    {
        // Arrange
        List<string> reached = [];
        List<IDisposable> subscriptions = signal.DeclaringType!.GetProperties(BindingFlags.Public | BindingFlags.Static)
            .Where(property => property.PropertyType.IsGenericType && property.PropertyType.GetGenericTypeDefinition() == typeof(IObservable<>))
            .Select(property => Subscribe(property, () => reached.Add(property.Name)))
            .ToList();

        // Some observables give their last value when subscribing.
        reached.Clear();

        try
        {
            // Act
            signal.Invoke(null, signal.GetParameters().Select(parameter => CreateValue(parameter.ParameterType)).ToArray());
        } finally
        {
            subscriptions.ForEach(subscription => subscription.Dispose());
        }

        // Assert
        reached.Count.ShouldBe(1);
        reached[0].ShouldStartWith(signal.Name["Signal".Length..]);
    }

    private static IDisposable Subscribe(PropertyInfo property, Action onNext) =>
        (IDisposable)typeof(EventHubTests).GetMethod(nameof(SubscribeTo), BindingFlags.NonPublic | BindingFlags.Static)!
            .MakeGenericMethod(property.PropertyType.GetGenericArguments())
            .Invoke(null, [property.GetValue(null), onNext])!;

    private static IDisposable SubscribeTo<T>(IObservable<T> observable, Action onNext) => observable.Subscribe(_ => onNext());

    private static object? CreateValue(Type type) => type.IsValueType ? Activator.CreateInstance(type) : null;
}