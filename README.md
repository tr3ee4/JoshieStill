<div align="center">

<img src="docs/assets/banner.svg" alt="Joshie Still — Capture · Stitch · Redact" width="100%">

*A restrained, native frosted-glass capture, stitching, and privacy redaction tool for Windows.*
*轻量、克制的 Windows 原生毛玻璃截图、拼接与隐私脱敏工具。*

![Release](https://img.shields.io/github/v/release/tr3ee4/JoshieStill) ![Downloads](https://img.shields.io/github/downloads/tr3ee4/JoshieStill/total) ![Stars](https://img.shields.io/github/stars/tr3ee4/JoshieStill) ![License](https://img.shields.io/github/license/tr3ee4/JoshieStill) ![Platform](https://img.shields.io/badge/platform-Windows%2010%20%2F%2011-0078D6) ![Runtime](https://img.shields.io/badge/.NET%20Framework-4.7.2%2B-512BD4)

<a href="https://github.com/tr3ee4/JoshieStill/releases/tag/v1.2.0"><img src="https://img.shields.io/badge/⬇_Download-v1.2.0_for_Windows-2ea44f?style=for-the-badge" alt="Download v1.2.0 for Windows"></a>

**[功能 Features](#features)** ｜ **[下载 Download](#downloads)** ｜ **[快捷键 Hotkeys](#hotkeys)** ｜ **[隐私 Privacy](#privacy)** ｜ **[构建 Build](#build)** ｜ **[联络 Contact](#contact)**

[中文说明 README.zh-CN.md](README.zh-CN.md) · [更新日志 Changelog](CHANGELOG.md)

</div>

<a id="features"></a>

## ✨ Features / 功能

<table>
<tr>
<td width="50%" valign="top">

**⌁ Quick Capture Bar — 快捷截图栏**

Release a selection and the image is instantly ready to paste. Apply **Mosaic**, **Blur**, or **Auto-Redaction** in place, then click the right-side **✓ Done** — or press Enter — to copy the final image. Cancelling restores your previous clipboard content. Press C to copy the pointer color as HEX.

松手选区即预复制，原处打码/模糊/脱敏，点「✓ 完成」复制最终画面；取消自动还原原剪贴板，按 C 取色。

</td>
<td width="50%" valign="top">

**🛡 Offline Smart Auto-Redaction — 离线智能脱敏**

A hybrid **fully local** engine: offline OCR + checksum validators — phone numbers, 18-digit IDs (ISO 7064), bank cards (Luhn), emails, API tokens — plus CV detectors for QR codes, chat avatars, and device bars. Amber glass review boxes, category filters, one-click batch apply. **Zero cloud uploads.**

全本地运行：离线 OCR + 校验和验证 + CV 检测，琥珀色确认框筛选后一键批量应用。

</td>
</tr>
<tr>
<td width="50%" valign="top">

**🧩 Stitching Studio — 拼接工作室**

**Vertical / Horizontal Seamless**, **Unified-Width Pure Stack** (mixed resolutions auto-scaled, no black bars), and **Movie Subtitle Stitch**. Auto-trims device chrome — status bars, notches, taskbars, fixed chat bars — with draggable seam handles for pixel-level micro-adjustment.

纵向/横向无缝、等宽纯堆叠、电影字幕拼接；自动裁除设备栏，接缝圆点可拖动微调。

</td>
<td width="50%" valign="top">

**🖼 Scrolling Capture & Pinning — 长截图与贴图**

Auto-scroll with manual takeover, Space for an extra frame, Undo Frame — up to 24,000 px per side, 42 MP total. Pin captures or clipboard images on the desktop: resize, adjust opacity, double-click to re-edit.

自动滚屏 + 手动接管、Space 补拍、可退回帧；截图可钉在桌面，缩放、调透明度、双击再编辑。

</td>
</tr>
</table>

**Annotation Editor — 标注编辑器**: arrows, shapes, pen, text, numbering, highlighter, solid redaction, and crop; pixelate and blur in Rectangle and Brush modes with continuous strokes and live preview. Grouped command bar, nine-color palette, redesigned typography (Segoe UI Variable + CJK fallback chain, 1.45× line height).
箭头、形状、画笔、文字、序号、荧光笔、纯黑遮挡与裁剪；分组命令栏、九色色盘与重构的字体排印。

## Screenshots / 界面一览

<div align="center">

<img src="docs/assets/shots/main-window-en.png" alt="Main window (English)" width="49%"> <img src="docs/assets/shots/main-window-zh.png" alt="主窗口（中文）" width="49%">

<sub>Main window — English / 中文</sub>

<img src="docs/assets/shots/settings-shortcuts-en.png" alt="Shortcut settings (English)" width="49%"> <img src="docs/assets/shots/settings-shortcuts-zh.png" alt="快捷键设置（中文）" width="49%">

<sub>Shortcut settings — recordable hotkeys with presets / 快捷键设置 — 可录制、带预设</sub>

</div>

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

<details>
<summary><b>Architecture / 架构目录（点击展开）</b></summary>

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

## Roadmap / 后续计划

- **v1.3.0 — planned for 2027-02-04 / 计划 2027 年 2 月 4 日发布**（unified cross-platform release; v1.3.0-alpha.1 in testing / 全端统一版本，v1.3.0-alpha.1 测试中）
- **Android client — postponed for further testing, expected February 2027 / 因测试暂缓，预计 2027 年 2 月推出**

> **A note on what follows v1.3.0 / 关于 v1.3.0 之后**
>
> v1.3.0 is planned as the release where Joshie Still's feature set is **complete and settled** — region and scrolling capture, stitching, redaction, pinning, and the unified visual system all in their final form. After v1.3.0 ships, development will **pause for an extended period**: the next update is expected **no sooner than 120–180 days later** (mid-2027 at the earliest), and will focus on maintenance and compatibility rather than new features. v1.3.0 is the version to settle on for the long term.
>
> v1.3.0 将是 Joshie Still **功能基本完善、整体成型**的定稿版本：框选与滚动截图、拼接、脱敏、贴图与全端统一视觉体系都将在这一版收齐。v1.3.0 发布之后，开发会**暂停较长一段时间**：下一次更新预计**至少在 120–180 天之后**（不早于 2027 年年中），且以维护与兼容为主，不再堆新功能。可以把 v1.3.0 当作长期使用的稳定版。

<a id="contact"></a>

## 📬 Contact / 联络与协议

<div align="center">

**Feedback is very welcome — 欢迎反馈 Bug、建议与兼容性问题**

📧 **[tr3ee4@gmail.com](mailto:tr3ee4@gmail.com)** · 请注明版本 v1.2.0

Released under the **MIT License** — see [LICENSE](LICENSE). Provided "AS IS", without warranty of any kind.
本软件按 MIT 协议发布，按“现状”提供，不附带任何担保；截取、拼接与分享内容的版权、保密与隐私责任由使用者自行承担。

*© 2026 Joshie · Still Joshie.*

</div>
