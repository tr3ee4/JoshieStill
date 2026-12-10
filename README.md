<div align="center">

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/home-hero-dark.png">
  <img src="docs/assets/home-hero-light.png" alt="Joshie Still" width="100%">
</picture>

*A restrained, native capture, stitching, and privacy redaction tool for Windows.*
*轻量、克制的 Windows 原生截图、拼接与隐私脱敏工具。*

</div>

<table align="center">
<tr>
<td align="center"><strong>Single EXE</strong><br><sub>Portable Binary</sub></td>
<td align="center"><strong>0 Bytes</strong><br><sub>Network Telemetry</sub></td>
<td align="center"><strong>4 Modes</strong><br><sub>Pixel Stitching</sub></td>
<td align="center"><strong>MIT</strong><br><sub>Open Source</sub></td>
</tr>
</table>

<div align="center">

[Download](#downloads) · [Features](#features) · [Hotkeys](#hotkeys) · [Privacy](#privacy) · [Build](#build) · [Contact](#contact)

[中文说明](README.zh-CN.md) · [Changelog](CHANGELOG.md)

</div>

---

<a id="features"></a>

## Features

<table>
<tr>
<td width="50%" valign="top">

**Quick Capture Bar**

Release a selection and the image is instantly ready to paste. Apply **Mosaic**, **Blur**, or **Auto-Redaction** in place, then click the right-side **✓ Done** — or press Enter — to copy the final image. Cancelling restores your previous clipboard content. Press C to copy the pointer color as HEX.

松手选区即预复制，原处打码、模糊或脱敏，点右侧「✓ 完成」复制最终画面；取消自动还原原剪贴板，按 C 取色。

</td>
<td width="50%" valign="top">

**Offline Smart Auto-Redaction**

A hybrid **fully local** engine: offline OCR + checksum validators — phone numbers, 18-digit IDs (ISO 7064), bank cards (Luhn), emails, API tokens — plus CV detectors for QR codes, chat avatars, and device bars. Amber glass review boxes, category filters, one-click batch apply. **Zero cloud uploads.**

全本地运行：离线 OCR + 校验和验证 + CV 检测，琥珀色确认框筛选后一键批量应用，零云端上传。

</td>
</tr>
<tr>
<td width="50%" valign="top">

**Stitching Studio**

**Vertical / Horizontal Seamless**, **Unified-Width Pure Stack** (mixed resolutions auto-scaled, no black bars), and **Movie Subtitle Stitch**. Auto-trims device chrome — status bars, notches, taskbars, fixed chat bars — with draggable seam handles for pixel-level micro-adjustment.

纵向、横向无缝，等宽纯堆叠，电影字幕拼接；自动裁除设备栏，接缝可拖动做像素级微调。

</td>
<td width="50%" valign="top">

**Scrolling Capture & Pinning**

Auto-scroll with manual takeover, Space for an extra frame, Undo Frame — up to 24,000 px per side, 42 MP total. Pin captures or clipboard images on the desktop: resize, adjust opacity, double-click to re-edit.

自动滚屏加手动接管，Space 补拍，可退回帧；截图可钉在桌面，缩放、调透明度、双击再编辑。

</td>
</tr>
</table>

**Annotation Editor** — arrows, shapes, pen, text, numbering, highlighter, solid redaction, and crop; pixelate and blur in Rectangle and Brush modes with continuous strokes and live preview. Grouped command bar, nine-color Apple HIG palette, and a calibrated font stack (HarmonyOS Sans SC → MiSans → Microsoft YaHei UI → PingFang SC → Source Han Sans SC → Segoe UI, 1.45× line height).

标注编辑器：箭头、形状、画笔、文字、序号、荧光笔、纯色遮挡与裁剪；矩形与笔刷两种打码、模糊模式，连续笔触、实时预览。分组命令栏、九色 Apple HIG 色盘与校准后的字体栈，1.45 倍行距。

<a id="gallery"></a>

## Gallery

<div align="center">

<img src="docs/assets/shots/main-window-en.png" alt="Main window (English)" width="49%"> <img src="docs/assets/shots/main-window-zh.png" alt="主窗口（中文）" width="49%">

<sub>Main window — English / 中文</sub>

<img src="docs/assets/shots/settings-shortcuts-en.png" alt="Shortcut settings (English)" width="49%"> <img src="docs/assets/shots/settings-shortcuts-zh.png" alt="快捷键设置（中文）" width="49%">

<sub>Shortcut settings — recordable hotkeys with presets / 快捷键设置 — 可录制、带预设</sub>

</div>

## Compatibility

| Aspect | Requirement |
| :--- | :--- |
| OS | **Windows 10 / 11** (no macOS / Linux) |
| Runtime | **.NET Framework 4.7.2+** |
| CPU | AnyCPU (x86 / x64) |
| DPI | PerMonitorV2, mixed-DPI multi-monitor |
| Glass | DWM materials on Windows 11 22H2+; acrylic fallback; solid gradient when transparency is off |
| Languages | English / 简体中文，运行时切换 |
| Storage | Preferences in `HKCU\Software\JoshieStill`; images only where you save them |

<a id="downloads"></a>

## Downloads

Latest pre-release: **[v1.2.1](https://github.com/tr3ee4/JoshieStill/releases/tag/v1.2.1)** — download `JoshieStill-v1.2.1-win-x64.zip` (or the bare `JoshieStill.exe`), extract, and run. No installer.

最新预发布版 **v1.2.1**：下载 `JoshieStill-v1.2.1-win-x64.zip`（或单独的 `JoshieStill.exe`），解压后双击运行，无需安装。稳定版见 [v1.2.0](https://github.com/tr3ee4/JoshieStill/releases/tag/v1.2.0)，附 SHA256SUMS.txt 可校验。

Press **Ctrl+Alt+A** to capture. Closing the main window sends the app to the tray; quit from the tray before upgrading.

按 Ctrl+Alt+A 开始截图；关闭主窗口收进托盘，升级前请先从托盘退出旧版。

<a id="hotkeys"></a>

## Hotkeys

| Action | Shortcut |
| :--- | :--- |
| Region capture 区域截图 | Ctrl+Alt+A |
| Scrolling capture 滚动长截图 | Ctrl+Alt+L |
| Stitching studio 拼接工作台 | Ctrl+Alt+S |
| Pin clipboard image 剪贴板贴图 | Ctrl+Alt+P |
| Cancel scrolling capture 取消长截图 | Ctrl+Alt+K |

> All hotkeys can be re-recorded in Settings → Shortcuts, with left-hand (Alt+Q/W/E/R/T) and function-key (F1–F5) presets.
> 全部快捷键可在「设置 → 快捷键」中重新录制，含左手与功能键两套预设。

<a id="privacy"></a>

## Privacy

<div align="center">

**100% local. No accounts. No telemetry. Nothing leaves your device.**

**全部功能本地运行 — 无账号、无遥测、不上传任何数据。**

</div>

Core features — capture, annotation, redaction, stitching, and file saving — run **100% locally and are fully isolated from the network**. Exported images are redrawn pixel-by-pixel into clean bitmaps, so no source EXIF metadata is carried over. The **only** network access is the update check: one silent check shortly after launch, or a manual click on **Check for Updates** — a single read-only query to https://api.github.com/repos/tr3ee4/JoshieStill/releases/latest (WinHTTP, cookies/redirects/auth disabled, no personal or device data sent). First launch shows a Privacy Promise card.

核心功能与本地文件目录彻底与网络隔离；导出图片经干净位图逐像素重绘，不携带源 EXIF 信息。唯一联网行为是更新检查（启动后一次静默检查，或手动点击「检查更新」），仅向 GitHub 发起一次只读版本查询。首次启动会展示隐私承诺卡。

<a id="build"></a>

## Build

```powershell
git clone https://github.com/tr3ee4/JoshieStill.git
cd JoshieStill
.\Build.cmd        # or Build.cmd /quiet — Windows-bundled .NET Framework csc.exe, no Visual Studio needed
```

<details>
<summary>Architecture / 架构目录</summary>

```
JoshieStill/
├─ Build.cmd                  # one-click build (icon generation + csc)
├─ src/
│  ├─ Core/Capture/           # CaptureSelection · ScrollCapture · CaptureClipboard · Imaging
│  ├─ Core/StitchRedact/      # StitchImaging · PrivacyDetector · PrivacyVision · EditorEffects
│  ├─ UI/ThemeMotion/         # ThemeTokens · GlassBackdrop · GlassControls · Motion · SecondarySymbols · Locale
│  ├─ UI/Views/               # Desktop · Editor · StitchStudio · PinWindow · TrayMenu · Settings · Toast …
│  ├─ Services/               # Hotkeys · UpdateChecker
│  ├─ Assets/                 # BrandMark (icon generator) · JoshieStill.ico
│  ├─ app.manifest / app.config
├─ README.md / README.zh-CN.md / CHANGELOG.md / LICENSE
```

</details>

## Roadmap

- **v1.3.0 — planned for 2027-02-04** (unified cross-platform release; v1.3.0-alpha.1 in testing)
- **Android client — postponed for further testing, expected February 2027**

> **A note on what follows v1.3.0**
>
> v1.3.0 is planned as the release where Joshie Still's feature set is **complete and settled** — region and scrolling capture, stitching, redaction, pinning, and the unified visual system all in their final form. After v1.3.0 ships, development will **pause for an extended period**: the next update is expected **no sooner than 120–180 days later** (mid-2027 at the earliest), and will focus on maintenance and compatibility rather than new features. v1.3.0 is the version to settle on for the long term.
>
> v1.3.0 将是 Joshie Still **功能基本完善、整体成型**的定稿版本：框选与滚动截图、拼接、脱敏、贴图与全端统一视觉体系都将在这一版收齐。v1.3.0 发布之后，开发会**暂停较长一段时间**：下一次更新预计**至少在 120–180 天之后**（不早于 2027 年年中），且以维护与兼容为主，不再堆新功能。可以把 v1.3.0 当作长期使用的稳定版。

<a id="contact"></a>

## Contact

<div align="center">

Feedback is very welcome — bugs, suggestions, and compatibility reports.
欢迎反馈 Bug、建议与兼容性问题。

**[tr3ee4@gmail.com](mailto:tr3ee4@gmail.com)**

Released under the **MIT License** — see [LICENSE](LICENSE). Provided "AS IS", without warranty of any kind.
本软件按 MIT 协议发布，按"现状"提供，不附带任何担保；截取、拼接与分享内容的版权、保密与隐私责任由使用者自行承担。

*© 2026 Joshie · Still Joshie.*

</div>
