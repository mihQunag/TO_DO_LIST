using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace TodoWidget.Services;

/// <summary>
/// Liquid Glass effect for a layered WPF window (AllowsTransparency=True).
/// A non-layered window with an extended DWM frame is painted solid white on Windows 11,
/// so the window must be layered for the accent blur to show the desktop through.
/// </summary>
public static class WindowBlurHelper
{
    public const double CornerRadius = 8.0;
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwcpRound = 2; // 8px Windows 11 native rounded corners

    public static void EnableFrostedGlass(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);

        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero)
            return;

        // Clip DWM blur cleanly on Windows 11 (8px anti-aliased rounded corners)
        int cornerPreference = DwmwcpRound;
        DwmSetWindowAttribute(hwnd, DwmwaWindowCornerPreference, ref cornerPreference, sizeof(int));

        ApplyAccent(hwnd, CreateLiquidGlassAccentPolicy());

        // Also clip the Win32 window region to match the card's 8px rounded corners
        ApplyRoundedRegion(window, hwnd);
        window.Loaded += (_, _) => ApplyRoundedRegion(window, hwnd);
        window.SizeChanged += (_, _) => ApplyRoundedRegion(window, hwnd);
        window.DpiChanged += (_, _) => ApplyRoundedRegion(window, hwnd);
    }

    internal static AccentPolicy CreateLiquidGlassAccentPolicy() =>
        new()
        {
            AccentState = AccentState.AccentEnableBlurBehind,
            AccentFlags = 0,
            GradientColor = 0
        };

    /// <summary>Rounded region in device pixels: (right, bottom, ellipseWidth, ellipseHeight).</summary>
    internal static (int Right, int Bottom, int EllipseWidth, int EllipseHeight) ComputeRoundedRegion(
        double width, double height, double dpiScaleX, double dpiScaleY, double cornerRadius)
    {
        var right = (int)Math.Round(width * dpiScaleX);
        var bottom = (int)Math.Round(height * dpiScaleY);
        var ellipseW = (int)Math.Round(cornerRadius * 2 * dpiScaleX);
        var ellipseH = (int)Math.Round(cornerRadius * 2 * dpiScaleY);
        return (right, bottom, ellipseW, ellipseH);
    }

    private static void ApplyRoundedRegion(Window window, IntPtr hwnd)
    {
        if (window.ActualWidth <= 0 || window.ActualHeight <= 0)
            return;

        var dpi = VisualTreeHelper.GetDpi(window);
        var (right, bottom, ew, eh) = ComputeRoundedRegion(
            window.ActualWidth, window.ActualHeight, dpi.DpiScaleX, dpi.DpiScaleY, CornerRadius);

        var region = CreateRoundRectRgn(0, 0, right, bottom, ew, eh);
        if (region == IntPtr.Zero)
            return;

        // On success the system owns the region; free it only on failure.
        if (SetWindowRgn(hwnd, region, true) == 0)
            DeleteObject(region);
    }

    private static void ApplyAccent(IntPtr hwnd, AccentPolicy accent)
    {
        var accentSize = Marshal.SizeOf(accent);
        var accentPtr = Marshal.AllocHGlobal(accentSize);
        try
        {
            Marshal.StructureToPtr(accent, accentPtr, false);
            var data = new WindowCompositionAttributeData
            {
                Attribute = WindowCompositionAttribute.WcaAccentPolicy,
                SizeOfData = accentSize,
                Data = accentPtr
            };
            SetWindowCompositionAttribute(hwnd, ref data);
        }
        finally
        {
            Marshal.FreeHGlobal(accentPtr);
        }
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    [DllImport("user32.dll")]
    private static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateRoundRectRgn(int left, int top, int right, int bottom, int ellipseW, int ellipseH);

    [DllImport("user32.dll")]
    private static extern int SetWindowRgn(IntPtr hwnd, IntPtr hRgn, bool redraw);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);

    internal enum AccentState
    {
        AccentDisabled = 0,
        AccentEnableBlurBehind = 3,
        AccentEnableAcrylicBlurBehind = 4
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct AccentPolicy
    {
        public AccentState AccentState;
        public int AccentFlags;
        public int GradientColor;
        public int AnimationId;
    }

    private enum WindowCompositionAttribute
    {
        WcaAccentPolicy = 19
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowCompositionAttributeData
    {
        public WindowCompositionAttribute Attribute;
        public IntPtr Data;
        public int SizeOfData;
    }
}
