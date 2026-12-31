using System.Runtime.InteropServices;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DigimonWorld.Frontend.Common.DigiRadar;
using DigimonWorld.Frontend.Common.Services;
using DigimonWorld.Frontend.Handheld;
using DigimonWorld.Frontend.Handheld.Controls;
using DigimonWorld.Frontend.Handheld.Inputs;
using Frontend.WPF.Tests.DigiRadar;
using MemoryAccess.Disc;
using MemoryAccess.MemoryValues.World;
using NUnit.Framework;
using Shared.Enums;
using Shared.Services;
using Shouldly;
using Convert = DigimonWorld.Frontend.Handheld.Conversion.Convert;

namespace Frontend.Handheld.Tests;

[TestFixture]
public sealed class ControlTests
{
    private static readonly Color _line = Color.Parse("#6789A5");

    [AvaloniaTest]
    public void InputsPanel_ShouldPutInputsNextToEachOther_AndGiveSettingsTheirOwnRow()
    {
        // Arrange
        InputsPanel sut = new();
        ActionsInput wide = new([]);
        (object? Input, double Height)[] inputs = [(null, 10), (null, 20), (null, 15), (wide, 30), (wide, 5), (null, 12)];

        foreach ((object? input, double height) in inputs)
        {
            sut.Children.Add(new Border { Height = height, DataContext = input });
        }

        // Act & Assert: a row is as high as its highest input.
        Arrange(sut, 200);
        sut.DesiredSize.Height.ShouldBe(20 + 15 + 30 + 5 + 12);
        sut.Children.Select(child => child.Bounds).ShouldBe(
            [new Rect(0, 0, 100, 10), new Rect(100, 0, 100, 20), new Rect(0, 20, 100, 15), new Rect(0, 35, 200, 30), new Rect(0, 65, 200, 5), new Rect(0, 70, 100, 12)]);

        // Act & Assert: a setting at the top does not leave an empty row above it.
        InputsPanel withSetting = new();
        withSetting.Children.Add(new Border { Height = 30, DataContext = wide });
        withSetting.Children.Add(new Border { Height = 10 });
        Arrange(withSetting, 200);
        withSetting.Children.Select(child => child.Bounds).ShouldBe([new Rect(0, 0, 200, 30), new Rect(0, 30, 100, 10)]);

        // Act & Assert: the page can choose the number of columns, also for the panels in it.
        Border page = new() { Child = sut };
        InputsPanel.SetColumns(page, 4);
        InputsPanel.GetColumns(sut).ShouldBe(4);
        sut.InvalidateMeasure();
        page.Measure(new Size(200, 1000));
        page.Arrange(new Rect(0, 0, 200, 1000));
        sut.Children.Select(child => child.Bounds.X).ShouldBe([0, 50, 100, 0, 0, 0]);
    }

    [AvaloniaTest]
    public void PlacesPanel_ShouldLeaveOutTheEmptyColumnsAndRows()
    {
        // Arrange
        using FakeDisc file = new();
        IReadOnlyList<PlaceOption> places = CreatePlaces(file, (2, 1), (3, 1), (2, 3));
        PlacesPanel sut = new();
        sut.Children.AddRange(places.Select(place => new Border { DataContext = place }));

        // Act
        Arrange(sut, 1000);

        // Assert
        sut.DesiredSize.ShouldBe(new Size(2 * 132, 3 * 108));
        Rect[] expected = [new(0, 0, 132, 108), new(132, 0, 132, 108), new(0, 216, 132, 108)];
        PlacesPanel.GetCells(places).ShouldBe(expected);
        sut.Children.Select(child => child.Bounds).ShouldBe(expected);
        PlacesPanel.GetMiddleOfPicture(expected[2]).ShouldBe(new Point(66, 216 + 4 + 33));
    }

