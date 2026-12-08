using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;

namespace JoshieStill
{
    internal enum Tool
    {
        Arrow, Rectangle, Ellipse, Pen, Highlight, Text, Badge, Mosaic, Blur, Cover, Crop, Pan, PrivacyBatch
    }

    internal sealed class Mark
    {
        internal Tool Tool;
        internal Point Start, End;
        internal Color Color;
        internal int Size, Number, BrushRadius;
        internal List<Point> Points;
        internal Rectangle[] Redactions;
        internal PrivacyStyle RedactionStyle;
        internal string Text;
        internal Rectangle Area { get { return Imaging.RectangleFrom(Start, End, true); } }

        internal void Apply(Bitmap bitmap, Bitmap effect = null)
        {
            if (Tool == Tool.PrivacyBatch)
            {
                using (Bitmap basis = Imaging.Cut(bitmap, new Rectangle(Point.Empty, bitmap.Size)))
                    PrivacyPaint.Apply(basis, bitmap, Redactions, RedactionStyle);
                return;
            }
            if (!EffectPaint.Applies(Tool))
            {
                using (Graphics graphics = Graphics.FromImage(bitmap)) Draw(graphics, false);
                return;
            }
            if (effect != null)
            {
                using (Graphics graphics = Graphics.FromImage(bitmap)) EffectPaint.Draw(graphics, effect, this);
                return;
            }
            using (var cache = new EffectCache()) cache.Apply(bitmap, bitmap, this);
        }

