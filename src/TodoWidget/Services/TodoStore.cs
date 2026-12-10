using TodoWidget.Models;

namespace TodoWidget.Services;

public sealed class TodoStore
{
    private readonly List<TodoItem> _items;

    public string Slogan { get; private set; }
    public IReadOnlyList<TodoItem> Items => _items;
    public int TotalCount => _items.Count;
    public int CompletedCount => _items.Count(i => i.IsCompleted);
    public int RemainingCount => _items.Count(i => !i.IsCompleted);

    public TodoStore(TodoState? initialState = null)
    {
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
                CreatedAt = i.CreatedAt == default ? DateTimeOffset.UtcNow : i.CreatedAt
            })
            .ToList() ?? new List<TodoItem>();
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

        item.IsCompleted = !item.IsCompleted;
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
        var changed = false;
        foreach (var item in _items)
        {
            if (!item.IsCompleted)
            {
                item.IsCompleted = true;
                changed = true;
            }
        }
        return changed;
    }

    public int ClearCompleted()
    {
        return _items.RemoveAll(i => i.IsCompleted);
    }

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
                CreatedAt = item.CreatedAt == default ? DateTimeOffset.UtcNow : item.CreatedAt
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

    public TodoState Snapshot()
    {
        return new TodoState
        {
            Slogan = Slogan,
            Items = _items.Select(i => new TodoItem
            {
                Id = i.Id,
                Text = i.Text,
                IsCompleted = i.IsCompleted,
                CreatedAt = i.CreatedAt
            }).ToList()
        };
    }
}
