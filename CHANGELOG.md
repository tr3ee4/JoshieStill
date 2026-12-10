# Changelog

All notable changes to **Joshie Still** will be documented in this file.
*Still Joshie.*

The format is based on [Keep a Changelog](https://keepachangelog.com/), and this project adheres to [Semantic Versioning](https://semver.org/).

> Roadmap: **v1.3.0** is planned for **2027-02-04** as the unified cross-platform release (current test build: **v1.3.0-alpha.1**). The Android client is postponed for further testing and is expected to launch in **February 2027**.

## [Unreleased]

### Notes
- **v1.3.0 (planned 2027-02-04)** is the settling release: the feature set is considered complete. After v1.3.0, updates pause for an extended period — the next release is expected no sooner than 120–180 days later and will be maintenance-focused.

## [1.2.1] - 2026-12-10

### Added
- **Silent Startup Update Check**: One silent update check runs 3 seconds after the main window appears; it stays invisible unless a newer release exists. Manual check remains available.
- **Stitch Studio Hotkey**: The stitching studio now has its own global shortcut — **Ctrl+Alt+S** by default (left-hand preset Alt+T, function preset F5) — with an automatic migration that keeps existing custom bindings intact. Per-action rebinding of Stitch in Settings arrives with v1.3.0; until then it follows the chosen preset.

### Fixed
- **Startup crash (IndexOutOfRangeException in `Hotkeys.Restore`)**: the hotkey registration state arrays were still sized for 4 actions after Stitch became the fifth; they are now sized to the action count.
- **Paint crash (ArgumentException in `Home.OnPaint`)**: the PREVIEW badge block disposed fonts owned by the shared `Look.Font` cache, so the next repaint measured text with a disposed font; the badge no longer disposes cache-owned fonts.

### Changed
- **Version Lock**: AssemblyVersion, AssemblyFileVersion, manifest and the in-app display are unified at 1.2.1.
- **EXIF Stripping (verified)**: Every save and clipboard exit already routes through a clean-Bitmap pixel redraw (`Flatten`), which carries no PropertyItems — exports contain no source EXIF metadata.
- **Codebase Reorganization**: Sources are grouped by responsibility under `src/` — `Core/Capture`, `Core/StitchRedact`, `UI/ThemeMotion`, `UI/Views`, `Services`, `Assets` — with `Build.cmd` updated to match. No behavior changes.
- **New Squircle Optical Mark**: The app icon is redrawn to the unified spec — squircle plate (diagonal obsidian gradient #1E2128 → #111318, 1px cold-silver inner highlight), a CNC-chamfered geometric J in pearl white (#F8FAFC → #DCE3EC), and an ice-blue focus dot (#38BDF8); rendered with 4× supersampling and shipped as a multi-resolution ICO (16–256). The build-time icon generator (`BrandMark`) produces the same mark.
- **Font Stack Calibration**: The UI font stack is unified across scripts — `HarmonyOS Sans SC` → `MiSans` → `Microsoft YaHei UI` → `PingFang SC` → `Source Han Sans SC` → `Segoe UI` — so Latin and CJK share one typeface with aligned baselines where installed. `Segoe UI Variable` was dropped (variable fonts render soft under GDI+); titles at 20px and above take the Semibold weight. Line height remains 1.45×. Effective in this build; the shipped v1.2.0 binary still uses the previous stack.

## [1.2.0] - 2026-12-08

### Added
- **Quick Capture Bar — Pre-Copy & In-Place Redaction**: Releasing a region selection now pre-copies the image (clipboard snapshot with automatic restore of your previous clipboard content on cancel). Mosaic, Blur, and Auto-Redaction can be applied in place, then **✓ Done** (right-side, thumb-friendly) or **Enter** copies the final image.
- **Offline Smart Privacy Auto-Redaction (Windows)**: A fully local hybrid engine — Windows built-in offline `Windows.Media.Ocr` (via reflection, no extra dependency) plus regex + checksum validators (Chinese phone numbers, 18-digit IDs with ISO 7064 check digit, bank cards with Luhn validation, emails, API tokens/secrets) and pure GDI+/LockBits CV detectors (QR finder patterns, chat avatar columns, device chrome bars). Detections appear as amber glass boxes in a review panel with category filters and one-click batch mosaic/blur/frost application (`PrivacyDetector.cs`, `PrivacyVision.cs`, `PrivacyReview.cs`).
- **Image Stitching Studio**: 4 modes — **Vertical Seamless**, **Horizontal Seamless**, **Unified-Width Pure Stack** (auto-scales mixed resolutions, no black bars), and **Movie Subtitle Stitch**. **Auto-Trim Device Chrome** detects and crops status bars, notches, gesture bars, taskbars, and fixed chat headers/footers. The preview supports wheel zoom and draggable seam handles for pixel-level micro-adjustment (`StitchImaging.cs`, `StitchStudio.cs`, `StitchPreview.cs`).
- **First-Launch Privacy Promise Card**: A one-time onboarding card states the local-first promise before first use (`PrivacyNotice.cs`).
- **Manual Update Checker**: Tray and Settings gain "Check for Updates". It is the app's **only** network feature — a manual, read-only WinHTTP query to `https://api.github.com/repos/tr3ee4/JoshieStill/releases/latest`, with cookies, redirects, and authentication disabled (`UpdateChecker.cs`, bound to `tr3ee4/JoshieStill`).
- **Secondary Context Menu Vector Icons**: A unified 16×16 GDI+ vector icon set for secondary submenus (redaction shapes/styles, stitch modes, chrome trim, seam adjustment, frame ordering) (`SecondarySymbols.cs`).
- **In-App Versioning**: Unified `v1.2.0` (assembly `1.2.0.0`, centralized in `Locale.cs`) across the launcher, editor status, tray tooltip, and Settings/About.

### Changed
- **Typography Redesign**: Rebuilt font stack — Latin: `Segoe UI Variable Display` (large) / `Segoe UI Variable Text` (body) with `Segoe UI` fallback; CJK fallback chain: `PingFang SC` → `HarmonyOS Sans SC` → `MiSans` → `Source Han Sans SC` → `Microsoft YaHei UI`. Line height standardized to **1.45×** (`ThemeTokens.cs`).
- **Directional Specular Borders & Artifact Cleanup**: Top-lit gradient glass rims (`LinearGradientBrush`), concentric 4px segmented-control padding, and removal of rectangular artifacts behind rounded buttons.
- **Editor Iconography & 9-Color Palette**: Primary tools grouped into ergonomic clusters with distinct Pen vs. Highlighter, Teardrop Blur, graded Mosaic, and Redact icons; calibrated 9-color annotation palette (7 functional colors + Charcoal Black & Pure White).
- **Frictionless Mosaic & Blur**: No blocking Apply/Cancel bar — brush strokes commit on mouse-up; rectangular redactions enter an 8-handle soft-adjust state with a floating ✓ / ✕ micro-pill.
- **License**: Joshie Still is now released under the **MIT License** (previously All Rights Reserved).

### Notes
- **Android client postponed**: The Android app (Kotlin / Jetpack Compose) is not part of this release; it is in testing and expected in **February 2027**. No APK is attached to v1.2.0.

## [1.1.0] - 2026-12-08

### Added
- **EditorChrome**: Grouped editor command bar (File / Tools / Export) that wraps on narrow windows, a properties panel, and a segmented Rectangle/Brush switch.
- **Nine-Color Annotation Palette**: Coral Red, Vibrant Orange, Amber Yellow, Jade Green, Clear Cyan, System Blue, Iris Purple, Charcoal Black, Pure White — single-row dots with bilingual accessible names.

### Changed
- Mosaic & Blur now support continuous brush strokes with live slider preview; rectangular selections auto-apply when starting the next rectangle, clicking outside, switching tools, or pressing Enter, with ✓ / ✕ buttons beside the selection.
- "Highlight" renamed to "Highlighter".
- New editor theme tokens (EditorGlass / EditorTrack / EditorSegment / EditorDivider), recalibrated for light/dark themes and 100% / 125% / 150% DPI.

## [1.0.0] - 2026-12-08

### Added
- First public release: region capture (`Ctrl+Alt+A`), scrolling capture (`Ctrl+Alt+L`, up to 24,000 px per side / 42 MP total), clipboard pinning (`Ctrl+Alt+P`), annotation editor (arrows, shapes, pen, text, numbering, highlighter, redaction, crop; mosaic & blur in Rectangle/Brush modes), recordable global hotkeys with presets, bilingual zh-CN / en-US UI, light/dark themes, PerMonitorV2 DPI, Windows 11 DWM glass with acrylic fallback.
- Contact & feedback: tr3ee4@gmail.com (in-app copy-email and mailto actions in Settings).
