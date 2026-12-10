using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32.SafeHandles;

namespace JoshieStill
{
    internal static class UpdateChecker
    {
        internal const string RepoOwner = "tr3ee4";
        internal const string RepoName = "JoshieStill";

        private const string Api = "api.github.com";
        private const string GitHub = "github.com";
        private const int MaximumJson = 512 * 1024;
        private const int SetSecurityProtocols = 84, Tls12 = 0x00000800;
        private const int DisableFeature = 63, DisableCookiesRedirectsAuthenticationKeepAlive = 1 | 2 | 4 | 8;
        private const int Direct = 1, Secure = 0x00800000, QueryNumericStatus = 19 | 0x20000000;
        private static bool checking;

        internal sealed class Release
        {
            internal string Tag, Notes;
            internal Uri Page;
            internal Version Number;
        }

        private sealed class HttpHandle : SafeHandleZeroOrMinusOneIsInvalid
        {
            private HttpHandle() : base(true) { }
            protected override bool ReleaseHandle() { return WinHttpCloseHandle(handle); }
        }

        [DllImport("winhttp.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern HttpHandle WinHttpOpen(string agent, int type, string proxy, string bypass, int flags);
        [DllImport("winhttp.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern HttpHandle WinHttpConnect(HttpHandle session, string server, ushort port, int reserved);
        [DllImport("winhttp.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern HttpHandle WinHttpOpenRequest(HttpHandle connection, string verb, string path,
            string version, string referer, IntPtr types, int flags);
        [DllImport("winhttp.dll", SetLastError = true)]
        private static extern bool WinHttpSetOption(HttpHandle handle, int option, ref int value, int length);
        [DllImport("winhttp.dll", SetLastError = true)]
        private static extern bool WinHttpSetTimeouts(HttpHandle session, int resolver, int connect, int send, int receive);
        [DllImport("winhttp.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool WinHttpSendRequest(HttpHandle request, string headers, int length, IntPtr data,
            int dataLength, int total, IntPtr context);
        [DllImport("winhttp.dll", SetLastError = true)]
        private static extern bool WinHttpReceiveResponse(HttpHandle request, IntPtr reserved);
        [DllImport("winhttp.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool WinHttpQueryHeaders(HttpHandle request, int info, string name, out int buffer,
            ref int size, IntPtr index);
        [DllImport("winhttp.dll", SetLastError = true)]
        private static extern bool WinHttpReadData(HttpHandle request, byte[] bytes, int length, out int read);
        [DllImport("winhttp.dll")] private static extern bool WinHttpCloseHandle(IntPtr handle);

        internal static void Check(Form owner) { CheckCore(owner, false); }

        // Startup path: fully silent unless a newer release exists — no toasts, no logging.
        internal static void CheckSilent(Form owner) { CheckCore(owner, true); }

        private static async void CheckCore(Form owner, bool silent)
        {
            if (checking) return;
            string path = ReleasePath(RepoOwner, RepoName);
            if (path == null)
            {
                if (!silent) Toast.ShowAt(owner, L.T("尚未配置 GitHub 更新仓库", "GitHub update repository is not configured"));
                return;
            }
            checking = true;
            if (!silent) Toast.ShowAt(owner, L.T("正在检查更新…", "Checking for updates…"));
            try
            {
                Release release = await Task.Run(() => Parse(Fetch(path), RepoOwner, RepoName));
                var current = new Version(L.AssemblyVersion);
                Form target = owner != null && !owner.IsDisposed && owner.Visible ? owner : null;
                if (release.Number.CompareTo(current) > 0)
                    new UpdateCard(release).Present(target);
                else if (!silent) Toast.ShowAt(target, L.T("当前已是最新版", "You are up to date"));
            }
            catch (Exception)
            {
                // Report the outcome without logging remote responses or network details.
                if (!silent)
                {
                    Form target = owner != null && !owner.IsDisposed ? owner : null;
                    Toast.ShowAt(target, L.T("暂时无法检查更新，请稍后重试", "Update check unavailable. Try again later."));
                }
            }
            finally { checking = false; }
        }

        private static string Fetch(string path)
        {
            using (HttpHandle session = WinHttpOpen("JoshieStill/" + L.Version.Substring(1), Direct, null, null, 0))
            {
                Require(!session.IsInvalid);
                // Set protocols on this isolated session instead of process-wide TLS settings.
                int protocol = Tls12;
                Require(WinHttpSetOption(session, SetSecurityProtocols, ref protocol, sizeof(int)));
                Require(WinHttpSetTimeouts(session, 5000, 5500, 5500, 6500));
                using (HttpHandle connection = WinHttpConnect(session, Api, 443, 0))
                {
                    Require(!connection.IsInvalid);
                    using (HttpHandle request = WinHttpOpenRequest(connection, "GET", path, null, null, IntPtr.Zero, Secure))
                    {
                        Require(!request.IsInvalid);
                        int features = DisableCookiesRedirectsAuthenticationKeepAlive;
                        Require(WinHttpSetOption(request, DisableFeature, ref features, sizeof(int)));
                        Require(WinHttpSendRequest(request, "Accept: application/vnd.github+json\r\n", -1,
                            IntPtr.Zero, 0, 0, IntPtr.Zero));
                        Require(WinHttpReceiveResponse(request, IntPtr.Zero));
                        int length = sizeof(int), status;
                        Require(WinHttpQueryHeaders(request, QueryNumericStatus, null, out status, ref length, IntPtr.Zero));
                        if (status != 200) throw new IOException();
                        using (var payload = new MemoryStream())
                        {
                            var block = new byte[8192];
                            int read;
                            var clock = Stopwatch.StartNew();
                            do
                            {
                                Require(WinHttpReadData(request, block, block.Length, out read));
                                if (payload.Length + read > MaximumJson || clock.ElapsedMilliseconds > 16000)
                                    throw new InvalidDataException();
                                payload.Write(block, 0, read);
                            } while (read != 0);
                            return Encoding.UTF8.GetString(payload.ToArray());
                        }
                    }
                }
            }
        }

        private static void Require(bool status) { if (!status) throw new Win32Exception(); }

        internal static string ReleasePath(string owner, string repo)
        {
            if (!Segment(owner) || !Segment(repo) || owner[0] == '.' || repo == "." || repo == "..") return null;
            return "/repos/" + owner + "/" + repo + "/releases/latest";
        }

        private static bool Segment(string value)
        {
            if (String.IsNullOrEmpty(value) || value.Length > 100) return false;
            foreach (char c in value)
                if (!(c >= '0' && c <= '9' || c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c == '_' || c == '-' || c == '.'))
                    return false;
            return true;
        }

        internal static Release Parse(string payload, string owner, string repo)
        {
            if (ReleasePath(owner, repo) == null) throw new InvalidDataException();
            var json = new JavaScriptSerializer { MaxJsonLength = MaximumJson, RecursionLimit = 24 };
            var data = json.Deserialize<Dictionary<string, object>>(payload);
            string tag = Read(data, "tag_name");
            string text = tag.StartsWith("v", StringComparison.OrdinalIgnoreCase) ? tag.Substring(1) : tag;
            Version number;
            if (!Segment(tag) || !Version.TryParse(text, out number)) throw new InvalidDataException();
            Uri link;
            string expected = "/" + owner + "/" + repo + "/releases/tag/" + tag;
            string main = "/" + owner + "/" + repo + "/releases";
            if (!Uri.TryCreate(Read(data, "html_url"), UriKind.Absolute, out link) ||
                link.Scheme != Uri.UriSchemeHttps || link.IdnHost != GitHub || link.Port != 443 ||
                link.UserInfo.Length != 0 || link.Query.Length != 0 || link.Fragment.Length != 0 ||
                !link.AbsolutePath.Equals(expected, StringComparison.Ordinal) &&
                !link.AbsolutePath.Equals(main, StringComparison.Ordinal))
                throw new InvalidDataException();
            string notes = Read(data, "body");
            var brief = new StringBuilder();
            bool space = false;
            foreach (char c in notes)
            {
                if (Char.IsControl(c) || Char.IsWhiteSpace(c)) { space = brief.Length > 0; continue; }
                if (Char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.Format) continue;
                if (space) brief.Append(' ');
                space = false;
                brief.Append(c);
                if (brief.Length >= 260 && !Char.IsHighSurrogate(c)) { brief.Append('…'); break; }
            }
            return new Release { Tag = tag, Notes = brief.ToString(), Page = link, Number =
                new Version(number.Major, number.Minor, Math.Max(0, number.Build), Math.Max(0, number.Revision)) };
        }

        private static string Read(Dictionary<string, object> data, string key)
        {
            object value;
            return data != null && data.TryGetValue(key, out value) ? value as string ?? "" : "";
        }

        private sealed class UpdateCard : GlassWindow
        {
            private readonly Release release;
            private readonly GlassButton download, close;

            internal UpdateCard(Release release) : base(24)
            {
                this.release = release;
                download = Look.Button(() => L.T("前往 GitHub 下载", "Download on GitHub"), delegate {
                    try { Process.Start(new ProcessStartInfo(release.Page.AbsoluteUri) { UseShellExecute = true }); Close(); }
                    catch (Exception e) { Look.Error(this, L.T("无法打开浏览器", "Could not open browser"), e); }
                }, true);
                close = Look.Button(() => L.Close, delegate { Close(); }, false);
                Controls.Add(download); Controls.Add(close);
                Look.Bind(this, () => { Text = L.T("发现新版本", "Update available"); Invalidate(true); });
            }

            internal void Present(Form owner)
            {
                OpenAt(new Size(465, 260), Screen.FromPoint(Cursor.Position).WorkingArea, null);
                if (owner != null) Show(owner);
                else { ShowInTaskbar = true; Show(); }
            }

            protected override void MeasureLayout()
            {
                Place(download, 221, 205, 221, 33);
                Place(close, 24, 205, 86, 33);
                download.Font = close.Font = Look.Font(13, Dpi, true, false);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                TextRenderer.DrawText(e.Graphics, Text + " · " + release.Tag, Look.Font(22, Dpi, true, false),
                    new Rectangle(S(24), S(21), S(417), S(36)), Theme.Text,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(e.Graphics, release.Notes.Length == 0 ?
                    L.T("完整发布说明可在 GitHub 查看。", "See GitHub for the full release notes.") : release.Notes,
                    Look.Font(13, Dpi, false, false), new Rectangle(S(24), S(69), S(417), S(118)), Theme.Text,
                    TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            }

            protected override bool ProcessCmdKey(ref Message msg, Keys key)
            {
                if (key == Keys.Escape) { Close(); return true; }
                return base.ProcessCmdKey(ref msg, key);
            }
        }
    }
}