    [AvaloniaTest]
    public void PlaceLines_ShouldGoAroundTheCorner_InTheColorOfTheirScreen()
    {
        // Arrange: a line from the first screen to the one below the second, and one to a screen that is not there anymore.
        using FakeDisc file = new();
        IReadOnlyList<PlaceOption> places = CreatePlaces(file, (0, 0), (1, 1), (2, 0));
        PlaceLines sut = new() { Places = places, Connections = [new PlaceConnection(0, 1), new PlaceConnection(1, 2), new PlaceConnection(0, 3), new PlaceConnection(3, 0)] };
        Window window = new() { Width = 3 * 132, Height = 2 * 108, Content = sut, Background = Brushes.Black };
        window.Show();

        // Act & Assert: to the right at the height of the first picture, and then down.
        Func<int, int, Color> colors = Draw(window);
        colors(130, 37).ShouldBe(_line);
        colors(198, 90).ShouldBe(_line);
        colors(66, 90).ShouldBe(Colors.Black);
        colors(270, 145).ShouldBe(_line);
        colors(330, 90).ShouldBe(_line);

        sut.Selected = places[0];
        colors = Draw(window);
        colors(130, 37).ShouldBe(Colors.Yellow);
        colors(330, 90).ShouldBe(_line);

        sut.Selected = places[2];
        colors = Draw(window);
        colors(130, 37).ShouldBe(_line);
        colors(330, 90).ShouldBe(Colors.Yellow);

        sut.Selected = places[1];
        colors = Draw(window);
        colors(130, 37).ShouldBe(Colors.Yellow);
        colors(330, 90).ShouldBe(Colors.Yellow);
        window.Close();
    }

    [AvaloniaTest]
    public void PlaceLines_ShouldHaveTheSelectedOneOnTop_WhenTheyCross()
    {
        // Arrange: both lines go through the same place.
        using FakeDisc file = new();
        IReadOnlyList<PlaceOption> places = CreatePlaces(file, (0, 0), (2, 0), (1, 0), (2, 1));
        PlaceLines sut = new() { Places = places, Connections = [new PlaceConnection(0, 1), new PlaceConnection(2, 3)] };
        Window window = new() { Width = 3 * 132, Height = 2 * 108, Content = sut };
        window.Show();

        // Act & Assert
        foreach (int selected in new[] { 0, 3 })
        {
            sut.Selected = places[selected];
            Draw(window)(264, 37).ShouldBe(Colors.Yellow);
        }

        window.Close();
    }

    [AvaloniaTest]
    public void Narrator_ShouldSpeakWordByWord_UntilTheUserTapsIt()
    {
        // Arrange
        const string TEXT = "This is a text of many words, which takes a long time to say when every letter appears on its own.";
        UserConfigurationManager.SetNarratorMode(NarratorMode.Speech);
        Narrator sut = new() { Speech = TEXT };
        Window window = new() { Width = 400, Height = 200, Content = sut };

        // Act & Assert
        window.Show();
        Dispatcher.UIThread.RunJobs();
        sut.Text.Length.ShouldBeLessThan(TEXT.Length);
        window.MouseDown(new Point(200, 50), MouseButton.Left);
        WaitFor(() => sut.Text == TEXT);

        // Act & Assert: another text is said too.
        UserConfigurationManager.SetNarratorMode(NarratorMode.Instant);
        sut.Speech = "Something else.";
        WaitFor(() => sut.Text == "Something else.");
        sut.GetVisualDescendants().OfType<TextBlock>().Select(block => block.Text).ShouldBe(["", "Something else."]);
        window.Close();
    }

    [AvaloniaTest]
    public void SlidingContent_ShouldSlideOpenAndClosed()
    {
        // Arrange
        Border child = new() { Height = 100 };
        SlidingContent sut = new() { Child = child };
        Border below = new() { Height = 10 };
        Window window = new() { Width = 200, Height = 300, Content = new StackPanel { Children = { sut, below } } };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        (sut.IsVisible, sut.ClipToBounds, below.Bounds.Y).ShouldBe((false, true, 0));

        // Act & Assert
        sut.IsOpen = true;
        List<(double Height, double Child)> steps = [];
        WaitFor(() =>
        {
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            steps.Add((sut.Bounds.Height, child.Bounds.Y));

            return sut.Bounds.Height >= 100;
        });
        sut.IsVisible.ShouldBeTrue();
        below.Bounds.Y.ShouldBe(100);
        child.Bounds.ShouldBe(new Rect(0, 0, 200, 100));
        steps.Where(step => step.Height is > 0 and < 100).ShouldNotBeEmpty("it slides");
        steps.Where(step => step.Height > 0).ShouldAllBe(step => Math.Abs(step.Child - (step.Height - 100)) < 1.01);

        sut.IsOpen = false;
        WaitFor(() =>
        {
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();

            return !sut.IsVisible;
        });
        below.Bounds.Y.ShouldBe(0);
        window.Close();
    }

