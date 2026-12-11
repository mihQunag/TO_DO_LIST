using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace TodoWidget.Services;

public static class WindowBlurHelper
{
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwaSystemBackdropType = 38;
    private const int DwmwcpRound = 2; // Exact 8px Windows 11 native corner radius
    private const int DwmsbtNone = 1;  // Disable Windows 11 Mica/Acrylic override

    public static void EnableFrostedGlass(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);

        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero)
            return;

        // 1. Clear WPF's default opaque HwndTarget background so DWM glass shows through
        if (HwndSource.FromHwnd(hwnd)?.CompositionTarget is { } compositionTarget)
        {
            compositionTarget.BackgroundColor = Colors.Transparent;
        }

        // 2. Extend DWM glass frame across the entire client area
        var margins = GetFullClientMargins();
        DwmExtendFrameIntoClientArea(hwnd, ref margins);

        // 3. Ensure Windows 11 does not apply a milky default Mica/Acrylic system backdrop
        int backdropType = DwmsbtNone;
        DwmSetWindowAttribute(hwnd, DwmwaSystemBackdropType, ref backdropType, sizeof(int));

        // 4. Apply native Windows 11 rounded corners (8px) to match the outer Border
        int cornerPreference = DwmwcpRound;
        DwmSetWindowAttribute(hwnd, DwmwaWindowCornerPreference, ref cornerPreference, sizeof(int));

        // 5. Enable translucent DWM BlurBehind (avoids Windows 11 Acrylic's milky luminosity veil)
        var accent = CreateLiquidGlassAccentPolicy();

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

    internal static Margins GetFullClientMargins() =>
        new() { Left = -1, Right = -1, Top = -1, Bottom = -1 };

    internal static AccentPolicy CreateLiquidGlassAccentPolicy() =>
        new()
        {
            AccentState = AccentState.AccentEnableBlurBehind,
            AccentFlags = 0,
            GradientColor = 0
        };

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    [DllImport("dwmapi.dll")]
    private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref Margins margins);

    [DllImport("user32.dll")]
    private static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);

    [StructLayout(LayoutKind.Sequential)]
    internal struct Margins
    {
        public int Left;
        public int Right;
        public int Top;
        public int Bottom;
    }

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