        internal void Draw(Graphics graphics, bool preview)
        {
            Rectangle area = Area;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            if (Tool == Tool.Mosaic || Tool == Tool.Blur || Tool == Tool.Crop)
            {
                if (!preview) return;
                using (var pen = new Pen(Color.FromArgb(20, 217, 189), 2) { DashStyle = DashStyle.Dash })
                using (var fill = new SolidBrush(System.Drawing.Color.FromArgb(58, 0, 141, 127)))
                {
                    graphics.FillRectangle(fill, area);
                    graphics.DrawRectangle(pen, area);
                }
                return;
            }

            if (Tool == Tool.Cover)
            {
                using (var brush = new SolidBrush(System.Drawing.Color.Black)) graphics.FillRectangle(brush, area);
                return;
            }
            if (Tool == Tool.Text)
            {
                if (String.IsNullOrEmpty(Text)) return;
                using (var font = new Font("Microsoft YaHei UI", Size, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var brush = new SolidBrush(Color))
                using (var format = StringFormat.GenericTypographic)
                {
                    graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                    graphics.DrawString(Text, font, brush, Start, format);
                }
                return;
            }
            if (Tool == Tool.Badge)
            {
                string text = Number.ToString();
                using (var font = new Font("Microsoft YaHei UI", Size / 2F, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var brush = new SolidBrush(Color))
                using (var fill = new SolidBrush(Color.GetBrightness() >= 0.62F ? System.Drawing.Color.Black : System.Drawing.Color.White))
                using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    float diameter = Math.Max(Size, graphics.MeasureString(text, font).Width + 6);
                    var circle = new RectangleF(Start.X - diameter / 2, Start.Y - diameter / 2, diameter, diameter);
                    graphics.FillEllipse(brush, circle);
                    graphics.DrawString(text, font, fill, circle, format);
                }
                return;
            }

            bool highlighting = Tool == Tool.Highlight;
            Color stroke = highlighting ? System.Drawing.Color.FromArgb(108, Color) : Color;
            using (var pen = new Pen(stroke, Size) { StartCap = LineCap.Round,
                EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                switch (Tool)
                {
                    case Tool.Arrow:
                        DrawArrow(graphics, pen, Size);
                        break;
                    case Tool.Rectangle:
                        graphics.DrawRectangle(pen, area.X, area.Y, area.Width - 1, area.Height - 1);
                        break;
                    case Tool.Ellipse:
                        graphics.DrawEllipse(pen, area.X, area.Y, area.Width - 1, area.Height - 1);
                        break;
                    case Tool.Pen:
                    case Tool.Highlight:
                        if (Points != null && Points.Count > 1)
                            graphics.DrawLines(pen, Points.ToArray());
                        else
                            using (var dot = new SolidBrush(stroke))
                                graphics.FillEllipse(dot, Start.X - Size / 2F, Start.Y - Size / 2F, Size, Size);
                        break;
                }
            }
        }

        private void DrawArrow(Graphics graphics, Pen pen, int width)
        {
            int dx = End.X - Start.X, dy = End.Y - Start.Y;
            double length = Math.Sqrt((double)dx * dx + (double)dy * dy);
            if (length < 1) return;
            double head = Math.Min(length, Math.Max(10, width * 4.2));
            double ux = dx / length, uy = dy / length;
            double bx = End.X - head * ux, by = End.Y - head * uy;
            double wing = head * 0.42;
            float neck = (float)(head * 0.7);
            graphics.DrawLine(pen, Start, new PointF(End.X - neck * (float)ux, End.Y - neck * (float)uy));
            using (var brush = new SolidBrush(Color))
                graphics.FillPolygon(brush, new[] { new PointF(End.X, End.Y),
                    new PointF((float)(bx - wing * uy), (float)(by + wing * ux)),
                    new PointF((float)(bx + wing * uy), (float)(by - wing * ux)) });
        }
    }

    internal sealed class ImageDocument : IDisposable
    {
        private readonly Bitmap original;
        private readonly List<Mark> history = new List<Mark>();
        private int position;
        internal Bitmap Current { get; private set; }
        internal bool CanUndo { get { return position > 0; } }
        internal bool CanRedo { get { return position < history.Count; } }
        internal IEnumerable<Mark> AppliedMarks() { for (int i = 0; i < position; i++) yield return history[i]; }
        internal int NextBadge
        {
            get
            {
                int count = 1;
                for (int index = 0; index < position; index++)
                    if (history[index].Tool == Tool.Badge) count++;
                return count;
            }
        }

        internal ImageDocument(Bitmap source) { Current = original = source; }

        internal void Add(Mark mark, EffectCache effect = null)
        {
            Bitmap next = Current;
            if (EffectPaint.Applies(mark.Tool) && Current != original && effect != null)
                effect.Apply(Current, Current, mark);
            else
                next = Render(mark, Current, effect);
            if (position < history.Count) history.RemoveRange(position, history.Count - position);
            history.Add(mark);
            position++;
            SetCurrent(next);
        }

        internal void Move(int offset)
        {
            int target = position + offset;
            if (target < 0 || target > history.Count) return;
            if (offset == 1)
            {
                Bitmap result = Render(history[position], Current);
                position = target;
                SetCurrent(result);
                return;
            }
            Bitmap image = original;
            try
            {
                for (int i = 0; i < target; i++)
                {
                    Bitmap next;
                    if (i > 0 && history[i].Tool != Tool.Crop)
                    {
                        history[i].Apply(image);
                        continue;
                    }
                    next = Render(history[i], image);
                    if (image != original) image.Dispose();
                    image = next;
                }
            }
            catch
            {
                if (image != original) image.Dispose();
                throw;
            }
            position = target;
            SetCurrent(image);
        }

        private static Bitmap Render(Mark mark, Bitmap basis, EffectCache effect = null)
        {
            if (mark.Tool == Tool.Crop)
                return Imaging.Cut(basis, Rectangle.Intersect(mark.Area, new Rectangle(Point.Empty, basis.Size)));
            Bitmap next = Imaging.Cut(basis, new Rectangle(Point.Empty, basis.Size));
            try
            {
                if (mark.Tool == Tool.PrivacyBatch) PrivacyPaint.Apply(basis, next, mark.Redactions, mark.RedactionStyle);
                else if (effect != null && EffectPaint.Applies(mark.Tool)) effect.Apply(basis, next, mark);
                else mark.Apply(next);
                return next;
            }
            catch { next.Dispose(); throw; }
        }

        private void SetCurrent(Bitmap next)
        {
            if (Current != original && Current != next) Current.Dispose();
            Current = next;
        }

        public void Dispose()
        {
            if (Current != original) Current.Dispose();
            original.Dispose();
        }
    }

    internal sealed class Editor : Form
    {
        private static readonly Tool[] Tools =
        {
            Tool.Arrow, Tool.Rectangle, Tool.Ellipse, Tool.Pen, Tool.Highlight, Tool.Text,
            Tool.Badge, Tool.Mosaic, Tool.Blur, Tool.Cover, Tool.Crop, Tool.Pan
        };
        private static readonly string[] NamesZh =
            { "箭头", "矩形", "椭圆", "画笔", "荧光笔", "文字", "序号", "马赛克", "模糊", "遮盖", "裁剪", "平移" };
        private static readonly string[] NamesEn =
            { "Arrow", "Rectangle", "Ellipse", "Pen", "Highlighter", "Text", "Number", "Pixelate", "Blur", "Redact", "Crop", "Pan" };
        private static readonly string[] HintsZh =
            { "拖动鼠标画箭头", "拖动鼠标画矩形", "拖动鼠标画椭圆", "按住鼠标绘制", "拖动鼠标高亮内容", "点击图片并输入文本",
            "点击图片放置连续序号", "框选或涂抹马赛克", "框选或涂抹模糊", "框选区域，用纯黑覆盖敏感信息", "拖动框选要保留的区域", "按住鼠标拖动查看图片" };
        private static readonly string[] HintsEn =
            { "Drag to draw an arrow", "Drag to draw a rectangle", "Drag to draw an ellipse", "Drag to draw freehand", "Drag to highlight", "Click the image and enter text",
            "Click to place a number", "Select or brush to pixelate", "Select or brush to blur", "Select an area to cover in solid black", "Drag around the area to keep", "Drag to move around the image" };
        private static readonly Color[] Colors = {
            Theme.Rgb(0xFF3B30), Theme.Rgb(0xFF9500), Theme.Rgb(0xFFCC00),
            Theme.Rgb(0x34C759), Theme.Rgb(0x32ADE6), Theme.Rgb(0x007AFF),
            Theme.Rgb(0xAF52DE), Theme.Rgb(0x1C1C1E), Color.White
        };
        private readonly ImageDocument document;
        private readonly Action<bool, Form> capture;
        private readonly Action<Form> openImage;
        private readonly Panel viewport, viewportHost;
        private readonly ImageView canvas;
        private readonly Label toolStatus, dimensions, zoomLabel, optionsLabel, brushLabel, versionLabel;
        private readonly GlassSlider sizeChoice, brushSize;
        private readonly EditorCommandBar commands;
        private readonly EditorProperties properties;
        private readonly EffectModeSwitch effectMode;
        private readonly EffectActions effectActions;
        private readonly PrivacyReview privacy;
        private readonly Motion scanMotion = new Motion();
        private CancellationTokenSource privacyJob;
        private bool reviewing;
        private readonly FlowLayoutPanel brushRow;
        private readonly EffectCache cache = new EffectCache();
        private bool usesBrush, shiftDown;
        private Mark effectSelection;
        private int effectHandle = -1;
        private Rectangle adjustmentStart;
        private Point adjustmentPoint;
        private readonly FlowLayoutPanel colorRow, sizeRow;
        private readonly GlassButton undo, redo;
        private readonly GlassButton[] toolButtons;
        private readonly GlassHints tips = new GlassHints();
        private readonly Action<Bitmap> pin;
        private Func<string> status;
        private bool cleanedUp;
        private readonly Dictionary<Tool, int> selectedSizes = new Dictionary<Tool, int>();
        private Tool currentTool = Tool.Arrow;
        private Color currentColor = Colors[0];
        private Color highlightColor = Colors[2];
        private float scale = 1;
        private bool fitting = true, updating, panning, reflowing;
        private Point panPoint, panScroll;
        private Point imageOrigin;
        private Mark pending;
        private Point gestureStart;

        internal Editor(Bitmap image, Icon icon, Action<bool, Form> capture, Action<Form> openImage, Action<Bitmap> pin, Action pinClipboard, Hotkeys hotkeys, Action openStudio = null)
        {
            this.capture = capture;
            this.openImage = openImage;
            this.pin = pin;
            DoubleBuffered = true;
            document = new ImageDocument(image);
            Text = L.Brand;
            Icon = icon;
            Font = Look.Body;
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Look.Paper;
            ForeColor = Look.Ink;
            StartPosition = FormStartPosition.CenterScreen;
            Rectangle screen = Screen.FromPoint(Cursor.Position).WorkingArea;
            ClientSize = new Size(Math.Min(1130, screen.Width - 85), Math.Min(770, screen.Height - 85));
            MinimumSize = new Size(690, 435);

            var layout = new BufferedPanel { Dock = DockStyle.Fill };
            var fileActions = EditorCommandBar.Group();
            AddAction(fileActions, "Capture", () => L.T("新截图", "New Capture"), () => capture(false, this),
                () => Badge(hotkeys, ShortcutAction.Region, "Ctrl+N"));
            AddAction(fileActions, "ScrollCapture", () => L.T("长截图", "Scroll Capture"), () => capture(true, this),
                () => Badge(hotkeys, ShortcutAction.Scroll, "Ctrl+L"));
            AddAction(fileActions, "Open", () => L.Open, () => openImage(this), () => "Ctrl+O");

            if (openStudio != null)
                AddSecondary(fileActions, "StitchV", () => L.Stitch, openStudio);
            var exportActions = EditorCommandBar.Group();
            AddAction(exportActions, "Copy", () => L.T("复制", "Copy"), Copy, () => "Ctrl+C");
            AddAction(exportActions, "Pin", () => L.T("贴到桌面", "Pin to Desktop"), Pin, () => "Ctrl+D");
            AddAction(exportActions, "Clipboard", () => L.T("剪贴板贴图", "Pin Clipboard"), pinClipboard,
                () => hotkeys.Label(ShortcutAction.ClipboardPin));
            AddAction(exportActions, "Save", () => L.T("保存", "Save"), Save, () => "Ctrl+S", true);

            var groups = new Control[5];
            for (int i = 0; i < groups.Length; i++) groups[i] = EditorCommandBar.Group();
            toolButtons = new GlassButton[Tools.Length];
            for (int i = 0; i < Tools.Length; i++)
            {
                int index = i;
                Tool tool = Tools[i];
                int group = i < 3 ? 0 : i < 7 ? 1 : i < 10 ? 2 : 3;
                GlassButton button = IconButton(tool.ToString(), () => (L.Chinese ? NamesZh : NamesEn)[index],
                    () => SelectTool(tool));
                tips.Add(button, () => button.AccessibleName + " · " + Hint(tool));
                groups[group].Controls.Add(button);
                toolButtons[i] = button;
            }
            undo = IconButton("Undo", () => L.T("撤销", "Undo"), () => MoveHistory(-1));
            redo = IconButton("Redo", () => L.T("重做", "Redo"), () => MoveHistory(1));
            tips.Add(undo, () => undo.AccessibleName, "Ctrl+Z");
            tips.Add(redo, () => redo.AccessibleName, "Ctrl+Y");
            AddSecondary(groups[2], "Privacy", () => L.Redact, StartPrivacy);
            groups[4].Controls.Add(undo);
            groups[4].Controls.Add(redo);
            commands = new EditorCommandBar(fileActions, groups, exportActions);

            var options = PropertyGroup();
            colorRow = PropertyGroup();
            for (int i = 0; i < Colors.Length; i++)
            {
                int index = i;
                Color color = Colors[i];
                var swatch = new PaletteDot(color);
                Look.Bind(swatch, () => swatch.AccessibleName = L.AnnotationColorName(index));
                tips.Add(swatch, () => swatch.AccessibleName);
                swatch.Click += delegate {
                    if (currentTool == Tool.Highlight) highlightColor = color;
                    else currentColor = color;
                    RefreshColors();
                };
                colorRow.Controls.Add(swatch);
            }
            effectMode = new EffectModeSwitch(SetBrush);
            tips.Add(effectMode.RectButton, () => L.T("框选后可拖动控点微调", "Resize a selection before applying"), "Shift");
            tips.Add(effectMode.BrushButton, () => L.T("松手即应用画笔涂抹", "Brush strokes apply on release"), "Shift");

            sizeRow = PropertyGroup();
            optionsLabel = Look.Label("", Look.Body, Look.Muted);
            sizeRow.Controls.Add(optionsLabel);
            sizeChoice = new GlassSlider();
            sizeChoice.Changed += delegate {
                if (updating) return;
                selectedSizes[currentTool] = sizeChoice.Value;
                if (pending != null) pending.Size = sizeChoice.Value;
                if (effectSelection != null) effectSelection.Size = sizeChoice.Value;
                canvas.Invalidate();
            };
            sizeRow.Controls.Add(sizeChoice);

            brushRow = PropertyGroup();
            brushLabel = Look.Label("", Look.Body, Look.Muted);
            brushRow.Controls.Add(brushLabel);
            brushSize = new GlassSlider();
            brushSize.Configure(3, 180, 25);
            brushSize.Changed += delegate {
                if (pending != null && pending.BrushRadius > 0) pending.BrushRadius = brushSize.Value;
                UpdateBrushCursor();
            };
            brushRow.Controls.Add(brushSize);
            tips.Add(brushSize, () => brushSize.AccessibleName, "[ / ]");

            options.Controls.Add(colorRow);
            options.Controls.Add(effectMode);
            options.Controls.Add(sizeRow);
            options.Controls.Add(brushRow);
            properties = new EditorProperties(options);

            viewport = new BufferedPanel { AutoScroll = true, TabStop = true, BackColor = Look.Canvas,
                Dock = DockStyle.Fill, Margin = new Padding(0) };
            viewportHost = new BufferedPanel { Dock = DockStyle.Fill };
            viewportHost.Controls.Add(viewport);
            effectActions = new EffectActions(() => CommitEffect(), CancelDraft);
            viewportHost.Controls.Add(effectActions);
            tips.Add(effectActions.Apply, () => effectActions.Apply.AccessibleName, "Enter");
            tips.Add(effectActions.Cancel, () => effectActions.Cancel.AccessibleName, "Esc");
            canvas = new ImageView(document, cache) { TabStop = false, Cursor = Cursors.Cross };
            privacy = new PrivacyReview(ApplyPrivacy, ClosePrivacy, () => canvas.Invalidate());
            canvas.Privacy = privacy;
            canvas.MouseDown += CanvasDown;
            canvas.MouseMove += CanvasMove;
            canvas.MouseUp += CanvasUp;
            canvas.MouseLeave += delegate { canvas.MoveBrushPointer(null); };
            canvas.MouseDoubleClick += delegate(object sender, MouseEventArgs e) {
                if (e.Button == MouseButtons.Left && effectSelection != null && effectSelection.Area.Contains(ToImage(e.Location))) CommitEffect();
            };
            canvas.MouseCaptureChanged += delegate {
                if (canvas.Capture) return;
                effectHandle = -1;
                if (pending != null || panning)
                {
                    pending = null; panning = false;
                    canvas.Preview = effectSelection;
                    canvas.Cursor = currentTool == Tool.Pan ? Cursors.Hand : Cursors.Cross;
                    canvas.Invalidate();
                }
                PositionEffectActions();
            };
            viewport.Controls.Add(canvas);
            viewport.MouseDown += delegate(object sender, MouseEventArgs e) {
                if (e.Button == MouseButtons.Left) CommitEffect();
            };
            viewport.Resize += delegate { if (Visible) Reflow(null); };
            viewport.Scroll += delegate { PositionEffectActions(); };

            var footer = new BufferedTable { ColumnCount = 2, RowCount = 1, Dock = DockStyle.Bottom,
                AutoSize = true, Margin = new Padding(0), Padding = new Padding(10, 4, 8, 4) };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            toolStatus = Look.Label("", Look.Small, Look.Muted);
            toolStatus.Anchor = AnchorStyles.Left;
            toolStatus.AutoEllipsis = true;
            toolStatus.AutoSize = false;
            toolStatus.Dock = DockStyle.Fill;
            toolStatus.TextAlign = ContentAlignment.MiddleLeft;
            footer.Controls.Add(toolStatus, 0, 0);
            var zoom = Look.Row(true);
            Button fit = Look.Button(() => L.T("适合窗口", "Fit"), delegate { Fit(); }, false);
            Button plus = Look.Button("+", delegate { Zoom(1.25F, null); }, false);
            Button minus = Look.Button("−", delegate { Zoom(0.8F, null); }, false);
            plus.Padding = minus.Padding = new Padding(3, 1, 3, 1);
            Look.Bind(plus, delegate { plus.AccessibleName = L.T("放大", "Zoom in"); });
            Look.Bind(minus, delegate { minus.AccessibleName = L.T("缩小", "Zoom out"); });
            tips.Add(fit, () => fit.Text, "Ctrl+0");
            zoomLabel = Look.Label("100%", Look.Small, Look.Ink);
            dimensions = Look.Label("", Look.Small, Look.Muted);
            zoomLabel.Margin = new Padding(8, 7, 8, 0);
            dimensions.Margin = new Padding(8, 7, 12, 0);
            zoom.Controls.Add(fit);
            zoom.Controls.Add(plus);
            zoom.Controls.Add(zoomLabel);
            zoom.Controls.Add(minus);
            zoom.Controls.Add(dimensions);
            versionLabel = Look.Label(L.Version, Look.Small, Theme.Muted);
            versionLabel.Margin = new Padding(8, 7, 6, 0);
            zoom.Controls.Add(versionLabel);
            footer.Controls.Add(zoom, 1, 0);
            layout.Controls.Add(viewportHost);
            layout.Controls.Add(footer);
            layout.Controls.Add(privacy);
            layout.Controls.Add(properties);
            layout.Controls.Add(commands);

            Controls.Add(layout);
            KeyPreview = true;
            SelectTool(currentTool);
            UpdateDocumentStatus();
            Look.Bind(this, delegate { RefreshAppearance(); });
            DpiChanged += delegate { BeginInvoke((MethodInvoker)delegate { if (!IsDisposed) RefreshAppearance(); }); };
        }

        private static string Badge(Hotkeys hotkeys, ShortcutAction action, string local)
        {
            string global = hotkeys.Label(action);
            return String.IsNullOrEmpty(global) ? local : local + "  ·  " + global;
        }

        private void AddAction(FlowLayoutPanel row, string icon, Func<string> label, Action action, Func<string> key, bool primary = false)
        {
            var button = IconButton(icon, label, action);
            button.Primary = primary;
            tips.Add(button, label, key);
            row.Controls.Add(button);
        }

        private void AddSecondary(Control group, string icon, Func<string> label, Action action)
        {
            var button = IconButton("", label, action);
            button.MiniGlyph = icon;
            tips.Add(button, label);
            group.Controls.Add(button);
        }

        private static FlowLayoutPanel PropertyGroup()
        {
            FlowLayoutPanel group = EditorCommandBar.Group();
            group.AutoSize = true;
            group.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            return group;
        }

        private static GlassButton IconButton(string glyph, Func<string> label, Action action)
        {
            var button = Look.Button("", delegate { action(); }, false);
            button.AutoSize = false;
            button.Quiet = true;
            button.EditorStyle = true;
            button.Glyph = glyph;
            Look.Bind(button, delegate { button.AccessibleName = label(); });
            return button;
        }

        private static string Hint(Tool tool) { return (L.Chinese ? HintsZh : HintsEn)[(int)tool]; }

        private void SetStatus(Func<string> message) { status = message; toolStatus.Text = message(); }

        private void RefreshAppearance()
        {
            if (commands == null || canvas == null) return;
            Text = L.Brand + " · " + L.T("图片编辑", "Image Editor");
            if (IsHandleCreated) GlassBackdrop.MatchChrome(Handle);
            int dpi = IsHandleCreated ? WindowMetrics.For(this) : 96;
            BackColor = Theme.Surface;
            ForeColor = Theme.Text;
            SuspendLayout();
            RestyleChildren(this, dpi);
            commands.RefreshMetrics(dpi);
            effectMode.RefreshMetrics(dpi);
            effectActions.RefreshMetrics(dpi);
            foreach (Control swatch in colorRow.Controls)
                swatch.Size = new Size(WindowMetrics.Scale(25, dpi), WindowMetrics.Scale(30, dpi));
            foreach (Control group in new Control[] { colorRow, sizeRow, brushRow })
            {
                group.BackColor = Theme.EditorGlass;
                group.Margin = new Padding(0, 0, WindowMetrics.Scale(10, dpi), 0);
            }
            sizeChoice.Size = brushSize.Size = new Size(WindowMetrics.Scale(150, dpi), WindowMetrics.Scale(30, dpi));
            viewport.BackColor = Theme.Canvas;
            dimensions.Font = zoomLabel.Font = versionLabel.Font = Look.Font(12, dpi, false, true);
            privacy.UpdateState();
            UpdateOptionsLabel();
            RefreshProperties();
            PositionEffectActions();
            toolStatus.Text = status == null ? Hint(currentTool) : status();
            ResumeLayout(true);
            Invalidate(true);
        }

        private void RestyleChildren(Control parent, int dpi)
        {
            foreach (Control child in parent.Controls)
            {
                if (child == viewport || child == canvas) continue;
                if (child is TableLayoutPanel && child.BackColor != Color.Transparent) child.BackColor = Theme.Surface;
                if (child is Label) child.ForeColor = Theme.Muted;
                if (child is Label || child is GlassButton)
                    child.Font = Look.Font(child is GlassButton ? 13 : 12, dpi, child is GlassButton, false);
                RestyleChildren(child, dpi);
            }
        }

        private void UpdateOptionsLabel()
        {
            optionsLabel.Text = currentTool == Tool.Mosaic ? L.T("块大小", "Block size") : currentTool == Tool.Blur ? L.T("模糊度", "Blur") :
                currentTool == Tool.Text || currentTool == Tool.Badge ? L.T("大小", "Size") : L.T("线宽", "Stroke");
            brushLabel.Text = L.T("笔刷大小", "Brush size");
            sizeChoice.AccessibleName = optionsLabel.Text;
            brushSize.AccessibleName = brushLabel.Text;
            int dpi = IsHandleCreated ? WindowMetrics.For(this) : 96;
            foreach (var label in new[] { optionsLabel, brushLabel })
            {
                label.Font = Look.Font(12, dpi, false, false);
                label.Margin = new Padding(0, WindowMetrics.Scale(7, dpi), WindowMetrics.Scale(5, dpi), 0);
                label.BackColor = Theme.EditorGlass;
            }
        }

        private void Pin()
        {
            if (!CanExport()) return;
            Bitmap snapshot;
            try { snapshot = Imaging.Cut(document.Current, new Rectangle(Point.Empty, document.Current.Size)); }
            catch (Exception error) { Look.Error(this, L.T("无法创建贴图", "Could not pin the image"), error); return; }
            pin(snapshot);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            RefreshAppearance();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            RefreshAppearance();
            Fit();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && !cleanedUp)
            {
                cleanedUp = true;
                ClosePrivacy();
                scanMotion.Dispose();
                tips.Dispose();
                cache.Dispose();
                document.Dispose();
            }
            base.Dispose(disposing);
        }

        private void SelectTool(Tool tool)
        {
            if (reviewing) ClosePrivacy();
            if (!CommitEffect()) return;
            CancelDraft();
            currentTool = tool;
            for (int i = 0; i < Tools.Length; i++) toolButtons[i].Selected = Tools[i] == tool;
            canvas.Cursor = tool == Tool.Pan ? Cursors.Hand : Cursors.Cross;
            colorRow.Visible = tool != Tool.Mosaic && tool != Tool.Blur && tool != Tool.Cover &&
                tool != Tool.Crop && tool != Tool.Pan;
            sizeRow.Visible = tool != Tool.Cover && tool != Tool.Crop && tool != Tool.Pan;
            UpdateOptionsLabel();
            updating = true;
            int min, max, initial;
            SizeRange(tool, out min, out max, out initial);
            int selected;
            sizeChoice.Configure(min, max, selectedSizes.TryGetValue(tool, out selected) ? selected : initial);
            updating = false;
            RefreshColors();
            UpdateEffectControls();
            if (!IsEffect) cache.Reset();
            SetStatus(() => Hint(currentTool));
        }

        private bool IsEffect { get { return EffectPaint.Applies(currentTool); } }
        private bool EffectiveBrush { get { return usesBrush ^ shiftDown; } }

        private void SetBrush(bool value)
        {
            if (value != usesBrush && !CommitEffect()) return;
            usesBrush = value;
            UpdateEffectControls();
        }

        private void UpdateEffectControls()
        {
            effectMode.Visible = IsEffect;
            effectMode.SetBrush(EffectiveBrush && effectSelection == null);
            brushRow.Visible = IsEffect && EffectiveBrush && effectSelection == null;
            RefreshProperties();
            PositionEffectActions();
            UpdateBrushCursor();
        }

        private void UpdateBrushCursor()
        {
            if (canvas == null) return;
            int radius = pending != null ? pending.BrushRadius :
                IsEffect && EffectiveBrush && effectSelection == null ? brushSize.Value : 0;
            Point? position = null;
            if (radius > 0 && canvas.IsHandleCreated)
            {
                Point pointer = canvas.PointToClient(Cursor.Position);
                if (canvas.ClientRectangle.Contains(pointer)) position = pointer;
            }
            canvas.MoveBrushPointer(position, radius);
        }

        private void RefreshProperties()
        {
            properties.Visible = !reviewing && currentTool != Tool.Cover && currentTool != Tool.Crop && currentTool != Tool.Pan;
            if (properties.Visible) properties.RefreshMetrics(IsHandleCreated ? WindowMetrics.For(this) : 96);
        }

        private bool CanExport()
        {
            if (reviewing) { Toast.ShowAt(this, L.T("请先应用或关闭脱敏预览。", "Apply or close the redaction review first.")); return false; }
            if (!CommitEffect()) return false;
            return pending == null || !EffectPaint.Applies(pending.Tool);
        }

        private void CancelDraft()
        {
            if (canvas == null) return;
            bool hadPreview = canvas.Preview != null;
            pending = effectSelection = null;
            effectHandle = -1;
            canvas.Preview = null;
            canvas.ShowHandles = false;
            if (canvas.Capture && !panning) canvas.Capture = false;
            UpdateEffectControls();
            if (hadPreview) canvas.Invalidate();
            if (status != null) SetStatus(() => Hint(currentTool));
        }

        private bool CommitEffect()
        {
            if (effectSelection == null) return true;
            if (!ApplyMark(effectSelection)) return false;
            CancelDraft();
            return true;
        }

        private void PositionEffectActions()
        {
            if (effectSelection == null || effectHandle >= 0 || panning || !viewport.IsHandleCreated)
            {
                effectActions.Hide();
                return;
            }
            Rectangle image = effectSelection.Area;
            Point topLeft = viewportHost.PointToClient(canvas.PointToScreen(
                new Point((int)Math.Floor(image.Left * scale), (int)Math.Floor(image.Top * scale))));
            Point bottomRight = viewportHost.PointToClient(canvas.PointToScreen(
                new Point((int)Math.Ceiling(image.Right * scale), (int)Math.Ceiling(image.Bottom * scale))));
            var selected = Rectangle.FromLTRB(topLeft.X, topLeft.Y, bottomRight.X, bottomRight.Y);
            var available = new Rectangle(viewport.Location, viewport.ClientSize);
            available.Inflate(-3, -3);
            if (!available.IntersectsWith(selected))
            {
                effectActions.Hide();
                return;
            }
            int gap = WindowMetrics.Scale(9, WindowMetrics.For(this));
            int w = effectActions.Width, h = effectActions.Height;
            var candidates = new[] {
                new Point(selected.Right + gap, selected.Bottom + gap),
                new Point(selected.Right - w, selected.Bottom + gap),
                new Point(selected.Right + gap, selected.Bottom - h),
                new Point(selected.Right - w, selected.Top - h - gap),
                new Point(selected.Left - w - gap, selected.Bottom - h)
            };
            Rectangle placement = new Rectangle(candidates[1], effectActions.Size);
            foreach (Point p in candidates)
            {
                var test = new Rectangle(p, effectActions.Size);
                if (available.Contains(test)) { placement = test; break; }
            }
            effectActions.Location = GlassPaint.Contain(placement, available).Location;
            effectActions.BringToFront();
            effectActions.Show();
        }

        private void RefreshColors()
        {
            Color active = AnnotationColor();
            foreach (PaletteDot swatch in colorRow.Controls) swatch.Selected = swatch.Tint == active;
        }

        private Color AnnotationColor()
        {
            return currentTool == Tool.Highlight ? highlightColor : currentColor;
        }

        private static void SizeRange(Tool tool, out int min, out int max, out int initial)
        {
            switch (tool)
            {
                case Tool.Highlight: min = 3; max = 96; initial = 18; break;
                case Tool.Text: case Tool.Badge: min = 8; max = 128; initial = 28; break;
                case Tool.Mosaic: min = 2; max = 96; initial = 16; break;
                case Tool.Blur: min = 1; max = 48; initial = 6; break;
                default: min = 1; max = 40; initial = 4; break;
            }
        }

        private Point ToImage(Point local)
        {
            return new Point(Math.Min(document.Current.Width - 1, Math.Max(0, (int)(local.X / scale))),
                Math.Min(document.Current.Height - 1, Math.Max(0, (int)(local.Y / scale))));
        }

        private void CanvasDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Middle || (e.Button == MouseButtons.Left && currentTool == Tool.Pan && !reviewing))
            {
                panning = true;
                panPoint = Cursor.Position;
                panScroll = viewport.AutoScrollPosition;
                canvas.Cursor = Cursors.SizeAll;
                canvas.Capture = true;
                return;
            }
            if (e.Button != MouseButtons.Left) return;
            Point point = ToImage(e.Location);
            if (reviewing)
            {
                if (canvas.PrivacyBoxes != null)
                    for (int i = canvas.PrivacyBoxes.Count - 1; i >= 0; i--)
                    {
                        PrivacyBox box = canvas.PrivacyBoxes[i];
                        if (!privacy.Shows(box) || !box.Bounds.Contains(point)) continue;
                        box.Selected = !box.Selected;
                        privacy.UpdateState();
                        canvas.Invalidate();
                        break;
                    }
                return;
            }
            bool brush = IsEffect && (usesBrush ^ ((ModifierKeys & Keys.Shift) != 0));
            if (effectSelection != null)
            {
                if (!brush)
                {
                    effectHandle = SizeHandles.Hit(effectSelection.Area, point, HandleTolerance());
                    if (effectHandle < 0 && effectSelection.Area.Contains(point)) effectHandle = 8;
                }
                if (effectHandle >= 0)
                {
                    adjustmentStart = effectSelection.Area;
                    adjustmentPoint = point;
                    canvas.Capture = true;
                    PositionEffectActions();
                    return;
                }
                if (!CommitEffect()) return;
            }
            gestureStart = e.Location;
            pending = new Mark { Tool = currentTool, Start = point, End = point,
                Size = sizeChoice.Value, BrushRadius = brush ? brushSize.Value : 0,
                Color = AnnotationColor(), Number = document.NextBadge };
            if (brush || currentTool == Tool.Pen || currentTool == Tool.Highlight)
                pending.Points = new List<Point> { point };
            canvas.Capture = true;
            canvas.Preview = pending;
            UpdateBrushCursor();
            canvas.Invalidate();
        }

