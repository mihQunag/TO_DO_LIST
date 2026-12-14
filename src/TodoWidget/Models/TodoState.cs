namespace TodoWidget.Models;

public sealed class TodoState
{
    public const string DefaultSlogan = "Act Now, Simplify Life. ☕";

    public string Slogan { get; set; } = DefaultSlogan;
    public string? LastActiveDate { get; set; }
    public List<TodoItem> Items { get; set; } = new();
    public Dictionary<string, int> DailyCompletionHistory { get; set; } = new();
}
