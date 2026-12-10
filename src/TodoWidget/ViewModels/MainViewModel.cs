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
    private TodoFilter _activeFilter = TodoFilter.All;
    private string _newItemText = string.Empty;
    private bool _isEditingSlogan;
    private string _sloganEditBuffer = string.Empty;

    public ObservableCollection<TodoItemViewModel> VisibleItems { get; } = new();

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

    public TodoFilter ActiveFilter
    {
        get => _activeFilter;
        set
        {
            if (_activeFilter == value) return;
            _activeFilter = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsAllSelected));
            OnPropertyChanged(nameof(IsInProgressSelected));
            OnPropertyChanged(nameof(IsCompletedSelected));
            RefreshVisibleItems();
        }
    }

    public bool IsAllSelected => _activeFilter == TodoFilter.All;
    public bool IsInProgressSelected => _activeFilter == TodoFilter.InProgress;
    public bool IsCompletedSelected => _activeFilter == TodoFilter.Completed;

    public bool HasAnyItems => _store.TotalCount > 0;
    public bool IsEmpty => _store.TotalCount == 0;
    public bool HasCompletedItems => _store.CompletedCount > 0;
    public bool HasRemainingItems => _store.RemainingCount > 0;

    // Matches the 4 reference screenshots:
    // - Mark All Done button shows whenever there is at least 1 item.
    // - In Progress / Completed / Clear Completed show when at least 1 item is completed.
    // - Finish all shows when at least 1 item is not completed.
    // - Clear All & Export data show when there is at least 1 item.
    public bool ShowMarkAllDone => HasAnyItems;
    public bool ShowFilterTabs => HasCompletedItems;
    public bool ShowFinishAll => HasRemainingItems;
    public bool ShowClearCompleted => HasCompletedItems;
    public bool ShowClearAll => HasAnyItems;
    public bool ShowExportData => HasAnyItems;

    public string RemainingText => _store.TotalCount == 0
        ? string.Empty
        : $"{_store.RemainingCount} items remaining";

    public MainViewModel(TodoStore? store = null, string? storagePath = null)
    {
        _storagePath = storagePath;
        _store = store ?? new TodoStore(
            string.IsNullOrEmpty(storagePath) ? null : TodoPersistence.Load(storagePath));
        _sloganEditBuffer = _store.Slogan;
        RefreshAll();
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

        if (_store.CompletedCount == 0 && _activeFilter != TodoFilter.All)
        {
            _activeFilter = TodoFilter.All;
        }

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

        if (_store.CompletedCount == 0 && _activeFilter != TodoFilter.All)
        {
            _activeFilter = TodoFilter.All;
        }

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

    public void MarkAllDone()
    {
        if (!_store.MarkAllDone())
            return;

        Persist();
        RefreshAll();
    }

    public void ClearCompleted()
    {
        if (_store.ClearCompleted() == 0)
            return;

        if (_activeFilter == TodoFilter.Completed || _store.CompletedCount == 0)
        {
            _activeFilter = TodoFilter.All;
        }

        Persist();
        RefreshAll();
    }

    public void ClearAll()
    {
        if (_store.ClearAll() == 0)
            return;

        _activeFilter = TodoFilter.All;
        Persist();
        RefreshAll();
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

    public TodoState GetSnapshot() => _store.Snapshot();

    public int ImportContent(string content, string extension)
    {
        var (items, slogan) = TodoPersistence.ParseImport(content, extension);
        var added = _store.ImportItems(items, slogan);
        if (added > 0 || !string.IsNullOrWhiteSpace(slogan))
        {
            Persist();
            RefreshAll();
        }
        return added;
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
        OnPropertyChanged(nameof(Slogan));
        OnPropertyChanged(nameof(ActiveFilter));
        OnPropertyChanged(nameof(IsAllSelected));
        OnPropertyChanged(nameof(IsInProgressSelected));
        OnPropertyChanged(nameof(IsCompletedSelected));
        OnPropertyChanged(nameof(HasAnyItems));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(HasCompletedItems));
        OnPropertyChanged(nameof(HasRemainingItems));
        OnPropertyChanged(nameof(ShowMarkAllDone));
        OnPropertyChanged(nameof(ShowFilterTabs));
        OnPropertyChanged(nameof(ShowFinishAll));
        OnPropertyChanged(nameof(ShowClearCompleted));
        OnPropertyChanged(nameof(ShowClearAll));
        OnPropertyChanged(nameof(ShowExportData));
        OnPropertyChanged(nameof(RemainingText));
    }

    private void RefreshVisibleItems()
    {
        VisibleItems.Clear();
        foreach (var item in _store.GetFiltered(_activeFilter))
        {
            VisibleItems.Add(new TodoItemViewModel(item));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
