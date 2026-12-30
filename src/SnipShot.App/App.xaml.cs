using System.Diagnostics;
using System.Windows;
using SnipShot.Core;
using SnipShot.Core.Hotkeys;
using SnipShot.Core.Settings;
using SnipShot.Services;
using SnipShot.Shell;
using SnipShot.UI;

namespace SnipShot;

public partial class App : Application
{
    private Mutex? _singleInstance;
    private SettingsStore _store = new(SettingsStore.DefaultFilePath());
    private AppSettings _settings = new();
    private TrayIconController? _tray;
    private HotkeyService? _hotkeys;
    private CaptureCoordinator? _coordinator;
    private ThumbnailManager? _thumbnails;
    private SettingsWindow? _settingsWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstance = new Mutex(initiallyOwned: true, @"Local\SnipShot.SingleInstance", out bool createdNew);
        if (!createdNew)
        {
            MessageBox.Show($"{AppInfo.Name} is already running — look for its icon in the system tray (^ near the clock).",
                AppInfo.Name, MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        DispatcherUnhandledException += (_, args) =>
        {
            Logger.Error("Unhandled UI exception", args.Exception);
            _tray?.ShowBalloon(AppInfo.Name, "Unexpected error: " + args.Exception.Message);
            args.Handled = true;   // keep the tray app alive
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) => Logger.Error("Unhandled exception", args.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, args) => { Logger.Error("Unobserved task exception", args.Exception); args.SetObserved(); };

        string version = typeof(App).Assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
            .OfType<System.Reflection.AssemblyInformationalVersionAttribute>().FirstOrDefault()?.InformationalVersion ?? "dev";
        int plus = version.IndexOf('+');
        if (plus > 0) version = version.Substring(0, plus);

        Logger.Info($"==== {AppInfo.Name} {version} starting | {Environment.OSVersion} | .NET {Environment.Version} ====");
        foreach (var m in MonitorService.GetMonitors())
            Logger.Info($"Monitor {m.DeviceName}: {m.Bounds.Width}x{m.Bounds.Height} at ({m.Bounds.X},{m.Bounds.Y}), scale {m.DpiScale:0.00}{(m.IsPrimary ? ", primary" : "")}");

        _store = new SettingsStore(SettingsStore.DefaultFilePath());
        _settings = _store.Load(out string? settingsWarning);
        if (settingsWarning is not null) Logger.Warn(settingsWarning);

        _tray = new TrayIconController($"{AppInfo.Name} {version}");
        DragExport.Cleanup();
        _thumbnails = new ThumbnailManager(message => _tray?.ShowBalloon(AppInfo.Name, message));
        _coordinator = new CaptureCoordinator(() => _settings, _tray, _thumbnails);
        _hotkeys = new HotkeyService();

        _hotkeys.HotkeyPressed += OnHotkey;
        _tray.CaptureRegionRequested += () => _coordinator.CaptureRegion();
        _tray.CaptureFullRequested += () => _coordinator.CaptureFull();
        _tray.SettingsRequested += ShowSettings;
        _tray.OpenLogsRequested += OpenLogFolder;
        _tray.QuitRequested += () => Shutdown();

        try { StartupRegistration.Apply(_settings.RunAtStartup); }
        catch (Exception ex) { Logger.Warn("Could not update run-at-startup: " + ex.Message); }

        var problems = RegisterHotkeys();
        if (settingsWarning is not null) problems = problems.Append(settingsWarning).ToList();

        if (problems.Count > 0)
        {
            _tray.ShowBalloon($"{AppInfo.Name} needs attention", string.Join(Environment.NewLine, problems));
            ShowSettings();
        }
        else
        {
            _tray.ShowBalloon($"{AppInfo.Name} is running",
                $"Region: {_settings.RegionHotkey}   ·   Full screen: {_settings.FullHotkey}");
        }
    }

    private void OnHotkey(HotkeyAction action)
    {
        Logger.Info("Hotkey pressed: " + action);
        if (action == HotkeyAction.CaptureRegion) _coordinator?.CaptureRegion();
        else if (action == HotkeyAction.CaptureFull) _coordinator?.CaptureFull();
    }

    private List<string> RegisterHotkeys()
    {
        var problems = new List<string>();
        _hotkeys!.UnregisterAll();   // release both first so the two combinations can be swapped
        TryRegister(HotkeyAction.CaptureRegion, _settings.RegionHotkey, "Region hotkey", problems);
        TryRegister(HotkeyAction.CaptureFull, _settings.FullHotkey, "Full-screen hotkey", problems);
        _tray?.SetHotkeyLabels(_settings.RegionHotkey, _settings.FullHotkey);
        return problems;
    }

    private void TryRegister(HotkeyAction action, string text, string label, List<string> problems)
    {
        if (!HotkeyGesture.TryParse(text, out var gesture))
        {
            problems.Add($"{label} '{text}' is not valid.");
            return;
        }

        if (_hotkeys!.TryRegister(action, gesture, out string? error))
        {
            Logger.Info($"{label} registered: {gesture}");
        }
        else
        {
            Logger.Warn($"{label} {gesture} failed: {error}");
            problems.Add($"{label} {gesture} {error}");
        }
    }

    /// <summary>Called by the settings window: persists, applies startup + hotkeys, returns any problems to show the user.</summary>
    private IReadOnlyList<string> ApplySettings(AppSettings updated)
    {
        updated.Normalize();
        _settings = updated;

        try { _store.Save(_settings); }
        catch (Exception ex)
        {
            Logger.Error("Saving settings failed", ex);
            return new[] { "Settings could not be saved: " + ex.Message };
        }

        try { StartupRegistration.Apply(_settings.RunAtStartup); }
        catch (Exception ex) { Logger.Warn("Could not update run-at-startup: " + ex.Message); }

        var problems = RegisterHotkeys();
        if (problems.Count > 0) _hotkeys!.UnregisterAll();   // window stays open: keep hotkeys suspended
        return problems;
    }

    private void ShowSettings()
    {
        if (_settingsWindow is not null)
        {
            _settingsWindow.Activate();
            return;
        }

        // Suspend global hotkeys while Settings is open, otherwise Windows swallows the current
        // combinations and the recorder boxes never see them.
        _hotkeys?.UnregisterAll();

        _settingsWindow = new SettingsWindow(_settings.Clone(), ApplySettings);
        _settingsWindow.Closed += (_, _) =>
        {
            _settingsWindow = null;
            foreach (var problem in RegisterHotkeys()) Logger.Warn(problem);
        };
        _settingsWindow.Show();
        _settingsWindow.Activate();
    }

    private static void OpenLogFolder()
    {
        try
        {
            System.IO.Directory.CreateDirectory(Logger.LogDirectory);
            Process.Start(new ProcessStartInfo { FileName = Logger.LogDirectory, UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Logger.Warn("Could not open log folder: " + ex.Message);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Logger.Info("Exiting");
        try { _thumbnails?.CloseAll(); } catch { /* ignore */ }
        if (_thumbnails is not null) DragExport.Cleanup();   // not for a second instance that exits immediately
        try { _hotkeys?.Dispose(); } catch { /* ignore */ }
        try { _tray?.Dispose(); } catch { /* ignore */ }
        try { _singleInstance?.ReleaseMutex(); } catch { /* not owned (second instance) */ }
        _singleInstance?.Dispose();
        base.OnExit(e);
    }
}
