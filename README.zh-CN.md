<div align="center">

# Joshie Still

### 轻量、克制的 Windows 原生毛玻璃截图、拼接与隐私脱敏工具
### *Still Joshie.*

![Version](https://img.shields.io/badge/version-v1.2.0-blue)
![Platform](https://img.shields.io/badge/platform-Windows%2010%20%2F%2011-0078D6)
![Runtime](https://img.shields.io/badge/.NET%20Framework-4.7.2%2B-512BD4)
![Architecture](https://img.shields.io/badge/arch-AnyCPU-lightgrey)
![License](https://img.shields.io/badge/license-MIT-green)
![Language](https://img.shields.io/badge/UI-%E4%B8%AD%E6%96%87%20%2F%20English-green)

[**⬇ 下载 v1.2.0**](https://github.com/tr3ee4/JoshieStill/releases/tag/v1.2.0) · [更新日志](CHANGELOG.md) · [English](README.md) · [反馈](#反馈与联络)

</div>

---

## 说明

**Joshie Still** 是一款只做静帧的 Windows 小工具，专注四件事：**截取**（区域截图 + 滚动长截图）、**轻标注**、**拼接**（四模式拼接工作室）和**脱敏**（离线智能隐私自动打码），做完即走。它常驻系统托盘，全局快捷键随时唤起，全部功能在本地运行。

## v1.2.0 新功能

- **快捷截图栏**：松手选区即预复制画面，可在原处直接使用马赛克、模糊或智能脱敏，再点右侧的人体工学「✓ 完成」钮（或按 Enter）复制最终画面；取消时自动还原你原来的剪贴板内容
- **离线智能自动脱敏**：Windows 自带离线 OCR + 校验和验证（手机号、18 位身份证 ISO 7064 校验位、银行卡 Luhn 校验、邮箱、API 令牌）+ 纯 GDI+ CV 检测（二维码、聊天头像列、设备栏）。识别结果以琥珀色玻璃框呈现，可按类别筛选、一键批量打码
- **拼接工作室**：纵向无缝、横向无缝、等宽纯堆叠（混合分辨率自动缩放、无黑边）、电影字幕拼接四种模式；自动裁除设备栏（状态栏、刘海、任务栏、聊天顶/底栏），预览可拖动接缝圆点做像素级微调
- **首次启动隐私承诺卡**，以及**手动检查更新**（软件唯一的联网功能，见下文）
- **字体设计重构**：拉丁字体 Segoe UI Variable Display/Text；中文字体回退链 PingFang SC → HarmonyOS Sans SC → MiSans → Source Han Sans SC → Microsoft YaHei UI；全文行距统一 1.45 倍

## 适配 / 兼容性

| 维度 | 适配情况 |
|---|---|
| 操作系统 | **Windows 10 / 11**（不支持 macOS / Linux） |
| 运行时 | **.NET Framework 4.7.2 或更新版本** |
| CPU 架构 | AnyCPU（x86 / x64 均可） |
| DPI | PerMonitorV2，多显示器混合 DPI |
| 毛玻璃 | Windows 11 22H2+ 使用 DWM 背景材质；旧系统回退亚克力，透明关闭时回退实色渐变 |
| 语言 | 简体中文 / English，运行时可切换 |
| 数据存储 | 偏好存于注册表 `HKCU\Software\JoshieStill`；图片只保存在你选择的位置 |

## 下载与快速开始

1. 从 [Releases](https://github.com/tr3ee4/JoshieStill/releases/tag/v1.2.0) 下载 `JoshieStill_v1.2.0_win64.zip`，可用 `SHA256SUMS.txt` 校验完整性
2. 完整解压后双击 `JoshieStill.exe` 运行，无需安装
3. 按 `Ctrl+Alt+A` 开始截图；关闭主窗口收进托盘，升级前请先从托盘退出旧版

## 默认快捷键

| 操作 | 快捷键 |
|---|---|
| 区域截图 | `Ctrl+Alt+A` |
| 滚动长截图 | `Ctrl+Alt+L` |
| 剪贴板贴图 | `Ctrl+Alt+P` |
| 取消长截图 | `Ctrl+Alt+K` |

全部快捷键可在「设置 → 快捷键」中重新录制（左手预设 `Alt+Q/W/E/R`，功能键预设 `F1–F4`）。

## 离线与网络隔离声明

核心功能 — 截取、标注、脱敏、拼接与文件保存 — **完全在本地离线运行，与网络彻底隔离**：无账号、无遥测、不上传你的图片、剪贴板或文件路径。**唯一的联网行为**发生在你手动点击「检查更新」时：向 `https://api.github.com/repos/tr3ee4/JoshieStill/releases/latest` 发起一次只读查询（WinHTTP，已禁用 Cookie、重定向与身份认证，不附带任何个人或设备数据）。

## 从源码构建

```powershell
git clone https://github.com/tr3ee4/JoshieStill.git
cd JoshieStill
.\Build.cmd        # 或 Build.cmd /quiet —— 使用 Windows 自带 .NET Framework 编译器，无需 Visual Studio
```

## 架构目录

```
JoshieStill/
├─ Build.cmd                  # 一键构建（生成图标 + csc 编译）
├─ src/
│  ├─ Desktop.cs              # 入口、托盘、主窗口
│  ├─ CaptureSelection.cs     # 区域选区 + 快捷截图栏
│  ├─ CaptureClipboard.cs     # 剪贴板快照 / 预复制 / 还原
│  ├─ ScrollCapture.cs        # 滚动长截图
│  ├─ Editor.cs / EditorChrome.cs / EditorEffects.cs   # 标注编辑器、命令栏、效果
│  ├─ StitchStudio.cs / StitchImaging.cs / StitchPreview.cs  # 拼接工作室、引擎、接缝预览
│  ├─ PrivacyDetector.cs / PrivacyVision.cs / PrivacyReview.cs / PrivacyNotice.cs
│  │                          # 离线 OCR+CV 脱敏、复核界面、隐私承诺卡
│  ├─ UpdateChecker.cs        # 手动检查更新（GitHub Releases API）
│  ├─ GlassControls.cs / GlassBackdrop.cs / ThemeTokens.cs / SecondarySymbols.cs
│  │                          # 毛玻璃控件、主题与字体、矢量图标
│  ├─ Hotkeys.cs / HotkeyRecorder.cs / SettingsDialog.cs / Locale.cs
│  ├─ PinWindow.cs / TrayMenu.cs / BrandMark.cs / Motion.cs / Toast.cs / Imaging.cs
│  ├─ app.manifest / app.config
│  └─ JoshieStill.ico
├─ README.md / README.zh-CN.md / CHANGELOG.md / LICENSE
```

## 后续计划

- **v1.2.1 — 计划于 2026 年 12 月 31 日发布**
- **Android 客户端 — 因测试原因暂缓，预计 2027 年 2 月正式推出**（v1.2.0 不包含）

## 反馈与联络

**欢迎反馈 — 非常欢迎。** Bug、功能建议、兼容性问题（请注明版本 v1.2.0 与 Windows 版本），都可以发邮件：

📧 **tr3ee4@gmail.com**

软件内也可以直接联络：设置页有一键复制邮箱和信封按钮。

## 协议与免责

本软件按 **MIT 协议**发布，见 [LICENSE](LICENSE)。软件按“现状”提供，不附带任何担保；截取、拼接与分享内容引发的版权、保密与隐私责任由使用者自行承担。

© 2026 Joshie
