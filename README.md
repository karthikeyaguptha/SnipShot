# SnipShot

A small, fast screenshot tool for **Windows 11**. Status: **V1 in development** (`1.0.0-alpha.1`).

| Feature | Milestone | Status |
|---|---|---|
| Tray app, rebindable global hotkeys, settings | M1 | Written, needs Windows verification |
| Full-screen capture → clipboard / file | M1 | Written, needs Windows verification |
| Floating thumbnail after capture | M2 | Not started |
| Region selection | M3 | Not started (the region hotkey currently opens a DPI test overlay) |
| Annotation tools and export | M4 | Not started |
| Installer and hardening | M5 | Not started |

## Quick start
Requires Windows 11 and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
git clone https://github.com/karthikeyaguptha/SnipShot.git
cd SnipShot
dotnet test
dotnet run --project src/SnipShot.App
```

SnipShot has no main window: look for its icon in the system tray (it may be under the `^` arrow).

| Default hotkey | Action |
|---|---|
| `Ctrl+Shift+F` | Capture full screen |
| `Ctrl+Shift+X` | Capture region (currently the M0 test overlay) |

## Layout
- `src/SnipShot.Core` – platform-neutral logic (settings, hotkey parsing, file names, geometry, pixels)
- `src/SnipShot.App` – WPF app (tray, hotkeys, capture, clipboard, settings, overlay)
- `tests/SnipShot.Core.Tests` – xUnit tests
- `docs/PLAN.md` – project plan and handover file. **Read this first.**
- `docs/TESTING.md` – how to test changes

Files: settings in `%APPDATA%\SnipShot\settings.json`, logs in `%LOCALAPPDATA%\SnipShot\logs`.
