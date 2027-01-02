using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DigimonWorld.Frontend.Common.Training;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.Training;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.Training;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class TrainingUserControlTests
{
    [SetUp]
    public void SetUp() => UiThread.Initialize();

    [TearDown]
    public void TearDown() => SynchronizationContext.SetSynchronizationContext(null);

    [Test]
    public void Dropdowns_ShouldOnlyHaveAnArrow_WhenTheUserCanChoose([Values] bool isConnected)
    {
        // Arrange
        TrainingUserControl sut = new();
        TrainingViewModel viewModel = (TrainingViewModel)sut.DataContext;
        Size size = new(1093, 565);
        UiThread.ProcessQueue();

        // Act
        viewModel.CanEdit = !isConnected;
        sut.Measure(size);
        sut.Arrange(new Rect(size));
        UiThread.ProcessQueue();

        // Assert - the food of the total can always be chosen
        IEnumerable<bool> arrows = Find<ComboBox>(sut).Select(box => Find<System.Windows.Shapes.Path>(box).Single().Visibility == Visibility.Visible);
        arrows.ShouldBe([!isConnected, !isConnected, true]);
        viewModel.Dispose();
    }

    private static IEnumerable<T> Find<T>(DependencyObject parent) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(parent, i);

            if (child is T match)
            {
                yield return match;
            }

            foreach (T descendant in Find<T>(child))
            {
                yield return descendant;
            }
        }
    }
}