        private void CanvasMove(object sender, MouseEventArgs e)
        {
            if (panning)
            {
                Point pos = Cursor.Position;
                viewport.AutoScrollPosition = new Point(-panScroll.X + panPoint.X - pos.X, -panScroll.Y + panPoint.Y - pos.Y);
                PositionEffectActions();
                return;
            }
            Point point = ToImage(e.Location);
            canvas.MoveBrushPointer(e.Location);
            if (effectSelection != null)
            {
                if (canvas.Capture && effectHandle >= 0)
                {
                    var limit = new Rectangle(Point.Empty, document.Current.Size);
                    Rectangle rect = adjustmentStart;
                    if (effectHandle == 8)
                    {
                        rect.Offset(point.X - adjustmentPoint.X, point.Y - adjustmentPoint.Y);
                        rect = GlassPaint.Contain(rect, limit);
                    }
                    else rect = SizeHandles.Resize(rect, effectHandle, point, limit, new Size(1, 1));
                    effectSelection.Start = rect.Location;
                    effectSelection.End = new Point(rect.Right - 1, rect.Bottom - 1);
                }
                else
                {
                    int hit = SizeHandles.Hit(effectSelection.Area, point, HandleTolerance());
                    canvas.Cursor = hit >= 0 ? SizeHandles.CursorFor(hit) :
                        effectSelection.Area.Contains(point) ? Cursors.SizeAll : Cursors.Cross;
                }
                canvas.Invalidate();
                return;
            }
            if (pending == null || point == pending.End) return;
            Point prior = pending.End;
            pending.End = point;
            if (pending.Points != null) pending.Points.Add(point);
            if (pending.BrushRadius > 0)
            {
                Rectangle affected = Imaging.RectangleFrom(prior, point, true);
                affected.Inflate(pending.BrushRadius + 4, pending.BrushRadius + 4);
                canvas.InvalidateImage(affected);
            }
            else canvas.Invalidate();
        }

