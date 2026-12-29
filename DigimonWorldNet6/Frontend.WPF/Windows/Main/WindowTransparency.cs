using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace DigimonWorld.Frontend.WPF.Windows.Main;

/// <summary>
/// Lets the graphics card make the empty parts of a window transparent. With <see cref="Window.AllowsTransparency"/>, every frame is copied out of the graphics card first, which is too slow to move something smoothly in a large window.
/// </summary>
/// <remarks>Windows only sends clicks on an empty part to the window behind it when that part is outside the shape of the window. The shape is taken from what is drawn, as soon as nothing moves anymore.</remarks>
public sealed class WindowTransparency
{
    private const int SCALE = 4;
    private const int BYTES_PER_PIXEL = 4;
    private const int DWM_BB_ENABLE = 1;
    private const int DWM_BB_BLURREGION = 2;
    private const int RGN_OR = 2;

    private static readonly TimeSpan _standstill = TimeSpan.FromMilliseconds(150);

    private readonly Window _window;
    private readonly FrameworkElement _page;
    private readonly DispatcherTimer _timer;
    private bool _hasShape;

    private WindowTransparency(Window window, FrameworkElement page)
    {
        _window = window;
        _page = page;
        _timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = _standstill };
        _timer.Tick += (_, _) => SetShape();

