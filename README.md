<div align="center">

# Joshie Still

### A restrained, native frosted-glass capture, stitching, and privacy redaction tool for Windows
### *Still Joshie.*

![Version](https://img.shields.io/badge/version-v1.2.0-blue)
![Platform](https://img.shields.io/badge/platform-Windows%2010%20%2F%2011-0078D6)
![Runtime](https://img.shields.io/badge/.NET%20Framework-4.7.2%2B-512BD4)
![Architecture](https://img.shields.io/badge/arch-AnyCPU-lightgrey)
![License](https://img.shields.io/badge/license-MIT-green)
![Language](https://img.shields.io/badge/UI-English%20%2F%20%E4%B8%AD%E6%96%87-green)

[**⬇ Download v1.2.0**](https://github.com/tr3ee4/JoshieStill/releases/tag/v1.2.0) · [Changelog](CHANGELOG.md) · [中文说明](README.zh-CN.md) · [Feedback](#feedback--contact)

</div>

---

## About

**Joshie Still** is a small Windows still-capture utility that does four things well — **capture** (region + scrolling screenshots), **annotate** (lightweight markup), **stitch** (a four-mode stitching studio), and **protect** (offline smart privacy redaction) — then gets out of your way. It lives in the system tray, answers to global hotkeys, and runs entirely on your machine.

> 中文版说明见 [README.zh-CN.md](README.zh-CN.md)。

## What's New in v1.2.0

- **Quick Capture Bar**: Releasing a selection pre-copies the image; apply Mosaic, Blur, or Auto-Redaction in place, then hit the right-side **✓ Done** (or Enter) to copy the final image. Cancelling restores your previous clipboard content.
- **Offline Smart Auto-Redaction**: Windows' built-in offline OCR + checksum validators (phone numbers, 18-digit IDs with ISO 7064, bank cards with Luhn, emails, API tokens) + pure GDI+ CV detectors (QR codes, chat avatars, device bars). Review detections in amber glass boxes, filter by category, apply in one click.
- **Stitching Studio**: Vertical Seamless, Horizontal Seamless, Unified-Width Pure Stack, and Movie Subtitle Stitch — with auto-trim of device chrome (status bars, notches, taskbars, chat bars) and draggable seam handles for pixel-level adjustment.
- **Privacy Promise Card** on first launch, and a **manual update checker** (the only network feature — see below).
- **Typography redesign**: Segoe UI Variable Display/Text for Latin; PingFang SC → HarmonyOS Sans SC → MiSans → Source Han Sans SC → Microsoft YaHei UI for CJK; 1.45× line height throughout.

## Compatibility

| Aspect | Requirement |
|---|---|
| OS | **Windows 10 / 11** (no macOS / Linux) |
| Runtime | **.NET Framework 4.7.2+** |
| CPU | AnyCPU (x86 / x64) |
| DPI | PerMonitorV2, multi-monitor ready |
| Glass effects | DWM backdrop on Windows 11 22H2+; acrylic fallback on older builds; opaque gradient if transparency is off |
| UI languages | English / 简体中文, switchable at runtime |
| Storage | Preferences in `HKCU\Software\JoshieStill`; images only where you save them |

## Download & Quick Start

1. Download `JoshieStill_v1.2.0_win64.zip` from [Releases](https://github.com/tr3ee4/JoshieStill/releases/tag/v1.2.0) and verify it with `SHA256SUMS.txt`
2. Extract the full ZIP and run `JoshieStill.exe` — no installer
3. Press `Ctrl+Alt+A` to capture. Closing the window hides it to the tray; quit from the tray before upgrading

## Default Hotkeys

| Action | Shortcut |
|---|---|
| Region capture | `Ctrl+Alt+A` |
| Scrolling capture | `Ctrl+Alt+L` |
| Pin clipboard image | `Ctrl+Alt+P` |
| Cancel scrolling capture | `Ctrl+Alt+K` |

All hotkeys can be re-recorded in Settings → Shortcuts (left-hand preset `Alt+Q/W/E/R`, function preset `F1–F4`).

## Offline & Network Statement

Core features — capture, annotation, redaction, stitching, and file saving — run **100% locally and are fully isolated from the network**. No accounts, no telemetry, no uploads of your images, clipboard, or paths. The **only** network access happens when you manually click **Check for Updates**: a single read-only query to `https://api.github.com/repos/tr3ee4/JoshieStill/releases/latest` (WinHTTP, cookies/redirects/auth disabled, no personal or device data sent).

## Build from Source

```powershell
git clone https://github.com/tr3ee4/JoshieStill.git
cd JoshieStill
.\Build.cmd        # or Build.cmd /quiet — uses the Windows-bundled .NET Framework csc.exe, no Visual Studio needed
```

## Architecture

```
JoshieStill/
├─ Build.cmd                  # one-click build (icon generation + csc)
├─ src/
│  ├─ Desktop.cs              # entry point, tray, main window
│  ├─ CaptureSelection.cs     # region selection + quick capture bar
│  ├─ CaptureClipboard.cs     # clipboard snapshot / pre-copy / restore
│  ├─ ScrollCapture.cs        # scrolling capture
│  ├─ Editor.cs / EditorChrome.cs / EditorEffects.cs
│  │                          # annotation editor, command bar, effects
│  ├─ StitchStudio.cs / StitchImaging.cs / StitchPreview.cs
│  │                          # stitching studio, engine, seam preview
│  ├─ PrivacyDetector.cs / PrivacyVision.cs / PrivacyReview.cs / PrivacyNotice.cs
│  │                          # offline OCR+CV redaction, review UI, promise card
│  ├─ UpdateChecker.cs        # manual update check (GitHub Releases API)
│  ├─ GlassControls.cs / GlassBackdrop.cs / ThemeTokens.cs / SecondarySymbols.cs
│  │                          # glass UI, themes & typography, vector icons
│  ├─ Hotkeys.cs / HotkeyRecorder.cs / SettingsDialog.cs / Locale.cs
│  ├─ PinWindow.cs / TrayMenu.cs / BrandMark.cs / Motion.cs / Toast.cs / Imaging.cs
│  ├─ app.manifest / app.config
│  └─ JoshieStill.ico
├─ README.md / README.zh-CN.md / CHANGELOG.md / LICENSE
```

## Roadmap

- **v1.2.1 — planned for 2026-12-31**
- **Android client — postponed for further testing, expected February 2027** (not included in v1.2.0)

## Feedback & Contact

Feedback is very welcome — bugs, suggestions, and compatibility reports (please include the version, `v1.2.0`, and your Windows build):

📧 **tr3ee4@gmail.com**

In-app: Settings has one-click copy-email and mail buttons.

## License

Released under the **MIT License** — see [LICENSE](LICENSE). Provided "AS IS", without warranty of any kind. You are responsible for the content you capture, stitch, and share, including copyright, confidentiality, and privacy compliance.

© 2026 Joshie
