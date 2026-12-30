# SnipShot — Handover

**Written and reviewed:** 2026-12-30 · **Release:** V1 (`1.0.0`) · **Latest build written:** `1.0.0-alpha.2`
**Repo:** https://github.com/karthikeyaguptha/SnipShot.git (not public) · **Owner:** Karthik

Read this file first, then `docs/PLAN.md` (full spec with requirement IDs) and `docs/TESTING.md` (test cases).
This file says **where things stand**. The plan says **what to build**. If they disagree about current state, check the repo.

---

## How to hand over (owner, on the Mac)

1. Copy this file to `docs/HANDOVER.md` in the repo, commit and push.
2. Package the committed code: `git archive --format=zip -o ~/Desktop/SnipShot-source.zip HEAD`
3. Attach that zip to the new chat and paste the prompt below. A model that can open the repo folder directly does not need the zip.

`git archive` includes **committed** files only, so commit the pending updates first (section 2).

## 0. Kickoff prompt (paste into the new chat, with the repo zip attached)

> You are taking over SnipShot, a Windows 11 screenshot tool in C#/WPF. Read `docs/HANDOVER.md`, then `docs/PLAN.md` and `docs/TESTING.md`. Before writing any code, tell me the current state as you understand it, what you need from me, and your next step. Do not claim something works unless it has been built or tested.

---

## 1. The product (owner requirements — do not change without asking)

A deliberately simple screenshot tool, inspired by macshot (macOS), written from scratch.

1. Global hotkeys
2. Full-screen screenshot
3. Partial (region) screenshot
4. Annotation tools on partial screenshots
5. Saving (clipboard and file)
6. A floating window after every capture; if unavailable, clipboard and/or notification
7. **Windows 11 and later only**

The app icon must change by **replacing image files only**. The owner may redesign it later.

**Owner's icon files:** the owner has their own set of 11 PNGs, named `SnipShot-NxN.png` for N = 16, 24, 32, 48, 64, 96, 128, 192, 256, 512, 1024. They go in `assets/icons/`, replacing the defaults (same names). Not yet confirmed as copied. Only a file listing has been seen, so their content and transparency are unchecked. The `.ico` holds 16, 20, 24, 32, 40, 48, 64, 96, 128 and 256 px; 20 and 40 are shrunk from the next larger file, and 192, 512 and 1024 end up unused.

Out of scope for V1: window snapping, scroll capture, recording, OCR, redaction of PII, beautify, history, cloud upload, video editor, auto-update, selections spanning monitors.

---

## 2. Current state

| Milestone | Code | Built by CI | Tested by hand on Windows 11 |
|---|---|---|---|
| M0 spikes (hotkey, capture, DPI overlay) | Written | Yes (alpha.1) | **No results reported** |
| M1 tray, hotkeys, settings, full capture | Written | Yes (alpha.1) | **No results reported** |
| Icon from `assets/icons` | Written | **Unknown** | No |
| M2 floating thumbnail, pin, drag-out | Written | **Unknown — never compiled** | No |
| M3 region selection | Not started (hotkey opens a DPI test overlay) | — | — |
| M4 annotation and export | Not started | — | — |
| M5 installer and hardening | Not started | — | — |

**Confirmed facts**
- `1.0.0-alpha.1` was pushed to `main` (commit `6e7706a`). CI run #1 passed, including its unit test step (the suite had 63 tests then).

**Delivered as zips, apply status unknown** (apply in this order)
1. `SnipShot-icon-update.zip`
2. `SnipShot-1.0.0-alpha.2-update.zip` (depends on the icon update)
3. Then the owner's icons, then this file (unzipping step 1 again would overwrite the owner's icons)

Check before doing anything else:
```bash
git log --oneline
ls assets/icons src/SnipShot.App/UI/ThumbnailWindow.xaml
```
and look at the Actions tab.

**Checks done on alpha.2 (in a Linux sandbox)**
- 79 Core tests passed through a stand-in xUnit runner (the 16 new ones have not run under real xUnit).
- Win32 interop and capture files compiled. WPF files only passed a syntax parse, XAML well-formedness and a handler-name cross-check.
- The icon build step was tested with a small console app, not with SnipShot on Windows.

---

**A source zip made by Claude** (`SnipShot-source-1.0.0-alpha.2.zip`) already includes both updates. It may differ from the repo: default icons instead of the owner's, no `LICENSE` file, no git history, and none of the owner's own edits. Compare with the repo before delivering changes.

