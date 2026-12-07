# 上传前检查报告 / Pre-upload Check Report

检查日期：2026-12-08 · 检查对象：`JoshieStill_Windows_Upgrade.zip`（25 个文件，约 504 KB 解压前内容 / 215 KB 压缩包）
检查环境：Linux 云主机（仅做静态检查；本项目为 Windows 程序，无法在此编译/运行实测）

## 结论
✅ 可上传。未发现密钥、密码、Token、私钥或 .env 文件；未发现网络上传/遥测代码；无 >10MB 大文件；无 node_modules 等冗余目录。

## 盘点
- 源码：18 个 `.cs` 文件，共约 5,900 行（最大 `Editor.cs` 1,198 行），统一命名空间 `JoshieStill`
- 入口：`JoshieStill.Program.Main`（Desktop.cs）；图标生成器入口 `JoshieStill.IconBuilder`（BrandMark.cs）
- 构建：`Build.cmd` 调用 Windows 自带 `csc.exe` (Framework64 v4.0.30319)，`/platform:anycpu /unsafe /optimize+`，先由源码生成七档图标 `src/JoshieStill.ico`，再产出 `JoshieStill.exe`
- 随附成品：`JoshieStill.exe` 197,120 字节，PE 头 AnyCPU (0x14c)，SHA-256 `a6c5c9fda79ae0fb292436b87214e313d9c2b04d57a3746a19564bbe24e18b78`
  → 按 GitHub 惯例不进源码仓库，改为随 v1.0.0 Release 发布，并附 SHA256SUMS 校验。

## 适配判定（均有源码/配置依据）
- OS：Windows 10 / 11 only — WinForms + P/Invoke (user32/dwmapi/gdi32，分布于 Desktop/GlassBackdrop/ScrollCapture/HotkeyRecorder/BrandMark)，manifest supportedOS 为 Windows 10 GUID
- 运行时：.NET Framework 4.7.2+ — app.config supportedRuntime v4.7.2，Desktop.cs TargetFramework v4.7.2，程序集版本 1.0.0.0
- DPI：PerMonitorV2 — app.manifest + app.config
- 毛玻璃分档：GlassBackdrop.cs 以 RtlGetVersion 取 Build：>=22621 DWM 材质，>=22000 圆角，>=17763 深色标题栏，>=17134 亚克力
- 存储：注册表 HKCU\Software\JoshieStill（偏好与 GlobalShortcuts）
- 隐私：全仓 grep 无 HttpClient/WebClient/Socket/Upload/遥测；仅免责声明文本提及 "does not collect, upload, or track"
- 联络邮箱一致性：README 与 Locale.cs 常量、SettingsDialog 复制/ mailto 逻辑均为 tr3ee4@gmail.com ✔

## 未验证 / 风险提示
- ⚠️ 未在 Windows 实机编译与运行：Build.cmd 与手动验收清单（原 README 文末 6 项）需在 Windows 10/11 上执行后才能声称“已实测”。
- ⚠️ 版权声明为 “© 2026 Joshie. All rights reserved” — 仓库公开 ≠ 开源授权，他人无复制/修改授权；如需开源须另选 LICENSE。
- `unsafe` 代码见于 Imaging.cs / GlassBackdrop.cs（指针处理图像），属正常用法，记录在案。

## 分内容提交划分（本地仓库已按此拆分）
1. `feat(core)` — Desktop / Imaging / CaptureSelection / ScrollCapture / PinWindow
2. `feat(editor)` — Editor / EditorEffects
3. `feat(ui)` — ThemeTokens / GlassBackdrop / GlassControls / TrayMenu / BrandMark / Motion / Toast
4. `feat(settings)` — Locale / SettingsDialog / Hotkeys / HotkeyRecorder
5. `build` — Build.cmd / src/app.config / src/app.manifest / src/JoshieStill.ico
6. `docs` — README / CHANGELOG / docs/CHECK_REPORT / .gitignore
版本标签：`v1.0.0`（对应程序内 v1.0）
