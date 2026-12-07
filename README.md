<div align="center">

# Joshie Still

### 轻量、克制的 Windows 原生静帧工具
### 区域截图 · 滚动长截图 · 轻标注 · 桌面贴图定格

*A lightweight, restrained native Windows utility for capturing, annotating, and pinning stills on your desktop.*

![Version](https://img.shields.io/badge/version-v1.1.0-blue)
![Platform](https://img.shields.io/badge/platform-Windows%2010%20%2F%2011-0078D6)
![Runtime](https://img.shields.io/badge/.NET%20Framework-4.7.2%2B-512BD4)
![Architecture](https://img.shields.io/badge/arch-AnyCPU-lightgrey)
![Language](https://img.shields.io/badge/UI-%E4%B8%AD%E6%96%87%20%2F%20English-green)

[**⬇ 下载最新版 Download**](https://github.com/tr3ee4/JoshieStill/releases/tag/v1.1.0) · [更新日志 Changelog](CHANGELOG.md) · [检查报告 Check Report](docs/CHECK_REPORT.md) · [反馈 Feedback](#反馈与联络--feedback--contact)

</div>

---

## 说明 / About

**Joshie Still 是一款只做静帧的 Windows 小工具，不联网、不臃肿、不打扰。**

它专注三件事：

| 功能 | 说明 |
|---|---|
| **截取** | 区域截图（默认 `Ctrl+Alt+A`）与滚动长截图（默认 `Ctrl+Alt+L`，自动滚屏 + 手动接管，单边最高 24,000 像素） |
| **轻标注** | 箭头、形状、画笔、文字、序号、高亮、马赛克 / 模糊（矩形与画笔双模式）、纯黑遮挡与裁剪，改完即走 |
| **贴图定格** | 把截图或剪贴板图像钉在桌面（默认 `Ctrl+Alt+P`），可缩放、调透明度，双击即可重新编辑 |

关闭主窗口会收进系统托盘，全局快捷键随时唤起，所有快捷键都可以在设置里重新录制。**核心功能完全在本地运行：不收集、不上传、不追踪你的截图、剪贴板内容或任何个人数据；没有账号，没有遥测。** 偏好设置仅保存在本机注册表 `HKCU\Software\JoshieStill`。

适合：写文档、提 Bug、做教程、远程协作时，需要「截一张、标一下、钉住对照」的人。

> English: Joshie Still is a local-first Windows still-capture utility — region & scrolling capture, light annotation, and desktop pinning. No account, no telemetry, nothing leaves your machine.

## 开发进展 / In Development

> **2026-12-08 · v1.1.0 已发布**：这一版是图片编辑器的专项重构 — 分组命令栏、九色色盘、矩形/画笔分段切换、马赛克与模糊的连续画笔和实时预览。截图、长截图与贴图功能与 v1.0.0 保持一致。详情见 [CHANGELOG](CHANGELOG.md) 与 [v1.1.0 Release](https://github.com/tr3ee4/JoshieStill/releases/tag/v1.1.0)。

## 下载与快速开始 / Download & Quick Start

1. 打开 [**Releases · v1.1.0**](https://github.com/tr3ee4/JoshieStill/releases/tag/v1.1.0)，下载 `JoshieStill-v1.1.0.zip`（可用同页的 `SHA256SUMS.txt` 校验完整性）
2. **完整解压**后双击 `JoshieStill.exe` 即可运行，无需安装
3. 按 `Ctrl+Alt+A` 开始第一次截图；关闭主窗口会收进托盘，从托盘菜单可退出
4. 升级时请先从旧版托盘菜单退出，释放旧进程占用的全局键位

Extract the full ZIP from Releases, then run `JoshieStill.exe` — no installer needed.

从源码构建：在 Windows 上运行 `Build.cmd`（或 `Build.cmd /quiet`），脚本使用系统自带 .NET Framework 编译器，无需 Visual Studio。

## 适配 / 兼容性 Compatibility

| 维度 | 适配情况 | 依据 / 验证状态 |
|---|---|---|
| 操作系统 | **Windows 10 / Windows 11**（不支持 macOS / Linux） | WinForms + Win32 P/Invoke（user32 / dwmapi / gdi32）；manifest 声明 Windows 10 兼容 GUID |
| 运行时 | **.NET Framework 4.7.2 或更新版本** | `app.config` 的 supportedRuntime 与程序集 TargetFramework 均为 v4.7.2 |
| CPU 架构 | **AnyCPU**（x86 / x64 Windows 均可运行） | 构建参数 `/platform:anycpu`；随附 exe 的 PE 头为 AnyCPU |
| DPI | **PerMonitorV2** 多显示器混合 DPI | `app.manifest` 与 `app.config` 均声明 PerMonitorV2 |
| 毛玻璃效果 | Windows 11 22H2（Build 22621+）用 DWM 背景材质；Win11 早期版本（Build 22000+）启用圆角/无边框；旧系统尝试旧版亚克力，透明关闭时回退实色渐变 | `GlassBackdrop.cs` 按 Build 号分档判断 |
| 构建环境 | 仅 Windows：系统自带 .NET Framework C# 编译器 `csc.exe`（Framework64 v4.0.30319）+ GDI+，运行 `Build.cmd` 即可，无需 Visual Studio | `Build.cmd` 实查 |
| 语言 | 简体中文 / English 双语，可在设置中切换 | `Locale.cs` |
| 数据存储 | 偏好与快捷键存于注册表 `HKCU\Software\JoshieStill`，无网络、无遥测 | 源码扫描：无 HttpClient/WebClient/上传代码 |
| 图像上限 | 长截图单边最大 24,000 像素、总计 4,200 万像素 | `Imaging.cs` 常量实查 |

> 说明：以上适配标注均来自本次上传前的源码与配置检查（见 `docs/CHECK_REPORT.md`）。运行效果未在 Windows 实机上由整理者复测，实机验收步骤见文末「手动验收」。

## 反馈与联络 / Feedback & Contact

**欢迎反馈 — 非常欢迎。** 无论是使用问题、Bug、功能建议、兼容性问题（请注明 Windows 版本与显示器 DPI 情况），还是合规 / 侵权 / 权利相关反馈，都可以发邮件：

📧 **tr3ee4@gmail.com**

- 来信请尽量写明：软件版本（v1.0）、Windows 版本、复现步骤；截图问题可附一张示例图（注意先打码隐私内容）。
- 软件内也可以直接联络：设置页有「复制邮箱」按钮和信封按钮（点按直接唤起邮件客户端，收件人已填好 `tr3ee4@gmail.com`）。
- Feedback in English is also welcome at the same address: **tr3ee4@gmail.com**.

---
| 操作 | 用法 |
| --- | --- |
| 区域截图 | 默认 **Ctrl+Alt+A**。松手后拖动选区或八个控点，选「复制」「贴图」「保存」「编辑」或「取消」。双击选区直接复制。按 **C** 复制指针下的 HEX 色值，**Esc** 取消。 |
| 滚动长截图 | 默认 **Ctrl+Alt+L** 开始或完成。框选可滚动内容后点「自动滚屏」，也可逐段手动滚动。滚轮或移动鼠标可接管自动滚屏；在内容区按 **Space** 补拍，用「退回」移除最后一帧；**Esc** 或默认 **Ctrl+Alt+K** 取消。 |
| 剪贴板贴图 | 默认 **Ctrl+Alt+P**，或用托盘「剪贴板贴图」。编辑器的「贴到桌面」或 **Ctrl+D** 则贴出当前编辑图像。 |
| 贴图交互 | 拖动移动，滚轮缩放，**Ctrl+滚轮** 调整透明度，双击重新编辑，右键打开菜单。**Esc** 关闭贴图。 |
| 标注与效果 | 保留箭头、形状、画笔、文字、序号、荧光笔、纯黑遮挡和裁剪。马赛克与模糊可选择矩形或画笔，按住 **Shift** 临时切换。矩形松手后用八控点微调。开始下一框、点空白处、切换工具或按 **Enter** 会应用选区，**Esc** 取消。选区旁也可点 ✓ 或 ✕。画笔在松手时应用。 |
| 大小和强度 | 使用滑块，或在画布中按 **[ / ]**、**Alt+滚轮** 调整。画笔模式下的快捷调节控制画笔半径，强度可通过工具栏滑块设置。 |
| 导出与历史 | **Ctrl+S** 导出 PNG/JPEG，**Ctrl+C** 复制。**Ctrl+Z** 撤销，**Ctrl+Y** 或 **Ctrl+Shift+Z** 重做。**Ctrl+滚轮** 缩放，中键拖动平移，**Ctrl+0** 适合窗口。 |
| 快捷键设置 | 在「设置 → 快捷键」点击胶囊录制。**Esc** 放弃，**Backspace** 或 **Delete** 清除。冲突会在行内显示。预设按区域、长截图、贴图、取消排列，左手用 **Alt+Q/W/E/R**，功能键用 **F1/F2/F3/F4**。 |

滚动截图时建议保持约四分之一的内容重叠。对齐会检测固定顶栏和底栏，并避开左右各约 20 像素的特征采样区域。实时缩略图会在回退时同步刷新。长截图最多单边 24,000 像素、总计 4,200 万像素。

反馈与联络：tr3ee4@gmail.com

© 2026 Joshie. 保留所有权利。

### 免责声明

1. 按原样提供：本软件按“现状”（AS IS）提供，不附带任何明示或暗示的担保，包括但不限于适销性、特定用途适用性或无故障运行的保证。使用本软件所产生的风险由用户自行承担。
2. 本地运行与隐私：本软件核心功能完全在本地运行，不会主动收集、上传或追踪您的截图画面、剪贴板内容或个人隐私数据。
3. 合规使用责任：请妥善保管并合法使用通过本软件截取或编辑的内容。因涉及版权保护、商业机密或他人隐私而引发的任何纠纷与法律责任，均由使用者自行承担。
4. 责任限制：在适用法律允许的最大范围内，开发者不对因使用或无法使用本软件而导致的任何直接、间接、附带或衍生损失承担赔偿责任。
5. 联络与权利反馈：如对本软件有任何疑问、建议或合规/侵权反馈，请发送邮件至：tr3ee4@gmail.com。

## English

A lightweight, restrained native Windows utility for capturing, annotating, and pinning stills on your desktop.

Extract the whole ZIP, then launch `JoshieStill.exe`. Runs on Windows 10 or 11 with .NET Framework 4.7.2 or later. Closing the main window hides it in the tray. Quit the previous build from the tray before upgrading so it releases its global shortcuts.

| Action | Controls |
| --- | --- |
| Capture a region | Default **Ctrl+Alt+A**. Release to adjust the selection with eight handles, then choose Copy, Pin, Save, Edit, or Cancel. Double-click inside the selection to copy it. Press **C** to copy the pointer color as HEX or **Esc** to cancel. |
| Capture scrolling content | Default **Ctrl+Alt+L** to start or finish. Select the content, then choose **Auto Scroll** or scroll manually. Move the pointer or use the wheel to take over. Press **Space** over the capture area for an extra frame. Use **Undo Frame** to drop the latest frame or **Esc** to cancel. |
| Pin from the clipboard | Default **Ctrl+Alt+P** or choose **Pin Clipboard Image** from the tray. **Pin to Desktop** or **Ctrl+D** in the editor pins the current image. |
| Interact with a pin | Drag to move, roll the wheel to resize, use **Ctrl+wheel** to change opacity, double-click to edit, and right-click for the menu. **Esc** closes the pin. |
| Annotate and apply effects | Use arrows, shapes, pen, text, numbering, highlight, solid redaction, or crop. Pixelate and blur offer Rectangle and Brush. Hold **Shift** to swap modes. Adjust a rectangle, then press **Enter** to apply or **Esc** to cancel. Brush strokes apply on release. |
| Adjust size and strength | Use the sliders, **[ / ]**, or **Alt+wheel** over the canvas. The shortcuts adjust radius in Brush mode. Use the toolbar slider to change effect intensity. |
| Export and undo | **Ctrl+S** saves PNG/JPEG. **Ctrl+C** copies. **Ctrl+Z** undoes and **Ctrl+Y** or **Ctrl+Shift+Z** redoes. **Ctrl+wheel** zooms, middle-drag pans, and **Ctrl+0** fits. |
| Record global shortcuts | In **Settings → Shortcuts**, click a capsule and press the shortcut. **Esc** cancels, **Backspace** or **Delete** clears it. The left-hand preset uses **Alt+Q/W/E/R** and the function preset uses **F1/F2/F3/F4**, in action order. |

Aim to retain about a quarter of the previous view when scrolling manually. Alignment detects stationary headers and footers and ignores up to about 20 pixels at each side when sampling features. Undo Frame updates the live preview. The size limit is 24,000 pixels per side and 42 million pixels total.

Contact & Feedback: tr3ee4@gmail.com

© 2026 Joshie. All rights reserved.

### Disclaimer

1. Provided "As Is": This software is provided strictly on an "AS IS" basis without warranties of any kind, express or implied, including but not limited to merchantability, fitness for a particular purpose, or uninterrupted operation. You use this software at your own risk.
2. Local-First & Privacy: Core features run locally on your device. Joshie Still does not collect, upload, or track your captures, clipboard contents, or personal data.
3. User Responsibility: You are solely responsible for how you capture, edit, store, and share content created with this software, including compliance with applicable copyright, confidentiality, and privacy laws.
4. Limitation of Liability: To the maximum extent permitted by applicable law, the author shall not be liable for any direct, indirect, incidental, or consequential damages arising from the use or inability to use this software.
5. Contact & Inquiries: For feedback, support, or legal and rights inquiries, please contact: tr3ee4@gmail.com.

## 构建 / Build

运行 `Build.cmd`，或在命令行运行 `Build.cmd /quiet`。脚本使用 Windows 自带的 .NET Framework C# 编译器和 GDI+，先从路径绘制并生成 `src/JoshieStill.ico`，再输出 `JoshieStill.exe` 及其运行配置。重新编译前请从托盘退出程序。

Run `Build.cmd` or use `Build.cmd /quiet` from a terminal. The script uses the Windows-bundled .NET Framework compiler and GDI+ to regenerate `src/JoshieStill.ico` from the geometric paths, then builds `JoshieStill.exe` and copies its runtime configuration. Quit the running app from the tray before rebuilding.

- `Desktop.cs` / `Editor.cs` / `Imaging.cs` · Capture, editing, and image processing
- `ThemeTokens.cs` / `GlassBackdrop.cs` / `GlassControls.cs` / `TrayMenu.cs` · Theme, composition, and controls
- `BrandMark.cs` · App and tray icons
- `Locale.cs` / `SettingsDialog.cs` · Preferences, bilingual copy, settings, and contact actions
- `Hotkeys.cs` / `HotkeyRecorder.cs` · Global registration, presets, and recording
- `Motion.cs` / `Toast.cs` · Shared animation timing and transient status
- `CaptureSelection.cs` / `ScrollCapture.cs` · Selection tools and scrolling controls
- `EditorEffects.cs` · Brush masks, live effect cache, and sliders
- `PinWindow.cs` · Movable, resizable desktop pins
- `app.manifest` / `app.config` · PerMonitorV2 declaration and WinForms scaling

偏好设置保存在 `HKCU\Software\JoshieStill`。/ Preferences are stored under `HKCU\Software\JoshieStill`.

Windows 11 22H2 及以上的悬浮窗口使用 DWM 背景材质。兼容系统尝试使用亚克力并在拖动时暂停旧版亚克力效果。系统关闭透明效果时使用实色渐变；截图选区胶囊和托盘菜单由应用自行绘制。

Floating windows use the DWM backdrop on Windows 11 22H2 and later. Compatible older systems try legacy acrylic and suspend that effect during window moves. Surfaces fall back to an opaque gradient when transparency is disabled. The selection capsule and tray menu are custom-painted.

## 快捷键存储 / Shortcut storage

`HKCU\Software\JoshieStill\GlobalShortcuts` 是以操作名和键位保存的可读文本。可接受修饰键组合、F1–F12 或 PrintScreen，Windows 保留或占用的组合以实际注册结果为准。应用自动为损坏的配置恢复默认值。

`HKCU\Software\JoshieStill\GlobalShortcuts` stores one named action and shortcut per line. Modifier combinations, F1–F12, and PrintScreen can be recorded, subject to the Windows registration result. The app falls back to the default set if the stored value is invalid.

## 手动验收 / Manual verification

1. 执行 `Build.cmd /quiet`，确认程序、运行配置与七档图标均生成。/ Run `Build.cmd /quiet` and check the executable, runtime config, and seven icon sizes.
2. 在设置中录制 **Ctrl+Shift+F8**，先观察悬停与修饰键回弹，再确认成功提示。用第二项已有的键位制造行内冲突，并测试 **Esc**、清除、三个预设、恢复默认与重启恢复。/ Record a free shortcut. Check hover, modifier bounce, and success feedback. Try an existing binding to see the inline conflict. Test cancel, clear, the presets, reset, and restart persistence.
3. 用一页有固定顶栏的长内容测试自动滚屏、手动接管、**Space**、回退和 **Esc**，再用接近全屏的选区确认内浮控制条。/ Test auto-scroll, manual takeover, Space, undo, and Esc on a page with a sticky header. Repeat with a near-fullscreen selection to check the inset HUD.
4. 测试马赛克和模糊的矩形、画笔、**Shift**、控点、滑块及画布快捷键，比较预览、确认后像素和导出结果。/ Test Rect and Brush for both effects, Shift to swap, handles, sliders and canvas shortcuts, then compare preview, applied pixels, and exports.
5. 使用区域截图五个按钮、双击和 **C** 取色。通过剪贴板贴图测试透明度、右键菜单与双击编辑。/ Exercise the five selection actions, double-click copy, and HEX sampling. Pin from the clipboard and test opacity, the context menu, and double-click editing.
6. 在不同 DPI 的显示器检查窗口和浮层位置。在设置切换深浅主题和语言，检查免责声明、邮箱复制与信封跳转。/ Check window and HUD placement at different DPIs. Test themes, languages, disclaimer scrolling, email copying, and the mail button.
