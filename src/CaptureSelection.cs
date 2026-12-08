using System;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace JoshieStill
{
    internal enum CaptureAction { Edit, Copy, Pin, Save }

    internal static class SizeHandles
    {
        internal static Point[] Points(Rectangle r)
        {
            int x = r.Left + r.Width / 2, y = r.Top + r.Height / 2;
            return new[] { r.Location, new Point(x, r.Top), new Point(r.Right, r.Top),
                new Point(r.Right, y), new Point(r.Right, r.Bottom), new Point(x, r.Bottom),
                new Point(r.Left, r.Bottom), new Point(r.Left, y) };
        }

        internal static int Hit(Rectangle r, Point point, int range)
        {
            Point[] points = Points(r);
            for (int i = 0; i < points.Length; i++)
                if (Math.Abs(point.X - points[i].X) <= range && Math.Abs(point.Y - points[i].Y) <= range) return i;
            return -1;
        }

        internal static Cursor CursorFor(int handle)
        {
            switch (handle)
            {
                case 0: case 4: return Cursors.SizeNWSE;
                case 2: case 6: return Cursors.SizeNESW;
                case 1: case 5: return Cursors.SizeNS;
                case 3: case 7: return Cursors.SizeWE;
                default: return Cursors.Cross;
            }
        }

        internal static Rectangle Resize(Rectangle r, int handle, Point point, Rectangle limit, Size min)
        {
            int l = r.Left, t = r.Top, right = r.Right, bottom = r.Bottom;
            if (handle == 0 || handle == 6 || handle == 7) l = Math.Min(right - min.Width, Math.Max(limit.Left, point.X));
            if (handle == 0 || handle == 1 || handle == 2) t = Math.Min(bottom - min.Height, Math.Max(limit.Top, point.Y));
            if (handle == 2 || handle == 3 || handle == 4) right = Math.Max(l + min.Width, Math.Min(limit.Right, point.X));
            if (handle == 4 || handle == 5 || handle == 6) bottom = Math.Max(t + min.Height, Math.Min(limit.Bottom, point.Y));
            return Rectangle.FromLTRB(l, t, right, bottom);
        }

        internal static void Draw(Graphics g, Rectangle r, float scale)
        {
            float d = Math.Max(4, 6 * scale);
            foreach (Point point in Points(r))
            {
                var rect = new RectangleF(point.X - d / 2, point.Y - d / 2, d, d);
                using (var border = new Pen(Theme.Accent, Math.Max(1F, scale)))
                {
                    g.FillEllipse(Brushes.White, rect);
                    g.DrawEllipse(border, rect);
                }
            }
        }
    }

    internal sealed class RegionSelector : Form
    {
        private readonly Bitmap desktop;
        private readonly Rectangle screenBounds;
        private readonly bool longMode;
        private readonly QuickBar bar, options;
        private readonly GlassButton mosaic, blur, smart, undo, pin, save, edit, dismiss, done, apply;
        private readonly EffectModeSwitch mode;
        private readonly GlassSlider strength;
        private readonly GlassHints hints = new GlassHints();
        private readonly EffectCache cache = new EffectCache();
        private readonly Motion reveal = new Motion(), finishGlow = new Motion();
        private CaptureClipboard clipboard;
        private ImageDocument document;
        private Mark gesture;
        private List<PrivacyBox> candidates;
        private CancellationTokenSource scan;
        private Point start, pointer, lastClick;
        private Rectangle before, renderedSelection;
        private int handle = -1, lastClickTime = Int32.MinValue, brushRadius = 24;
        private int mosaicSize = 16, blurSize = 8;
        private bool moving, finalized, brush = true, copied, committed, cleaned;
        private float optionsProgress;
        private string status;
        private Tool? tool;
        internal Rectangle Selection { get; private set; }
        internal CaptureAction Action { get; private set; }

        internal RegionSelector(Bitmap desktop, Rectangle screenBounds, bool longMode)
        {
            this.desktop = desktop;
            this.screenBounds = screenBounds;
            this.longMode = longMode;
            TopMost = true;
            KeyPreview = true;
            ShowInTaskbar = false;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque, true);
            Bounds = screenBounds;
            Cursor = Cursors.Cross;
            bar = new QuickBar(true);
            options = new QuickBar(false);
            mosaic = Add(bar, "MosaicSmall", () => L.T("马赛克", "Mosaic"), () => Select(Tool.Mosaic), "M");
            blur = Add(bar, "BlurSmall", () => L.T("模糊", "Blur"), () => Select(Tool.Blur), "B");
            smart = Add(bar, "Privacy", () => L.Redact, Smart);
            undo = Add(bar, "Undo", () => L.T("撤销", "Undo"), Undo, "Ctrl+Z");
            pin = Add(bar, "Pin", () => L.T("贴图", "Pin"), () => Finish(CaptureAction.Pin));
            save = Add(bar, "SaveSmall", () => L.T("保存", "Save"), () => Finish(CaptureAction.Save));
            edit = Add(bar, "Edit", () => L.T("完整编辑", "Full editor"), () => Finish(CaptureAction.Edit));
            dismiss = Add(bar, "Dismiss", () => L.Cancel, CancelCapture, "Esc");
            done = Add(bar, "Apply", () => L.T("完成并复制", "Finish and copy"), () => Finish(CaptureAction.Copy), "Enter");
            done.Round = true;
            Look.Bind(done, () => done.Text = L.T("完成", "Done"));
            mode = new EffectModeSwitch(value => { brush = value; mode.SetBrush(value); Invalidate(Selection); });
            mode.SetBrush(brush);
            strength = new GlassSlider();
            strength.Changed += delegate {
                if (tool == Tool.Mosaic) mosaicSize = strength.Value;
                if (tool == Tool.Blur) blurSize = strength.Value;
                if (gesture != null) gesture.Size = strength.Value;
                Invalidate(Selection);
            };
            hints.Add(strength, () => L.T("效果强度", "Effect strength"), "[ / ]");
            apply = Add(options, "Apply", () => L.T("应用选中的候选框", "Apply selected detections"), ApplyCandidates);
            Look.Bind(apply, () => apply.Text = L.T("应用脱敏", "Apply redactions"));
            options.Controls.Add(mode);
            options.Controls.Add(strength);
            Controls.Add(bar);
            Controls.Add(options);
        }

        private GlassButton Add(QuickBar parent, string icon, Func<string> label, Action click, string shortcut = "")
        {
            var button = Look.Button("", delegate { click(); }, false);
            button.AutoSize = false;
            button.EditorStyle = true;
            if (icon == "Undo" || icon == "Pin") button.Glyph = icon;
            else button.MiniGlyph = icon;
            button.Quiet = true;
            Look.Bind(button, () => button.AccessibleName = label());
            hints.Add(button, label, shortcut);
            parent.Controls.Add(button);
            return button;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Bounds = screenBounds;
            if (!longMode && clipboard == null) clipboard = new CaptureClipboard(Handle);
            Activate();
        }

        internal Bitmap TakeImage()
        {
            return document == null ? Imaging.Cut(desktop, Selection) :
                Imaging.Cut(document.Current, new Rectangle(Point.Empty, document.Current.Size));
        }

        private void Publish()
        {
            if (clipboard == null) clipboard = new CaptureClipboard(Handle);
            clipboard.Image(document.Current);
            copied = true;
            status = null;
        }

        private void TryPublish()
        {
            try { Publish(); }
            catch (Exception)
            {
                copied = false;
                status = L.T("剪贴板忙 · 完成时重试", "Clipboard busy · Done retries");
            }
        }

        private void Finish(CaptureAction action)
        {
            if (!finalized || document == null || scan != null) return;
            if (candidates != null && !AcceptCandidates()) return;
            try
            {
                // Route the edited version to the clipboard before any exit can expose the raw pre-copy.
                if (document.CanUndo || !copied || !clipboard.OwnsCurrent && action == CaptureAction.Copy)
                    Publish();
            }
            catch (Exception)
            {
                status = L.T("剪贴板忙 · 请重试完成", "Clipboard busy · Try Done again");
                Invalidate();
                return;
            }
            committed = true;
            Action = action;
            DialogResult = DialogResult.OK;
        }

        private void CancelCapture()
        {
            bool restored = RestoreClipboard();
            DialogResult = DialogResult.Cancel;
            if (!restored) Toast.ShowAt(null, L.T("无法还原原剪贴板。", "Could not restore the previous clipboard."));
        }

        private bool RestoreClipboard()
        {
            if (clipboard == null) return true;
            bool success = committed || clipboard.Rollback();
            clipboard.Dispose();
            clipboard = null;
            return success;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            RestoreClipboard();
            base.OnFormClosing(e);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape) { CancelCapture(); return true; }
            if (keyData == Keys.Enter && finalized) { Finish(CaptureAction.Copy); return true; }
            if (keyData == (Keys.Control | Keys.C) && finalized) { Finish(CaptureAction.Copy); return true; }
            if (keyData == (Keys.Control | Keys.Z) && finalized) { Undo(); return true; }
            if (keyData == Keys.M && finalized) { Select(Tool.Mosaic); return true; }
            if (keyData == Keys.B && finalized) { Select(Tool.Blur); return true; }
            if (keyData == Keys.OemOpenBrackets || keyData == Keys.OemCloseBrackets)
            {
                if (tool != null) Adjust(keyData == Keys.OemOpenBrackets ? -1 : 1);
                return tool != null || base.ProcessCmdKey(ref msg, keyData);
            }
            if (keyData == Keys.C && !longMode && scan == null)
            {
                try
                {
                    Point pixel = Clamp(PointToClient(Cursor.Position));
                    Color color = document != null && renderedSelection.Contains(pixel) ?
                        document.Current.GetPixel(pixel.X - renderedSelection.X, pixel.Y - renderedSelection.Y) : desktop.GetPixel(pixel.X, pixel.Y);
                    string hex = String.Format("#{0:X2}{1:X2}{2:X2}", color.R, color.G, color.B);
                    if (clipboard == null) clipboard = new CaptureClipboard(Handle);
                    clipboard.Color(hex);
                    copied = false;
                    status = L.T("已复制 ", "Copied ") + hex;
                    Invalidate();
                }
                catch (Exception error) { Look.Error(this, L.T("无法复制色值", "Could not copy the color"), error); }
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void Adjust(int step)
        {
            if (tool == null || scan != null) return;
            if (brush)
            {
                brushRadius = Math.Max(3, Math.Min(180, brushRadius + 2 * step));
                if (gesture != null && gesture.Points != null) gesture.BrushRadius = brushRadius;
                status = L.T("笔刷大小 ", "Brush size ") + brushRadius + " px";
                Invalidate();
            }
            else strength.Value += step;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (tool != null && (ModifierKeys & Keys.Alt) != 0) Adjust(Math.Sign(e.Delta));
            else base.OnMouseWheel(e);
        }

        private Point Local(Point p)
        {
            return new Point(Math.Max(0, Math.Min(Selection.Width - 1, p.X - Selection.X)),
                Math.Max(0, Math.Min(Selection.Height - 1, p.Y - Selection.Y)));
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) { CancelCapture(); return; }
            if (e.Button != MouseButtons.Left || scan != null) return;
            int dpi = WindowMetrics.At(PointToScreen(e.Location));
            handle = finalized ? SizeHandles.Hit(Selection, e.Location, WindowMetrics.Scale(tool == null ? 8 : 5, dpi)) : -1;
            if (finalized && handle < 0)
            {
                if (!Selection.Contains(e.Location)) { Finish(CaptureAction.Copy); return; }
                if (candidates != null)
                {
                    Point point = Local(e.Location);
                    foreach (PrivacyBox entry in candidates.AsEnumerable().Reverse())
                        if (entry.Bounds.Contains(point)) { entry.Selected = !entry.Selected; RefreshBar(); Invalidate(); break; }
                    return;
                }
                if (tool.HasValue)
                {
                    Point point = Local(e.Location);
                    gesture = new Mark { Tool = tool.Value, Size = strength.Value, Start = point, End = point,
                        BrushRadius = brush ? brushRadius : 0, Points = brush ? new List<Point> { point } : null };
                    Capture = true;
                    Invalidate(Selection);
                    return;
                }
                int age = unchecked(Environment.TickCount - lastClickTime);
                if (age >= 0 && age <= SystemInformation.DoubleClickTime &&
                    Math.Abs(lastClick.X - e.X) <= SystemInformation.DoubleClickSize.Width &&
                    Math.Abs(lastClick.Y - e.Y) <= SystemInformation.DoubleClickSize.Height)
                {
                    Finish(CaptureAction.Copy);
                    return;
                }
                lastClickTime = Environment.TickCount;
                lastClick = e.Location;
                handle = 8;
            }
            start = Clamp(e.Location);
            before = Selection;
            moving = true;
            Capture = true;
            bar.Hide(); options.Hide();
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            Point oldPointer = pointer;
            pointer = e.Location;
            if (gesture != null)
            {
                Point point = Local(e.Location);
                Point prior = gesture.End;
                Rectangle oldArea = gesture.Area;
                gesture.End = point;
                bool freehand = gesture.Points != null;
                if (freehand && point != prior) gesture.Points.Add(point);

                Rectangle dirty = freehand ? Imaging.RectangleFrom(prior, point, true) : Rectangle.Union(oldArea, gesture.Area);
                dirty.Inflate(freehand ? brushRadius + 6 : 3, freehand ? brushRadius + 6 : 3);
                dirty.Offset(Selection.Location);
                Invalidate(dirty);
                return;
            }
            else if (moving)
            {
                if (handle == 8)
                {
                    var next = before;
                    next.Offset(e.X - start.X, e.Y - start.Y);
                    Selection = GlassPaint.Contain(next, ClientRectangle);
                }
                else if (handle >= 0) Selection = SizeHandles.Resize(before, handle, e.Location, ClientRectangle, new Size(3, 3));
                else Selection = Imaging.RectangleFrom(start, Clamp(e.Location), true);
            }
            else if (finalized)
            {
                int hit = SizeHandles.Hit(Selection, e.Location, WindowMetrics.Scale(tool == null ? 8 : 5, WindowMetrics.At(PointToScreen(e.Location))));
                Cursor = hit >= 0 ? SizeHandles.CursorFor(hit) : tool != null || candidates != null ?
                    Cursors.Cross : Selection.Contains(e.Location) ? Cursors.SizeAll : Cursors.Default;
            }
            if (tool != null && brush && finalized && !moving)
            {
                Rectangle ring = Imaging.RectangleFrom(oldPointer, pointer, true);
                ring.Inflate(brushRadius + 6, brushRadius + 6);
                Invalidate(ring);
            }
            else Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (gesture != null)
            {
                OnMouseMove(e);
                Mark mark = gesture;
                gesture = null;
                Capture = false;
                if (mark.BrushRadius > 0 || mark.Area.Width > 1 && mark.Area.Height > 1) AddMark(mark);
                Invalidate(Selection);
                return;
            }
            if (!moving) return;
            OnMouseMove(e);
            moving = false;
            Capture = false;
            if (Selection.Width < (longMode ? 96 : 3) || Selection.Height < (longMode ? 120 : 3))
            {
                Selection = Rectangle.Empty;
                Invalidate();
                return;
            }
            if (longMode) { committed = true; Action = CaptureAction.Edit; DialogResult = DialogResult.OK; return; }
            bool reshape = document == null || renderedSelection != Selection;
            if (reshape && !Rebuild()) Selection = renderedSelection;
            finalized = document != null;
            if (finalized)
            {
                if (reshape) TryPublish();
                if (before != Selection) lastClickTime = Int32.MinValue;
                RefreshBar();
                PlaceBar();
            }
            Invalidate();
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if (!Capture && (moving || gesture != null))
            {
                gesture = null;
                if (moving) Selection = before;
                moving = false;
                if (finalized) PlaceBar();
                Invalidate();
            }
            base.OnMouseCaptureChanged(e);
        }

        private bool Rebuild()
        {
            ImageDocument next = null;
            try
            {
                next = new ImageDocument(Imaging.Cut(desktop, Selection));
                if (document != null)
                    foreach (Mark mark in document.AppliedMarks())
                        next.Add(Offset(mark, renderedSelection.X - Selection.X, renderedSelection.Y - Selection.Y), cache);
                if (document != null) document.Dispose();
                document = next;
                cache.Reset();
                renderedSelection = Selection;
                candidates = null;
                return true;
            }
            catch (Exception error)
            {
                if (next != null) next.Dispose();
                cache.Reset();
                Look.Error(this, L.T("无法调整选区", "Could not reshape selection"), error);
                return false;
            }
        }

        private static Mark Offset(Mark original, int dx, int dy)
        {
            Func<Point, Point> move = p => new Point(p.X + dx, p.Y + dy);
            return new Mark { Tool = original.Tool, Size = original.Size, BrushRadius = original.BrushRadius,
                Start = move(original.Start), End = move(original.End), RedactionStyle = original.RedactionStyle,
                Points = original.Points == null ? null : original.Points.Select(move).ToList(),
                Redactions = original.Redactions == null ? null : original.Redactions.Select(r => {
                    r.Offset(dx, dy); return r;
                }).ToArray() };
        }

        private bool AddMark(Mark mark)
        {
            try
            {
                bool first = !document.CanUndo;
                document.Add(mark, cache);
                copied = false;
                status = null;
                RefreshBar();
                if (first)
                    finishGlow.Tween(240, t => { done.PrimaryReveal = Motion.EaseOutCubic(t); done.Invalidate(); });
                return true;
            }
            catch (Exception error) { Look.Error(this, L.T("无法应用打码", "Could not apply redaction"), error); return false; }
        }

        private void Undo()
        {
            if (scan != null || document == null || !document.CanUndo) return;
            try
            {
                candidates = null;
                document.Move(-1);
                cache.Reset();
                if (!document.CanUndo) TryPublish();
                else copied = false;
                RefreshBar(); PlaceBar(); Invalidate();
            }
            catch (Exception error) { Look.Error(this, L.T("无法撤销打码", "Could not undo redaction"), error); }
        }

        private void Select(Tool value)
        {
            if (!finalized || scan != null) return;
            candidates = null;
            tool = tool == value ? (Tool?)null : value;
            status = null;
            if (tool.HasValue)
                strength.Configure(tool == Tool.Mosaic ? 2 : 1, tool == Tool.Mosaic ? 96 : 48,
                    tool == Tool.Mosaic ? mosaicSize : blurSize);
            AnimateOptions();
            RefreshBar();
            Invalidate();
        }

        private async void Smart()
        {
            if (!finalized || scan != null) return;
            if (candidates != null)
            {
                candidates = null; status = null; RefreshBar(); PlaceBar(); Invalidate(); return;
            }
            var ticket = new CancellationTokenSource();
            scan = ticket;
            tool = null;
            status = L.T("正在本地分析…", "Scanning locally…");
            RefreshBar(); AnimateOptions(); Invalidate();
            try
            {
                // The worker owns a detached copy. The window can close while OCR completes.
                using (Bitmap pixels = TakeImage())
                {
                    PrivacyReport report = await Task.Run(() => PrivacyDetector.Scan(pixels, ticket.Token));
                    if (cleaned || ticket.IsCancellationRequested) return;
                    candidates = report.Boxes.Count == 0 ? null : report.Boxes;
                    status = candidates == null ? L.T("未发现候选区域", "No candidates found") :
                        (report.OcrLanguages == 0 ? L.T("仅视觉检测", "Visual scan only") + " · " : "") +
                        L.T("点击候选框可取消", "Click candidates to deselect");
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception)
            {
                if (!cleaned) status = L.T("无法扫描 · 可手动打码", "Scan unavailable · Redact manually");
            }
            finally
            {
                scan = null;
                ticket.Dispose();
                if (!cleaned) { RefreshBar(); PlaceBar(); Invalidate(); }
            }
        }

        private bool AcceptCandidates()
        {
            if (candidates == null) return true;
            Rectangle[] boxes = candidates.Where(x => x.Selected).Select(x => x.Bounds).ToArray();
            if (boxes.Length > 0 && !AddMark(new Mark { Tool = Tool.PrivacyBatch, Redactions = boxes,
                RedactionStyle = PrivacyStyle.Frost })) return false;
            candidates = null;
            status = null;
            RefreshBar(); PlaceBar(); Invalidate();
            return true;
        }

        private void ApplyCandidates() { AcceptCandidates(); }

        private void RefreshBar()
        {
            bool busy = scan != null;
            foreach (Control b in new Control[] { mosaic, blur, smart, pin, save, edit, done }) b.Enabled = !busy;
            undo.Enabled = !busy && document != null && document.CanUndo;
            done.Primary = document != null && document.CanUndo;
            mosaic.Selected = tool == Tool.Mosaic;
            blur.Selected = tool == Tool.Blur;
            smart.Selected = busy || candidates != null;
            apply.Enabled = candidates != null && candidates.Any(x => x.Selected);
            if (!done.Primary) { finishGlow.Stop(); done.PrimaryReveal = 0F; }
            bar.Invalidate(true);
        }

        private void AnimateOptions()
        {
            float from = optionsProgress, target = tool != null || scan != null || candidates != null ? 1 : 0;
            reveal.Tween(150, t => { optionsProgress = from + (target - from) * Motion.EaseOutCubic(t); PlaceBar(); });
        }

        private Point Clamp(Point point)
        {
            return new Point(Math.Max(0, Math.Min(desktop.Width - 1, point.X)), Math.Max(0, Math.Min(desktop.Height - 1, point.Y)));
        }

        private Rectangle Work()
        {
            Rectangle area = finalized ? Selection : new Rectangle(PointToClient(Cursor.Position), new Size(1, 1));
            area.Offset(screenBounds.Location);
            Rectangle work = Screen.FromRectangle(area).WorkingArea;
            work.Offset(-screenBounds.Left, -screenBounds.Top);
            return work;
        }

        private void PlaceBar()
        {
            if (!finalized || moving) return;
            var display = Selection; display.Offset(screenBounds.Location);
            int dpi = WindowMetrics.At(new Point(display.Left + display.Width / 2, display.Top + display.Height / 2));
            Func<int, int> s = n => WindowMetrics.Scale(n, dpi);
            Rectangle work = Work();
            int gap = s(7), h = s(39), secondary = s(34), pad = s(4);
            int width = Math.Min(work.Width, s(340));
            int x = Math.Max(work.Left, Math.Min(Selection.Right - width, work.Right - width));
            bool show = tool.HasValue || candidates != null;
            int below = Selection.Bottom + gap, above = Selection.Top - gap - h;
            bool fitsBelow = below + h + (show ? secondary + gap : 0) <= work.Bottom;
            bool placeAbove = !fitsBelow && above - (show ? secondary + gap : 0) >= work.Top;
            int y = fitsBelow ? below : placeAbove ? above : Math.Max(work.Top, work.Bottom - h - (show ? secondary + gap : 0));
            bar.Bounds = new Rectangle(x, y, width, h);
            var buttons = new[] { mosaic, blur, smart, undo, pin, save, edit, dismiss };
            int separator = width > s(230) ? s(8) : 1;
            int action = Math.Min(s(74), Math.Max(s(34), width / 5));
            int cell = Math.Max(1, (width - 2 * pad - 2 * separator - action) / buttons.Length);
            int left = pad;
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i].Font = Look.Font(12, dpi, true, false);
                buttons[i].Bounds = new Rectangle(left, pad, cell, h - 2 * pad);
                left += cell;
                if (i == 3 || i == 6) left += separator;
            }
            bar.SetDividers(undo.Right + separator / 2, edit.Right + separator / 2);
            done.Font = Look.Font(12, dpi, true, false);
            done.Bounds = new Rectangle(left, pad, Math.Max(1, width - pad - left), h - 2 * pad);
            bar.Show();
            if (!show) { options.Hide(); return; }
            int sw = Math.Min(work.Width, s(tool.HasValue ? 324 : 145));
            int ox = Math.Max(work.Left, Math.Min(x + width - sw, work.Right - sw));
            int baseY = placeAbove ? y - secondary - gap : y + h + gap;
            int oy = Math.Max(work.Top, Math.Min(work.Bottom - secondary, baseY +
                (placeAbove ? 1 : -1) * (int)Math.Round(s(4) * (1 - optionsProgress))));
            options.Bounds = new Rectangle(ox, oy, sw, secondary);
            mode.RefreshMetrics(dpi);
            mode.Location = new Point(pad, s(2));
            strength.Bounds = new Rectangle(Math.Min(sw - s(32), mode.Right + s(8)), s(2),
                Math.Max(s(18), sw - mode.Right - s(13)), s(30));
            apply.Font = Look.Font(12, dpi, true, false);
            apply.Bounds = new Rectangle(pad, s(2), Math.Max(1, sw - 2 * pad), s(30));
            mode.Visible = strength.Visible = tool.HasValue;
            apply.Visible = candidates != null;
            options.Show();
            bar.BringToFront();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle clip = Rectangle.Intersect(e.ClipRectangle, ClientRectangle);
            if (clip.Width <= 0 || clip.Height <= 0) return;
            g.DrawImage(desktop, clip, clip, GraphicsUnit.Pixel);
            using (var shade = new SolidBrush(Color.FromArgb(97, 0, 0, 0))) g.FillRectangle(shade, clip);
            Rectangle work = Work();
            int dpi = WindowMetrics.At(Cursor.Position);
            if (!Selection.IsEmpty)
            {
                g.DrawImage(desktop, Selection, Selection, GraphicsUnit.Pixel);
                if (document != null)
                {
                    var state = g.Save();
                    g.SetClip(Selection, CombineMode.Intersect);
                    g.DrawImageUnscaled(document.Current, renderedSelection.Location);
                    g.TranslateTransform(renderedSelection.X, renderedSelection.Y);
                    if (gesture != null) cache.Draw(g, document.Current, gesture);
                    if (candidates != null)
                        foreach (PrivacyBox box in candidates)
                        {
                            if (box.Selected)
                                using (var shade = new SolidBrush(Color.FromArgb(68, Color.Orange))) g.FillRectangle(shade, box.Bounds);
                            using (var pen = new Pen(box.Selected ? Color.Orange : Color.FromArgb(130, Color.Orange), 1.25F))
                                g.DrawRectangle(pen, box.Bounds);
                        }
                    g.Restore(state);
                }
                using (var border = new Pen(Theme.Dark ? Color.White : Theme.Accent))
                    g.DrawRectangle(border, Selection.Left, Selection.Top, Selection.Width - 1, Selection.Height - 1);
                int top = Selection.Top - WindowMetrics.Scale(37, dpi);
                Rectangle size = Caption(g, Selection.Width + " × " + Selection.Height + " px", Selection.Left, top, work, dpi, true);
                if (finalized && !moving)
                {
                    GlassPaint.Quality(g);
                    SizeHandles.Draw(g, Selection, dpi / 96F);
                    string text = status ?? (document.CanUndo ? L.T("已打码 · 完成并复制", "Redacted · Finish to copy") :
                        copied ? L.T("已复制到剪贴板 · 可直接粘贴或打码", "Copied · Paste now or redact") : null);
                    if (text != null)
                    {
                        int x = size.Right + WindowMetrics.Scale(6, dpi);
                        int y = size.Top;
                        if (x + TextRenderer.MeasureText(text, Look.Font(12, dpi, false, false)).Width + WindowMetrics.Scale(21, dpi) > work.Right)
                        { x = size.Left; y = size.Bottom + WindowMetrics.Scale(4, dpi); }
                        Caption(g, text, x, y, work, dpi, false);
                    }
                }
            }
            else
            {
                int inset = WindowMetrics.Scale(20, dpi);
                string text = longMode ? L.T("框选滚动内容 · Esc 取消", "Select scrolling content · Esc to cancel") :
                    L.T("拖动框选 · C 复制指针色值 · Esc 取消", "Drag to select · C copies the pointer color · Esc cancels");
                Caption(g, text, work.Left + inset, work.Top + inset, work, dpi, false);
            }
            if (!longMode && (!finalized || moving)) DrawLoupe(g, work, dpi);
            if (tool != null && brush && !moving && Selection.Contains(pointer))
            {
                var state = g.Save();
                g.SetClip(Selection, CombineMode.Intersect);
                GlassPaint.Quality(g);
                var ring = new Rectangle(pointer.X - brushRadius, pointer.Y - brushRadius, brushRadius * 2, brushRadius * 2);
                using (var pen = new Pen(Color.FromArgb(170, Color.Black), 2.4F)) g.DrawEllipse(pen, ring);
                using (var pen = new Pen(Color.FromArgb(205, Color.White))) g.DrawEllipse(pen, ring);
                g.Restore(state);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && !cleaned)
            {
                cleaned = true;
                if (scan != null) scan.Cancel();
                RestoreClipboard();
                if (document != null) document.Dispose();
                cache.Dispose(); hints.Dispose(); reveal.Dispose(); finishGlow.Dispose();
            }
            base.Dispose(disposing);
        }

        private void DrawLoupe(Graphics g, Rectangle work, int dpi)
        {
            Point pointer = Clamp(PointToClient(Cursor.Position));
            int size = WindowMetrics.Scale(107, dpi), gap = WindowMetrics.Scale(25, dpi);
            int x = pointer.X + size + gap <= work.Right ? pointer.X + gap : pointer.X - size - gap;
            int y = pointer.Y + size + gap <= work.Bottom ? pointer.Y + gap : pointer.Y - size - gap;
            Rectangle box = GlassPaint.Contain(new Rectangle(x, y, size, size), work);
            var source = new Rectangle(pointer.X - 8, pointer.Y - 8, 17, 17);
            Color color = desktop.GetPixel(pointer.X, pointer.Y);
            using (var circle = new GraphicsPath())
            {
                circle.AddEllipse(box);
                var state = g.Save();
                g.SetClip(circle, CombineMode.Intersect);
                g.FillRectangle(Brushes.Black, box);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(desktop, box, source, GraphicsUnit.Pixel);
                int mark = Math.Max(3, size / 17);
                g.DrawRectangle(Pens.White, box.Left + (size - mark) / 2, box.Top + (size - mark) / 2, mark, mark);
                g.Restore(state);
                GlassPaint.Quality(g);
                using (var outline = new Pen(Theme.Text, Math.Max(1, dpi / 96F))) g.DrawPath(outline, circle);
            }
            Caption(g, String.Format("#{0:X2}{1:X2}{2:X2}", color.R, color.G, color.B), box.Left, box.Bottom - gap, work, dpi, true);
        }

        private static Rectangle Caption(Graphics graphics, string text, int x, int y, Rectangle work, int dpi, bool mono)
        {
            Font font = Look.Font(12, dpi, true, mono);
            int width = Math.Min(work.Width, TextRenderer.MeasureText(graphics, text, font).Width + WindowMetrics.Scale(22, dpi));
            Rectangle bounds = GlassPaint.Contain(new Rectangle(x, y, width, WindowMetrics.Scale(29, dpi)), work);
            GlassPaint.Surface(graphics, bounds, WindowMetrics.Scale(11, dpi), dpi / 96F, true);
            TextRenderer.DrawText(graphics, text, font, bounds, Theme.Text, TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            return bounds;
        }
    }

    internal sealed class QuickBar : BufferedPanel
    {
        private readonly bool groups;
        private int div1, div2;
        internal QuickBar(bool groups) { this.groups = groups; Visible = false; BackColor = Theme.EditorGlass; }
        internal void SetDividers(int a, int b) { div1 = a; div2 = b; Invalidate(); }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (Width < 3 || Height < 3) return;
            int radius = WindowMetrics.Scale(14, WindowMetrics.For(this));
            using (GraphicsPath path = GlassPaint.Round(ClientRectangle, radius))
            {
                Region old = Region;
                Region = new Region(path);
                if (old != null) old.Dispose();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            BackColor = Theme.EditorGlass;
            int dpi = WindowMetrics.For(this);
            GlassPaint.Surface(e.Graphics, ClientRectangle, WindowMetrics.Scale(14, dpi), dpi / 96F, false);
            if (groups)
                using (var pen = new Pen(Theme.Line, Math.Max(1, dpi / 96F)))
                {
                    e.Graphics.DrawLine(pen, div1, Height / 4, div1, Height * 3 / 4);
                    e.Graphics.DrawLine(pen, div2, Height / 4, div2, Height * 3 / 4);
                }
            base.OnPaint(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && Region != null)
            {
                var bounds = Region;
                Region = null;
                bounds.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
