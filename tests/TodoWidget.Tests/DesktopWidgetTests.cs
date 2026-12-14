using System.IO;
using System.Windows;
using TodoWidget.Services;

namespace TodoWidget.Tests;

public class DesktopWidgetTests
{
    [Fact]
    public void ComputeWidgetExtendedStyle_AddsToolWindowAndRemovesAppWindow()
    {
        const long initial = DesktopWidgetHelper.WsExAppWindow | 0x00080000L; // WS_EX_APPWINDOW | WS_EX_LAYERED
        var updated = DesktopWidgetHelper.ComputeWidgetExtendedStyle(initial);

        Assert.NotEqual(0, updated & DesktopWidgetHelper.WsExToolWindow);
        Assert.Equal(0, updated & DesktopWidgetHelper.WsExAppWindow);
        Assert.NotEqual(0, updated & 0x00080000L);
    }

    [Fact]
    public void PinToDesktop_NullWindow_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => DesktopWidgetHelper.PinToDesktop(null!));
    }

    [Fact]
    public void PinToDesktop_WindowWithoutHandle_ReturnsSafely()
    {
        Exception? exception = null;
        var thread = new Thread(() =>
        {
            try
            {
                DesktopWidgetHelper.PinToDesktop(new Window());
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

    [Fact]
    public void MainWindow_HidesFromTaskbarAndOmitsDemoCloseButton()
    {
        var xamlPath = Path.Combine(FindRepoRoot(), "src", "TodoWidget", "MainWindow.xaml");
        var xaml = File.ReadAllText(xamlPath);

        Assert.Contains("ShowInTaskbar=\"False\"", xaml);
        Assert.DoesNotContain("CloseButton_Click", xaml);
        Assert.DoesNotContain("WindowCloseButtonStyle", xaml);
        Assert.DoesNotContain("SloganText_MouseLeftButtonDown", xaml);
    }

    [Fact]
    public void TrayIconService_ContainsEditSloganMenuItem()
    {
        var trayPath = Path.Combine(FindRepoRoot(), "src", "TodoWidget", "Services", "TrayIconService.cs");
        var code = File.ReadAllText(trayPath);

        Assert.Contains("\"Edit Slogan\"", code);
        Assert.Contains("onEditSlogan", code);
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "TodoWidget.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("TodoWidget.sln not found");
    }
}
