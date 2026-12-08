using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace JoshieStill
{
    internal enum PrivacyCategory { Contact, Identity, Credentials, Visual, Chrome }
    internal enum PrivacyStyle { Mosaic, Blur, Frost, Background }

    internal sealed class PrivacyBox
    {
        internal readonly Rectangle Bounds;
        internal readonly PrivacyCategory Category;
        internal bool Selected = true;
        internal PrivacyBox(Rectangle bounds, PrivacyCategory category) { Bounds = bounds; Category = category; }
    }

    internal sealed class PrivacyReport
    {
        internal readonly List<PrivacyBox> Boxes = new List<PrivacyBox>();
        internal int OcrLanguages;
    }

    internal sealed class OcrToken
    {
        internal readonly string Text;
        internal readonly Rectangle Bounds;
        internal OcrToken(string text, Rectangle bounds) { Text = text; Bounds = bounds; }
    }

    internal static class PrivacyDetector
    {
        private static readonly Regex Id = Pattern(@"(?<![A-Za-z0-9])\d{17}[\dXx](?![A-Za-z0-9])");
        private static readonly Regex Bank = Pattern(@"(?<!\d)(?:\d[ \-]?){15,18}\d(?![ \-]?\d)");
        private static readonly Regex Phone = Pattern(@"(?<!\d)(?:(?:\+?86[ \-]?)?1[3-9]\d(?:[ \-]?\d){8}|0\d{2,3}[ \-]\d{7,8}|\+?\d{1,3}[ \-]\(?\d{2,4}\)?[ \-]\d{3,4}[ \-]\d{4}|\(?\d{3}\)?[ \-]\d{3}[ \-]\d{4})(?![ \-]?\d)");
        private static readonly Regex Email = Pattern(@"(?<![\w.+-])[A-Z0-9][A-Z0-9._%+-]*\s*@\s*[A-Z0-9][A-Z0-9.-]*\s*\.\s*[A-Z]{2,}(?![A-Z])");
        private static readonly Regex Address = Pattern(@"(?<![0-9A-F:.])(?:(?:\d{1,3}\s*\.\s*){3}\d{1,3}|[A-F0-9]{0,4}(?:\s*:\s*[A-F0-9]{0,4}){2,8})(?![0-9A-F:.])");
        private static readonly Regex Mac = Pattern(@"(?<![0-9A-F])(?:[0-9A-F]\s*[0-9A-F]\s*[:-]\s*){5}[0-9A-F]\s*[0-9A-F](?![0-9A-F])");
        private static readonly Regex IpField = Pattern(@"\bIP(?:v[46])?(?:\s+address)?\s*[:=]\s*(?<value>(?:\d\s*){1,3}\s*\.\s*(?:[\d.\s]){3,19})(?![A-Z0-9])");
        private static readonly Regex Credential = Pattern(@"(?<![\w-])(?<value>(?:sk-[A-Z0-9_-]{12,}|ghp_[A-Z0-9]{16,}|AKIA[A-Z0-9]{16}))(?![\w-])|\b(?:Bearer\s+|(?:password|pwd|token|secret|(?:api[ _-]?)?key)\s*[:：=]\s*[""']?)(?<value>[^\s,;""'，；]{3,})");
        private static readonly Regex Chinese = Pattern(@"(?:姓名|收件人|地址|订单号|微信号|手机号)\s*[:：]\s*(?<value>.+?)(?=\s*(?:姓名|收件人|地址|订单号|微信号|手机号)\s*[:：]|$)");

        private static Regex Pattern(string pattern)
        {
            return new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
                TimeSpan.FromMilliseconds(140));
        }

        internal static PrivacyReport Scan(Bitmap bitmap, CancellationToken cancel)
        {
            var result = new PrivacyReport();
            foreach (Rectangle rect in PrivacyVision.Find(bitmap, cancel)) Add(result.Boxes, rect, PrivacyCategory.Visual, bitmap.Size);
            Rectangle content = DeviceChromeDetector.Find(new[] { bitmap })[0];
            if (content.Top > 0) Add(result.Boxes, new Rectangle(0, 0, bitmap.Width, content.Top), PrivacyCategory.Chrome, bitmap.Size);
            if (content.Bottom < bitmap.Height)
                Add(result.Boxes, Rectangle.FromLTRB(0, content.Bottom, bitmap.Width, bitmap.Height), PrivacyCategory.Chrome, bitmap.Size);
            result.OcrLanguages = OfflineOcr.Read(bitmap, cancel, line => DetectLine(line, result.Boxes, bitmap.Size));
            return result;
        }

        internal static bool ValidId(string value)
        {
            if (value.Length != 18) return false;
            int[] weights = { 7, 9, 10, 5, 8, 4, 2, 1, 6, 3, 7, 9, 10, 5, 8, 4, 2 };
            int sum = 0;
            for (int i = 0; i < weights.Length; i++)
            {
                if (value[i] < '0' || value[i] > '9') return false;
                sum += (value[i] - '0') * weights[i];
            }
            return Char.ToUpperInvariant(value[17]) == "10X98765432"[sum % 11];
        }

        internal static bool ValidBank(string text)
        {
            string value = new string(text.Where(c => c >= '0' && c <= '9').ToArray());
            if (value.Length < 16 || value.Length > 19 || value.All(c => c == value[0])) return false;
            int sum = 0;
            bool twice = false;
            for (int i = value.Length - 1; i >= 0; i--)
            {
                int n = (value[i] - '0') * (twice ? 2 : 1);
                sum += n > 9 ? n - 9 : n; twice = !twice;
            }
            return sum % 10 == 0;
        }

        internal static void DetectLine(IList<OcrToken> words, List<PrivacyBox> output, Size image)
        {
            if (words.Count == 0) return;
            var text = new StringBuilder();
            var rectangles = new List<Rectangle>();
            foreach (OcrToken token in words)
            {
                string normalized = token.Text.Normalize(NormalizationForm.FormKC);
                if (text.Length > 0 && !(IsChinese(text[text.Length - 1]) && normalized.Length > 0 && IsChinese(normalized[0])))
                {
                    text.Append(' '); rectangles.Add(Rectangle.Empty);
                }
                for (int i = 0; i < normalized.Length; i++)
                {
                    text.Append(normalized[i]);
                    // Latin values can share an OCR word with their field label.
                    // Keep the whole word box to avoid leaking fragments of variable-width glyphs.
                    rectangles.Add(token.Bounds);
                }
            }
            string line = text.ToString();
            var claimed = new List<Tuple<int, int>>();
            ScanPattern(Credential, "value", PrivacyCategory.Credentials, null, line, rectangles, claimed, output, image);
            ScanPattern(Id, null, PrivacyCategory.Identity, ValidId, line, rectangles, claimed, output, image);
            ScanPattern(Bank, null, PrivacyCategory.Identity, ValidBank, line, rectangles, claimed, output, image);
            ScanPattern(Email, null, PrivacyCategory.Contact, null, line, rectangles, claimed, output, image);
            ScanPattern(Phone, null, PrivacyCategory.Contact, null, line, rectangles, claimed, output, image);
            ScanPattern(Mac, null, PrivacyCategory.Credentials, null, line, rectangles, claimed, output, image);
            ScanPattern(Address, null, PrivacyCategory.Credentials, ValidAddress, line, rectangles, claimed, output, image);
            ScanPattern(IpField, "value", PrivacyCategory.Credentials, PossibleIpField, line, rectangles, claimed, output, image);
            ScanPattern(Chinese, "value", PrivacyCategory.Contact, null, line, rectangles, claimed, output, image);
        }

        private static bool IsChinese(char c) { return c >= '\u3400' && c <= '\u9fff' || c == '：'; }

        private static bool PossibleIpField(string text)
        {
            int digits = text.Count(Char.IsDigit);
            return digits >= 6 && digits <= 12;
        }

        private static bool ValidAddress(string text)
        {
            text = new string(text.Where(c => !Char.IsWhiteSpace(c)).ToArray());
            if (!text.Contains(":"))
            {
                string[] octets = text.Split('.');
                return octets.Length == 4 && octets.All(part => {
                    byte value;
                    return part.Length <= 3 && Byte.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out value);
                });
            }
            string[] halves = text.Split(new[] { "::" }, StringSplitOptions.None);
            if (halves.Length > 2 || text.Length <= 3) return false;
            string[] groups = halves.Where(part => part.Length > 0).SelectMany(part => part.Split(':')).ToArray();
            return (halves.Length == 1 ? groups.Length == 8 : groups.Length < 8) &&
                groups.All(part => part.Length >= 1 && part.Length <= 4 && part.All(Uri.IsHexDigit));
        }

        private static void ScanPattern(Regex regex, string name, PrivacyCategory category, Func<string, bool> valid,
            string line, List<Rectangle> lookup, List<Tuple<int, int>> claimed, List<PrivacyBox> output, Size image)
        {
            try
            {
                foreach (Match hit in regex.Matches(line))
                {
                    Group value = name == null ? hit : hit.Groups[name];
                    int begin = value.Index, end = begin + value.Length;
                    if (value.Length == 0 || (valid != null && !valid(value.Value)) ||
                        claimed.Any(p => p.Item1 <= begin && p.Item2 >= end)) continue;
                    Rectangle rect = Rectangle.Empty;
                    for (int i = begin; i < end; i++)
                        if (!lookup[i].IsEmpty) rect = rect.IsEmpty ? lookup[i] : Rectangle.Union(rect, lookup[i]);
                    if (rect.IsEmpty) continue;
                    rect.Inflate(Math.Max(2, rect.Height / 12), Math.Max(2, rect.Height / 10));
                    Add(output, rect, category, image);
                    claimed.Add(Tuple.Create(begin, end));
                }
            }
            catch (RegexMatchTimeoutException) { }
        }

        private static void Add(List<PrivacyBox> output, Rectangle rect, PrivacyCategory category, Size size)
        {
            rect.Intersect(new Rectangle(Point.Empty, size));
            if (rect.Width < 2 || rect.Height < 2) return;
            foreach (PrivacyBox item in output)
            {
                if (item.Category != category) continue;
                Rectangle overlap = Rectangle.Intersect(item.Bounds, rect);
                double area = Math.Min((double)item.Bounds.Width * item.Bounds.Height, (double)rect.Width * rect.Height);
                if ((double)overlap.Width * overlap.Height / area > .72 && 
                    Math.Abs((double)item.Bounds.Width * item.Bounds.Height - (double)rect.Width * rect.Height) / area < .4) return;
            }
            output.Add(new PrivacyBox(rect, category));
        }
    }

    internal static class OfflineOcr
    {
        private static Type WindowsType(string name) { return Type.GetType(name + ", Windows, ContentType=WindowsRuntime", true); }

        internal static int Read(Bitmap bitmap, CancellationToken cancel, Action<IList<OcrToken>> output)
        {
            int successes = 0;
            try
            {
                Type engine = WindowsType("Windows.Media.Ocr.OcrEngine"), lang = WindowsType("Windows.Globalization.Language");
                Type software = WindowsType("Windows.Graphics.Imaging.SoftwareBitmap");
                var framework = Assembly.Load("System.Runtime.WindowsRuntime, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089");
                var asBuffer = framework.GetType("System.Runtime.InteropServices.WindowsRuntime.WindowsRuntimeBufferExtensions")
                    .GetMethod("AsBuffer", new[] { typeof(byte[]) });
                var taskFactory = framework.GetType("System.WindowsRuntimeSystemExtensions").GetMethods().First(m =>
                    m.Name == "AsTask" && m.IsGenericMethodDefinition && m.GetGenericArguments().Length == 1 &&
                    m.GetParameters().Length == 2 && m.GetParameters()[1].ParameterType == typeof(CancellationToken) &&
                    m.GetParameters()[0].ParameterType.Name == "IAsyncOperation\u00601")
                    .MakeGenericMethod(WindowsType("Windows.Media.Ocr.OcrResult"));
                var pix = Enum.Parse(WindowsType("Windows.Graphics.Imaging.BitmapPixelFormat"), "Bgra8");
                MethodInfo create = software.GetMethods().Single(m => m.Name == "CreateCopyFromBuffer" && m.GetParameters().Length == 4);
                int max = Math.Min(2250, Convert.ToInt32(engine.GetProperty("MaxImageDimension").GetValue(null, null)));
                if (max < 256) return 0;
                MethodInfo recognize = engine.GetMethod("RecognizeAsync");
                foreach (string name in new[] { "zh-CN", "en-US" })
                {
                    cancel.ThrowIfCancellationRequested();
                    try
                    {
                        object reader = engine.GetMethod("TryCreateFromLanguage").Invoke(null, new[] { Activator.CreateInstance(lang, name) });
                        if (reader == null) continue;
                        var lines = new List<IList<OcrToken>>();
                        foreach (Rectangle r in Tiles(bitmap.Size, max))
                        {
                            cancel.ThrowIfCancellationRequested();
                            using (Bitmap area = Imaging.Cut(bitmap, r))
                            {
                                object bytes = asBuffer.Invoke(null, new object[] { Pixels(area) });
                                using (var input = (IDisposable)create.Invoke(null, new[] { bytes, pix, (object)r.Width, r.Height }))
                                {
                                    object async = recognize.Invoke(reader, new[] { input });
                                    Task task = (Task)taskFactory.Invoke(null, new[] { async, (object)cancel });
                                    task.GetAwaiter().GetResult();
                                    object result = task.GetType().GetProperty("Result").GetValue(task, null);
                                    foreach (object line in (IEnumerable)Property(result, "Lines"))
                                    {
                                        var words = new List<OcrToken>();
                                        foreach (object word in (IEnumerable)Property(line, "Words"))
                                        {
                                            object box = Property(word, "BoundingRect");
                                            words.Add(new OcrToken((string)Property(word, "Text"),
                                                new Rectangle(r.X + (int)Math.Floor(Number(box, "X")), r.Y + (int)Math.Floor(Number(box, "Y")),
                                                    (int)Math.Ceiling(Number(box, "Width")), (int)Math.Ceiling(Number(box, "Height")))));
                                        }
                                        lines.Add(words);
                                    }
                                }
                            }
                        }
                        successes++;
                        foreach (var line in lines) output(line);
                    }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception) { cancel.ThrowIfCancellationRequested(); }
                }
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception) { cancel.ThrowIfCancellationRequested(); }
            return successes;
        }

        private static object Property(object value, string name) { return value.GetType().GetProperty(name).GetValue(value, null); }
        private static double Number(object value, string name) { return Convert.ToDouble(Property(value, name)); }

        private static IEnumerable<Rectangle> Tiles(Size image, int max)
        {
            int y = 0;
            while (true)
            {
                int x = 0;
                while (true)
                {
                    var rect = new Rectangle(x, y, Math.Min(max, image.Width - x), Math.Min(max, image.Height - y));
                    yield return rect;
                    if (rect.Right == image.Width) break;
                    x += max - 160;
                }
                if (y + max >= image.Height) break;
                y += max - 160;
            }
        }

        private static byte[] Pixels(Bitmap bitmap)
        {
            var pixels = new byte[bitmap.Width * bitmap.Height * 4];
            BitmapData data = bitmap.LockBits(new Rectangle(Point.Empty, bitmap.Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
            try
            {
                for (int y = 0; y < bitmap.Height; y++)
                    Marshal.Copy(IntPtr.Add(data.Scan0, data.Stride * y), pixels, bitmap.Width * 4 * y, bitmap.Width * 4);
            }
            finally { bitmap.UnlockBits(data); }
            for (int i = 3; i < pixels.Length; i += 4) pixels[i] = 255;
            return pixels;
        }
    }
}