        private void CanvasUp(object sender, MouseEventArgs e)
        {
            if (panning)
            {
                panning = false;
                canvas.Capture = false;
                canvas.Cursor = currentTool == Tool.Pan ? Cursors.Hand : Cursors.Cross;
                PositionEffectActions();
                return;
            }
            if (effectSelection != null && effectHandle >= 0 && e.Button == MouseButtons.Left)
            {
                CanvasMove(sender, e);
                effectHandle = -1;
                canvas.Capture = false;
                PositionEffectActions();
                return;
            }
            if (pending == null || e.Button != MouseButtons.Left) return;
            CanvasMove(sender, e);
            Mark mark = pending;
            pending = null;
            canvas.Capture = false;
            canvas.Preview = null;
            canvas.Invalidate();

            if (EffectPaint.Applies(mark.Tool) && mark.BrushRadius == 0)
            {
                int minimum = WindowMetrics.Scale(3, WindowMetrics.For(this));
                if (Math.Abs(e.X - gestureStart.X) < minimum && Math.Abs(e.Y - gestureStart.Y) < minimum) return;
                effectSelection = mark;
                canvas.Preview = mark;
                canvas.ShowHandles = true;
                UpdateEffectControls();
                SetStatus(() => L.T("拖动控点微调 · 继续绘制或按 Enter 应用 · Esc 取消",
                    "Resize with handles · Continue drawing or press Enter to apply · Esc cancels"));
                return;
            }
            if (mark.Tool == Tool.Text)
            {
                using (var dialog = new TextPrompt())
                {
                    if (dialog.Present(this) != DialogResult.OK) return;
                    mark.Text = dialog.Value;
                }
                if (String.IsNullOrWhiteSpace(mark.Text)) return;
            }
            if (mark.Tool == Tool.Arrow && mark.Start == mark.End) return;
            if ((mark.Tool == Tool.Crop || mark.Tool == Tool.Rectangle || mark.Tool == Tool.Ellipse)
                && (mark.Area.Width < 2 || mark.Area.Height < 2)) return;
            if (mark.Tool == Tool.Crop && mark.Area.Size == document.Current.Size) return;
            ApplyMark(mark);
            UpdateBrushCursor();
        }

