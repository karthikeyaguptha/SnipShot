# SnipShot — V1 Project Plan & Handover

> **Purpose of this file:** single source of truth for any Claude model (or human) picking up this project. Read it fully before doing anything. Update the **Status Board** and **Session Log** at the end of every work session.

- **Owner:** Karthik
- **Plan version:** 1.1 — 2026-12-28
- **Release:** V1 (`1.0.0`); current development build `1.0.0-alpha.2`
- **Repository:** https://github.com/karthikeyaguptha/SnipShot.git
- **Product name:** `SnipShot` (owner-chosen, LOCKED)
- **Origin:** simplified Windows 11 take on [macshot](https://github.com/sw33tLie/macshot) (macOS, Swift/AppKit, GPLv3). Not a port: a rewrite of a small subset.

---

## 1. How to use this file (rules for any model)

1. Read sections 1–9 before writing code. Sections 10–13 are reference.
2. Work **one milestone at a time** (section 8), in order. Do not start a later milestone while an earlier one has failing acceptance criteria.
3. Items marked **LOCKED** were stated by the owner. Do not change them without asking.
4. Items marked **RECOMMENDED** are proposals from the analysis phase, not confirmed by the owner. Follow them unless the owner objects; if you deviate, record why in the Session Log.
5. Never silently expand scope. Anything in section 3 "Out of scope" needs explicit owner approval.
6. When finishing a session: tick checkboxes, update the Status Board, append to the Session Log, list open questions.
7. Do not copy macshot source code unless the licensing decision (section 9) says the project is GPLv3. Reading it for *behaviour* is always fine.
8. State uncertainty. If a Windows API behaviour is not verified on a real Windows 11 machine, say so in the log rather than assuming.

---

## 2. Requirements (owner-stated) — LOCKED

The owner wants to keep this very simple. Essential features only:

| # | Requirement |
|---|---|
| R1 | **Global hotkeys** for quick access (at least: partial capture, full capture) |
| R2 | **Full-screen screenshot** |
| R3 | **Partial (region) screenshot** |
| R4 | **Annotation tools** available on partial screenshots |
| R5 | **Saving mechanisms** for partial screenshots (clipboard + file) |
| R6 | After **every** capture (full or partial), show a **floating window**. Feasibility confirmed (see 6.4). If the floating window is disabled/unavailable, fall back to **clipboard copy and/or a notification** |
| R7 | **Target OS: Windows 11 and later versions only.** No Windows 10 support |

---

## 3. Scope

### In scope (v1)
- System tray app, global hotkeys (rebindable), settings window
- Full-screen capture (monitor under cursor by default; all-monitors option)
- Region capture: freeze screen → dim → drag selection → resize handles → size label
- Annotation tools (section 5.4) with undo/redo, colour, stroke width, select/move/delete
- Output: auto-copy to clipboard, quick save, Save As, PNG/JPEG, filename template
- Floating thumbnail window after every capture (Copy / Save / Pin / Close, drag-out, auto-dismiss)
- Optional toast notification
- Run at startup, installer

### Out of scope (v1) — needs owner approval to add
Window snapping, scroll capture, screen/GIF recording, OCR/translate, background removal, face/PII auto-redact, beautify/gradients, history panel, cloud uploads (Drive/imgbb/S3), video editor ("Studio"), auto-update, localisation beyond English, selections spanning multiple monitors (see risk R-3).

### Stretch (only after v1 is done and accepted)
- Thumbnail "Annotate" button that reopens a full-screen capture in the annotation canvas
- Cross-monitor spanning selection
- Window snapping

---

## 4. Decisions

### 4.1 Locked
- Windows 11+ only (baseline suggestion: Windows 11 24H2, build 26100, plus latest release; confirm current Microsoft servicing dates before finalising)
- Scope per section 2

### 4.2 Recommended (awaiting owner confirmation)

| Topic | Recommendation | Why |
|---|---|---|
| Language/runtime | **C# on .NET 10 (LTS)** — confirm it is still the current LTS | Best Win32/WinRT interop, one toolchain |
| UI framework | **WPF** | Mature for borderless topmost overlays; WinUI 3 is more awkward for full-screen transparent overlays |
| Drawing | Plain WPF (`DrawingVisual`/`Canvas`/`RenderTargetBitmap`). **No SkiaSharp** for v1 | Scope is small; fewer dependencies |
| P/Invoke | `Microsoft.Windows.CsWin32` source generator | Fewer hand-written signatures |
| Tray icon | `H.NotifyIcon.Wpf` (or WinForms `NotifyIcon`) | Simple |
| Toasts | Windows App SDK `AppNotificationManager`, or the Community Toolkit notifications package (verify current package name) | Works for unpackaged apps |
| Capture backend | **Decide in Milestone 0 spike**: GDI `BitBlt` (simplest) vs Windows.Graphics.Capture single frame (more robust, needs D3D11 interop). Pick BitBlt if it passes the test matrix | Avoid unneeded complexity |
| Settings storage | JSON in `%APPDATA%\<AppName>\settings.json` | Simple, inspectable |
| Tests | xUnit for core logic; manual checklist for UI (section 11) | |
| Installer | MSIX or Velopack (decide in M5) + winget manifest later | |

### 4.3 Implementation decisions taken in 1.0.0-alpha.1
| Topic | What the code does |
|---|---|
| Capture | GDI `BitBlt` (still subject to the M0 test results) |
| Tray and notifications | WinForms `NotifyIcon`; its balloon appears as a Windows 11 notification (no extra package) |
| P/Invoke | Small hand-written `NativeMethods.cs` instead of CsWin32 |
| Target framework | Core: `net10.0`; App: `net10.0-windows10.0.22621.0`, minimum OS 10.0.22000 |
| File name template | Date formats go in braces: `Screenshot {yyyy-MM-dd HH.mm.ss}` |
| Hotkeys | Suspended while the Settings window is open |
| Q3–Q6 | Suggested defaults implemented; owner has not confirmed them |

### 4.4 Open questions for the owner

| # | Question | Suggested default |
|---|---|---|
| Q1 | Product name | **Answered: SnipShot** |
| Q2 | Licence: GPLv3 (can reuse macshot logic) or own licence (clean-room, no copying) | Own licence, clean-room, unless owner wants to reuse code |
| Q3 | Default hotkeys | Region `Ctrl+Shift+X`, Full `Ctrl+Shift+F` (mirrors macshot). Avoid PrintScreen / Win+Shift+S, owned by Snipping Tool by default on Windows 11 |
| Q4 | Default save folder | `%USERPROFILE%\Pictures\<AppName>` |
| Q5 | Full capture: current monitor or all monitors by default? | Monitor under cursor, with a setting |
| Q6 | Auto-save every capture, or only on Save? | Off (clipboard only) by default |
| Q7 | Will this be distributed publicly (needs code signing) or personal use? | Unknown |

---

## 5. Functional specification

### 5.1 Hotkeys & tray
- **HK-1** Region hotkey starts region capture. **HK-2** Full hotkey starts full capture.
- **HK-3** Hotkeys are rebindable in Settings (key-recorder control).
- **HK-4** If registration fails (already in use), show a clear message naming the conflicting combo; the app keeps running.
- **HK-5** Tray icon menu: Capture Region, Capture Full, Settings, Quit. Double-click = region capture.
- Implementation: `RegisterHotKey` on a hidden message window (HWND). `Win`-key combos are unreliable; do not default to them.

### 5.2 Full-screen capture
- **FS-1** Captures the monitor under the cursor (default) or the whole virtual screen (setting).
- **FS-2** Output is at native physical pixel resolution. No overlay is shown.
- **FS-3** The app's own windows (thumbnail, overlay) never appear in the capture (hide them before capture and/or `SetWindowDisplayAffinity(WDA_EXCLUDEFROMCAPTURE)`).
- **FS-4** After capture: auto-copy (if enabled) → floating thumbnail (if enabled) → toast (if enabled).

### 5.3 Region capture
- **RS-1** On hotkey: capture every monitor, show one borderless topmost overlay window per monitor displaying the frozen image, dimmed.
- **RS-2** Drag to select. Selection shows pixel dimensions. Esc cancels everywhere.
- **RS-3** Selection can be moved and resized via 8 handles before confirming; selection brighter than the dimmed area.
- **RS-4** v1: selection is limited to the monitor where the drag started (spanning = stretch goal).
- **RS-5** Annotation toolbar appears next to the selection (stays on-screen near edges).
- **RS-6** Enter or Ctrl+C = confirm and copy; Ctrl+S = quick save; Ctrl+Shift+S = Save As; Esc = cancel.
- **RS-7** Correct on 100/125/150/200% scaling and mixed-DPI monitors; coordinates are physical pixels internally.

### 5.4 Annotation tools
Tool shortcuts mirror macshot (active after a region is selected): **A** arrow, **L** line, **P** pencil, **M** marker/highlighter, **R** rectangle, **E**/**O** ellipse (choose, document), **T** text, **N** numbered marker, **B** blur, **X** pixelate, **S** select/edit. `Shift` while drawing constrains to straight lines / perfect shapes. `Delete` removes the selected annotation. `Ctrl+Z` / `Ctrl+Shift+Z` undo/redo.

| Priority | Tools |
|---|---|
| **P0 (must)** | Arrow, Rectangle, Pencil, Text, Blur/Pixelate, Select/Move/Delete, Undo/Redo, Colour, Stroke width |
| **P1 (in v1 if time)** | Ellipse, Line, Numbered markers, Marker/highlighter |
| Later | Rotation handles, stamps/emoji, measure, loupe, colour sampler |

- **AN-1** Annotations are vector objects until export; selectable, movable, resizable, deletable.
- **AN-2** Blur/pixelate must operate on the **original source pixels** and be irreversible in the exported image.
- **AN-3** Undo/redo uses a command stack covering create, move, resize, style change, delete.
- **AN-4** Text: in-place editing, font size, colour, multi-line, click to re-edit.
- **AN-5** Export flattens annotations at native resolution (no DPI scaling blur).

### 5.5 Output & saving
- **OUT-1** Clipboard: write **both** PNG and DIB/bitmap formats so Slack, Office, browsers and Paint all paste correctly. Retry on `CLIPBRD_E_CANT_OPEN`. Use persistent clipboard so it survives app exit.
- **OUT-2** File formats PNG (default) and JPEG (quality slider).
- **OUT-3** Filename template default `Screenshot yyyy-MM-dd HH.mm.ss`; sanitise illegal characters; avoid overwrite (append counter).
- **OUT-4** Quick save writes to the default folder silently; Save As opens a file dialog.
- **OUT-5** Auto-copy to clipboard and auto-save are independent settings.

### 5.6 Floating thumbnail (R6)
- **FT-1** Shown after every full and region capture (if enabled in settings).
- **FT-2** Borderless, topmost, bottom-right of the work area of the monitor containing the cursor, above the taskbar. Styles `WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW` so it never steals focus or appears in Alt-Tab.
- **FT-3** Hover shows buttons: **Copy, Save, Pin, Close** (+ Open folder if saved).
- **FT-4** Auto-dismiss after N seconds (default 6, configurable); timer pauses while hovered.
- **FT-5** Up to 3–5 thumbnails stack; newest on top; oldest dismissed first.
- **FT-6** Drag the thumbnail into other apps (Explorer, Slack, Teams): provide a file-drop (temp PNG) plus bitmap data.
- **FT-7** Pin = persistent always-on-top window; draggable; Esc/close button dismisses.
- **FT-8** Excluded from screen capture (`WDA_EXCLUDEFROMCAPTURE`).
- **FT-9** Fallback chain: if thumbnail disabled → clipboard (if enabled) + optional toast. Toasts can be suppressed by Focus Assist/Do Not Disturb, which is why the thumbnail is the primary feedback.
- **FT-10** Windows 11 look: DWM rounded corners and shadow.
- Known limit: will not appear over exclusive-fullscreen games (borderless-fullscreen is fine).

### 5.7 Settings
Hotkeys · save folder · format + JPEG quality · filename template · auto-copy · auto-save · thumbnail on/off + duration · toast on/off · all-monitors vs current monitor for full capture · run at startup (HKCU `Run` key) · tray icon behaviour.

### 5.8 Proposed non-functional targets (not yet validated)
- Capture-to-thumbnail latency < 300 ms on a single 1440p display.
- Idle memory under ~80 MB.
- No crashes or leaks after 200 consecutive captures (QA soak test).

---

## 6. Architecture

### 6.1 Solution layout (actual)
```
SnipShot.sln
src/SnipShot.Core/     Geometry, Imaging, Hotkeys, Output, Settings (no UI or Windows dependencies)
src/SnipShot.App/      WPF: App, Native, Services, Shell (tray, coordinator), UI (settings, overlay)
tests/SnipShot.Core.Tests/
docs/PLAN.md, docs/TESTING.md
.github/workflows/ci.yml
```

### 6.2 Core flow
```
Hotkey ─┬─ Full:   capture monitor(s) ─────────────────────────┐
        └─ Region: capture all monitors → overlays → select    │
                   → annotate → confirm ───────────────────────┤
                                                               ▼
                                         ExportPipeline (flatten → bitmap)
                                           ├─ auto-copy → Clipboard (PNG + DIB)
                                           ├─ auto-save → file
                                           ├─ FloatingThumbnail (if enabled)
                                           └─ Toast (if enabled / as fallback)
```

### 6.3 Key technical rules
1. **Process DPI awareness:** PerMonitorV2 via app manifest from day one.
2. **All internal geometry is in physical pixels.** Convert to WPF device-independent units only at the UI edge (use per-window DPI from `VisualTreeHelper.GetDpi`). Position overlay windows with `SetWindowPos` in physical pixels.
3. **Freeze first, then show UI.** Capture before any overlay is visible so the app never captures itself.
4. **Monitors with negative coordinates** (left of / above primary) must work.
5. **Blur/pixelate read from the original bitmap**, never from rendered, already-annotated output.
6. **Flatten with `RenderTargetBitmap`** at 96 dpi × scale = native pixel size, to avoid resampling blur.
7. Keep the Core project free of UI types so annotation/export logic is unit-testable.

### 6.4 Feasibility summary (verified by analysis; confirm in spikes)
Hotkeys ✅ · Full capture ✅ · Region capture ✅ · Annotations ✅ · Clipboard/save ✅ · **Floating window ✅** (topmost no-activate window) · Toast fallback ✅.

---

## 7. Effort estimate (Windows 11 only)

Working days, **one experienced C#/WPF developer**. Error margin ±30% or more.

| Phase | Days |
|---|---|
| Setup and technical spikes | 2–3 |
| Tray, hotkeys, settings | 4–5 |
| Full-screen capture, clipboard/save plumbing | 2–3 |
| Region selection overlay | 6–9 |
| Annotation engine, tools, toolbar, undo/redo | 10–14 |
| Export (flatten, formats, filename, Save As) | 2–3 |
| Floating thumbnail (pin, drag-out) | 3–5 |
| Toast (optional) | 0.5–1 |
| Installer, icon, signing prep | 2–3 |
| QA (DPI, monitors, hotkey conflicts) | 3–5 |
| **Total** | **~35–51 days (7–10 weeks)** |

- Leaner cut (one monitor, 5 tools: arrow, rectangle, pencil, text, blur; no pin/drag-out): ~25–33 days
- With heavy AI-assisted development: ~20–32 days
- Add 3–5 days for cross-monitor spanning selections

---

## 8. Milestones & task checklists

Legend: `[x]` done and verified · `[~]` code written, **not yet verified on Windows** · `[ ]` not started

> Order matters: every capture should get feedback (thumbnail) before annotation work begins.

### M0 — Setup & spikes (2–3 d)
- [~] Create solution, .NET 10 WPF app, PerMonitorV2 manifest
- [~] Spike: `RegisterHotKey` on hidden window, fires while another app has focus
- [~] Spike: capture one monitor (BitBlt vs Windows.Graphics.Capture) — choose and record decision
- [~] Spike: per-monitor topmost overlay on a **mixed-DPI dual-monitor** setup showing the frozen image 1:1
- [ ] Record spike results in the Session Log (this is the largest technical risk)

### M1 — Shell + full capture (6–8 d)
- [~] Tray icon + menu, single-instance guard
- [~] `HotkeyService`, rebinding UI, conflict messages (HK-1…5)
- [~] `SettingsStore` + Settings window (5.7)
- [~] Full capture (FS-1…4; thumbnail part of FS-4 comes in M2), `ClipboardService` (OUT-1), save pipeline (OUT-2…5)
- [~] Run at startup
- [x] Unit tests: filename formatter, settings round-trip, hotkeys, geometry, pixel buffer

### M2 — Floating thumbnail + toast (3.5–6 d)
- [~] `FloatingThumbnailWindow` (FT-1…5, FT-8, FT-10: rounded corners and a border; no custom shadow)
- [~] Hover actions Copy/Save/Pin/Close; stack manager
- [~] Drag-out (FT-6), Pin (FT-7)
- [~] Notification + fallback logic (FT-9; used only when the thumbnail is off)

### M3 — Region overlay (6–9 d)
- [ ] Per-monitor overlay windows with frozen, dimmed image (RS-1)
- [ ] Drag select, handles, move/resize, dimension label (RS-2, RS-3)
- [ ] Esc/Enter/Ctrl+C/Ctrl+S behaviour (RS-6) wired to export pipeline
- [ ] DPI and negative-coordinate correctness (RS-7)

### M4 — Annotation + export (12–17 d)
- [ ] Annotation model, hit-testing, selection handles, undo/redo (AN-1, AN-3)
- [ ] P0 tools: arrow, rectangle, pencil, text (AN-4), blur/pixelate (AN-2)
- [ ] Toolbar UI: tools, colour, stroke width, shortcuts (5.4)
- [ ] Flatten export at native resolution (AN-5)
- [ ] P1 tools if time: ellipse, line, numbered markers, marker
- [ ] Unit tests: undo/redo, hit-testing, flatten pixel size

### M5 — Package & harden (5–8 d)
- [ ] Installer (MSIX or Velopack), icon, version stamping
- [ ] Code-signing prep if distributing publicly (Q7)
- [ ] Full QA pass (section 11), soak test, bug fixing
- [ ] README + user-facing docs

---

## 9. Licensing notes
- macshot is **GPLv3**. Translating or copying its code makes this project a derivative work: it must be GPLv3, source published, copyright notices kept.
- Reimplementing from the *feature list and observed behaviour only* (clean-room) lets the owner choose the licence. Recommended if the owner wants flexibility.
- Do **not** reuse the name or logo "macshot".
- The owner should decide Q2 before M1 and record it in section 4.

---

## 10. Reference: macshot (read for behaviour, not for copying)

Repo: `https://github.com/sw33tLie/macshot` — Swift 5, AppKit, ~185 app source files, ~68.6k lines (plus ~18.5k lines of tests). Active; changelog showed 4.5.0-beta.4 (2026-12-19) while the site showed v4.4.0.

Most useful files:
| Topic | Path in repo |
|---|---|
| Architecture notes (best overview) | `CLAUDE.md` |
| Capture overlay (large, 11k lines — skim only) | `macshot/UI/Overlay/OverlayView.swift` |
| Overlay window handling | `macshot/UI/Overlay/OverlayWindowController.swift` |
| Annotation model | `macshot/Model/Annotation.swift` |
| Toolbar definitions | `macshot/UI/Toolbar/ToolbarDefinitions.swift` |
| Floating thumbnail behaviour | `macshot/UI/Windows/FloatingThumbnailController.swift` |
| Pin window | `macshot/UI/Windows/PinWindowController.swift` |
| Hotkeys / tool shortcuts | `macshot/Services/HotkeyManager.swift`, `ToolShortcutManager.swift` |
| Save/filename logic | `macshot/Services/ImageSaveService.swift`, `FilenameFormatter.swift` |
| Behaviour tests (good acceptance ideas) | `macshotTests/` |

macshot keys for reference (macOS): Capture Area `Cmd+Shift+X`, Full Screen `Cmd+Shift+F`, Enter/`Cmd+C` copy, `Cmd+S` save, `Cmd+Z` undo, `Esc` cancel, right-click-drag quick save. Translate `Cmd` → `Ctrl`.

Windows-specific dependencies macshot has that this project deliberately **does not** replicate in v1: ScreenCaptureKit, Vision (OCR/scroll stitching), AVFoundation (recording), Sparkle (updates).

---

## 11. QA plan

### 11.1 Environment matrix
- Windows 11 24H2 and latest release (physical or VM; **multi-monitor needs physical or a VM that supports it**)
- Scaling: 100 / 125 / 150 / 200%
- Displays: single; dual same DPI; dual **mixed DPI**; secondary monitor left of / above primary (negative coordinates); one 4K display
- HDR on/off; a pen/touch device if available (optional)

### 11.2 Core manual test cases
| ID | Test | Expected |
|---|---|---|
| T-01 | Press region hotkey while another app has focus | Overlay appears on all monitors |
| T-02 | Press full hotkey | Capture of monitor under cursor; thumbnail appears; clipboard filled |
| T-03 | Drag selection on each monitor at each DPI | Selection matches pointer exactly; size label correct |
| T-04 | Exported image pixel size equals selection pixel size | Yes, no blur |
| T-05 | Draw each P0 tool, undo, redo | State restored exactly |
| T-06 | Pixelate text, open saved file | Text unrecoverable |
| T-07 | Paste into Slack/Teams, Word, Paint, browser | Image pastes correctly in all |
| T-08 | Ctrl+S, Ctrl+Shift+S, auto-save on/off | Files created/not created as configured |
| T-09 | Thumbnail does not steal focus (type in Notepad while it shows) | Typing uninterrupted |
| T-10 | Take second screenshot while thumbnail is visible | Thumbnail not in the capture |
| T-11 | Drag thumbnail into Explorer/Slack | File/image arrives |
| T-12 | Disable thumbnail; capture | Clipboard (and toast if enabled) fallback works |
| T-13 | Hotkey already used by another app | Clear error, app keeps running |
| T-14 | Capture an elevated (admin) window area | Pixels captured correctly |
| T-15 | Capture DRM video / exclusive-fullscreen game | Black/limited result is a known limitation, no crash |
| T-16 | 200 captures in a row | No crash, memory stable |
| T-17 | Run at startup toggle; reboot | Behaves as set |
| T-18 | Esc at every stage | Cancels cleanly, no stray windows |

### 11.3 Automated tests (Core.Tests)
Annotation undo/redo, hit-testing, filename formatting/sanitising, settings round-trip, flatten pixel-size maths, DPI conversion helpers.

---

## 12. Risks

| ID | Risk | Mitigation |
|---|---|---|
| R-1 | Mixed-DPI multi-monitor overlay math wrong | M0 spike on real mixed-DPI hardware; physical-pixel internal model |
| R-2 | Hotkey conflicts with Snipping Tool/other apps | Non-default combos, clear error, rebinding |
| R-3 | Cross-monitor selection complexity | Out of scope for v1; stretch goal |
| R-4 | Text annotation editing is fiddly | Budget 2–3 days; keep v1 text simple |
| R-5 | Thumbnail steals focus or appears in captures | `WS_EX_NOACTIVATE`, `WDA_EXCLUDEFROMCAPTURE`, test T-09/T-10 |
| R-6 | Antivirus/SmartScreen flags an unsigned hotkey app | Code signing if distributed (Q7) |
| R-7 | Scope creep from macshot's large feature set | Section 3 is the contract; changes need owner sign-off |
| R-8 | HDR displays produce washed-out captures | Test early; document limitation if needed |

---

## 13. Definition of Done (v1)

- [ ] All P0 items in sections 5.1–5.7 implemented and passing their IDs
- [ ] Test cases T-01…T-18 pass on the section 11.1 matrix (known limits documented)
- [ ] Unit tests green
- [ ] Installer builds and installs cleanly on a fresh Windows 11 machine
- [ ] No out-of-scope features added
- [ ] README written; this plan updated to reflect final state

---

## 14. Status Board

| Milestone | Status | Notes |
|---|---|---|
| M0 Setup & spikes | ◐ Awaiting Windows test | Record S-02 and DPI spike results here |
| M1 Shell + full capture | ◐ Awaiting Windows test | Smoke tests S-01…S-13 in docs/TESTING.md |
| M2 Floating thumbnail + toast | ◐ Awaiting Windows test | T2-01…T2-12 in docs/TESTING.md |
| M3 Region overlay | ☐ Not started | |
| M4 Annotation + export | ☐ Not started | |
| M5 Package & harden | ☐ Not started | |

**Decisions recorded so far:** name SnipShot; release V1; Windows 11+ only; scope per section 2. Everything else in 4.2 is a recommendation pending owner confirmation.

---

## 15. Session Log (append newest at the bottom)

| Date | Model/Author | What was done | Decisions / deviations | Open questions / next step |
|---|---|---|---|---|
| 2026-12-21 | Claude (planning) | Analysed macshot repo and site; feasibility and effort for full port, then narrowed scope; wrote this plan | Scope narrowed to essentials; Windows 11 only | Owner to answer Q1–Q7; next step M0 spikes |
| 2026-12-28 | Claude (build) | M0 spike and M1 code written; 63 Core tests passed in a Linux sandbox via an xUnit shim; interop/capture code compiled there; WPF app NOT compiled or run | See 4.3 | Owner: push, check CI, run docs/TESTING.md, report results. Then M2 |
| 2026-12-30 | Claude (build) | Icon is generated at build time from `assets/icons` (`build/Icon.targets`, `build/PngToIco.cs`); build step tested on Linux with a small app | Owner chose the current icon, may redesign; replacing the PNGs is enough | Owner: copy own PNGs, push, check CI and S-14 |
| 2026-12-30 | Claude (build) | M2 written (thumbnail, pin, drag-out, settings); 79 Core tests pass via shim; WPF parts not compiled locally | Started M2 although M0/M1 manual results are not reported yet (owner asked to continue). Stack limit 4; Save As lives on the pin window | Owner: check CI, run smoke + DPI tests and T2-01…T2-12. M3 needs the DPI spike result first |