---

## 3. Code map

```
SnipShot.sln
Directory.Build.props          version, shared settings
.github/workflows/ci.yml       Windows: restore, build, test, publish, upload "SnipShot-win"
assets/icons/*.png             app icon sources (owner may overwrite with own files)
build/Icon.targets             generates obj/app.ico before each build
build/PngToIco.cs              inline MSBuild task (C# 7.3 / netstandard2.0, no packages)
src/SnipShot.Core/             net10.0, no UI or Windows dependencies
  Geometry/  PixelRect, MonitorInfo, ScreenLayout
  Imaging/   PixelBuffer (BGRA, Crop, ForceOpaque)
  Hotkeys/   HotkeyGesture (parse, validate, format)
  Output/    FilenameFormatter, ImageFileFormat
  Settings/  AppSettings, SettingsStore (JSON)
  Thumbnails/ ThumbnailLayout, DismissCountdown
src/SnipShot.App/              net10.0-windows10.0.22621.0, minimum OS 10.0.22000, WPF
  App.xaml(.cs)                startup, single instance, hotkey registration, settings
  Native/    NativeMethods, WindowEffects
  Services/  Capture, Monitor, Clipboard, Save, DragExport, Hotkey, ImageEncoding, Logger, Startup
  Shell/     TrayIconController, CaptureCoordinator
  UI/        SettingsWindow, HotkeyRecorderBox, RegionOverlayWindow (spike),
             ThumbnailWindow, ThumbnailManager, PinWindow
tests/SnipShot.Core.Tests/     xUnit
docs/                          PLAN.md, TESTING.md, HANDOVER.md
```

Settings: `%APPDATA%\SnipShot\settings.json` · Logs: `%LOCALAPPDATA%\SnipShot\logs\snipshot.log`

---

## 4. Decisions and rules that are easy to break

- **All geometry is in physical pixels.** PerMonitorV2 is declared in `app.manifest`. Place windows with `SetWindowPos`; convert to WPF units only at the UI edge.
- **Capture before showing any UI.** Capture uses GDI `BitBlt`; alpha is forced opaque afterwards.
- The WPF SDK does **not** add `System.IO` or `System.Net.Http` to implicit usings. Add them explicitly.
- WinForms is enabled only for the tray `NotifyIcon`; its global usings are removed to avoid type clashes.
- Hotkeys are unregistered while Settings is open (so the recorder can see the keys), and both are released before re-registering (so they can be swapped).
- With the thumbnail on, no success notification is shown (it would cover the thumbnail).
- The thumbnail is excluded from screen capture on purpose. Pin windows are not.
- Thumbnails hide while the region overlay is open.
- File name template: date formats go in braces, `Screenshot {yyyy-MM-dd HH.mm.ss}`.
- Icons: one PNG per pixel size; names are ignored; at least one of 256 px or more; duplicates fail the build.
- No NuGet packages in the app project. Test project only uses xUnit packages.
- macshot is GPLv3. No macshot code has been copied; keep it that way unless the owner chooses GPLv3.

**Defaults implemented but not confirmed by the owner:** `Ctrl+Shift+X` region, `Ctrl+Shift+F` full, save to `Pictures\SnipShot`, full capture = monitor under the mouse, auto-copy on, auto-save off, thumbnail 6 s, maximum 4 stacked.

---

## 5. Building and testing

- **Owner's setup:** uses git on a **Mac** (`~/IdeaProjects/SnipShot`), tests on a **Windows 11** PC or VM. The app cannot run on macOS.
- Whether the Windows machine is a PC or a VM is not recorded. A VM on an Apple Silicon Mac still needs the **x64** runtime for this build.
- Pushing changes under `.github/workflows` with a classic personal access token needs the `workflow` scope. Never ask the owner to paste a token into chat.
- `.idea/` is ignored by git and should stay out of the repo.
- Bump `<Version>` in `Directory.Build.props` for each delivered build.
- **CI is the only automatic compile of the WPF app** unless the new model has a Windows machine.
- Windows, local: `dotnet test`, then `dotnet run --project src/SnipShot.App` (needs .NET 10 SDK).
- CI artifact: needs the x64 .NET 10 Desktop Runtime. The app is unsigned, so SmartScreen may warn.
- **Linux sandbox:** .NET 10 SDK installs from the Ubuntu archive (`apt-get install dotnet-sdk-10.0`). NuGet was unreachable, so Core tests ran through a small hand-written `Xunit` shim (not in the repo). WPF does not compile there.

