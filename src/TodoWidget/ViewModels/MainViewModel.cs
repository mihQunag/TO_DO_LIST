using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using TodoWidget.Models;
using TodoWidget.Services;

namespace TodoWidget.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged
{
    private readonly TodoStore _store;
    private readonly string? _storagePath;
    private string _newItemText = string.Empty;
    private bool _isEditingSlogan;
    private string _sloganEditBuffer = string.Empty;
    private bool _isStatsView;

    public ObservableCollection<TodoItemViewModel> VisibleItems { get; } = new();
    public ObservableCollection<DailyStatBar> DailyStats { get; } = new();

    public string NewItemText
    {
        get => _newItemText;
        set
        {
            if (_newItemText == value) return;
            _newItemText = value;
            OnPropertyChanged();
        }
    }

    public string Slogan => _store.Slogan;

    public bool IsEditingSlogan
    {
        get => _isEditingSlogan;
        set
        {
            if (_isEditingSlogan == value) return;
            _isEditingSlogan = value;
            OnPropertyChanged();
        }
    }

    public string SloganEditBuffer
    {
        get => _sloganEditBuffer;
        set
        {
            if (_sloganEditBuffer == value) return;
            _sloganEditBuffer = value;
            OnPropertyChanged();
        }
    }

    public bool IsStatsView
    {
        get => _isStatsView;
        set
        {
            if (_isStatsView == value) return;
            _isStatsView = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsListView));
            if (_isStatsView)
            {
                RefreshStats();
            }
        }
    }

    public bool IsListView => !_isStatsView;
    public bool HasAnyItems => _store.TotalCount > 0;
    public bool IsEmpty => _store.TotalCount == 0;

    public string RemainingText => _store.TotalCount == 0
        ? string.Empty
        : $"{_store.RemainingCount} items remaining";

    public int CompletedTodayCount => _store.GetCompletedTodayCount();
    public int CompletedLast7DaysCount => DailyStats.Sum(d => d.Count);
    public string StatsSummaryText => $"Today: {CompletedTodayCount}   •   Last 7 days: {CompletedLast7DaysCount}";

    public MainViewModel(TodoStore? store = null, string? storagePath = null)
    {
        _storagePath = storagePath;
        TodoState? loadedState = null;
        if (store is null && !string.IsNullOrEmpty(storagePath))
        {
            loadedState = TodoPersistence.Load(storagePath);
        }

        _store = store ?? new TodoStore(loadedState);
        _sloganEditBuffer = _store.Slogan;

        if (loadedState is not null &&
            !string.Equals(loadedState.LastActiveDate, _store.LastActiveDate, StringComparison.Ordinal))
        {
            Persist();
        }

        RefreshAll();
    }

    public bool CheckDailyReset()
    {
        if (!_store.ResetIfNewDay())
            return false;

        Persist();
        RefreshAll();
        return true;
    }

    public void ToggleStatsView()
    {
        IsStatsView = !IsStatsView;
    }

    public bool AddNewItem()
    {
        var added = _store.Add(NewItemText);
        if (added is null)
            return false;

        NewItemText = string.Empty;
        Persist();
        RefreshAll();
        return true;
    }

    public void ToggleItem(string id)
    {
        if (!_store.Toggle(id))
            return;

        Persist();
        RefreshAll();
    }

    public void BeginEditItem(TodoItemViewModel itemVm)
    {
        foreach (var item in VisibleItems)
        {
            item.IsEditing = false;
        }

        itemVm.EditBuffer = itemVm.Text;
        itemVm.IsEditing = true;
    }

    public void CommitEditItem(TodoItemViewModel itemVm)
    {
        if (!itemVm.IsEditing)
            return;

        itemVm.IsEditing = false;
        if (_store.Edit(itemVm.Id, itemVm.EditBuffer))
        {
            Persist();
            RefreshAll();
        }
        else
        {
            itemVm.EditBuffer = itemVm.Text;
        }
    }

    public void CancelEditItem(TodoItemViewModel itemVm)
    {
        itemVm.IsEditing = false;
        itemVm.EditBuffer = itemVm.Text;
    }

    public void DeleteItem(string id)
    {
        if (!_store.Delete(id))
            return;

        Persist();
        RefreshAll();
    }

    public void ReorderItems(string sourceId, string targetId)
    {
        if (!_store.Reorder(sourceId, targetId))
            return;

        Persist();
        RefreshVisibleItems();
    }

    public void BeginEditSlogan()
    {
        SloganEditBuffer = Slogan;
        IsEditingSlogan = true;
    }

    public void CommitEditSlogan()
    {
        if (!IsEditingSlogan)
            return;

        IsEditingSlogan = false;
        _store.SetSlogan(SloganEditBuffer);
        Persist();
        OnPropertyChanged(nameof(Slogan));
    }

    public void CancelEditSlogan()
    {
        IsEditingSlogan = false;
        SloganEditBuffer = Slogan;
    }

    private void Persist()
    {
        if (!string.IsNullOrEmpty(_storagePath))
        {
            TodoPersistence.Save(_storagePath, _store.Snapshot());
        }
    }

    private void RefreshAll()
    {
        RefreshVisibleItems();
        RefreshStats();
        OnPropertyChanged(nameof(Slogan));
        OnPropertyChanged(nameof(HasAnyItems));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(RemainingText));
    }

    private void RefreshVisibleItems()
    {
        VisibleItems.Clear();
        foreach (var item in _store.Items)
        {
            VisibleItems.Add(new TodoItemViewModel(item));
        }
    }

    private void RefreshStats()
    {
        DailyStats.Clear();
        foreach (var bar in _store.GetRecentDailyStats(days: 7, maxBarHeight: 76.0))
        {
            DailyStats.Add(bar);
        }
        OnPropertyChanged(nameof(CompletedTodayCount));
        OnPropertyChanged(nameof(CompletedLast7DaysCount));
        OnPropertyChanged(nameof(StatsSummaryText));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
