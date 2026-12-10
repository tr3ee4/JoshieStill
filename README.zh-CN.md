<div align="center">

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/home-hero-dark.png">
  <img src="docs/assets/home-hero-light.png" alt="Joshie Still" width="100%">
</picture>

*轻量、克制的 Windows 原生截图、拼接与隐私脱敏工具。*
*A restrained, native capture, stitching, and privacy redaction tool for Windows.*

</div>

<table align="center">
<tr>
<td align="center"><strong>单文件 EXE</strong><br><sub>免安装便携版</sub></td>
<td align="center"><strong>0 字节</strong><br><sub>网络遥测</sub></td>
<td align="center"><strong>4 种模式</strong><br><sub>像素级拼接</sub></td>
<td align="center"><strong>MIT</strong><br><sub>开源协议</sub></td>
</tr>
</table>

<div align="center">

[下载](#downloads) · [功能](#features) · [快捷键](#hotkeys) · [隐私](#privacy) · [构建](#build) · [联络](#contact)

[English](README.md) · [更新日志](CHANGELOG.md)

</div>

---

<a id="features"></a>

## 功能

<table>
<tr>
<td width="50%" valign="top">

**快捷截图栏**

松手选区即预复制。原处打码、模糊或脱敏，点右侧「✓ 完成」— 或按回车 — 复制最终画面；取消自动还原原剪贴板。按 C 复制指针处颜色的 HEX 值。

Release a selection and the image is instantly ready to paste; finish with the right-side ✓ Done, or cancel to restore your clipboard.

</td>
<td width="50%" valign="top">

**离线智能脱敏**

全本地混合引擎：离线 OCR + 校验和验证（手机号、18 位身份证 ISO 7064、银行卡 Luhn、邮箱、API 令牌），加上二维码、聊天头像、设备栏的 CV 检测。琥珀色确认框按类别筛选，一键批量应用。**零云端上传。**

Fully local OCR + checksum validators + CV detectors. Zero cloud uploads.

</td>
</tr>
<tr>
<td width="50%" valign="top">

**拼接工作室**

**纵向 / 横向无缝**、**等宽纯堆叠**（混合分辨率自动缩放、无黑边）、**电影字幕拼接**。自动裁除设备栏（状态栏、刘海、任务栏、聊天固定栏），接缝可拖动做像素级微调。

Vertical / Horizontal Seamless, Unified-Width Stack, and Movie Subtitle Stitch, with draggable seams.

</td>
<td width="50%" valign="top">

**长截图与贴图**

自动滚屏加手动接管，Space 补拍，可退回帧 — 单边最长 24,000 px、总计 4,200 万像素。截图或剪贴板图片可钉在桌面：缩放、调透明度、双击再编辑。

Auto-scroll with manual takeover; pin captures on the desktop with zoom and opacity controls.

</td>
</tr>
</table>

**标注编辑器** — 箭头、形状、画笔、文字、序号、荧光笔、纯色遮挡与裁剪；矩形与笔刷两种打码、模糊模式，连续笔触、实时预览。分组命令栏、九色 Apple HIG 色盘与校准后的字体栈（HarmonyOS Sans SC → MiSans → Microsoft YaHei UI → PingFang SC → Source Han Sans SC → Segoe UI，1.45 倍行距）。

<a id="gallery"></a>

## 界面一览

<div align="center">

<img src="docs/assets/shots/main-window-zh.png" alt="主窗口（中文）" width="49%"> <img src="docs/assets/shots/main-window-en.png" alt="Main window (English)" width="49%">

<sub>主窗口 — 中文 / English</sub>

<img src="docs/assets/shots/settings-shortcuts-zh.png" alt="快捷键设置（中文）" width="49%"> <img src="docs/assets/shots/settings-shortcuts-en.png" alt="Shortcut settings (English)" width="49%">

<sub>快捷键设置 — 可录制、带预设 / Shortcut settings</sub>

</div>

## 适配

| 维度 | 要求 |
| :--- | :--- |
| 操作系统 | **Windows 10 / 11**（不支持 macOS / Linux） |
| 运行时 | **.NET Framework 4.7.2+** |
| CPU 架构 | AnyCPU（x86 / x64 均可） |
| DPI | PerMonitorV2，多显示器混合 DPI |
| 毛玻璃 | Windows 11 22H2+ 用 DWM 材质；旧系统回退亚克力；透明关闭时回退实色渐变 |
| 语言 | 简体中文 / English，运行时切换 |
| 存储 | 偏好存于注册表 `HKCU\Software\JoshieStill`；图片只保存在你选择的位置 |

<a id="downloads"></a>

## 下载

最新预发布版：**[v1.2.1](https://github.com/tr3ee4/JoshieStill/releases/tag/v1.2.1)** — 下载 `JoshieStill-v1.2.1-win-x64.zip`（或单独的 `JoshieStill.exe`），解压后双击运行，无需安装。稳定版见 [v1.2.0](https://github.com/tr3ee4/JoshieStill/releases/tag/v1.2.0)，附 SHA256SUMS.txt 可校验。

按 **Ctrl+Alt+A** 开始截图；关闭主窗口收进托盘，升级前请先从托盘退出旧版。

<a id="hotkeys"></a>

## 默认快捷键

| 操作 | 快捷键 |
| :--- | :--- |
| 区域截图 | Ctrl+Alt+A |
| 滚动长截图 | Ctrl+Alt+L |
| 拼接工作台 | Ctrl+Alt+S |
| 剪贴板贴图 | Ctrl+Alt+P |
| 取消长截图 | Ctrl+Alt+K |

> 全部快捷键可在「设置 → 快捷键」中重新录制，含左手（Alt+Q/W/E/R/T）与功能键（F1–F5）两套预设。

<a id="privacy"></a>

## 隐私承诺

<div align="center">

**全部功能本地运行 — 无账号、无遥测、不上传任何数据。**

**100% local. No accounts. No telemetry. Nothing leaves your device.**

</div>

核心功能 — 截图、标注、脱敏、拼接与文件保存 — **100% 本地运行，与网络彻底隔离**。导出图片经干净位图逐像素重绘，不携带源 EXIF 信息。唯一联网行为是更新检查：启动后一次静默检查，或手动点击「检查更新」，仅向 https://api.github.com/repos/tr3ee4/JoshieStill/releases/latest 发起一次只读查询（WinHTTP，禁用 Cookie、重定向与认证，不发送任何个人或设备数据）。首次启动会展示隐私承诺卡。

<a id="build"></a>

## 从源码构建

```powershell
git clone https://github.com/tr3ee4/JoshieStill.git
cd JoshieStill
.\Build.cmd        # 或 Build.cmd /quiet — 使用 Windows 自带 .NET Framework csc.exe，无需 Visual Studio
```

<details>
<summary>架构目录</summary>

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

## 后续计划

- **v1.3.0 — 计划 2027 年 2 月 4 日发布**（全端统一版本，v1.3.0-alpha.1 测试中）
- **Android 客户端 — 因测试原因暂缓，预计 2027 年 2 月正式推出**

> **关于 v1.3.0 之后**
>
> v1.3.0 将是 Joshie Still **功能基本完善、整体成型**的定稿版本：框选与滚动截图、拼接、脱敏、贴图与全端统一视觉体系都将在这一版收齐。v1.3.0 发布之后，开发会**暂停较长一段时间**：下一次更新预计**至少在 120–180 天之后**（不早于 2027 年年中），且以维护与兼容为主，不再堆新功能。可以把 v1.3.0 当作长期使用的稳定版。
>
> After v1.3.0 ships, development will pause for an extended period — the next update is expected no sooner than 120–180 days later (mid-2027 at the earliest), focused on maintenance rather than new features. v1.3.0 is the version to settle on for the long term.

<a id="contact"></a>

## 联络与协议

<div align="center">

欢迎反馈 Bug、建议与兼容性问题。
Feedback is very welcome — bugs, suggestions, and compatibility reports.

**[tr3ee4@gmail.com](mailto:tr3ee4@gmail.com)**

本软件按 **MIT 协议**发布（见 [LICENSE](LICENSE)），按"现状"提供，不附带任何担保；截取、拼接与分享内容的版权、保密与隐私责任由使用者自行承担。

*© 2026 Joshie · Still Joshie.*

</div>