    [AvaloniaTest]
    public void ScaledView_ShouldGiveMoreRoom_WhenTheScreenHasAnotherShape()
    {
        // Arrange
        Border child = new();
        ScaledView sut = new() { Child = child };

        // Act: twice as high as needed.
        sut.Measure(new Size(560, 976));
        sut.Arrange(new Rect(0, 0, 560, 976));

        // Assert
        child.Bounds.Size.ShouldBe(new Size(560, 976));
        sut.Measure(new Size(1120, 1952));
        sut.Arrange(new Rect(0, 0, 1120, 1952));
        child.Bounds.Size.ShouldBe(new Size(560, 976));
        ScaleTransform scale = child.RenderTransform.ShouldBeOfType<ScaleTransform>();
        (scale.ScaleX, scale.ScaleY, child.RenderTransformOrigin).ShouldBe((2, 2, RelativePoint.TopLeft));
        sut.DesiredSize.ShouldBe(new Size(1120, 1952));

        // Act & Assert: twice as wide as needed, so the height gives the scale.
        sut.Measure(new Size(2240, 976));
        sut.Arrange(new Rect(0, 0, 2240, 976));
        child.Bounds.Size.ShouldBe(new Size(1120, 488));
    }

    [AvaloniaTest]
    public void Platform_ShouldFindTheImages_AlsoTheSmallerCopies()
    {
        // Act & Assert
        HandheldPlatform.GetImage("/Images/Digimon/Agumon.png").ShouldNotBeNull();
        HandheldPlatform.GetImage("Images/Digimon/Agumon.png").ShouldNotBeNull();
        HandheldPlatform.GetImage("Images/Digimon/Nobodymon.png").ShouldBeNull();
        UiPlatform.ImageExists("Images/Digimon/Agumon.png").ShouldBeTrue();
        UiPlatform.ImageExists("Images/Digimon/Nobodymon.png").ShouldBeFalse();
        UiPlatform.ImageRoot.ShouldBeEmpty();
    }

    [AvaloniaTest]
    public void Platform_ShouldMakeThePictureOfAScreen_AndMeasureTexts()
    {
        // Arrange
        using FakeDisc file = new();
        ScreenPicture picture = new GameDisc(file.Path).ReadPicture(FakeDisc.FIRST_SCREEN);

        // Act
        WriteableBitmap result = UiPlatform.CreatePicture(picture).ShouldBeOfType<WriteableBitmap>();

        // Assert: the left half is red, and the right half blue.
        result.PixelSize.ShouldBe(new PixelSize(256, 128));
        Func<int, int, Color> colors = Read(result);
        (int, int)[] corners = [(0, 0), (127, 127), (128, 0), (255, 127)];
        corners.Select(corner => colors(corner.Item1, corner.Item2)).Select(color => (color.R > 200, color.B > 200)).ShouldBe([(true, false), (true, false), (false, true), (false, true)]);
        // Assert: the rows are in their own place.
        ScreenPicture rows = new(1, 2, 2, [unchecked((int)0xFFFF0000), unchecked((int)0xFFFF0000), unchecked((int)0xFF0000FF), unchecked((int)0xFF0000FF)], [], 0, (0, 0), []);
        colors = Read(UiPlatform.CreatePicture(rows).ShouldBeOfType<WriteableBitmap>());
        (colors(0, 0), colors(1, 1)).ShouldBe((colors(1, 0), colors(0, 1)));
        colors(0, 0).ShouldNotBe(colors(0, 1));

        // Assert: in the font of the game.
        Typeface font = new((FontFamily)Application.Current!.Resources["Dw1Font"]!);
        UiPlatform.MeasureText("Two words", 16).ShouldBe(new FormattedText("Two words", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, font, 16, Brushes.White).Width);
        UiPlatform.MeasureText("Two words", 16).ShouldBeGreaterThan(UiPlatform.MeasureText("Two", 16));
        UiPlatform.MeasureText("Two", 32).ShouldBe(UiPlatform.MeasureText("Two", 16) * 2, 0.5);
    }

