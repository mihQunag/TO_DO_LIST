using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Win32;
using TodoWidget.Models;
using TodoWidget.Services;
using TodoWidget.ViewModels;

namespace TodoWidget;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;
    private readonly StartupRegistryService _startupService;
    private readonly string _settingsPath;
    private readonly WidgetSettings _settings;
    private readonly DispatcherTimer _dailyResetTimer;
    private TrayIconService? _trayIcon;
    private bool _isLoaded;
    private Point _dragStartPoint;
    private TodoItemViewModel? _draggedItem;

    public MainWindow()
    {
        InitializeComponent();

        _vm = new MainViewModel(storagePath: TodoPersistence.DefaultFilePath);
        DataContext = _vm;

        _settingsPath = WidgetSettingsService.DefaultFilePath;
        _settings = WidgetSettingsService.Load(_settingsPath);
        _startupService = new StartupRegistryService();
        _settings.StartWithWindows = _startupService.IsEnabled();

        ApplySettings(_settings);

        SourceInitialized += (_, _) =>
        {
            WindowBlurHelper.EnableFrostedGlass(this);
            DesktopWidgetHelper.PinToDesktop(this);
        };

        Loaded += (_, _) =>
        {
            _isLoaded = true;
            InitializeTrayIcon();
        };

        LocationChanged += (_, _) => SaveBoundsIfReady();
        SizeChanged += (_, _) => SaveBoundsIfReady();

        _dailyResetTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMinutes(1)
        };
        _dailyResetTimer.Tick += (_, _) => _vm.CheckDailyReset();
        _dailyResetTimer.Start();

        SystemEvents.PowerModeChanged += OnPowerModeChanged;
    }

    private void ApplySettings(WidgetSettings settings)
    {
        Width = settings.Width;
        Height = settings.Height;
        Opacity = settings.Opacity;

        if (settings.Left.HasValue && settings.Top.HasValue)
        {
            var (left, top) = WidgetSettingsService.ClampPositionToScreen(
                settings.Left.Value,
                settings.Top.Value,
                Width,
                Height,
                SystemParameters.VirtualScreenLeft,
                SystemParameters.VirtualScreenTop,
                SystemParameters.VirtualScreenWidth,
                SystemParameters.VirtualScreenHeight);

            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = left;
            Top = top;
        }

        ApplyLockState(settings.IsPositionLocked);
    }

    private void ApplyLockState(bool isLocked)
    {
        _settings.IsPositionLocked = isLocked;
        ResizeMode = isLocked ? ResizeMode.NoResize : ResizeMode.CanResize;
        WidgetWindowChrome.ResizeBorderThickness = isLocked ? new Thickness(0) : new Thickness(6);
    }

    private void InitializeTrayIcon()
    {
        if (_trayIcon is not null)
            return;

        _trayIcon = new TrayIconService(
            isPositionLocked: _settings.IsPositionLocked,
            currentOpacity: _settings.Opacity,
            startWithWindows: _settings.StartWithWindows,
            onEditSlogan: () => Dispatcher.Invoke(BeginSloganEditFromTray),
            onLockChanged: isLocked =>
            {
                Dispatcher.Invoke(() =>
                {
                    ApplyLockState(isLocked);
                    PersistSettings();
                });
            },
            onOpacityChanged: opacity =>
            {
                Dispatcher.Invoke(() =>
                {
                    _settings.Opacity = opacity;
                    Opacity = opacity;
                    PersistSettings();
                });
            },
            onStartWithWindowsChanged: enabled =>
            {
                var ok = _startupService.SetEnabled(enabled);
                if (ok)
                {
                    _settings.StartWithWindows = enabled;
                    PersistSettings();
                }
                return ok;
            },
            onExit: () => Dispatcher.Invoke(() => Application.Current.Shutdown()));
    }

    private void SaveBoundsIfReady()
    {
        if (!_isLoaded || WindowState != WindowState.Normal)
            return;

        _settings.Left = Left;
        _settings.Top = Top;
        _settings.Width = ActualWidth > 0 ? ActualWidth : Width;
        _settings.Height = ActualHeight > 0 ? ActualHeight : Height;
        PersistSettings();
    }

    private void PersistSettings()
    {
        WidgetSettingsService.Save(_settingsPath, _settings);
    }

    private void OnPowerModeChanged(object? sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Resume)
        {
            Dispatcher.BeginInvoke(() => _vm.CheckDailyReset());
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _dailyResetTimer.Stop();
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        _trayIcon?.Dispose();
        _trayIcon = null;
        base.OnClosed(e);
    }

    private void GlassSurface_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_settings.IsPositionLocked)
            return;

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

    // Slogan inline edit (triggered via System Tray right-click menu)
    private void BeginSloganEditFromTray()
    {
        _vm.BeginEditSlogan();
        Activate();
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            SloganEditBox.Focus();
            SloganEditBox.SelectAll();
        });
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