        private int HandleTolerance()
        {
            return Math.Max(1, (int)Math.Round(WindowMetrics.Scale(7, WindowMetrics.For(this)) / scale));
        }

        private bool ApplyMark(Mark mark)
        {
            try
            {
                Size oldSize = document.Current.Size;
                document.Add(mark, cache);
                if (oldSize != document.Current.Size) Fit();
                else canvas.Invalidate();
                UpdateDocumentStatus();
                SetStatus(() => Hint(currentTool));
                return true;
            }
            catch (Exception error)
            {
                Look.Error(this, L.T("无法应用编辑", "Could not apply the edit"), error);
                return false;
            }
        }

        private void UpdateDocumentStatus()
        {
            undo.Enabled = document.CanUndo;
            redo.Enabled = document.CanRedo;
            dimensions.Text = document.Current.Width + " × " + document.Current.Height + " px";
        }

        private async void StartPrivacy()
        {
            if (reviewing) { ClosePrivacy(); return; }
            if (!CommitEffect()) return;
            CancelDraft();
            reviewing = true;
            privacy.Start();
            RefreshProperties();
            canvas.Cursor = Cursors.Cross;
            canvas.MoveBrushPointer(null, 0);
            var ticket = new CancellationTokenSource();
            privacyJob = ticket;
            canvas.ScanPhase = 0;
            if (Theme.Animate)
                scanMotion.Run(ms => {
                    if (!reviewing || privacyJob != ticket) return false;
                    canvas.ScanPhase = (float)(ms % 1550 / 1550);
                    canvas.Invalidate();
                    return true;
                });
            else canvas.Invalidate();
            try
            {
                using (Bitmap snapshot = Imaging.Cut(document.Current, new Rectangle(Point.Empty, document.Current.Size)))
                {
                    PrivacyReport report = await Task.Run(() => PrivacyDetector.Scan(snapshot, ticket.Token));
                    if (IsDisposed || privacyJob != ticket || ticket.IsCancellationRequested) return;
                    canvas.PrivacyBoxes = report.Boxes;
                    privacy.Set(report);
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception e)
            {
                if (!IsDisposed && privacyJob == ticket)
                {
                    ClosePrivacy();
                    Look.Error(this, L.T("无法扫描图像", "Could not inspect image"), e);
                }
            }
            finally
            {
                if (privacyJob == ticket)
                {
                    privacyJob = null;
                    scanMotion.Stop();
                    canvas.ScanPhase = -1;
                    canvas.Invalidate();
                }
                ticket.Dispose();
            }
        }

        private void ClosePrivacy()
        {
            if (!reviewing) return;
            reviewing = false;
            if (privacyJob != null) { privacyJob.Cancel(); privacyJob = null; }
            scanMotion.Stop();
            privacy.Hide();
            canvas.ScanPhase = -1;
            canvas.PrivacyBoxes = null;
            canvas.Cursor = currentTool == Tool.Pan ? Cursors.Hand : Cursors.Cross;
            RefreshProperties();
            UpdateBrushCursor();
            canvas.Invalidate();
        }

        private void ApplyPrivacy()
        {
            Rectangle[] boxes = privacy.Selected();
            if (boxes.Length == 0) return;
            if (ApplyMark(new Mark { Tool = Tool.PrivacyBatch, Redactions = boxes, RedactionStyle = privacy.Style }))
            {
                ClosePrivacy();
                Toast.ShowAt(this, L.T("已应用脱敏", "Redactions applied"));
            }
        }

        private void MoveHistory(int offset)
        {
            if (reviewing) ClosePrivacy();
            CancelDraft();
            if (offset < 0 && !document.CanUndo || offset > 0 && !document.CanRedo) return;
            try
            {
                Size before = document.Current.Size;
                document.Move(offset);
                cache.Reset();
                if (before != document.Current.Size) Fit();
                else canvas.Invalidate();
                UpdateDocumentStatus();
                SetStatus(() => offset < 0 ? L.T("已撤销", "Undone") : L.T("已重做", "Redone"));
            }
            catch (Exception error) { Look.Error(this, L.T("无法更新编辑历史", "Could not update edit history"), error); }
        }

        private void Copy()
        {
            if (!CanExport()) return;
            try
            {
                Imaging.Copy(document.Current);
                Toast.ShowAt(this, L.T("已复制到剪贴板", "Copied to the clipboard"));
            }
            catch (Exception error) { Look.Error(this, L.T("无法复制图片", "Could not copy the image"), error); }
        }

        private void Save()
        {
            if (!CanExport()) return;
            try
            {
                string path;
                if (Imaging.SaveDialog(this, document.Current, out path))
                    Toast.ShowAt(this, L.T("已保存 ", "Saved ") + Path.GetFileName(path));
            }
            catch (Exception error) { Look.Error(this, L.T("无法保存图片", "Could not save the image"), error); }
        }

        private void Fit() { fitting = true; Reflow(null); }

        private void Zoom(float multiplier, Point? location)
        {
            Point anchor = location ?? new Point(viewport.ClientSize.Width / 2, viewport.ClientSize.Height / 2);
            var reference = new PointF((anchor.X - canvas.Left) / scale, (anchor.Y - canvas.Top) / scale);
            fitting = false;
            scale = ClampScale(scale * multiplier);
            Reflow(new ZoomAnchor(anchor, reference));
        }

        private float ClampScale(float value)
        {
            int largest = Math.Max(document.Current.Width, document.Current.Height);
            return Math.Max(0.02F, Math.Min(Math.Min(4F, 28000F / largest), value));
        }

        private struct ZoomAnchor
        {
            internal Point View;
            internal PointF Image;
            internal ZoomAnchor(Point view, PointF image) { View = view; Image = image; }
        }

        private void Reflow(ZoomAnchor? anchor)
        {
            if (reflowing || viewport.Width <= 48 || viewport.Height <= 48 || canvas == null) return;
            reflowing = true;
            try { ReflowCanvas(anchor); }
            finally { reflowing = false; }
        }

        private void ReflowCanvas(ZoomAnchor? anchor)
        {
            Size image = document.Current.Size;
            int fullWidth = viewport.Width, fullHeight = viewport.Height;
            int padding = WindowMetrics.Scale(16, WindowMetrics.For(this));
            int scrollWidth = SystemInformation.VerticalScrollBarWidth;
            int scrollHeight = SystemInformation.HorizontalScrollBarHeight;
            bool tall = image.Height > image.Width * 2.1;
            if (fitting)
            {
                float byWidth = (float)(fullWidth - 2 * padding - (tall ? scrollWidth : 0)) / image.Width;
                float byHeight = (float)(fullHeight - 2 * padding) / image.Height;
                scale = ClampScale(Math.Min(1, tall ? byWidth : Math.Min(byHeight, byWidth)));
            }
            else scale = ClampScale(scale);

            var scaled = new Size(Math.Max(1, (int)Math.Round(image.Width * scale)),
                Math.Max(1, (int)Math.Round(image.Height * scale)));
            int viewWidth = fullWidth, viewHeight = fullHeight;
            if (scaled.Height + 2 * padding > viewHeight) viewWidth -= scrollWidth;
            if (scaled.Width + 2 * padding > viewWidth) viewHeight -= scrollHeight;
            if (viewWidth == fullWidth && scaled.Height + 2 * padding > viewHeight) viewWidth -= scrollWidth;
            var nextOrigin = new Point(Math.Max(padding, (viewWidth - scaled.Width) / 2),
                Math.Max(padding, (viewHeight - scaled.Height) / 2));
            Point oldScroll = viewport.AutoScrollPosition;
            Point newScroll = fitting ? Point.Empty : new Point(-oldScroll.X, -oldScroll.Y);
            if (anchor.HasValue)
            {
                ZoomAnchor target = anchor.Value;
                newScroll = new Point(Math.Max(0, (int)(nextOrigin.X + target.Image.X * scale - target.View.X)),
                    Math.Max(0, (int)(nextOrigin.Y + target.Image.Y * scale - target.View.Y)));
            }
            if (canvas.Size != scaled || imageOrigin != nextOrigin)
            {
                viewport.SuspendLayout();
                viewport.AutoScrollPosition = Point.Empty;
                canvas.Bounds = new Rectangle(nextOrigin, scaled);
                viewport.AutoScrollMinSize = new Size(scaled.Width + 2 * padding, scaled.Height + 2 * padding);
                viewport.ResumeLayout(true);
                imageOrigin = nextOrigin;
            }
            viewport.AutoScrollPosition = newScroll;
            canvas.ScaleFactor = scale;
            zoomLabel.Text = ((int)Math.Round(scale * 100)) + "%";
            PositionEffectActions();
            canvas.Invalidate();
        }

        internal bool RouteWheel(int delta)
        {
            Rectangle bounds = viewport.RectangleToScreen(viewport.ClientRectangle);
            if (!bounds.Contains(Cursor.Position)) return false;
            if ((ModifierKeys & Keys.Alt) != 0) { AdjustSize(Math.Sign(delta)); return true; }
            if (pending != null || panning) return true;
            if ((ModifierKeys & Keys.Control) != 0)
            {
                Zoom((float)Math.Pow(1.25, delta / 120.0), viewport.PointToClient(Cursor.Position));
                return true;
            }
            Point position = viewport.AutoScrollPosition;
            int movement = delta * 62 / 120;
            bool horizontal = viewport.HorizontalScroll.Visible &&
                (!viewport.VerticalScroll.Visible || (ModifierKeys & Keys.Shift) != 0);
            viewport.AutoScrollPosition = horizontal
                ? new Point(Math.Max(0, -position.X - movement), -position.Y)
                : new Point(-position.X, Math.Max(0, -position.Y - movement));
            PositionEffectActions();
            return true;
        }

        private void AdjustSize(int direction)
        {
            if (direction == 0 || currentTool == Tool.Cover || currentTool == Tool.Crop || currentTool == Tool.Pan) return;
            bool brush = IsEffect && EffectiveBrush && effectSelection == null;
            var slider = brush ? brushSize : sizeChoice;
            slider.Value += direction * (brush ? 2 : 1);
            Toast.ShowAt(this, (brush ? L.T("笔刷大小 ", "Brush size ") : optionsLabel.Text + " ") + slider.Value + " px");
        }

        private void ShiftMode(bool down)
        {
            if (shiftDown == down) return;
            shiftDown = down;
            if (IsEffect) UpdateEffectControls();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.ShiftKey) ShiftMode(true);
            base.OnKeyDown(e);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.ShiftKey) ShiftMode(false);
            base.OnKeyUp(e);
        }

        protected override void OnDeactivate(EventArgs e)
        {
            ShiftMode(false);
            base.OnDeactivate(e);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Control | Keys.C: Copy(); return true;
                case Keys.Control | Keys.S: Save(); return true;
                case Keys.Control | Keys.O: openImage(this); return true;
                case Keys.Control | Keys.N: capture(false, this); return true;
                case Keys.Control | Keys.L: capture(true, this); return true;
                case Keys.Control | Keys.Z: MoveHistory(-1); return true;
                case Keys.Control | Keys.Shift | Keys.Z:
                case Keys.Control | Keys.Y: MoveHistory(1); return true;
                case Keys.Control | Keys.D: Pin(); return true;
                case Keys.Control | Keys.D0: Fit(); return true;
                case Keys.OemOpenBrackets: AdjustSize(-1); return true;
                case Keys.OemCloseBrackets: AdjustSize(1); return true;
                case Keys.Enter: if (effectSelection != null) { CommitEffect(); return true; } break;
                case Keys.Escape:
                    if (reviewing) { ClosePrivacy(); return true; }
                    if (effectSelection != null) { CancelDraft(); SetStatus(() => Hint(currentTool)); return true; }
                    if (pending != null || panning) { canvas.Capture = false; return true; }
                    break;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }

    internal sealed class ImageView : Control
    {
        private readonly ImageDocument document;
        internal Mark Preview;
        private readonly EffectCache effects;
        internal PrivacyReview Privacy;
        internal List<PrivacyBox> PrivacyBoxes;
        internal float ScanPhase = -1;
        private Point? brushPointer;
        private int brushRadius;
        internal bool ShowHandles;
        internal float ScaleFactor = 1;

        internal ImageView(ImageDocument document, EffectCache effects)
        {
            this.document = document;
            this.effects = effects;
            BackColor = Color.White;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.Opaque, true);
        }

        internal void InvalidateImage(Rectangle bounds)
        {
            Invalidate(Rectangle.FromLTRB((int)Math.Floor(bounds.Left * ScaleFactor),
                (int)Math.Floor(bounds.Top * ScaleFactor), (int)Math.Ceiling(bounds.Right * ScaleFactor),
                (int)Math.Ceiling(bounds.Bottom * ScaleFactor)));
        }

        internal void MoveBrushPointer(Point? location, int? newRadius = null)
        {
            InvalidateBrush(brushPointer, brushRadius);
            brushPointer = location;
            if (newRadius.HasValue) brushRadius = newRadius.Value;
            InvalidateBrush(brushPointer, brushRadius);
        }

        private void InvalidateBrush(Point? point, int radius)
        {
            if (!point.HasValue || radius <= 0) return;
            int pad = (int)Math.Ceiling(Math.Max(3, radius * ScaleFactor) + 4 * WindowMetrics.For(this) / 96F);
            Invalidate(new Rectangle(point.Value.X - pad, point.Value.Y - pad, 2 * pad + 1, 2 * pad + 1));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Rectangle clip = Rectangle.Intersect(ClientRectangle, e.ClipRectangle);
            if (clip.IsEmpty) return;
            using (BufferedGraphics buffer = BufferedGraphicsManager.Current.Allocate(e.Graphics, clip))
            {
                PaintFrame(buffer.Graphics, clip);
                buffer.Render(e.Graphics);
            }
        }

        private void PaintFrame(Graphics graphics, Rectangle clip)
        {
            Bitmap bitmap = document.Current;
            if (ScaleFactor == 1) graphics.DrawImageUnscaled(bitmap, 0, 0);
            else
            {
                graphics.InterpolationMode = ScaleFactor > 1 ?
                    InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
                graphics.PixelOffsetMode = PixelOffsetMode.Half;
                Rectangle visible = clip;
                float sx = (float)Width / bitmap.Width, sy = (float)Height / bitmap.Height;
                int left = Math.Max(0, (int)Math.Floor(visible.Left / sx) - 2);
                int top = Math.Max(0, (int)Math.Floor(visible.Top / sy) - 2);
                int right = Math.Min(bitmap.Width, (int)Math.Ceiling(visible.Right / sx) + 2);
                int bottom = Math.Min(bitmap.Height, (int)Math.Ceiling(visible.Bottom / sy) + 2);
                var destination = RectangleF.FromLTRB(left * sx, top * sy, right * sx, bottom * sy);
                if (right > left && bottom > top)
                    graphics.DrawImage(bitmap, destination, RectangleF.FromLTRB(left, top, right, bottom), GraphicsUnit.Pixel);
            }
            if (Preview != null)
            {
                var state = graphics.Save();
                graphics.ScaleTransform(ScaleFactor, ScaleFactor);
                if (EffectPaint.Applies(Preview.Tool)) effects.Draw(graphics, bitmap, Preview);
                else Preview.Draw(graphics, true);
                if (ShowHandles)
                {
                    GlassPaint.Quality(graphics);
                    using (var border = new Pen(Theme.Accent, 1F / ScaleFactor))
                        graphics.DrawRectangle(border, Preview.Area);
                    SizeHandles.Draw(graphics, Preview.Area, WindowMetrics.For(this) / (96F * ScaleFactor));
                }
                graphics.Restore(state);
            }
            if (ScanPhase >= 0)
            {
                float y = Math.Max(0, (Height - 6) * ScanPhase);
                var band = new RectangleF(0, y, Math.Max(1, Width), Math.Max(1, WindowMetrics.Scale(26, WindowMetrics.For(this))));
                using (var glow = new LinearGradientBrush(band, Color.FromArgb(142, Theme.Accent), Color.Transparent, LinearGradientMode.Vertical))
                    graphics.FillRectangle(glow, band);
            }
            if (PrivacyBoxes != null)
            {
                var state = graphics.Save();
                graphics.ScaleTransform(ScaleFactor, ScaleFactor);
                GlassPaint.Quality(graphics);
                foreach (PrivacyBox box in PrivacyBoxes)
                {
                    if (!Privacy.Shows(box)) continue;
                    Color amber = Theme.Rgb(0xE6A23A);
                    if (box.Selected)
                        using (var tint = new SolidBrush(Color.FromArgb(68, amber))) graphics.FillRectangle(tint, box.Bounds);
                    using (var edge = new Pen(Color.FromArgb(box.Selected ? 245 : 120, amber), 1.35F / ScaleFactor)
                        { DashStyle = box.Selected ? DashStyle.Solid : DashStyle.Dash })
                        graphics.DrawRectangle(edge, box.Bounds);
                }
                graphics.Restore(state);
            }
            if (brushPointer.HasValue && brushRadius > 0)
            {
                Point point = brushPointer.Value;
                float radius = Math.Max(3, brushRadius * ScaleFactor), unit = WindowMetrics.For(this) / 96F;
                var ring = new RectangleF(point.X - radius, point.Y - radius, radius * 2, radius * 2);
                GlassPaint.Quality(graphics);
                using (var outline = new Pen(Color.FromArgb(145, Color.Black), 2.5F * unit))
                using (var light = new Pen(Color.FromArgb(188, Color.White), unit))
                {
                    graphics.DrawEllipse(outline, ring);
                    graphics.DrawEllipse(light, ring);
                }
            }
        }
    }

    internal sealed class WheelRouter : IMessageFilter
    {
        public bool PreFilterMessage(ref Message m)
        {
            const int mouseWheel = 0x020A;
            if (m.Msg != mouseWheel) return false;
            Editor editor = Form.ActiveForm as Editor;
            return editor != null && editor.RouteWheel(unchecked((short)(m.WParam.ToInt64() >> 16)));
        }
    }

    internal sealed class TextPrompt : GlassWindow
    {
        private readonly TextBox entry;
        private readonly GlassButton accept, cancel;
        internal string Value { get { return entry.Text; } }

        internal TextPrompt()
        {
            entry = new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical,
                MaxLength = 1200, AcceptsReturn = true, BorderStyle = BorderStyle.FixedSingle };
            accept = Look.Button(() => L.T("插入文字", "Insert Text"), null, true);
            accept.DialogResult = DialogResult.OK;
            cancel = Look.Button(() => L.Cancel, null, false);
            cancel.DialogResult = DialogResult.Cancel;
            CancelButton = cancel;
            Controls.AddRange(new Control[] { entry, accept, cancel });
            ActiveControl = entry;
            Look.Bind(this, delegate {
                Text = L.T("添加文字", "Add Text");
                entry.AccessibleName = L.T("标注内容", "Annotation text");
                entry.BackColor = Theme.Layer;
                entry.ForeColor = Theme.Text;
                if (IsHandleCreated) MeasureLayout();
            });
        }

        internal DialogResult Present(Form owner)
        {
            OpenAt(new Size(426, 212), Screen.FromControl(owner).WorkingArea, null);
            return ShowDialog(owner);
        }

        protected override bool DragAnywhere { get { return true; } }

        protected override void MeasureLayout()
        {
            Place(entry, 16, 45, 394, 106);
            Place(cancel, 212, 165, 82, 32);
            Place(accept, 300, 165, 110, 32);
            entry.Font = Look.Font(14, Dpi, false, false);
            accept.Font = cancel.Font = Look.Font(13, Dpi, true, false);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            TextRenderer.DrawText(e.Graphics, Text, Look.Font(14, Dpi, true, false),
                new Rectangle(S(16), S(11), Width - S(32), S(28)), Theme.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.Enter)) { DialogResult = DialogResult.OK; return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