    [AvaloniaTest]
    public void Converters_ShouldGiveTheRightColors()
    {
        // Act & Assert
        IBrush met = To<IBrush>(Convert.Requirement, true)!;
        IBrush notMet = To<IBrush>(Convert.Requirement, false)!;
        IBrush unknown = To<IBrush>(Convert.Requirement, null)!;
        new[] { met, notMet, unknown }.Select(brush => ((ISolidColorBrush)brush).Color).ShouldBe([Color.Parse("#7CFC00"), Color.Parse("#FF7A6B"), Color.Parse("#D6D6D8")]);
        To<IBrush>(Convert.MoveColor, MoveStatus.CanLearn).ShouldBe(met);
        To<IBrush>(Convert.MoveColor, MoveStatus.Learned).ShouldBe(unknown);
        To<double>(Convert.MoveOpacity, MoveStatus.CannotLearn).ShouldBe(0.4);
        To<double>(Convert.MoveOpacity, MoveStatus.CanLearn).ShouldBe(1);
        To<double>(Convert.HereOpacity, true).ShouldBe(1);
        To<double>(Convert.HereOpacity, false).ShouldBe(0.5);
        To<IBrush>(Convert.Color, null).ShouldBe(Brushes.White);
        ((ISolidColorBrush)To<IBrush>(Convert.Color, "#102030")!).Color.ShouldBe(Color.Parse("#102030"));
        ((RotateTransform)To<ITransform>(Convert.ArrowTurn, 0.5)!).Angle.ShouldBe(45);
        To<IList<Point>>(Convert.Points, new MapPoint[] { new(1, 2), new(3, 4) }).ShouldBe([new Point(1, 2), new Point(3, 4)]);
        To<IList<Point>>(Convert.Points, null).ShouldBeEmpty();
        To<Geometry>(Convert.PathData, "").ShouldBeNull();
        To<Geometry>(Convert.PathData, "M 0,0 L 10,20").ShouldNotBeNull().Bounds.Size.ShouldBe(new Size(10, 20));
        object same = new();
        Convert.PlaceFrame.Convert([same, same], typeof(IBrush), null, System.Globalization.CultureInfo.InvariantCulture).ShouldBe(Brushes.Yellow);
        Convert.PlaceFrame.Convert([same, new object()], typeof(IBrush), null, System.Globalization.CultureInfo.InvariantCulture).ShouldNotBe(Brushes.Yellow);
    }

    [AvaloniaTest]
    public void Converters_ShouldGiveTheRightPictures()
    {
        // Act & Assert
        To<Bitmap>(Convert.Image, "").ShouldBeNull();
        To<Bitmap>(Convert.Image, null).ShouldBeNull();
        To<Bitmap>(Convert.Image, "Images/Digimon/Agumon.png").ShouldNotBeNull();
        To<Bitmap>(Convert.EvolutionArt, EvolutionResult.Greymon).ShouldBe(HandheldPlatform.GetImage("Images/Digimon/Greymon.png"));
        To<Bitmap>(Convert.DigimonIcon, DigimonName.Agumon).ShouldNotBeNull();
        To<Bitmap>(Convert.ItemIcon, new Item(40, "Steak")).ShouldNotBeNull();
    }

    private static T? To<T>(Avalonia.Data.Converters.IValueConverter converter, object? value) => (T?)converter.Convert(value, typeof(T), null, System.Globalization.CultureInfo.InvariantCulture);

    private static IReadOnlyList<PlaceOption> CreatePlaces(FakeDisc file, params (int Column, int Row)[] positions)
    {
        GameDisc disc = new(file.Path);

        return positions.Select((position, index) => new PlaceOption($"Screen {index + 1}", [disc.Screens[0]], disc, position)).ToList();
    }

    private static void Arrange(Control control, double width)
    {
        control.Measure(new Size(width, 1000));
        control.Arrange(new Rect(0, 0, width, 1000));
    }

    private static void WaitFor(Func<bool> condition) => SpinWait.SpinUntil(() =>
    {
        Dispatcher.UIThread.RunJobs();

        return condition();
    }, TimeSpan.FromSeconds(5)).ShouldBeTrue();

    private static Func<int, int, Color> Draw(Window window)
    {
        Dispatcher.UIThread.RunJobs();

        return Read(window.CaptureRenderedFrame()!);
    }

    private static Func<int, int, Color> Read(WriteableBitmap picture)
    {
        using ILockedFramebuffer buffer = picture.Lock();
        int rowBytes = buffer.RowBytes;
        bool isRgba = buffer.Format == PixelFormat.Rgba8888;
        byte[] pixels = new byte[rowBytes * buffer.Size.Height];
        Marshal.Copy(buffer.Address, pixels, 0, pixels.Length);

        return (x, y) =>
        {
            int index = y * rowBytes + x * 4;
            (byte first, byte green, byte last) = (pixels[index], pixels[index + 1], pixels[index + 2]);

            return isRgba ? Color.FromRgb(first, green, last) : Color.FromRgb(last, green, first);
        };
    }
}