        window.SourceInitialized += (_, _) => MakeTransparent();
        window.SizeChanged += (_, _) => RemoveShape();
        window.DpiChanged += (_, _) => RemoveShape();
        window.Closed += (_, _) => _timer.Stop();
    }

    /// <param name="window">Not shown yet.</param>
    /// <param name="page">Always completely part of the window.</param>
    /// <param name="movingParts">What moves the parts of the window, or shows and hides them.</param>
    /// <param name="otherProperties">The properties of those that do not change the shape of the window.</param>
    public static void Apply(Window window, FrameworkElement page, IEnumerable<INotifyPropertyChanged> movingParts, IReadOnlyList<string> otherProperties)
    {
        // Without a graphics card nothing has to be copied, so the normal way is fine.
        if (RenderCapability.Tier == 0)
        {
            return;
        }

        window.AllowsTransparency = false;
        WindowTransparency transparency = new(window, page);

        foreach (INotifyPropertyChanged part in movingParts)
        {
            part.PropertyChanged += (_, e) =>
            {
                if (otherProperties.Contains(e.PropertyName))
                {
                    return;
                }

                // The emulator can change something from another thread.
                if (window.CheckAccess())
                {
                    transparency.RemoveShape();
                } else
                {
                    window.Dispatcher.BeginInvoke(transparency.RemoveShape);
                }
            };
        }
    }

    /// <returns>The rectangles that cover everything that is not transparent, with a margin of one pixel.</returns>
    /// <param name="alpha">How visible every pixel is, row by row.</param>
    public static List<Int32Rect> FindShape(IReadOnlyList<byte> alpha, int width)
    {
        int height = alpha.Count / width;
        List<Int32Rect> shape = [];
        List<(int Start, int End)> previous = [];
        int top = 0;

        for (int y = 0; y <= height; y++)
        {
            List<(int Start, int End)> parts = y < height ? FindParts(y) : [];

            // Rows that are the same become one rectangle.
            if (!parts.SequenceEqual(previous))
            {
                shape.AddRange(previous.Select(part => new Int32Rect(part.Start, top, part.End - part.Start, y - top)));
                previous = parts;
                top = y;
            }
        }

        return shape;

        List<(int Start, int End)> FindParts(int y)
        {
            List<(int Start, int End)> parts = [];

            for (int x = 0; x < width; x++)
            {
                if (!IsVisible(x, y))
                {
                    continue;
                }

                if (parts.Count > 0 && parts[^1].End == x)
                {
                    parts[^1] = (parts[^1].Start, x + 1);
                } else
                {
                    parts.Add((x, x + 1));
                }
            }

            return parts;
        }

        bool IsVisible(int x, int y)
        {
            for (int row = Math.Max(0, y - 1); row <= Math.Min(height - 1, y + 1); row++)
            {
                for (int column = Math.Max(0, x - 1); column <= Math.Min(width - 1, x + 1); column++)
                {
                    if (alpha[row * width + column] > 0)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }

    private void MakeTransparent()
    {
        HwndSource source = (HwndSource)PresentationSource.FromVisual(_window)!;
        source.CompositionTarget!.BackgroundColor = Colors.Transparent;

        // Windows only blurs an empty region, so nothing, but uses the transparency of the whole window.
        IntPtr empty = CreateRectRgn(0, 0, -1, -1);
        BlurBehind blur = new() { Flags = DWM_BB_ENABLE | DWM_BB_BLURREGION, IsEnabled = true, Region = empty };
        DwmEnableBlurBehindWindow(source.Handle, ref blur);
        DeleteObject(empty);
    }

    /// <summary>What moves must not be cut off, so the whole window is there until everything stands still.</summary>
    private void RemoveShape()
    {
        _timer.Stop();
        _timer.Start();

        if (_hasShape)
        {
            _hasShape = false;
            SetWindowRgn(new WindowInteropHelper(_window).Handle, IntPtr.Zero, false);
        }
    }

    private void SetShape()
    {
        _timer.Stop();
        int width = (int)Math.Ceiling(_window.ActualWidth / SCALE);
        int height = (int)Math.Ceiling(_window.ActualHeight / SCALE);

        if (width == 0 || height == 0 || new WindowInteropHelper(_window).Handle is var handle && handle == IntPtr.Zero)
        {
            return;
        }

        const double DPI = 96d / SCALE;
        RenderTargetBitmap picture = new(width, height, DPI, DPI, PixelFormats.Pbgra32);
        picture.Render((Visual)_window.Content);
        byte[] pixels = new byte[width * height * BYTES_PER_PIXEL];
        picture.CopyPixels(pixels, width * BYTES_PER_PIXEL, 0);

        Rect page = _page.TransformToAncestor(_window).TransformBounds(new Rect(_page.RenderSize));
        IEnumerable<Rect> shape = FindShape(pixels.Where((_, index) => index % BYTES_PER_PIXEL == BYTES_PER_PIXEL - 1).ToArray(), width)
            .Select(part => new Rect(part.X * SCALE, part.Y * SCALE, part.Width * SCALE, part.Height * SCALE))
            .Append(page);
        DpiScale dpi = VisualTreeHelper.GetDpi(_window);
        IntPtr region = CreateRectRgn(0, 0, 0, 0);

        foreach (Rect part in shape)
        {
            IntPtr partRegion = CreateRectRgn((int)(part.Left * dpi.DpiScaleX), (int)(part.Top * dpi.DpiScaleY), (int)Math.Ceiling(part.Right * dpi.DpiScaleX), (int)Math.Ceiling(part.Bottom * dpi.DpiScaleY));
            CombineRgn(region, region, partRegion, RGN_OR);
            DeleteObject(partRegion);
        }

        // Windows owns the region from now on.
        SetWindowRgn(handle, region, false);
        _hasShape = true;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmEnableBlurBehindWindow(IntPtr window, ref BlurBehind blur);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateRectRgn(int left, int top, int right, int bottom);

    [DllImport("gdi32.dll")]
    private static extern int CombineRgn(IntPtr result, IntPtr first, IntPtr second, int mode);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr handle);

    [DllImport("user32.dll")]
    private static extern int SetWindowRgn(IntPtr window, IntPtr region, bool redraw);

    [StructLayout(LayoutKind.Sequential)]
    private struct BlurBehind
    {
        public int Flags;
        [MarshalAs(UnmanagedType.Bool)]
        public bool IsEnabled;
        public IntPtr Region;
        [MarshalAs(UnmanagedType.Bool)]
        public bool TransitionOnMaximized;
    }
}