# How to test SnipShot changes

There are three layers. Run them in this order for every change.

## 1. Automatic: GitHub Actions (every push)
1. Push to `main` or open a pull request.
2. Open the repository's **Actions** tab and select the latest **CI** run.
3. Green = the solution builds on Windows and the unit tests pass.
4. Download the **SnipShot-win** artifact, unzip it and run `SnipShot.exe` (needs the .NET 10 Desktop Runtime).

Private repositories use your Actions minutes; check your GitHub plan.

## 2. Local build and unit tests
Prerequisite: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Visual Studio or VS Code is optional.

```powershell
dotnet build
dotnet test
dotnet run --project src/SnipShot.App
```
Quit SnipShot (tray → Quit) before rebuilding, or the build fails because the exe is locked.

## 3. Manual smoke test (M0 + M1)
| ID | Steps | Expected |
|---|---|---|
| S-01 | Start the app, then start it a second time | Tray icon and "running" notification; second start says it is already running |
| S-02 | Press `Ctrl+Shift+F`, paste into Paint | Image of the monitor under the cursor, sharp, not transparent |
| S-03 | Move the mouse to another monitor, repeat | That monitor is captured |
| S-04 | Settings → enable auto-save, capture twice quickly | Files in `Pictures\SnipShot`; a same-second duplicate gets ` (2)` |
| S-05 | Settings → JPEG, quality 50, capture | `.jpg` file is created |
| S-06 | Settings → include all monitors, capture | One image spanning all monitors |
| S-07 | Settings → record new hotkeys, including swapping the two | Both work after Save. Hotkeys are intentionally off while Settings is open |
| S-08 | Record `Shift+X`; then try to set both hotkeys the same | Each is rejected with a message |
| S-09 | Record a combination another app already uses globally | "Already in use" message; app keeps running |
| S-10 | Paste a capture into Slack/Teams, Word and a browser | Pastes correctly in all |
| S-11 | Toggle "Start when I sign in", sign out and in | Behaves as set |
| S-12 | Tray → Quit | Process is gone from Task Manager |
| S-13 | Type in Notepad and press the full-screen hotkey | Capture works and Notepad keeps focus |

### M0 DPI spike (most important result to report)
Press `Ctrl+Shift+X`. On **every** monitor check:
1. The red border is visible on all four edges.
2. `Window rect ... => OK` (not `MISMATCH`).
3. Moving the mouse shows `delta` within about ±1.0.
4. The dimmed picture lines up with the real screen (no zoom or shift).
5. `Esc` closes all overlays.

Test with different scaling per monitor (for example 100% and 150%), and with a second monitor placed to the **left of or above** the primary one. With one monitor, try 100%, 125%, 150% and 200%.

## Reporting a problem
Send these:
- the test ID, what you did, what you expected, what happened
- Windows version (`winver`) and each monitor's resolution and scaling
- the log (tray → **Open log folder** → `snipshot.log`)
- for build failures, the full `dotnet build` output
- for overlay problems, a phone photo or screenshot of the info panel
