namespace TodoWidget.Models;

public sealed class WidgetSettings
{
    public const double DefaultWidth = 340.0;
    public const double DefaultHeight = 310.0;
    public const double MinWidth = 285.0;
    public const double MinHeight = 240.0;
    public const double MinOpacity = 0.3;
    public const double MaxOpacity = 1.0;

    public double? Left { get; set; }
    public double? Top { get; set; }
    public double Width { get; set; } = DefaultWidth;
    public double Height { get; set; } = DefaultHeight;
    public bool IsPositionLocked { get; set; }
    public double Opacity { get; set; } = MaxOpacity;
    public bool StartWithWindows { get; set; }
}
