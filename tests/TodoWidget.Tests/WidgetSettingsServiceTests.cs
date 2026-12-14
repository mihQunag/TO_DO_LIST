using System.IO;
using Microsoft.Win32;
using TodoWidget.Models;
using TodoWidget.Services;

namespace TodoWidget.Tests;

public class WidgetSettingsServiceTests
{
    [Fact]
    public void SaveAndLoad_RoundTripsNormalizedSettings()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "TodoWidgetSettingsTests_" + Guid.NewGuid().ToString("N"));
        var filePath = Path.Combine(tempDir, "settings.json");
        try
        {
            var settings = new WidgetSettings
            {
                Left = 120.5,
                Top = 80.25,
                Width = 400,
                Height = 350,
                IsPositionLocked = true,
                Opacity = 0.85,
                StartWithWindows = true
            };

            WidgetSettingsService.Save(filePath, settings);
            var loaded = WidgetSettingsService.Load(filePath);

            Assert.Equal(120.5, loaded.Left);
            Assert.Equal(80.25, loaded.Top);
            Assert.Equal(400, loaded.Width);
            Assert.Equal(350, loaded.Height);
            Assert.True(loaded.IsPositionLocked);
            Assert.Equal(0.85, loaded.Opacity);
            Assert.True(loaded.StartWithWindows);
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void Normalize_ClampsInvalidOpacityAndDimensions()
    {
        var normalizedLow = WidgetSettingsService.Normalize(new WidgetSettings
        {
            Width = 50,
            Height = 50,
            Opacity = 0.05
        });

        Assert.Equal(WidgetSettings.MinWidth, normalizedLow.Width);
        Assert.Equal(WidgetSettings.MinHeight, normalizedLow.Height);
        Assert.Equal(WidgetSettings.MinOpacity, normalizedLow.Opacity);

        var normalizedHigh = WidgetSettingsService.Normalize(new WidgetSettings
        {
            Width = double.NaN,
            Height = double.PositiveInfinity,
            Opacity = 2.5
        });

        Assert.Equal(WidgetSettings.DefaultWidth, normalizedHigh.Width);
        Assert.Equal(WidgetSettings.DefaultHeight, normalizedHigh.Height);
        Assert.Equal(WidgetSettings.MaxOpacity, normalizedHigh.Opacity);
    }

    [Fact]
    public void Load_MissingOrCorruptFile_ReturnsDefaults()
    {
        var missingPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
        var missing = WidgetSettingsService.Load(missingPath);
        Assert.Equal(WidgetSettings.DefaultWidth, missing.Width);
        Assert.Equal(WidgetSettings.DefaultHeight, missing.Height);
        Assert.Equal(WidgetSettings.MaxOpacity, missing.Opacity);

        var corruptPath = Path.GetTempFileName();
        try
        {
            File.WriteAllText(corruptPath, "{ invalid json");
            var corrupt = WidgetSettingsService.Load(corruptPath);
            Assert.Equal(WidgetSettings.DefaultWidth, corrupt.Width);
            Assert.False(corrupt.IsPositionLocked);
        }
        finally
        {
            File.Delete(corruptPath);
        }
    }

    [Fact]
    public void ClampPositionToScreen_KeepsWidgetInsideVirtualScreen()
    {
        var (left, top) = WidgetSettingsService.ClampPositionToScreen(
            left: 5000,
            top: -200,
            width: 340,
            height: 310,
            virtualLeft: 0,
            virtualTop: 0,
            virtualWidth: 1920,
            virtualHeight: 1080);

        Assert.Equal(1580, left);
        Assert.Equal(0, top);
    }

    [Fact]
    public void StartupRegistryService_TogglesIsolatedRegistryKey()
    {
        var testSubKey = $@"Software\TodoWidgetTests_{Guid.NewGuid():N}";
        var service = new StartupRegistryService(testSubKey, "TodoWidgetTest");
        try
        {
            Assert.False(service.IsEnabled());
            Assert.True(service.SetEnabled(true, @"C:\Tools\TodoWidget.exe"));
            Assert.True(service.IsEnabled());

            Assert.True(service.SetEnabled(false));
            Assert.False(service.IsEnabled());
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(testSubKey, throwOnMissingSubKey: false);
        }
    }
}
