using SnipShot.Native;
using Drawing = System.Drawing;
using Drawing2D = System.Drawing.Drawing2D;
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
            Icon = CreateIcon(),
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

    /// <summary>Draws a simple "crop marks" icon at runtime so no binary asset is needed yet (real icon arrives in M5).</summary>
    private static Drawing.Icon CreateIcon()
    {
        using var bitmap = new Drawing.Bitmap(32, 32, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (var g = Drawing.Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(Drawing.Color.Transparent);

            using var background = new Drawing.SolidBrush(Drawing.Color.FromArgb(255, 14, 116, 144));
            using var path = RoundedRect(new Drawing.Rectangle(1, 1, 30, 30), 7);
            g.FillPath(background, path);

            using var pen = new Drawing.Pen(Drawing.Color.White, 3f)
            {
                StartCap = Drawing2D.LineCap.Round,
                EndCap = Drawing2D.LineCap.Round,
                LineJoin = Drawing2D.LineJoin.Round,
            };
            g.DrawLines(pen, new[] { new Drawing.Point(9, 15), new Drawing.Point(9, 9), new Drawing.Point(15, 9) });
            g.DrawLines(pen, new[] { new Drawing.Point(17, 9), new Drawing.Point(23, 9), new Drawing.Point(23, 15) });
            g.DrawLines(pen, new[] { new Drawing.Point(23, 17), new Drawing.Point(23, 23), new Drawing.Point(17, 23) });
            g.DrawLines(pen, new[] { new Drawing.Point(15, 23), new Drawing.Point(9, 23), new Drawing.Point(9, 17) });
        }

        IntPtr handle = bitmap.GetHicon();
        try
        {
            using var temporary = Drawing.Icon.FromHandle(handle);
            return (Drawing.Icon)temporary.Clone();   // clone so we can free the native handle
        }
        finally
        {
            NativeMethods.DestroyIcon(handle);
        }
    }

    private static Drawing2D.GraphicsPath RoundedRect(Drawing.Rectangle r, int radius)
    {
        int d = radius * 2;
        var path = new Drawing2D.GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }
}
