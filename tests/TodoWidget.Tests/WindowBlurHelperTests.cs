using System.IO;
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

    [Theory]
    [InlineData(1.0, 340, 310, 16)]
    [InlineData(1.5, 510, 465, 24)]
    public void ComputeRoundedRegion_ScalesToDevicePixels(double scale, int right, int bottom, int ellipse)
    {
        var r = WindowBlurHelper.ComputeRoundedRegion(340, 310, scale, scale, WindowBlurHelper.CornerRadius);

        Assert.Equal(right, r.Right);
        Assert.Equal(bottom, r.Bottom);
        Assert.Equal(ellipse, r.EllipseWidth);
        Assert.Equal(ellipse, r.EllipseHeight);
    }

    [Fact]
    public void MainWindow_IsLayeredWithRoundedWindowChrome()
    {
        var xamlPath = Path.Combine(FindRepoRoot(), "src", "TodoWidget", "MainWindow.xaml");
        var xaml = File.ReadAllText(xamlPath);

        Assert.Contains("AllowsTransparency=\"True\"", xaml);
        Assert.Contains("GlassFrameThickness=\"0\"", xaml);
        Assert.Contains("CornerRadius=\"8\"", xaml);
        Assert.DoesNotContain("CornerRadius=\"0\"", xaml);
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
                WindowBlurHelper.EnableFrostedGlass(new Window());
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

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "TodoWidget.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("TodoWidget.sln not found");
    }
}
