using Drawing = System.Drawing;
using WinForms = System.Windows.Forms;

namespace SnipShot.Shell;

/// <summary>System-tray icon + context menu + balloon (Windows 11 shows these as toast notifications).</summary>
internal sealed class TrayIconController : IDisposable
{
    private readonly WinForms.NotifyIcon _icon;
    private readonly WinForms.ToolStripMenuItem _regionItem;
    private readonly WinForms.ToolStripMenuItem _fullItem;

    public event Action? CaptureRegionRequested;
    public event Action? CaptureFullRequested;
    public event Action? SettingsRequested;
    public event Action? OpenLogsRequested;
    public event Action? QuitRequested;

    public TrayIconController(string tooltip)
    {
        _regionItem = new WinForms.ToolStripMenuItem("Capture region", null, (_, _) => CaptureRegionRequested?.Invoke());
        _fullItem = new WinForms.ToolStripMenuItem("Capture full screen", null, (_, _) => CaptureFullRequested?.Invoke());

        var menu = new WinForms.ContextMenuStrip();
        menu.Items.Add(_regionItem);
        menu.Items.Add(_fullItem);
        menu.Items.Add(new WinForms.ToolStripSeparator());
        menu.Items.Add(new WinForms.ToolStripMenuItem("Settings…", null, (_, _) => SettingsRequested?.Invoke()));
        menu.Items.Add(new WinForms.ToolStripMenuItem("Open log folder", null, (_, _) => OpenLogsRequested?.Invoke()));
        menu.Items.Add(new WinForms.ToolStripSeparator());
        menu.Items.Add(new WinForms.ToolStripMenuItem("Quit", null, (_, _) => QuitRequested?.Invoke()));

        _icon = new WinForms.NotifyIcon
        {
            Icon = LoadIcon(),
            Text = tooltip.Length > 63 ? tooltip.Substring(0, 63) : tooltip,   // NotifyIcon limit
            Visible = true,
            ContextMenuStrip = menu,
        };
        _icon.DoubleClick += (_, _) => CaptureRegionRequested?.Invoke();
    }

    public void SetHotkeyLabels(string region, string full)
    {
        _regionItem.ShortcutKeyDisplayString = region;
        _fullItem.ShortcutKeyDisplayString = full;
    }

    public void ShowBalloon(string title, string text)
    {
        _icon.BalloonTipTitle = title;
        _icon.BalloonTipText = text;
        _icon.BalloonTipIcon = WinForms.ToolTipIcon.None;
        _icon.ShowBalloonTip(4000);
    }

    /// <summary>Loads the icon generated at build time from assets/icons, at the size the tray needs for this DPI.</summary>
    private static Drawing.Icon LoadIcon()
    {
        using var stream = typeof(TrayIconController).Assembly.GetManifestResourceStream("SnipShot.app.ico");
        return stream is null
            ? (Drawing.Icon)Drawing.SystemIcons.Application.Clone()
            : new Drawing.Icon(stream, WinForms.SystemInformation.SmallIconSize);
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }
}
