using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TodoWidget.Services;
using TodoWidget.ViewModels;

namespace TodoWidget;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;
    private Point _dragStartPoint;
    private TodoItemViewModel? _draggedItem;

    public MainWindow()
    {
        InitializeComponent();
        _vm = new MainViewModel(storagePath: TodoPersistence.DefaultFilePath);
        DataContext = _vm;
        SourceInitialized += (_, _) => WindowBlurHelper.EnableFrostedGlass(this);
    }

    private void GlassSurface_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is FrameworkElement fe && IsInteractiveControl(fe))
            return;

        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private static bool IsInteractiveControl(DependencyObject element)
    {
        var current = element;
        while (current is not null)
        {
            if (current is TextBox or Button)
                return true;
            current = System.Windows.Media.VisualTreeHelper.GetParent(current);
        }
        return false;
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private void ToggleStats_Click(object sender, RoutedEventArgs e) => _vm.ToggleStatsView();

    private void AddButton_Click(object sender, RoutedEventArgs e)
    {
        _vm.AddNewItem();
        NewTodoTextBox.Focus();
    }

    private void NewTodoTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            _vm.AddNewItem();
            e.Handled = true;
        }
    }

    private void ToggleTask_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string id })
        {
            _vm.ToggleItem(id);
        }
    }

    private void DeleteTask_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string id })
        {
            _vm.DeleteItem(id);
        }
    }

    // Slogan inline edit (double-click)
    private void SloganText_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            _vm.BeginEditSlogan();
            Dispatcher.BeginInvoke(() =>
            {
                SloganEditBox.Focus();
                SloganEditBox.SelectAll();
            });
            e.Handled = true;
        }
    }

    private void SloganEditBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            _vm.CommitEditSlogan();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            _vm.CancelEditSlogan();
            e.Handled = true;
        }
    }

    private void SloganEditBox_LostFocus(object sender, RoutedEventArgs e) => _vm.CommitEditSlogan();

    // Task inline edit (double-click)
    private void TaskText_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2 && sender is FrameworkElement { DataContext: TodoItemViewModel itemVm })
        {
            _vm.BeginEditItem(itemVm);
            e.Handled = true;
        }
    }

    private void TaskEditBox_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is TextBox tb && tb.IsVisible)
        {
            Dispatcher.BeginInvoke(() =>
            {
                tb.Focus();
                tb.SelectAll();
            });
        }
    }

    private void TaskEditBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (sender is not TextBox { DataContext: TodoItemViewModel itemVm })
            return;

        if (e.Key == Key.Enter)
        {
            _vm.CommitEditItem(itemVm);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            _vm.CancelEditItem(itemVm);
            e.Handled = true;
        }
    }

    private void TaskEditBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (sender is TextBox { DataContext: TodoItemViewModel itemVm })
        {
            _vm.CommitEditItem(itemVm);
        }
    }

    // Drag & Drop to reorder tasks
    private void TaskCard_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount > 1)
            return;

        if (sender is FrameworkElement { DataContext: TodoItemViewModel itemVm } && !itemVm.IsEditing)
        {
            _dragStartPoint = e.GetPosition(null);
            _draggedItem = itemVm;
        }
    }

    private void TaskCard_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || _draggedItem is null || _draggedItem.IsEditing)
            return;

        var currentPos = e.GetPosition(null);
        var diff = _dragStartPoint - currentPos;
        if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
            Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
        {
            var data = new DataObject("TodoItemId", _draggedItem.Id);
            DragDrop.DoDragDrop((DependencyObject)sender, data, DragDropEffects.Move);
            _draggedItem = null;
        }
    }

    private void TaskCard_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent("TodoItemId") ? DragDropEffects.Move : DragDropEffects.None;
        e.Handled = true;
    }

    private void TaskCard_Drop(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent("TodoItemId"))
            return;

        var sourceId = e.Data.GetData("TodoItemId") as string;
        if (!string.IsNullOrEmpty(sourceId) &&
            sender is FrameworkElement { DataContext: TodoItemViewModel targetVm })
        {
            _vm.ReorderItems(sourceId, targetVm.Id);
        }
        e.Handled = true;
    }
}
