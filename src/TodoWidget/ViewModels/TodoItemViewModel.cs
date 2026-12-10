using System.ComponentModel;
using System.Runtime.CompilerServices;
using TodoWidget.Models;

namespace TodoWidget.ViewModels;

public sealed class TodoItemViewModel : INotifyPropertyChanged
{
    private string _text;
    private bool _isCompleted;
    private bool _isEditing;
    private string _editBuffer = string.Empty;

    public string Id { get; }

    public string Text
    {
        get => _text;
        set
        {
            if (_text == value) return;
            _text = value;
            OnPropertyChanged();
        }
    }

    public bool IsCompleted
    {
        get => _isCompleted;
        set
        {
            if (_isCompleted == value) return;
            _isCompleted = value;
            OnPropertyChanged();
        }
    }

    public bool IsEditing
    {
        get => _isEditing;
        set
        {
            if (_isEditing == value) return;
            _isEditing = value;
            OnPropertyChanged();
        }
    }

    public string EditBuffer
    {
        get => _editBuffer;
        set
        {
            if (_editBuffer == value) return;
            _editBuffer = value;
            OnPropertyChanged();
        }
    }

    public TodoItemViewModel(TodoItem item)
    {
        Id = item.Id;
        _text = item.Text;
        _isCompleted = item.IsCompleted;
        _editBuffer = item.Text;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
