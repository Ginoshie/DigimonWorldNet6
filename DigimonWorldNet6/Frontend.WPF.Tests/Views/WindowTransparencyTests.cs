using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using DigimonWorld.Frontend.WPF.Windows.Main;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.Views;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class WindowTransparencyTests
{
    [SetUp]
    public void SetUp() => UiThread.Initialize();

    [TearDown]
    public void TearDown() => SynchronizationContext.SetSynchronizationContext(null);

    [Test]
    public void FindShape_ShouldCoverWhatIsDrawnWithAMargin_WhenThePartsAreApart()
    {
        // Arrange: two pixels in the same row, and one in the corner below them.
        const int WIDTH = 9;
        byte[] alpha = new byte[WIDTH * 7];
        alpha[WIDTH + 1] = 255;
        alpha[WIDTH + 6] = 1;
        alpha[^1] = 255;

        // Act & Assert
        WindowTransparency.FindShape(alpha, WIDTH).ShouldBe([new Int32Rect(0, 0, 3, 3), new Int32Rect(5, 0, 3, 3), new Int32Rect(7, 5, 2, 2)]);
        WindowTransparency.FindShape(new byte[WIDTH], WIDTH).ShouldBeEmpty();
    }

    [Test]
    public void MainWindow_ShouldOnlyHaveAShape_WhenNothingMoves()
    {
        if (RenderCapability.Tier == 0)
        {
            Assert.Ignore("Without a graphics card the window uses the normal transparency.");
        }

        // Arrange
        MainWindow window = new() { Left = -8000, Top = 0, WindowStartupLocation = WindowStartupLocation.Manual, ShowInTaskbar = false, ShowActivated = false };
        window.Show();
        IntPtr handle = new WindowInteropHelper(window).Handle;

        // Act & Assert
        window.AllowsTransparency.ShouldBeFalse();
        UiThread.WaitUntil(HasShape, "the window has its shape");

        ((MainWindowViewModel)window.DataContext).LeftPaneViewModelComponent.ToggleLeftPaneCommand.Execute(null);
        UiThread.WaitUntil(() => !HasShape(), "the pane can move without being cut off");
        UiThread.WaitUntil(HasShape, "the window has its shape again");
        window.Close();

        bool HasShape() => GetWindowRgnBox(handle, out _) != 0;
    }

    [DllImport("user32.dll")]
    private static extern int GetWindowRgnBox(IntPtr window, out Int32Rect box);
}