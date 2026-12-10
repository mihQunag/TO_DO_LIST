namespace TodoWidget.Models;

public sealed class DailyStatBar
{
    public string DateKey { get; init; } = string.Empty;
    public string DayLabel { get; init; } = string.Empty;
    public string ShortDate { get; init; } = string.Empty;
    public int Count { get; init; }
    public double BarHeight { get; init; }
    public bool IsToday { get; init; }
}
