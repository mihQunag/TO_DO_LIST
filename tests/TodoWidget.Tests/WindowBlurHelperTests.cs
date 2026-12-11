using System.Windows;
using TodoWidget.Services;

namespace TodoWidget.Tests;

public class WindowBlurHelperTests
{
    [Fact]
    public void CreateLiquidGlassAccentPolicy_UsesClearBlurBehindWithoutAcrylicVeil()
    {
        var policy = WindowBlurHelper.CreateLiquidGlassAccentPolicy();

        Assert.Equal(WindowBlurHelper.AccentState.AccentEnableBlurBehind, policy.AccentState);
        Assert.Equal(0, policy.AccentFlags);
        Assert.Equal(0, policy.GradientColor);
    }

    [Fact]
    public void GetFullClientMargins_ExtendsAcrossEntireClientArea()
    {
        var margins = WindowBlurHelper.GetFullClientMargins();

        Assert.Equal(-1, margins.Left);
        Assert.Equal(-1, margins.Right);
        Assert.Equal(-1, margins.Top);
        Assert.Equal(-1, margins.Bottom);
    }

    [Fact]
    public void EnableFrostedGlass_NullWindow_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => WindowBlurHelper.EnableFrostedGlass(null!));
    }

    [Fact]
    public void EnableFrostedGlass_WindowWithoutHandle_ReturnsSafely()
    {
        Exception? exception = null;
        var thread = new Thread(() =>
        {
            try
            {
                var window = new Window();
                WindowBlurHelper.EnableFrostedGlass(window);
            }
            catch (Exception ex)
            {
                exception = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        Assert.Null(exception);
    }
}
