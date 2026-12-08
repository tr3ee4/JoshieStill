<div align="center">

# Joshie Still

### Region Capture · Scrolling Capture · Stitching · Auto-Redaction

*A restrained, native frosted-glass capture, stitching, and privacy redaction tool for Windows.*
*轻量、克制的 Windows 原生毛玻璃截图、拼接与隐私脱敏工具。*

**Still Joshie.**

![Version](https://img.shields.io/badge/version-v1.2.0-blue) ![Platform](https://img.shields.io/badge/platform-Windows%2010%20%2F%2011-0078D6) ![Runtime](https://img.shields.io/badge/.NET%20Framework-4.7.2%2B-512BD4) ![Architecture](https://img.shields.io/badge/arch-AnyCPU-lightgrey) ![License](https://img.shields.io/badge/license-MIT-green) ![Language](https://img.shields.io/badge/UI-English%20%2F%20%E4%B8%AD%E6%96%87-green)

**[⬇ 下载 Download](#downloads)** ｜ **[✨ 功能 Features](#features)** ｜ **[⌨ 快捷键 Hotkeys](#hotkeys)** ｜ **[🔐 隐私 Privacy](#privacy)** ｜ **[🛠 构建 Build](#build)** ｜ **[📬 联络 Contact](#contact)**

[中文说明 README.zh-CN.md](README.zh-CN.md) · [更新日志 Changelog](CHANGELOG.md)

</div>

<a id="features"></a>

## ✨ Features / 功能

### Quick Capture Bar — 快捷截图栏

> Release a selection and the image is instantly ready to paste. Apply **Mosaic**, **Blur**, or **Auto-Redaction** in place, then click the right-side **✓ Done** — or press Enter — to copy the final image. Cancelling restores your previous clipboard content. Press C to copy the pointer color as HEX.
>
> 松手选区即预复制，可在原处打码、模糊或智能脱敏，点右侧「✓ 完成」复制最终画面；取消时自动还原原剪贴板，按 C 取色。

### Scrolling Capture — 滚动长截图

> Auto-scroll with manual takeover, Space for an extra frame, and Undo Frame — up to 24,000 px per side and 42 million pixels in total. Fixed headers and footers are detected during alignment.
>
> 自动滚屏 + 手动接管，Space 补拍、可退回帧；单边最高 24,000 像素、总计 4,200 万像素，对齐时自动识别固定顶/底栏。

### Offline Smart Auto-Redaction — 离线智能自动脱敏

> A hybrid **fully local** engine: Windows built-in offline OCR + checksum validators — phone numbers, 18-digit IDs (ISO 7064), bank cards (Luhn), emails, API tokens — plus pure GDI+/LockBits CV detectors for QR codes, chat avatars, and device bars. Detections appear as amber glass boxes with category filters and one-click batch application.
>
> 全本地运行：离线 OCR + 校验和验证 + CV 检测，琥珀色确认框可按类别筛选、一键批量应用。

### Stitching Studio — 拼接工作室

| Mode / 模式 | Description / 说明 |
| :--- | :--- |
| **Vertical Seamless** | 纵向无缝拼接 |
| **Horizontal Seamless** | 横向无缝拼接 |
| **Unified-Width Pure Stack** | 等宽纯堆叠 — mixed resolutions auto-scaled, no black bars / 混合分辨率自动缩放、无黑边 |
| **Movie Subtitle Stitch** | 电影字幕拼接 |

> Auto-trims device chrome — status bars, notches, taskbars, fixed chat bars — and offers draggable seam handles for pixel-level micro-adjustment.
> 自动裁除设备栏，接缝圆点可拖动做像素级微调。

### Annotation Editor & Desktop Pinning — 标注编辑器与桌面贴图

> Arrows, shapes, pen, text, numbering, highlighter, solid redaction, and crop; pixelate and blur in Rectangle and Brush modes with continuous strokes and live preview. Pin captures or clipboard images on the desktop — resize, adjust opacity, double-click to re-edit. Grouped command bar, nine-color palette, redesigned typography (Segoe UI Variable + CJK fallback chain, 1.45× line height).
>
> 完整的轻标注工具与桌面贴图定格；分组命令栏、九色色盘与重构后的字体排印。

## Compatibility / 适配

| Aspect / 维度 | Requirement / 要求 |
| :--- | :--- |
| OS 操作系统 | **Windows 10 / 11**（不支持 macOS / Linux） |
| Runtime 运行时 | **.NET Framework 4.7.2+** |
| CPU 架构 | AnyCPU（x86 / x64 均可） |
| DPI | PerMonitorV2，多显示器混合 DPI |
| Glass 毛玻璃 | Windows 11 22H2+ 用 DWM 材质；旧系统回退亚克力；透明关闭时回退实色渐变 |
| Languages 语言 | English / 简体中文，运行时切换 |
| Storage 存储 | 偏好存于注册表 HKCU\Software\JoshieStill；图片只保存在你选择的位置 |

<a id="downloads"></a>

## ⬇ Downloads / 下载与快速开始

1. Download **JoshieStill_v1.2.0_win64.zip** from [Releases](https://github.com/tr3ee4/JoshieStill/releases/tag/v1.2.0) and verify it with SHA256SUMS.txt
2. Extract the full ZIP and run **JoshieStill.exe** — no installer / 完整解压后双击运行，无需安装
3. Press **Ctrl+Alt+A** to capture / 按 Ctrl+Alt+A 开始截图；关闭主窗口收进托盘，升级前请先从托盘退出旧版

<a id="hotkeys"></a>

## ⌨ Hotkeys / 默认快捷键

| Action / 操作 | Shortcut / 快捷键 |
| :--- | :--- |
| Region capture 区域截图 | Ctrl+Alt+A |
| Scrolling capture 滚动长截图 | Ctrl+Alt+L |
| Pin clipboard image 剪贴板贴图 | Ctrl+Alt+P |
| Cancel scrolling capture 取消长截图 | Ctrl+Alt+K |

> All hotkeys can be re-recorded in Settings → Shortcuts, with left-hand (Alt+Q/W/E/R) and function-key (F1–F4) presets.
> 全部快捷键可在「设置 → 快捷键」中重新录制，含左手与功能键两套预设。

<a id="privacy"></a>

## 🔐 Privacy / 隐私承诺

<div align="center">

**100% local. No accounts. No telemetry. Nothing leaves your device.**

**全部功能本地运行 — 无账号、无遥测、不上传任何数据。**

</div>

Core features — capture, annotation, redaction, stitching, and file saving — run **100% locally and are fully isolated from the network**. The **only** network access happens when you manually click **Check for Updates**: a single read-only query to https://api.github.com/repos/tr3ee4/JoshieStill/releases/latest (WinHTTP, cookies/redirects/auth disabled, no personal or device data sent). First launch shows a Privacy Promise card.

核心功能与本地文件目录彻底与网络隔离；唯一联网行为是你手动点击「检查更新」时向 GitHub 发起的一次只读版本查询。首次启动会展示隐私承诺卡。

<a id="build"></a>

## 🛠 Build / 从源码构建

```powershell
git clone https://github.com/tr3ee4/JoshieStill.git
cd JoshieStill
.\Build.cmd        # or Build.cmd /quiet — Windows-bundled .NET Framework csc.exe, no Visual Studio needed
```

### Architecture / 架构目录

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

## Roadmap / 后续计划

- **v1.2.1 — planned for 2026-12-31 / 计划 2026 年 12 月 31 日发布**
- **Android client — postponed for further testing, expected February 2027 / 因测试暂缓，预计 2027 年 2 月推出**

<a id="contact"></a>

## 📬 Contact / 联络与协议

<div align="center">

**Feedback is very welcome — 欢迎反馈 Bug、建议与兼容性问题**

📧 **[tr3ee4@gmail.com](mailto:tr3ee4@gmail.com)** · 请注明版本 v1.2.0

Released under the **MIT License** — see [LICENSE](LICENSE). Provided "AS IS", without warranty of any kind.
本软件按 MIT 协议发布，按“现状”提供，不附带任何担保；截取、拼接与分享内容的版权、保密与隐私责任由使用者自行承担。

*© 2026 Joshie · Still Joshie.*

</div>
