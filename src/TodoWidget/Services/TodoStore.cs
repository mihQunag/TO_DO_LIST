using System.Globalization;
using TodoWidget.Models;

namespace TodoWidget.Services;

public sealed class TodoStore
{
    private readonly List<TodoItem> _items;
    private readonly Dictionary<string, int> _dailyHistory;
    private readonly Func<DateOnly> _todayProvider;

    public string Slogan { get; private set; }
    public string LastActiveDate { get; private set; }
    public IReadOnlyList<TodoItem> Items => _items;
    public int TotalCount => _items.Count;
    public int CompletedCount => _items.Count(i => i.IsCompleted);
    public int RemainingCount => _items.Count(i => !i.IsCompleted);

    public TodoStore(TodoState? initialState = null, Func<DateOnly>? todayProvider = null)
    {
        _todayProvider = todayProvider ?? (() => DateOnly.FromDateTime(DateTime.Now));

        Slogan = string.IsNullOrWhiteSpace(initialState?.Slogan)
            ? TodoState.DefaultSlogan
            : initialState.Slogan.Trim();

        _items = initialState?.Items
            .Where(i => !string.IsNullOrWhiteSpace(i.Text))
            .Select(i => new TodoItem
            {
                Id = string.IsNullOrWhiteSpace(i.Id) ? Guid.NewGuid().ToString("N") : i.Id,
                Text = i.Text.Trim(),
                IsCompleted = i.IsCompleted,
                CreatedAt = i.CreatedAt == default ? DateTimeOffset.UtcNow : i.CreatedAt,
                CompletedAt = i.CompletedAt
            })
            .ToList() ?? new List<TodoItem>();

        _dailyHistory = new Dictionary<string, int>(StringComparer.Ordinal);
        if (initialState?.DailyCompletionHistory is not null)
        {
            foreach (var (key, count) in initialState.DailyCompletionHistory)
            {
                if (!string.IsNullOrWhiteSpace(key) && count > 0)
                {
                    _dailyHistory[key] = count;
                }
            }
        }

        var todayKey = FormatDateKey(_todayProvider());
        var storedDate = initialState?.LastActiveDate?.Trim();
        if (string.IsNullOrEmpty(storedDate))
        {
            LastActiveDate = todayKey;
        }
        else
        {
            LastActiveDate = storedDate;
            ResetIfNewDay();
        }
    }

    /// <summary>
    /// Clears the to-do list once when the current date advances past <see cref="LastActiveDate"/>.
    /// Preserves slogan and daily completion history.
    /// </summary>
    public bool ResetIfNewDay()
    {
        var todayKey = FormatDateKey(_todayProvider());
        if (string.Equals(LastActiveDate, todayKey, StringComparison.Ordinal))
            return false;

        _items.Clear();
        LastActiveDate = todayKey;
        return true;
    }

    public TodoItem? Add(string? text)
    {
        var trimmed = text?.Trim();
        if (string.IsNullOrEmpty(trimmed))
            return null;

        var item = new TodoItem { Text = trimmed };
        _items.Add(item);
        return item;
    }

    public bool Toggle(string id)
    {
        var item = _items.FirstOrDefault(i => i.Id == id);
        if (item is null)
            return false;

        var today = _todayProvider();
        if (!item.IsCompleted)
        {
            item.IsCompleted = true;
            item.CompletedAt = new DateTimeOffset(today.ToDateTime(TimeOnly.FromDateTime(DateTime.Now)));
            AdjustHistory(today, +1);
        }
        else
        {
            var recordedDate = item.CompletedAt.HasValue
                ? DateOnly.FromDateTime(item.CompletedAt.Value.LocalDateTime)
                : today;
            item.IsCompleted = false;
            item.CompletedAt = null;
            AdjustHistory(recordedDate, -1);
        }

        return true;
    }

    public bool Edit(string id, string? newText)
    {
        var trimmed = newText?.Trim();
        if (string.IsNullOrEmpty(trimmed))
            return false;

        var item = _items.FirstOrDefault(i => i.Id == id);
        if (item is null)
            return false;

        item.Text = trimmed;
        return true;
    }

    public bool Delete(string id)
    {
        var index = _items.FindIndex(i => i.Id == id);
        if (index < 0)
            return false;

        _items.RemoveAt(index);
        return true;
    }

    public bool Reorder(string sourceId, string targetId)
    {
        if (sourceId == targetId)
            return false;

        var sourceIndex = _items.FindIndex(i => i.Id == sourceId);
        var targetIndex = _items.FindIndex(i => i.Id == targetId);
        if (sourceIndex < 0 || targetIndex < 0)
            return false;

        var item = _items[sourceIndex];
        _items.RemoveAt(sourceIndex);
        _items.Insert(targetIndex, item);
        return true;
    }

