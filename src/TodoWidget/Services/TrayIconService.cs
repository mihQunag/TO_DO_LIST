using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using Forms = System.Windows.Forms;

namespace TodoWidget.Services;

public sealed class TrayIconService : IDisposable
{
    public static readonly double[] OpacityPresets = { 1.0, 0.9, 0.8, 0.7, 0.6, 0.5 };

    private readonly Forms.NotifyIcon _notifyIcon;
    private readonly Forms.ContextMenuStrip _menu;
    private readonly Forms.ToolStripMenuItem _lockItem;
    private readonly Forms.ToolStripMenuItem _startupItem;
    private readonly List<(double Value, Forms.ToolStripMenuItem Item)> _opacityItems = new();
    private readonly Icon _icon;
    private bool _disposed;

    public TrayIconService(
        bool isPositionLocked,
        double currentOpacity,
        bool startWithWindows,
        Action onEditSlogan,
        Action<bool> onLockChanged,
        Action<double> onOpacityChanged,
        Func<bool, bool> onStartWithWindowsChanged,
        Action onExit)
    {
        _icon = CreateTrayIcon();
        _menu = new Forms.ContextMenuStrip();

        var editSloganItem = new Forms.ToolStripMenuItem("Edit Slogan");
        editSloganItem.Click += (_, _) => onEditSlogan();

        _lockItem = new Forms.ToolStripMenuItem("Lock Position")
        {
            CheckOnClick = true,
            Checked = isPositionLocked
        };
        _lockItem.CheckedChanged += (_, _) => onLockChanged(_lockItem.Checked);

        var opacityMenu = new Forms.ToolStripMenuItem("Opacity");
        foreach (var preset in OpacityPresets)
        {
            var percent = (int)Math.Round(preset * 100);
            var item = new Forms.ToolStripMenuItem($"{percent}%");
            item.Click += (_, _) =>
            {
                UpdateOpacityChecks(preset);
                onOpacityChanged(preset);
            };
            _opacityItems.Add((preset, item));
            opacityMenu.DropDownItems.Add(item);
        }
        UpdateOpacityChecks(currentOpacity);

        _startupItem = new Forms.ToolStripMenuItem("Start with Windows")
        {
            CheckOnClick = true,
            Checked = startWithWindows
        };
        _startupItem.Click += (_, _) =>
        {
            var desired = _startupItem.Checked;
            if (!onStartWithWindowsChanged(desired))
            {
                _startupItem.Checked = !desired;
            }
        };

        var exitItem = new Forms.ToolStripMenuItem("Exit");
        exitItem.Click += (_, _) => onExit();

        _menu.Items.Add(editSloganItem);
        _menu.Items.Add(new Forms.ToolStripSeparator());
        _menu.Items.Add(_lockItem);
        _menu.Items.Add(opacityMenu);
        _menu.Items.Add(_startupItem);
        _menu.Items.Add(new Forms.ToolStripSeparator());
        _menu.Items.Add(exitItem);

        _notifyIcon = new Forms.NotifyIcon
        {
            Icon = _icon,
            Text = "TodoWidget",
            ContextMenuStrip = _menu,
            Visible = true
        };
    }

    private void UpdateOpacityChecks(double currentOpacity)
    {
        var closest = OpacityPresets.MinBy(p => Math.Abs(p - currentOpacity));
        foreach (var (value, item) in _opacityItems)
        {
            item.Checked = Math.Abs(value - closest) < 0.001;
        }
    }

    private static Icon CreateTrayIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            using var fill = new SolidBrush(Color.FromArgb(255, 255, 209, 227)); // Pastel pink
            using var border = new Pen(Color.FromArgb(255, 28, 28, 30), 2.5f);
            using var checkPen = new Pen(Color.FromArgb(255, 28, 28, 30), 3.2f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            };

            var rect = new Rectangle(3, 3, 25, 25);
            g.FillRectangle(fill, rect);
            g.DrawRectangle(border, rect);
            g.DrawLines(checkPen, new[]
            {
                new Point(9, 16),
                new Point(14, 21),
                new Point(23, 11)
            });
        }

        var hIcon = bmp.GetHicon();
        try
        {
            using var temp = Icon.FromHandle(hIcon);
            return (Icon)temp.Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;

        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _menu.Dispose();
        _icon.Dispose();
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);
}
