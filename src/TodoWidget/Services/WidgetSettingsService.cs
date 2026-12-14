using System.IO;
using System.Text;
using System.Text.Json;
using TodoWidget.Models;

namespace TodoWidget.Services;

public static class WidgetSettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static string DefaultFilePath =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "TodoWidget",
            "settings.json");

    public static WidgetSettings Load(string filePath)
    {
        if (!File.Exists(filePath))
            return new WidgetSettings();

        try
        {
            var json = File.ReadAllText(filePath, Encoding.UTF8);
            var settings = JsonSerializer.Deserialize<WidgetSettings>(json, JsonOptions) ?? new WidgetSettings();
            return Normalize(settings);
        }
        catch
        {
            return new WidgetSettings();
        }
    }

    public static void Save(string filePath, WidgetSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var normalized = Normalize(settings);
        var json = JsonSerializer.Serialize(normalized, JsonOptions);
        File.WriteAllText(filePath, json, Encoding.UTF8);
    }

    public static WidgetSettings Normalize(WidgetSettings settings)
    {
        var width = double.IsFinite(settings.Width)
            ? Math.Max(WidgetSettings.MinWidth, settings.Width)
            : WidgetSettings.DefaultWidth;
        var height = double.IsFinite(settings.Height)
            ? Math.Max(WidgetSettings.MinHeight, settings.Height)
            : WidgetSettings.DefaultHeight;
        var opacity = double.IsFinite(settings.Opacity)
            ? Math.Clamp(settings.Opacity, WidgetSettings.MinOpacity, WidgetSettings.MaxOpacity)
            : WidgetSettings.MaxOpacity;

        return new WidgetSettings
        {
            Left = settings.Left.HasValue && double.IsFinite(settings.Left.Value) ? settings.Left.Value : null,
            Top = settings.Top.HasValue && double.IsFinite(settings.Top.Value) ? settings.Top.Value : null,
            Width = width,
            Height = height,
            IsPositionLocked = settings.IsPositionLocked,
            Opacity = Math.Round(opacity, 2),
            StartWithWindows = settings.StartWithWindows
        };
    }

    public static (double Left, double Top) ClampPositionToScreen(
        double left,
        double top,
        double width,
        double height,
        double virtualLeft,
        double virtualTop,
        double virtualWidth,
        double virtualHeight)
    {
        var maxLeft = Math.Max(virtualLeft, virtualLeft + virtualWidth - width);
        var maxTop = Math.Max(virtualTop, virtualTop + virtualHeight - height);

        return (
            Math.Clamp(left, virtualLeft, maxLeft),
            Math.Clamp(top, virtualTop, maxTop));
    }
}
