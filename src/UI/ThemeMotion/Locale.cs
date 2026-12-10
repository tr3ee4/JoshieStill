using System;
using System.Globalization;
using System.Security;
using Microsoft.Win32;

namespace JoshieStill
{
    internal static class Preferences
    {
        internal const string Store = @"Software\JoshieStill";
        internal static event EventHandler Changed;
        internal static event Action<Exception> SaveFailed;
        internal static string Language { get; private set; }
        internal static string Theme { get; private set; }
        internal static bool PrivacyAcknowledged { get; private set; }

        internal static void Load()
        {
            Language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh" ? "zh-CN" : "en-US";
            Theme = "system";
            PrivacyAcknowledged = false;
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(Store))
                {
                    if (key == null) return;
                    PrivacyAcknowledged = String.Equals(key.GetValue("PrivacyAcknowledged") as string, "1", StringComparison.Ordinal);
                    string language = key.GetValue("Language") as string;
                    string theme = key.GetValue("Theme") as string;
                    if (language == "zh-CN" || language == "en-US") Language = language;
                    if (theme == "dark" || theme == "light" || theme == "system") Theme = theme;
                }
            }
            catch (UnauthorizedAccessException) { }
            catch (SecurityException) { }
            catch (System.IO.IOException) { }
        }

        internal static void SetLanguage(string language)
        {
            if (Language == language) return;
            Language = language;
            Save("Language", language);
            Refresh();
        }

        internal static void SetTheme(string theme)
        {
            if (Theme == theme) return;
            Theme = theme;
            Save("Theme", theme);
            Refresh();
        }

        internal static void Refresh()
        {
            JoshieStill.Theme.Refresh();
            var handler = Changed;
            if (handler != null) handler(null, EventArgs.Empty);
        }

        internal static bool AcknowledgePrivacy()
        {
            if (PrivacyAcknowledged) return true;
            PrivacyAcknowledged = Save("PrivacyAcknowledged", "1");
            return PrivacyAcknowledged;
        }

        private static bool Save(string key, string value)
        {
            try
            {
                using (var settings = Registry.CurrentUser.CreateSubKey(Store))
                    settings.SetValue(key, value, RegistryValueKind.String);
                return true;
            }
            catch (UnauthorizedAccessException error) { ReportSaveFailure(error); }
            catch (SecurityException error) { ReportSaveFailure(error); }
            catch (System.IO.IOException error) { ReportSaveFailure(error); }
            return false;
        }

        private static void ReportSaveFailure(Exception error)
        {
            var handler = SaveFailed;
            if (handler != null) handler(error);
        }
    }

    internal static class L
    {
        internal const string AssemblyVersion = "1.2.1.0";
        internal const string Version = "v1.2.1";
        internal static string Stitch { get { return T("图片拼接", "Stitch Studio"); } }
        internal static string Redact { get { return T("智能脱敏", "Auto Redact"); } }
        internal const string Brand = "Joshie Still";
        internal const string Email = "tr3ee4@gmail.com";
        internal static string CheckUpdates { get { return T("检查更新", "Check for Updates"); } }
        internal static string PrivacyBadge { get { return T("100% 本地离线 · 隐私隔离", "100% local · Privacy isolated"); } }
        internal static string PrivacyPromise
        {
            get
            {
                return T("本地运行 · 绝不上传您的隐私。Joshie Still 的截屏、标注、智能脱敏、长图拼接与文件保存均 100% 在您的设备本地完成，核心功能与本地文件目录彻底与网络隔离。本软件不收集任何账号信息、设备标识、剪贴板记录或图片内容，亦无任何后台统计与遥测。唯一联网行为仅发生在您手动点击「检查更新」时，向 GitHub 官方代码仓库发起一次只读版本查询，不附带任何个人或本地数据。",
                    "Local-First · Zero Privacy Uploads. All capturing, annotation, smart redaction, stitching, and file saving in Joshie Still run 100% locally on your device. Core workflows and local storage are strictly isolated from the network—zero telemetry, zero analytics, and zero uploads of your screenshots, clipboard, or file paths. The only network access occurs solely when you manually click \"Check for Updates\" to run a read-only version query against the official GitHub repository, transmitting no personal or device data.");
            }
        }
        internal static bool Chinese { get { return Preferences.Language == "zh-CN"; } }
        internal static string T(string zh, string en) { return Chinese ? zh : en; }
        private static readonly string[] ColorsZh =
        {
            "珊瑚红", "活力橙", "琥珀黄", "翡翠绿", "清透青", "系统蓝", "鸢尾紫", "炭墨黑", "纯净白"
        };

        private static readonly string[] ColorsEn =
        {
            "Coral Red", "Vibrant Orange", "Amber Yellow", "Jade Green", "Clear Cyan",
            "System Blue", "Iris Purple", "Charcoal Black", "Pure White"
        };

        internal static string AnnotationColorName(int index) { return (Chinese ? ColorsZh : ColorsEn)[index]; }

        internal static string About { get { return T("关于", "About"); } }
        internal static string Disclaimer { get { return T("免责声明", "Disclaimer"); } }
        internal static string Cancel { get { return T("取消", "Cancel"); } }
        internal static string Close { get { return T("关闭", "Close"); } }
        internal static string Open { get { return T("打开图片", "Open Image"); } }
        internal static string Contact { get { return T("反馈与联络：tr3ee4@gmail.com", "Contact & Feedback: tr3ee4@gmail.com"); } }
        internal static string Description
        {
            get { return T("轻量、克制的 Windows 原生静帧工具。专注于纯粹的截取、轻标注与桌面悬浮定格体验。",
                "A lightweight, restrained native Windows utility for capturing, annotating, and pinning stills on your desktop."); }
        }
        internal static string Copyright
        {
            get { return T("© 2026 Joshie. 保留所有权利。", "© 2026 Joshie. All rights reserved."); }
        }

        internal static string[] Terms
        {
            get
            {
                if (Chinese) return new[] {
                    "按原样提供：本软件按“现状”（AS IS）提供，不附带任何明示或暗示的担保，包括但不限于适销性、特定用途适用性或无故障运行的保证。使用本软件所产生的风险由用户自行承担。",
                    "本地运行与隐私：本软件核心功能完全在本地运行，不会主动收集、上传或追踪您的截图画面、剪贴板内容或个人隐私数据。",
                    "合规使用责任：请妥善保管并合法使用通过本软件截取或编辑的内容。因涉及版权保护、商业机密或他人隐私而引发的任何纠纷与法律责任，均由使用者自行承担。",
                    "责任限制：在适用法律允许的最大范围内，开发者不对因使用或无法使用本软件而导致的任何直接、间接、附带或衍生损失承担赔偿责任。",
                    "联络与权利反馈：如对本软件有任何疑问、建议或合规/侵权反馈，请发送邮件至：tr3ee4@gmail.com。"
                };
                return new[] {
                    "Provided \"As Is\": This software is provided strictly on an \"AS IS\" basis without warranties of any kind, express or implied, including but not limited to merchantability, fitness for a particular purpose, or uninterrupted operation. You use this software at your own risk.",
                    "Local-First & Privacy: Core features run locally on your device. Joshie Still does not collect, upload, or track your captures, clipboard contents, or personal data.",
                    "User Responsibility: You are solely responsible for how you capture, edit, store, and share content created with this software, including compliance with applicable copyright, confidentiality, and privacy laws.",
                    "Limitation of Liability: To the maximum extent permitted by applicable law, the author shall not be liable for any direct, indirect, incidental, or consequential damages arising from the use or inability to use this software.",
                    "Contact & Inquiries: For feedback, support, or legal and rights inquiries, please contact: tr3ee4@gmail.com."
                };
            }
        }
    }
}