---

## 6. What to do next

1. **Confirm repo state** and get the zips applied. Fix any CI errors first.
2. **Collect test results** from the owner. Start with startup, full capture (S-02) and the DPI spike; then the rest of S-01…S-14 and T2-01…T2-12. For the DPI spike ask for a screenshot of the info panel, monitor resolutions and scaling.
3. **Fix failures** before adding features.
4. **M3 region selection** (needs a passing DPI spike):
   - Replace `RegionOverlayWindow`; keep its physical-pixel placement code if it proved correct.
   - Freeze, dim, drag, 8 resize handles, size label; selection stays on the monitor where the drag started.
   - Put selection and handle maths in Core with tests.
   - Crop with `PixelBuffer.Crop` and send the result through `CaptureCoordinator.Deliver`, which already handles clipboard, auto-save and thumbnail.
   - Enter / `Ctrl+C` copy, `Ctrl+S` save, `Ctrl+Shift+S` Save As, `Esc` cancel.
5. **M4 annotation** (plan section 5.4, AN-1…AN-5): arrow, rectangle, pencil, text, blur/pixelate, select/move/delete, undo/redo first.
6. **M5:** installer, signing decision, full test matrix.

Estimate from planning (not re-measured): about 35–51 working days for the whole of V1 by one experienced developer.

---

## 7. Unverified risks and things to review

- Whether `WDA_EXCLUDEFROMCAPTURE` keeps the thumbnail out of `BitBlt` captures (test T2-05).
- Overlay and thumbnail placement on mixed-DPI and negative-coordinate monitors.
- Memory: each thumbnail or pin holds the full image (a 4K frame is about 33 MB). The plan's 80 MB idle target has not been measured.
- Speed: capture, clipboard PNG encoding and saving all run on the UI thread. The 300 ms target has not been measured.
- Thumbnail has rounded corners and a border, but no custom shadow (plan FT-10).
- Closing one spike overlay with `Alt+F4` leaves the others open.
- Monitor changes while thumbnails are open are not handled.
- Drag-out starts from a window that never takes focus; untested (T2-07).
- With auto-copy and auto-save both off, a capture is lost once its thumbnail closes. This follows the settings, but confirm the owner expects it.
- Dragging writes temporary image files to `%TEMP%\SnipShot\drag`; they are deleted at app start and exit.
- "Save As" exists only on the pin window (right-click), not on the thumbnail.
- Known Windows limits: exclusive-fullscreen games and DRM video capture as black; dragging into an elevated app does not work.

---

## 7a. Where the other docs are out of date

- `PLAN.md` 4.2 recommends CsWin32, H.NotifyIcon and a toast package. **Section 4.3 replaces them:** hand-written P/Invoke and WinForms `NotifyIcon` balloons.
- `PLAN.md` OUT-3 shows the file name template without braces; the braces form in section 4 above is what the code does.
- `PLAN.md` M5 lists "icon"; icon generation is already done. The installer is not.
- `PLAN.md` HK-5: the tray menu also has "Open log folder".
- Three sets of test IDs exist: `TESTING.md` **S-xx** (smoke) and **T2-xx** (thumbnail) are for the current build; `PLAN.md` 11.2 **T-xx** is the V1 acceptance list.
- `CHANGELOG.md` lists the icon under alpha.1, but it was added after the alpha.1 build.

Fix these in the next update that touches the docs.

## 8. Open questions for the owner

1. Licence: the repo already has a `LICENSE` file. Which licence is it, and is that the intent?
2. Are the defaults in section 4 right?
3. Personal use or public distribution (decides code signing)?

---

## 9. Working with the owner

- Works in QA, so give test cases with IDs, steps and expected results.
- Give terminal commands for **macOS**, short enough to run one at a time.
- Deliver updates as zips that keep repo paths, containing **changed files only**. Do not overwrite `assets/icons` unless asked.
- Screenshots are a normal way for the owner to report status.
- State plainly what was and was not compiled or tested.

---

## 10. Session log (append below, and in `docs/PLAN.md` section 15)

| Date | Who | Done | Next |
|---|---|---|---|
| 2026-12-30 | Claude | Analysis, plan, M0–M2 code, configurable icon, this handover | Section 6, step 1 |
| 2026-12-30 | Claude | Reviewed handover against code and docs: added hand-over steps, owner's icon set, extra risks, stale-doc list | Unchanged |
