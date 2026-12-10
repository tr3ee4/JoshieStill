<div align="center">

<img src="docs/assets/banner.svg" alt="Joshie Still — 截图 · 拼接 · 脱敏" width="100%">

*轻量、克制的 Windows 原生毛玻璃截图、拼接与隐私脱敏工具。*
*A restrained, native frosted-glass capture, stitching, and privacy redaction tool for Windows.*

![Release](https://img.shields.io/github/v/release/tr3ee4/JoshieStill) ![Downloads](https://img.shields.io/github/downloads/tr3ee4/JoshieStill/total) ![Stars](https://img.shields.io/github/stars/tr3ee4/JoshieStill) ![License](https://img.shields.io/github/license/tr3ee4/JoshieStill) ![Platform](https://img.shields.io/badge/platform-Windows%2010%20%2F%2011-0078D6) ![Runtime](https://img.shields.io/badge/.NET%20Framework-4.7.2%2B-512BD4)

<a href="https://github.com/tr3ee4/JoshieStill/releases/tag/v1.2.0"><img src="https://img.shields.io/badge/⬇_下载-v1.2.0_Windows_版-2ea44f?style=for-the-badge" alt="下载 v1.2.0 Windows 版"></a>

**[功能](#features)** ｜ **[下载](#downloads)** ｜ **[快捷键](#hotkeys)** ｜ **[隐私](#privacy)** ｜ **[构建](#build)** ｜ **[联络](#contact)**

[English README.md](README.md) · [更新日志 Changelog](CHANGELOG.md)

</div>

<a id="features"></a>

## ✨ 功能 / Features

<table>
<tr>
<td width="50%" valign="top">

**⌁ 快捷截图栏 — Quick Capture Bar**

松手选区即预复制画面，可在原处直接使用马赛克、模糊或智能脱敏，再点右侧的人体工学「✓ 完成」钮（或按 Enter）复制最终画面；取消时自动还原你原来的剪贴板内容。按 C 可复制指针下的 HEX 色值。

Release a selection and the image is instantly ready to paste — redact in place, hit ✓ Done, cancelling restores your clipboard.

</td>
<td width="50%" valign="top">

**🛡 离线智能自动脱敏 — Offline Auto-Redaction**

全本地混合引擎：Windows 自带离线 OCR + 校验和验证（手机号、18 位身份证 ISO 7064、银行卡 Luhn、邮箱、API 令牌）+ 纯 GDI+/LockBits CV 检测（二维码、聊天头像列、设备栏）。琥珀色玻璃确认框可按类别筛选、一键批量应用。

Fully local OCR + checksum validators + CV detectors. Zero cloud uploads.

</td>
</tr>
<tr>
<td width="50%" valign="top">

**🧩 拼接工作室 — Stitching Studio**

**纵向无缝 / 横向无缝**、**等宽纯堆叠**（混合分辨率自动缩放、无黑边）、**电影字幕拼接**。自动裁除设备栏（状态栏、刘海、任务栏、聊天顶/底栏），预览可拖动接缝圆点做像素级微调。

Vertical / Horizontal Seamless, Unified-Width Pure Stack, Movie Subtitle Stitch — with auto chrome trimming and draggable seams.

</td>
<td width="50%" valign="top">

**🖼 滚动长截图与贴图 — Scrolling & Pinning**

自动滚屏 + 手动接管，Space 补拍、可退回帧；单边最高 24,000 像素、总计 4,200 万像素。截图或剪贴板图像可钉在桌面：缩放、调透明度、双击再编辑。

Auto-scroll with manual takeover and frame undo, up to 24,000 px per side / 42 MP total. Pin stills on your desktop.

</td>
</tr>
</table>

**标注编辑器 — Annotation Editor**：箭头、形状、画笔、文字、序号、荧光笔、纯黑遮挡与裁剪；马赛克与模糊支持矩形/画笔双模式、连续画笔与实时预览。分组命令栏、九色标注色盘、重构的字体排印（Segoe UI Variable + 中文字体回退链、1.45 倍行距）。

## 界面一览 / Screenshots

<div align="center">

<img src="docs/assets/shots/main-window-zh.png" alt="主窗口（中文）" width="49%"> <img src="docs/assets/shots/main-window-en.png" alt="Main window (English)" width="49%">

<sub>主窗口 — 中文 / English</sub>

<img src="docs/assets/shots/settings-shortcuts-zh.png" alt="快捷键设置（中文）" width="49%"> <img src="docs/assets/shots/settings-shortcuts-en.png" alt="Shortcut settings (English)" width="49%">

<sub>快捷键设置 — 可录制、带预设 / Shortcut settings — recordable hotkeys with presets</sub>

</div>

## 适配 / Compatibility

| 维度 / Aspect | 要求 / Requirement |
| :--- | :--- |
| 操作系统 | **Windows 10 / 11**（不支持 macOS / Linux） |
| 运行时 | **.NET Framework 4.7.2 或更新版本** |
| CPU 架构 | AnyCPU（x86 / x64 均可） |
| DPI | PerMonitorV2，多显示器混合 DPI |
| 毛玻璃 | Windows 11 22H2+ 用 DWM 材质；旧系统回退亚克力；透明关闭时回退实色渐变 |
| 语言 | 简体中文 / English，运行时切换 |
| 存储 | 偏好存于注册表 HKCU\Software\JoshieStill；图片只保存在你选择的位置 |

<a id="downloads"></a>

## ⬇ 下载与快速开始 / Downloads

1. 从 [Releases](https://github.com/tr3ee4/JoshieStill/releases/tag/v1.2.0) 下载 **JoshieStill_v1.2.0_win64.zip**，可用 SHA256SUMS.txt 校验完整性
2. 完整解压后双击 **JoshieStill.exe** 运行，无需安装
3. 按 **Ctrl+Alt+A** 开始截图；关闭主窗口收进托盘，升级前请先从托盘退出旧版

<a id="hotkeys"></a>

## ⌨ 默认快捷键 / Hotkeys

| 操作 / Action | 快捷键 / Shortcut |
| :--- | :--- |
| 区域截图 | Ctrl+Alt+A |
| 滚动长截图 | Ctrl+Alt+L |
| 剪贴板贴图 | Ctrl+Alt+P |
| 取消长截图 | Ctrl+Alt+K |

> 全部快捷键可在「设置 → 快捷键」中重新录制，含左手（Alt+Q/W/E/R）与功能键（F1–F4）两套预设。
> All hotkeys can be re-recorded in Settings → Shortcuts.

<a id="privacy"></a>

## 🔐 隐私承诺 / Privacy

<div align="center">

**全部功能本地运行 — 无账号、无遥测、不上传任何数据。**

**100% local. No accounts. No telemetry. Nothing leaves your device.**

</div>

核心功能 — 截取、标注、脱敏、拼接与文件保存 — **完全在本地离线运行，与网络彻底隔离**。**唯一的联网行为**发生在你手动点击「检查更新」时：向 https://api.github.com/repos/tr3ee4/JoshieStill/releases/latest 发起一次只读查询（WinHTTP，已禁用 Cookie、重定向与身份认证，不附带任何个人或设备数据）。首次启动会展示隐私承诺卡。

<a id="build"></a>

## 🛠 从源码构建 / Build

```powershell
git clone https://github.com/tr3ee4/JoshieStill.git
cd JoshieStill
.\Build.cmd        # 或 Build.cmd /quiet —— 使用 Windows 自带 .NET Framework 编译器，无需 Visual Studio
```

<details>
<summary><b>架构目录 / Architecture（点击展开）</b></summary>

```
JoshieStill/
├─ Build.cmd                  # 一键构建（生成图标 + csc 编译）
├─ src/
│  ├─ Core/Capture/           # 区域选区 · 滚动长截图 · 剪贴板 · 图像基础
│  ├─ Core/StitchRedact/      # 拼接引擎 · 离线脱敏检测 · CV 检测 · 效果引擎
│  ├─ UI/ThemeMotion/         # 主题令牌 · 毛玻璃 · 控件 · 动效 · 矢量图标 · 双语
│  ├─ UI/Views/               # 主窗口 · 编辑器 · 拼接工作室 · 贴图 · 托盘 · 设置 …
│  ├─ Services/               # 全局快捷键 · 检查更新
│  ├─ Assets/                 # BrandMark（图标生成器）· JoshieStill.ico
│  ├─ app.manifest / app.config
├─ README.md / README.zh-CN.md / CHANGELOG.md / LICENSE
```

</details>

## 后续计划 / Roadmap

- **v1.3.0 — 计划 2027 年 2 月 4 日发布**（全端统一版本，v1.3.0-alpha.1 测试中）
- **Android 客户端 — 因测试原因暂缓，预计 2027 年 2 月正式推出**

> **关于 v1.3.0 之后**
>
> v1.3.0 将是 Joshie Still **功能基本完善、整体成型**的定稿版本：框选与滚动截图、拼接、脱敏、贴图与全端统一视觉体系都将在这一版收齐。v1.3.0 发布之后，开发会**暂停较长一段时间**：下一次更新预计**至少在 120–180 天之后**（不早于 2027 年年中），且以维护与兼容为主，不再堆新功能。可以把 v1.3.0 当作长期使用的稳定版。
>
> After v1.3.0 ships, development will pause for an extended period — the next update is expected no sooner than 120–180 days later (mid-2027 at the earliest), focused on maintenance rather than new features. v1.3.0 is the version to settle on for the long term.

<a id="contact"></a>

## 📬 联络与协议 / Contact

<div align="center">

**欢迎反馈 — 非常欢迎。Bug、建议与兼容性问题都可以发邮件**

📧 **[tr3ee4@gmail.com](mailto:tr3ee4@gmail.com)** · 请注明版本 v1.2.0

本软件按 **MIT 协议**发布，见 [LICENSE](LICENSE)。按“现状”提供，不附带任何担保；截取、拼接与分享内容的版权、保密与隐私责任由使用者自行承担。

*© 2026 Joshie · Still Joshie.*

</div>
