using DigimonWorld.Frontend.Common.DigiRadar;
using System.Windows;
using System.Windows.Controls;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.Panes;
using Frontend.WPF.Tests.DigiRadar;
using MemoryAccess.Disc;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.Panes;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class AreaOverviewPanelTests
{
    [Test]
    public void Layout_ShouldGiveEveryScreenAnEqualPartOfTheRoom_WhenTheyAreLarge()
    {
        // Arrange
        using FakeDisc file = new();
        GameDisc disc = new(file.Path);
        AreaOverviewPanel sut = new() { Connections = [new PlaceConnection(0, 1)] };
        List<Border> screens = new[] { (0, 0), (1, 0), (1, 1) }
            .Select((position, index) => new Border { Width = 5000, Height = 5000, DataContext = new PlaceOption($"Screen {index + 1}", [disc.Screens[0]], disc, position) })
            .ToList();
        screens.ForEach(screen => sut.Children.Add(screen));

        // Act
        sut.Measure(new Size(456, 248));
        sut.Arrange(new Rect(sut.DesiredSize));

        // Assert
        sut.DesiredSize.ShouldBe(new Size(456, 248));
        screens.Select(screen => screen.DesiredSize).ShouldAllBe(size => size == new Size(200, 100));
        screens.Select(screen => System.Windows.Controls.Primitives.LayoutInformation.GetLayoutSlot(screen).TopLeft).ShouldBe([new Point(12, 12), new Point(244, 12), new Point(244, 136)]);
    }

    [Test]
    public void Layout_ShouldTakeNoSpace_WhenThereAreNoScreens()
    {
        // Arrange
        AreaOverviewPanel sut = new();

        // Act
        sut.Measure(new Size(400, 200));

        // Assert
        sut.DesiredSize.ShouldBe(new Size());
    }
}