    public bool MarkAllDone()
    {
        var today = _todayProvider();
        var changed = false;
        foreach (var item in _items)
        {
            if (!item.IsCompleted)
            {
                item.IsCompleted = true;
                item.CompletedAt = new DateTimeOffset(today.ToDateTime(TimeOnly.FromDateTime(DateTime.Now)));
                AdjustHistory(today, +1);
                changed = true;
            }
        }
        return changed;
    }

    public int ClearCompleted() => _items.RemoveAll(i => i.IsCompleted);

    public int ClearAll()
    {
        var count = _items.Count;
        _items.Clear();
        return count;
    }

    public void SetSlogan(string? slogan)
    {
        var trimmed = slogan?.Trim();
        Slogan = string.IsNullOrEmpty(trimmed) ? TodoState.DefaultSlogan : trimmed;
    }

    public int ImportItems(IEnumerable<TodoItem> items, string? importedSlogan = null)
    {
        var added = 0;
        foreach (var item in items)
        {
            var trimmed = item.Text?.Trim();
            if (string.IsNullOrEmpty(trimmed))
                continue;

            _items.Add(new TodoItem
            {
                Id = Guid.NewGuid().ToString("N"),
                Text = trimmed,
                IsCompleted = item.IsCompleted,
                CreatedAt = item.CreatedAt == default ? DateTimeOffset.UtcNow : item.CreatedAt,
                CompletedAt = item.CompletedAt
            });
            added++;
        }

        if (!string.IsNullOrWhiteSpace(importedSlogan))
        {
            Slogan = importedSlogan.Trim();
        }

        return added;
    }

    public IReadOnlyList<TodoItem> GetFiltered(TodoFilter filter)
    {
        return filter switch
        {
            TodoFilter.InProgress => _items.Where(i => !i.IsCompleted).ToList(),
            TodoFilter.Completed => _items.Where(i => i.IsCompleted).ToList(),
            _ => _items.ToList()
        };
    }

    public IReadOnlyList<DailyStatBar> GetRecentDailyStats(int days = 7, double maxBarHeight = 110.0)
    {
        if (days <= 0)
            return Array.Empty<DailyStatBar>();

        var today = _todayProvider();
        var raw = new List<(DateOnly Date, string Key, int Count)>(days);
        var maxCount = 0;

        for (var offset = days - 1; offset >= 0; offset--)
        {
            var date = today.AddDays(-offset);
            var key = FormatDateKey(date);
            var count = _dailyHistory.TryGetValue(key, out var c) ? c : 0;
            if (count > maxCount) maxCount = count;
            raw.Add((date, key, count));
        }

        var result = new List<DailyStatBar>(days);
        foreach (var (date, key, count) in raw)
        {
            var height = count == 0 || maxCount == 0
                ? 0.0
                : Math.Max(10.0, Math.Round((double)count / maxCount * maxBarHeight, 1));

            result.Add(new DailyStatBar
            {
                DateKey = key,
                DayLabel = date == today ? "Today" : date.ToString("ddd", CultureInfo.InvariantCulture),
                ShortDate = date.ToString("MM/dd", CultureInfo.InvariantCulture),
                Count = count,
                BarHeight = height,
                IsToday = date == today
            });
        }

        return result;
    }

    public int GetCompletedCountForDate(DateOnly date)
        => _dailyHistory.TryGetValue(FormatDateKey(date), out var count) ? count : 0;

    public int GetCompletedTodayCount() => GetCompletedCountForDate(_todayProvider());

    public TodoState Snapshot()
    {
        return new TodoState
        {
            Slogan = Slogan,
            LastActiveDate = LastActiveDate,
            Items = _items.Select(i => new TodoItem
            {
                Id = i.Id,
                Text = i.Text,
                IsCompleted = i.IsCompleted,
                CreatedAt = i.CreatedAt,
                CompletedAt = i.CompletedAt
            }).ToList(),
            DailyCompletionHistory = new Dictionary<string, int>(_dailyHistory, StringComparer.Ordinal)
        };
    }

    private void AdjustHistory(DateOnly date, int delta)
    {
        var key = FormatDateKey(date);
        _dailyHistory.TryGetValue(key, out var current);
        var next = current + delta;
        if (next <= 0)
            _dailyHistory.Remove(key);
        else
            _dailyHistory[key] = next;
    }

    public static string FormatDateKey(DateOnly date)
        => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
