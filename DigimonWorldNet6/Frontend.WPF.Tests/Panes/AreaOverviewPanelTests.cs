using System.Globalization;
using System.Reflection;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Media;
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

    [Test]
    public void Lines_ShouldHaveTheColorOfTheirScreen_WhenItIsSelected()
    {
        // Arrange: only the first two of three screens are connected.
        using FakeDisc file = new();
        GameDisc disc = new(file.Path);
        AreaOverviewPanel sut = new() { Connections = [new PlaceConnection(0, 1), new PlaceConnection(1, 9)] };
        List<ListBoxItem> screens = Enumerable.Range(0, 3)
            .Select(index => new ListBoxItem { Width = 200, Height = 100, Template = new ControlTemplate(typeof(ListBoxItem)), DataContext = new PlaceOption($"Screen {index + 1}", [disc.Screens[0]], disc, (index, 0)) })
            .ToList();
        screens.ForEach(screen => sut.Children.Add(screen));

        // Act & Assert: the middle between the screens, which are 200 wide.
        GetColor(12 + 200 + 16).ShouldBe(Color.FromRgb(0x67, 0x89, 0xA5));
        GetColor(12 + 200 + 32 + 200 + 16).ShouldBe(Colors.Transparent with { R = 0, G = 0, B = 0 });

        screens[2].IsSelected = true;
        GetColor(12 + 200 + 16).ShouldBe(Color.FromRgb(0x67, 0x89, 0xA5));

        screens[2].IsSelected = false;
        screens[0].IsSelected = true;
        GetColor(12 + 200 + 16).ShouldBe(Colors.Yellow);

        Color GetColor(int x)
        {
            sut.Measure(new Size(688, 124));
            sut.Arrange(new Rect(sut.DesiredSize));
            sut.InvalidateVisual();
            sut.UpdateLayout();
            RenderTargetBitmap picture = new(688, 124, 96, 96, PixelFormats.Pbgra32);
            picture.Render(sut);
            byte[] pixel = new byte[4];
            picture.CopyPixels(new Int32Rect(x, 62, 1, 1), pixel, 4, 0);

            return Color.FromArgb(pixel[3], pixel[2], pixel[1], pixel[0]);
        }
    }

    [Test]
    public void Layout_ShouldMakeThePicturesSmaller_WhenTheirNamesNeedTheRoom()
    {
        // Arrange: a picture with a name of 40 below it, which does not get smaller.
        using FakeDisc file = new();
        GameDisc disc = new(file.Path);
        AreaOverviewPanel sut = new();
        List<ListBoxItem> screens = new[] { (0, 0), (1, 0), (0, 1) }.Select((position, index) => CreateScreen(disc, index, position, 5000, 5000)).ToList();
        screens.ForEach(screen => sut.Children.Add(screen));

        // Act
        sut.Measure(new Size(456, 248));
        sut.Arrange(new Rect(sut.DesiredSize));
        sut.UpdateLayout();

        // Assert
        sut.DesiredSize.ShouldBe(new Size(456, 248));
        GetPictures(sut, screens).ShouldBe([new Rect(12, 12, 200, 60), new Rect(244, 12, 200, 60), new Rect(12, 136, 200, 60)]);
    }

    [Test]
    public void Layout_ShouldPutThePicturesOfARowOnTheSameHeight_WhenOneIsSmaller()
    {
        // Arrange
        using FakeDisc file = new();
        GameDisc disc = new(file.Path);
        AreaOverviewPanel sut = new();
        List<ListBoxItem> screens = [CreateScreen(disc, 0, (0, 0), 100, 80), CreateScreen(disc, 1, (1, 0), 60, 40), CreateScreen(disc, 2, (1, 1), 100, 80)];
        screens.ForEach(screen => sut.Children.Add(screen));

        // Act
        sut.Measure(new Size(1000, 1000));
        sut.Arrange(new Rect(sut.DesiredSize));
        sut.UpdateLayout();

        // Assert: each in the middle of its column, and no larger than needed.
        sut.DesiredSize.ShouldBe(new Size(2 * 12 + 2 * 100 + 32, 2 * 12 + 2 * 120 + 24));
        GetPictures(sut, screens).ShouldBe([new Rect(12, 12, 100, 80), new Rect(164, 32, 60, 40), new Rect(144, 156, 100, 80)]);
    }

    [Test]
    public void Lines_ShouldStartAtThePictures_WhenTheScreensHaveNames()
    {
        // Arrange: a line to the right at the height of the pictures, and one down that starts below the name.
        using FakeDisc file = new();
        GameDisc disc = new(file.Path);
        AreaOverviewPanel sut = new() { Connections = [new PlaceConnection(0, 1), new PlaceConnection(0, 2), new PlaceConnection(9, 0), new PlaceConnection(3, 0)] };
        List<ListBoxItem> screens = new[] { (0, 0), (1, 0), (0, 1) }.Select((position, index) => CreateScreen(disc, index, position, 100, 80)).ToList();
        screens.ForEach(screen => sut.Children.Add(screen));

        // Act
        Func<int, int, Color> colors = Draw(sut);

        // Assert
        colors(112 + 16, 52).ShouldBe(_line);
        colors(112 + 16, 72).A.ShouldBe((byte)0);
        colors(62, 12 + 120 + 12).ShouldBe(_line);
    }

    [Test]
    public void Lines_ShouldGlowAndBeOnTop_WhenTheirScreenIsSelected()
    {
        // Arrange: the lines between the opposite corners cross each other, like the two between the ones next to each other do not.
        using FakeDisc file = new();
        GameDisc disc = new(file.Path);
        PicturePoint right = new(0.5, 0);
        PicturePoint left = new(-0.5, 0);
        AreaOverviewPanel sut = new() { Connections = [new PlaceConnection(0, 3, right, left), new PlaceConnection(2, 1, right, left)] };
        List<ListBoxItem> screens = new[] { (0, 0), (2, 0), (0, 2), (2, 2), (1, 1) }.Select((position, index) => CreateScreen(disc, index, position, 100, 80)).ToList();
        screens.ForEach(screen => sut.Children.Add(screen));

        // Act & Assert
        foreach (int selected in new[] { 0, 1, 2, 3 })
        {
            screens.ForEach(screen => screen.IsSelected = false);
            screens[selected].IsSelected = true;
            Func<int, int, Color> colors = Draw(sut);
            List<Color> drawn = Enumerable.Range(0, (int)sut.ActualWidth).SelectMany(x => Enumerable.Range(0, (int)sut.ActualHeight).Select(y => colors(x, y))).ToList();
            drawn.Count(color => color == Colors.Yellow).ShouldBeGreaterThan(drawn.Count(color => color == _line), "the selected line is on top where they cross");
            drawn.ShouldContain(_line);
            drawn.ShouldContain(color => color.A > 0 && color.A < 100 && color.R > 0 && color.R == color.G && color.B == 0, "the line has a glow");
        }
    }

    [Test]
    public void Lines_ShouldFollowTheSelection_WithoutAnotherLayout()
    {
        // Arrange
        using FakeDisc file = new();
        GameDisc disc = new(file.Path);
        AreaOverviewPanel sut = new() { Connections = [new PlaceConnection(0, 1)] };
        List<ListBoxItem> screens = new[] { (0, 0), (1, 0) }.Select((position, index) => CreateScreen(disc, index, position, 100, 80)).ToList();
        screens.ForEach(screen => sut.Children.Add(screen));
        Draw(sut)(112 + 16, 52).ShouldBe(_line);

        // Act & Assert
        screens[1].IsSelected = true;
        sut.UpdateLayout();
        TakePicture(sut)(112 + 16, 52).ShouldBe(Colors.Yellow);

        screens[1].IsSelected = false;
        sut.UpdateLayout();
        TakePicture(sut)(112 + 16, 52).ShouldBe(_line);
    }

    private static readonly Color _line = Color.FromRgb(0x67, 0x89, 0xA5);
    private static readonly Color _hoveredLine = Color.FromRgb(0x90, 0xD9, 0xFA);

    /// <summary>With a picture and a name of 40 high, by the same names as in ScreenStyle.</summary>
    private static ListBoxItem CreateScreen(GameDisc disc, int index, (int Column, int Row) position, double width, double height)
    {
        FrameworkElementFactory name = new(typeof(Border), "Label");
        name.SetValue(DockPanel.DockProperty, Dock.Bottom);
        name.SetValue(FrameworkElement.HeightProperty, 40d);
        FrameworkElementFactory picture = new(typeof(Border), "Frame");
        picture.SetValue(FrameworkElement.MaxWidthProperty, width);
        picture.SetValue(FrameworkElement.MaxHeightProperty, height);
        FrameworkElementFactory content = new(typeof(Border));
        content.SetValue(FrameworkElement.WidthProperty, width);
        content.SetValue(FrameworkElement.HeightProperty, height);
        picture.AppendChild(content);
        FrameworkElementFactory screen = new(typeof(DockPanel));
        screen.AppendChild(name);
        screen.AppendChild(picture);

        return new ListBoxItem { Template = new ControlTemplate(typeof(ListBoxItem)) { VisualTree = screen }, DataContext = new PlaceOption($"Screen {index + 1}", [disc.Screens[0]], disc, position) };
    }

    private static IEnumerable<Rect> GetPictures(AreaOverviewPanel panel, IEnumerable<ListBoxItem> screens) => screens
        .Select(screen => (FrameworkElement)screen.Template.FindName("Frame", screen))
        .Select(picture => picture.TransformToAncestor(panel).TransformBounds(new Rect(picture.RenderSize)));

    private static Func<int, int, Color> Draw(AreaOverviewPanel panel)
    {
        panel.Measure(new Size(1000, 1000));
        panel.Arrange(new Rect(panel.DesiredSize));
        panel.InvalidateVisual();
        panel.UpdateLayout();

        return TakePicture(panel);
    }

    private static Func<int, int, Color> TakePicture(AreaOverviewPanel panel)
    {
        int width = (int)panel.ActualWidth;
        RenderTargetBitmap picture = new(width, (int)panel.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        picture.Render(panel);
        byte[] pixels = new byte[picture.PixelHeight * width * 4];
        picture.CopyPixels(pixels, width * 4, 0);

        return (x, y) => (y * width + x) * 4 is var index ? Color.FromArgb(pixels[index + 3], pixels[index + 2], pixels[index + 1], pixels[index]) : default;
    }

    [Test]
    public void Lines_ShouldHaveRoundCorners_AndTheSameWayInEveryOrder()
    {
        // Arrange
        using FakeDisc file = new();
        GameDisc disc = new(file.Path);
        PlaceConnection[] connections = [new(0, 4), new(0, 1), new(1, 3), new(3, 2)];

        // Act
        List<(Pen Pen, string Line)> lines = GetLines(connections);

        // Assert
        lines.Select(line => line.Line).ShouldBe(["M110,52L146,52", "M278,196L110,196", "M194,136L194,154Q194,166,206,166L278,166", "M110,82L124,82Q136,82,136,94L136,328Q136,340,148,340L278,340"]);
        lines.Select(line => line.Pen.Thickness).ShouldAllBe(thickness => thickness == 4);
        GetLines(connections.Reverse()).Select(line => line.Line).ShouldBe(lines.Select(line => line.Line), ignoreOrder: true);

        // Act & Assert: the glow is below its own line, the wide one first, and the selected lines are on top.
        List<(Pen Pen, string Line)> selected = GetLines(connections, 0);
        selected.Select(line => (line.Pen.Thickness, Math.Round(line.Pen.Brush.Opacity, 2), ((SolidColorBrush)line.Pen.Brush).Color == Colors.Yellow)).ShouldBe(
            [(4, 1, false), (4, 1, false), (14, 0.16, true), (9, 0.28, true), (4, 1, true), (14, 0.16, true), (9, 0.28, true), (4, 1, true)]);

        List<(Pen Pen, string Line)> GetLines(IEnumerable<PlaceConnection> connections, int? selected = null)
        {
            AreaOverviewPanel sut = new() { Connections = [.. connections] };
            List<ListBoxItem> screens = new[] { (0, 0), (1, 0), (0, 1), (2, 1), (2, 2) }.Select((position, index) => CreateScreen(disc, index, position, 100, 80)).ToList();
            screens.ForEach(screen => sut.Children.Add(screen));

            if (selected is { } index)
            {
                screens[index].IsSelected = true;
            }

            Draw(sut);

            return VisualTreeHelper.GetDrawing(sut).Children.OfType<GeometryDrawing>().Select(drawing => (drawing.Pen, PathGeometry.CreateFromGeometry(drawing.Geometry).ToString(CultureInfo.InvariantCulture))).ToList();
        }
    }

    [Test]
    public void Layout_ShouldFollowThePictures_WhenTheyBecomeSmaller()
    {
        // Arrange
        using FakeDisc file = new();
        GameDisc disc = new(file.Path);
        AreaOverviewPanel sut = new();
        Border screen = new() { Width = 100, Height = 80, DataContext = new PlaceOption("Screen 1", [disc.Screens[0]], disc, (0, 0)) };
        sut.Children.Add(screen);
        sut.Measure(new Size(1000, 1000));
        sut.DesiredSize.ShouldBe(new Size(124, 104));

        // Act
        screen.Width = 50;
        screen.Height = 40;
        sut.InvalidateMeasure();
        sut.Measure(new Size(1000, 1000));

        // Assert
        sut.DesiredSize.ShouldBe(new Size(74, 64));
    }

    [Test]
    public void Lines_ShouldLightUp_WhileTheMouseIsOverTheirScreen()
    {
        // Arrange
        using FakeDisc file = new();
        GameDisc disc = new(file.Path);
        AreaOverviewPanel sut = new() { Connections = [new PlaceConnection(0, 1), new PlaceConnection(1, 2)] };
        List<ListBoxItem> screens = new[] { (0, 0), (1, 0), (2, 0) }.Select((position, index) => CreateScreen(disc, index, position, 100, 80)).ToList();
        screens.ForEach(screen => sut.Children.Add(screen));
        screens[1].IsSelected = true;
        Draw(sut);
        GetColors().ShouldBe([Colors.Yellow, Colors.Yellow]);

        // Act & Assert
        PutMouseOver(0);
        GetColors().ShouldBe([_hoveredLine, Colors.Yellow]);
        VisualTreeHelper.GetDrawing(sut).Children.OfType<GeometryDrawing>().Select(drawing => ((SolidColorBrush)drawing.Pen.Brush).Color)
            .ShouldBe([Colors.Yellow, Colors.Yellow, Colors.Yellow, _hoveredLine, _hoveredLine, _hoveredLine], "the glow has the color of its line");

        PutMouseOver(2);
        GetColors().ShouldBe([Colors.Yellow, _hoveredLine]);

        PutMouseOver(null);
        GetColors().ShouldBe([Colors.Yellow, Colors.Yellow]);

        // Act & Assert: another screen can come below the mouse without the mouse moving.
        SetMouseOver(0, true);
        Draw(sut);
        GetColors().ShouldBe([_hoveredLine, Colors.Yellow]);

        List<Color> GetColors()
        {
            sut.UpdateLayout();
            Func<int, int, Color> colors = TakePicture(sut);

            return [colors(112 + 16, 52), colors(112 + 32 + 100 + 16, 52)];
        }

        void PutMouseOver(int? screen)
        {
            for (int index = 0; index < screens.Count; index++)
            {
                SetMouseOver(index, index == screen);
            }

            sut.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = screen == null ? Mouse.MouseLeaveEvent : Mouse.MouseMoveEvent });
        }

        // Without the real mouse, WPF only knows this by its own flag.
        void SetMouseOver(int screen, bool isOver)
        {
            MethodInfo write = typeof(UIElement).GetMethod("WriteFlag", BindingFlags.Instance | BindingFlags.NonPublic)!;
            write.Invoke(screens[screen], [Enum.Parse(write.GetParameters()[0].ParameterType, "IsMouseOverCache"), isOver]);
            screens[screen].IsMouseOver.ShouldBe(isOver);
        }
    }

    [Test]
    public void Lines_ShouldBeMadeStraightAndShortFirst_WhereverTheScreensAre()
    {
        // Arrange
        (int Column, int Row)[] places = [(1, 1), (4, 1), (1, 3), (2, 2), (3, 2), (4, 2)];
        PlaceConnection[] connections = [new(0, 3), new(5, 2), new(1, 0), new(2, 0), new(1, 5), new(3, 4)];
        using FakeDisc file = new();
        GameDisc disc = new(file.Path);

        foreach (IEnumerable<PlaceConnection> order in new[] { connections, connections.Reverse() })
        {
            AreaOverviewPanel sut = new() { Connections = [.. order] };
            List<ListBoxItem> screens = places.Select((position, index) => CreateScreen(disc, index, position, 100, 80)).ToList();
            screens.ForEach(screen => sut.Children.Add(screen));

            // Act
            Draw(sut);

            // Assert
            List<Rect> lines = VisualTreeHelper.GetDrawing(sut).Children.OfType<GeometryDrawing>().Select(drawing => drawing.Geometry.Bounds).ToList();
            lines.Select(line => line.Height < 1 ? "right" : line.Width < 1 ? "down" : "around").ShouldBe(["right", "down", "down", "right", "around", "around"]);
            lines[1].Height.ShouldBeLessThan(lines[2].Height);
            lines[0].Width.ShouldBeLessThan(lines[3].Width);
            lines[4].Width.ShouldBeLessThan(lines[5].Width);
        }
    }
}