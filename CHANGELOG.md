# Changelog

## 1.0.0-alpha.2 (V1, in progress)
### Added
- Floating thumbnail after each capture: Copy, Save, Pin, Close, Open folder, drag into other apps, auto-dismiss (pauses on hover), up to 4 stacked per monitor.
- Pin window: always on top, draggable, Esc to close, right-click Copy / Save / Save As.
- Settings for the thumbnail and its duration.
### Changed
- The notification is now only used when the thumbnail is turned off.

## 1.0.0-alpha.1 (V1, in progress)
### Added
- App, window, notification and tray icon built from the PNGs in `assets/icons`.
- Solution scaffold: `SnipShot.Core`, `SnipShot.App` (WPF), xUnit tests, Windows CI workflow.
- Tray icon and menu, single-instance guard, file logging.
- Rebindable global hotkeys with conflict messages.
- Full-screen capture (monitor under cursor or all monitors), clipboard copy (PNG + bitmap), auto-save as PNG/JPEG with a file name template.
- Settings window, run at sign-in.
- M0 spike: per-monitor overlay that reports window placement, DPI and cursor accuracy.
