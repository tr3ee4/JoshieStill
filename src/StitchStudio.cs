using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace JoshieStill
{
    internal sealed class StitchStudio : GlassWindow
    {
        private readonly List<Bitmap> images = new List<Bitmap>();
        private readonly List<string> names = new List<string>();
        private readonly Action<Bitmap> edit;
        private readonly StitchPreview preview;
        private readonly ListBox files;
        private readonly GlassButton add, paste, clear, up, down, remove, trim, keep, orientation, layout, apply, save, copy, close, seamButton;
        private readonly GlassButton[] modes = new GlassButton[4];
        private readonly List<Control> commands = new List<Control>();
        private StitchMode mode;
        private bool autoTrim, keepEnds, horizontal, cards, working;
        private StitchPlan plan, baseline;
        private int?[] seams;
        private CancellationTokenSource job;
        private string error = "";
        private int order = 1;

        internal StitchStudio(Action<Bitmap> edit) : base(25)
        {
            this.edit = edit;
            ShowInTaskbar = true;
            for (int i = 0; i < modes.Length; i++)
            {
                int index = i;
                modes[i] = Button(() => ModeName(index), new[] { "StitchV", "StitchH", "Stack", "Subtitle" }[i],
                    () => { mode = (StitchMode)index; Rebuild(); });
            }
            add = Button(() => L.T("添加图片", "Add images"), "Add", Pick);
            paste = Button(() => L.T("粘贴", "Paste"), "ClipboardSmall", Paste);
            clear = Button(() => L.T("清空", "Clear"), "Clear", () => { DisposeImages(); names.Clear(); Rebuild(); });
            up = Button(() => L.T("上移", "Up"), "MoveUp", () => Reorder(-1));
            down = Button(() => L.T("下移", "Down"), "MoveDown", () => Reorder(1));
            remove = Button(() => L.T("移除", "Remove"), "Dismiss", Remove);
            orientation = Button(() => horizontal ? L.T("横向堆叠", "Across") : L.T("纵向堆叠", "Down"), "Stack",
                () => { horizontal = !horizontal; Rebuild(); });
            layout = Button(() => L.T("间距与圆角", "Card spacing"), "Background", () => { cards = !cards; Rebuild(); });
            trim = Button(() => L.T("自动去设备栏", "Auto-trim chrome"), "Trim", () => { autoTrim = !autoTrim; Rebuild(); });
            keep = Button(() => L.T("保留首尾栏", "Keep first/last"), "Trim", () => { keepEnds = !keepEnds; Rebuild(); });
            apply = Button(() => L.T("送入编辑器", "Open in editor"), "Apply", OpenInEditor, true);
            save = Button(() => L.T("导出", "Export"), "SaveSmall", () => Output(b => { string path; Imaging.SaveDialog(this, b, out path); }));
            copy = Button(() => L.T("复制", "Copy"), "ClipboardSmall", () => Output(b => { Imaging.Copy(b); Toast.ShowAt(this, L.T("已复制拼图", "Stitch copied")); }));
            close = Button(() => L.Close, "Dismiss", Close);
            seamButton = Button(() => L.T("接缝微调", "Seams"), "Seam", ToggleSeams);
            files = new ListBox { IntegralHeight = false, BorderStyle = BorderStyle.None };
            Controls.Add(files);
            preview = new StitchPreview(images, MoveSeam);
            Controls.Add(preview);
            foreach (Control target in new Control[] { this, files, preview })
            {
                target.AllowDrop = true;
                target.DragEnter += delegate(object sender, DragEventArgs e) {
                    e.Effect = !working && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
                };
                target.DragDrop += delegate(object sender, DragEventArgs e) {
                    if (!working) Import(e.Data.GetData(DataFormats.FileDrop) as string[]);
                };
            }
            Look.Bind(this, RefreshControls);
        }

        protected override bool DragAnywhere { get { return true; } }

        internal void Present()
        {
            Rectangle work = Screen.FromPoint(Cursor.Position).WorkingArea;
            OpenAt(new Size(1000, 665), work, null);
            if (Width > work.Width || Height > work.Height) Bounds = work;
            Show();
        }

        private static string ModeName(int n)
        {
            switch ((StitchMode)n)
            {
                case StitchMode.Vertical: return L.T("纵向无缝", "Vertical seam");
                case StitchMode.Horizontal: return L.T("横向无缝", "Horizontal seam");
                case StitchMode.Stack: return L.T("等宽堆叠", "Uniform stack");
                default: return L.T("台词拼图", "Subtitle strip");
            }
        }

        private GlassButton Button(Func<string> name, string glyph, Action action, bool primary = false)
        {
            var b = Look.Button(name, delegate { action(); }, primary);
            b.MiniGlyph = glyph;
            commands.Add(b);
            Controls.Add(b);
            return b;
        }

        private void RefreshControls()
        {
            Text = L.Stitch;
            foreach (Control b in commands) b.Enabled = !working;
            close.Enabled = true;
            files.BackColor = Theme.EditorGlass; files.ForeColor = Theme.Text;
            apply.Enabled = save.Enabled = copy.Enabled = !working && plan != null;
            keep.Enabled = !working && autoTrim;
            seamButton.Enabled = !working && images.Count > 1;
            seamButton.Selected = preview.SeamsVisible;
            orientation.Visible = layout.Visible = mode == StitchMode.Stack;
            trim.Selected = autoTrim; keep.Selected = keepEnds; layout.Selected = cards; orientation.Selected = horizontal;
            orientation.Text = horizontal ? L.T("横向堆叠", "Across") : L.T("纵向堆叠", "Down");
            for (int i = 0; i < modes.Length; i++) modes[i].Selected = i == (int)mode;
            if (IsHandleCreated) MeasureLayout();
            Invalidate(true);
        }

        protected override void MeasureLayout()
        {
            if (preview == null) return;
            int w = Math.Max(480, ClientSize.Width * 96 / Dpi), h = Math.Max(350, ClientSize.Height * 96 / Dpi);
            int side = w >= 800 ? 245 : 184;
            bool compact = w < 800;
            foreach (Control c in commands) c.Font = Look.Font(12, Dpi, true, false);
            int each = (w - 50) / 4;
            for (int i = 0; i < modes.Length; i++) Place(modes[i], 23 + i * each, 53, each - 6, 31);
            Place(close, w - 90, 14, 68, 30);
            Place(add, 22, 100, side * 55 / 100 - 13, 32);
            Place(paste, 18 + side * 55 / 100, 100, side * 45 / 100 - 9, 32);
            Place(files, 23, 141, side - 19, h - 246);
            files.Font = Look.Font(13, Dpi, false, false);
            int tools = h - 98, third = (side - 17) / 3;
            Place(up, 22, tools, third - 4, 29); Place(down, 22 + third, tools, third - 4, 29);
            Place(remove, 22 + third * 2, tools, third - 4, 29); Place(clear, 22, tools + 34, 87, 29);
            Place(seamButton, 113, tools + 34, side - 108, 29);
            int x = side + 18, cap = w - x - 22, half = cap / 2;
            Place(trim, x, 100, compact ? half - 4 : 162, 30);
            Place(keep, x + (compact ? half : 168), 100, compact ? half - 4 : 129, 30);
            int y = compact && mode == StitchMode.Stack ? 166 : 135;
            Place(orientation, compact ? x : x + 304, compact ? 133 : 100, compact ? half - 4 : 92, 30);
            Place(layout, compact ? x + half : x + 401, compact ? 133 : 100, compact ? half - 4 : 112, 30);
            Place(preview, x, y, cap, h - y - 68);
            int primary = Math.Min(138, cap / 2), exportWidth = Math.Min(99, (cap - primary - 12) / 2);
            Place(copy, w - 22 - primary - exportWidth * 2 - 10, h - 40, exportWidth, 30);
            Place(save, w - 22 - primary - exportWidth - 5, h - 40, exportWidth, 30);
            Place(apply, w - 22 - primary, h - 40, primary, 30);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            TextRenderer.DrawText(g, L.Stitch, Look.Font(22, Dpi, true, false), new Rectangle(S(23), S(12), Width - S(140), S(34)),
                Theme.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            int weak = plan == null ? 0 : plan.LowConfidence.Count(value => value);
            string note = working ? L.T("正在分析拼接…", "Analyzing overlaps…") : error.Length > 0 ? error : plan == null ?
                L.T("拖入图片，或从剪贴板粘贴。", "Drop or paste images.") :
                plan.Size.Width + " × " + plan.Size.Height + " px" + (weak == 0 ? "" :
                L.T(" · 请复核 " + weak + " 处接缝", " · Review " + weak + " seams"));
            TextRenderer.DrawText(g, note, Look.Font(12, Dpi, false, false),
                new Rectangle(preview.Left, Height - S(66), preview.Width, S(22)), Theme.Muted,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        private void Pick()
        {
            using (var dialog = new OpenFileDialog { Multiselect = true,
                Filter = L.T("图片", "Images") + "|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff|*.*|*.*" })
                if (dialog.ShowDialog(this) == DialogResult.OK) Import(dialog.FileNames);
        }

        private void Import(string[] paths)
        {
            if (paths == null || working) return;
            int skipped = 0;
            foreach (string path in paths)
                try { images.Add(Imaging.Read(path)); names.Add(Path.GetFileName(path)); }
                catch (Exception) { skipped++; }
            Rebuild();
            if (skipped > 0) Toast.ShowAt(this, L.T("有图片无法读取。", "Some images could not be read."));
        }

        private void Paste()
        {
            if (working) return;
            try
            {
                if (Clipboard.ContainsFileDropList()) { Import(Clipboard.GetFileDropList().Cast<string>().ToArray()); return; }
                Bitmap b = Imaging.ClipboardImage();
                if (b == null) { Toast.ShowAt(this, L.T("剪贴板中没有图片。", "No image in the clipboard.")); return; }
                images.Add(b); names.Add(L.T("已粘贴图片 ", "Pasted image ") + order++); Rebuild();
            }
            catch (Exception e) { Look.Error(this, L.T("无法粘贴图片", "Could not paste image"), e); }
        }

        private void Reorder(int direction)
        {
            int index = files.SelectedIndex, other = index + direction;
            if (index < 0 || other < 0 || other >= images.Count) return;
            Bitmap b = images[index]; images[index] = images[other]; images[other] = b;
            string name = names[index]; names[index] = names[other]; names[other] = name;
            Rebuild(other);
        }

        private void Remove()
        {
            int i = files.SelectedIndex;
            if (i < 0 || working) return;
            images[i].Dispose(); images.RemoveAt(i); names.RemoveAt(i); Rebuild(Math.Min(i, names.Count - 1));
        }

        private void DisposeImages() { foreach (Bitmap b in images) b.Dispose(); images.Clear(); }

        private async void Rebuild(int index = -1)
        {
            if (working) return;
            files.Items.Clear(); files.Items.AddRange(names.ToArray());
            if (index >= 0) files.SelectedIndex = index;
            seams = new int?[images.Count];
            preview.Set(null); plan = baseline = null; error = "";
            if (images.Count == 0) { RefreshControls(); return; }
            working = true;
            var ticket = new CancellationTokenSource();
            job = ticket;
            RefreshControls();
            StitchMode method = mode;
            bool across = horizontal, trimming = autoTrim, ends = keepEnds, frames = cards && mode == StitchMode.Stack;
            try
            {
                var result = await Task.Run(() => StitchPlanner.Create(images, method, across, trimming, ends,
                    frames ? 12 : 0, frames, null, ticket.Token));
                if (!IsDisposed && !ticket.IsCancellationRequested) { baseline = plan = result; preview.Set(plan); }
            }
            catch (OperationCanceledException) { }
            catch (Exception failure) { if (!IsDisposed) error = failure.Message; }
            finally
            {
                job = null; ticket.Dispose(); working = false;
                if (IsDisposed || Disposing) DisposeImages();
                else RefreshControls();
            }
        }

        private void ToggleSeams()
        {
            preview.SeamsVisible = !preview.SeamsVisible;
            seamButton.Selected = preview.SeamsVisible;
            preview.Invalidate();
        }

        private void MoveSeam(int i, int delta)
        {
            if (working || baseline == null) return;
            int? old = seams[i];
            seams[i] = delta;
            try
            {
                bool frames = cards && mode == StitchMode.Stack;
                plan = StitchPlanner.Create(images, mode, horizontal, autoTrim, keepEnds, frames ? 12 : 0, frames,
                    seams, CancellationToken.None, baseline);
                preview.Set(plan, false);
                Invalidate();
            }
            catch (InvalidOperationException) { seams[i] = old; }
        }

        private void OpenInEditor()
        {
            if (working || plan == null) return;
            try { edit(plan.Render(images)); }
            catch (Exception error) { Look.Error(this, L.T("无法打开拼图", "Could not open the stitch"), error); }
        }

        private void Output(Action<Bitmap> output)
        {
            if (working || plan == null) return;
            try { using (Bitmap stitched = plan.Render(images)) output(stitched); }
            catch (Exception e) { Look.Error(this, L.T("无法输出拼图", "Could not output stitch"), e); }
        }

        protected override bool ProcessCmdKey(ref Message message, Keys key)
        {
            if (!working && key == (Keys.Control | Keys.V)) { Paste(); return true; }
            if (!working && key == (Keys.Control | Keys.O)) { Pick(); return true; }
            if (!working && key == (Keys.Control | Keys.S)) { save.PerformClick(); return true; }
            if (key == Keys.Escape) { Close(); return true; }
            return base.ProcessCmdKey(ref message, key);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { if (job != null) job.Cancel(); else DisposeImages(); }
            base.Dispose(disposing);
        }
    }
}
