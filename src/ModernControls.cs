using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace DualSenseHub
{
    public static class AppAssets
    {
        public static Icon LoadAppIcon()
        {
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("app-icon.ico"))
                {
                    if (s != null)
                    {
                        return new Icon(s);
                    }
                }
            }
            catch
            {
            }

            try
            {
                string localIco = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets\\app-icon.ico");
                if (File.Exists(localIco))
                {
                    return new Icon(localIco);
                }
            }
            catch
            {
            }

            using (Bitmap bmp = new Bitmap(32, 32))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);
                    using (SolidBrush bg = new SolidBrush(Color.FromArgb(18, 24, 38)))
                    {
                        g.FillEllipse(bg, 1, 1, 30, 30);
                    }
                    using (Pen ring = new Pen(UiTheme.AccentBlue, 2.2f))
                    {
                        g.DrawEllipse(ring, 2, 2, 28, 28);
                    }
                    using (SolidBrush led = new SolidBrush(UiTheme.AccentCyan))
                    {
                        g.FillRectangle(led, 10, 13, 12, 5);
                    }
                }
                return Icon.FromHandle(bmp.GetHicon());
            }
        }

        public static Image LoadAppLogoImage()
        {
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("app-icon.png"))
                {
                    if (s != null)
                    {
                        using (Image tmp = Image.FromStream(s))
                        {
                            return new Bitmap(tmp);
                        }
                    }
                }
            }
            catch
            {
            }

            try
            {
                string localPng = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets\\app-icon.png");
                if (File.Exists(localPng))
                {
                    using (Image tmp = Image.FromFile(localPng))
                    {
                        return new Bitmap(tmp);
                    }
                }
            }
            catch
            {
            }

            using (Icon ico = LoadAppIcon())
            {
                return ico.ToBitmap();
            }
        }
    }

    public sealed class DarkMenuColorTable : ProfessionalColorTable
    {
        public override Color MenuBorder { get { return UiTheme.BorderHairline; } }
        public override Color MenuItemBorder { get { return UiTheme.BorderStrong; } }
        public override Color MenuItemSelected { get { return UiTheme.BgSurfaceElevated; } }
        public override Color MenuItemSelectedGradientBegin { get { return UiTheme.BgSurfaceElevated; } }
        public override Color MenuItemSelectedGradientEnd { get { return UiTheme.BgSurfaceElevated; } }
        public override Color MenuItemPressedGradientBegin { get { return UiTheme.BgControl; } }
        public override Color MenuItemPressedGradientEnd { get { return UiTheme.BgControl; } }
        public override Color ToolStripDropDownBackground { get { return UiTheme.BgSurface; } }
        public override Color ImageMarginGradientBegin { get { return UiTheme.BgSurface; } }
        public override Color ImageMarginGradientMiddle { get { return UiTheme.BgSurface; } }
        public override Color ImageMarginGradientEnd { get { return UiTheme.BgSurface; } }
        public override Color SeparatorDark { get { return UiTheme.BorderHairline; } }
        public override Color SeparatorLight { get { return UiTheme.BorderHairline; } }
        public override Color CheckBackground { get { return Color.FromArgb(26, 40, 68); } }
        public override Color CheckSelectedBackground { get { return Color.FromArgb(37, 99, 235); } }
        public override Color CheckPressedBackground { get { return Color.FromArgb(37, 99, 235); } }
    }

    public sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        public DarkMenuRenderer() : base(new DarkMenuColorTable())
        {
            RoundedEdges = false;
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? UiTheme.TextPrimary : UiTheme.TextMuted;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF box = new RectangleF(e.ImageRectangle.X + 2f, e.ImageRectangle.Y + 2f, 16f, 16f);
            using (SolidBrush br = new SolidBrush(UiTheme.AccentBlue))
            using (Pen check = new Pen(Color.White, 1.8f))
            {
                UiGfx.FillRoundedRect(g, br, box, 4f);
                g.DrawLine(check, box.X + 3.5f, box.Y + 8.5f, box.X + 7f, box.Y + 12f);
                g.DrawLine(check, box.X + 7f, box.Y + 12f, box.X + 12.5f, box.Y + 4.5f);
            }
        }
    }
    public static class UiTheme
    {
        public static readonly Color BgCanvas = Color.FromArgb(11, 14, 20);
        public static readonly Color BgSidebar = Color.FromArgb(15, 19, 28);
        public static readonly Color BgSurface = Color.FromArgb(21, 27, 40);
        public static readonly Color BgSurfaceElevated = Color.FromArgb(28, 36, 54);
        public static readonly Color BgControl = Color.FromArgb(30, 39, 56);
        public static readonly Color BgInput = Color.FromArgb(15, 20, 30);
        public static readonly Color BorderHairline = Color.FromArgb(37, 48, 71);
        public static readonly Color BorderStrong = Color.FromArgb(56, 72, 104);

        public static readonly Color AccentBlue = Color.FromArgb(59, 130, 246);
        public static readonly Color AccentBlueHover = Color.FromArgb(37, 99, 235);
        public static readonly Color AccentCyan = Color.FromArgb(56, 189, 248);
        public static readonly Color AccentGreen = Color.FromArgb(34, 197, 94);
        public static readonly Color AccentAmber = Color.FromArgb(245, 158, 11);
        public static readonly Color AccentRed = Color.FromArgb(239, 68, 68);

        public static readonly Color TextPrimary = Color.FromArgb(241, 245, 249);
        public static readonly Color TextSecondary = Color.FromArgb(148, 163, 184);
        public static readonly Color TextMuted = Color.FromArgb(132, 148, 170);
    }

    public static class UiGfx
    {
        public static GraphicsPath CreateRoundedRect(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            if (rect.Width <= 0f || rect.Height <= 0f)
            {
                path.AddRectangle(new RectangleF(rect.X, rect.Y, 1f, 1f));
                return path;
            }
            float maxR = Math.Min(rect.Width, rect.Height) * 0.5f;
            float r = Math.Min(radius, maxR);
            if (r <= 0.5f)
            {
                path.AddRectangle(rect);
                path.CloseFigure();
                return path;
            }

            float d = r * 2f;
            path.AddArc(rect.X, rect.Y, d, d, 180f, 90f);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270f, 90f);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0f, 90f);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        public static void FillRoundedRect(Graphics g, Brush brush, RectangleF rect, float radius)
        {
            using (GraphicsPath path = CreateRoundedRect(rect, radius))
            {
                g.FillPath(brush, path);
            }
        }

        public static void DrawRoundedRect(Graphics g, Pen pen, RectangleF rect, float radius)
        {
            using (GraphicsPath path = CreateRoundedRect(rect, radius))
            {
                g.DrawPath(pen, path);
            }
        }

        public static Color Blend(Color c1, Color c2, float t)
        {
            if (t <= 0f) return c1;
            if (t >= 1f) return c2;
            int a = (int)Math.Round(c1.A + (c2.A - c1.A) * t);
            int r = (int)Math.Round(c1.R + (c2.R - c1.R) * t);
            int g = (int)Math.Round(c1.G + (c2.G - c1.G) * t);
            int b = (int)Math.Round(c1.B + (c2.B - c1.B) * t);
            return Color.FromArgb(a, r, g, b);
        }
    }

    public sealed class RoundedCard : Panel
    {
        private int _cornerRadius = 12;
        private Color _surfaceColor = UiTheme.BgSurface;
        private Color _borderColor = UiTheme.BorderHairline;
        private string _cardTitle = "";
        private string _cardSubtitle = "";

        public int CornerRadius
        {
            get { return _cornerRadius; }
            set { _cornerRadius = Math.Max(0, value); Invalidate(); }
        }

        public Color SurfaceColor
        {
            get { return _surfaceColor; }
            set { _surfaceColor = value; BackColor = value; Invalidate(); }
        }

        public Color BorderColor
        {
            get { return _borderColor; }
            set { _borderColor = value; Invalidate(); }
        }

        public string CardTitle
        {
            get { return _cardTitle; }
            set { _cardTitle = value ?? ""; Invalidate(); }
        }

        public string CardSubtitle
        {
            get { return _cardSubtitle; }
            set { _cardSubtitle = value ?? ""; Invalidate(); }
        }

        public RoundedCard()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = UiTheme.BgSurface;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Color outerBg = Parent != null ? Parent.BackColor : UiTheme.BgCanvas;
            e.Graphics.Clear(outerBg);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            RectangleF bounds = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (SolidBrush fill = new SolidBrush(_surfaceColor))
            {
                UiGfx.FillRoundedRect(g, fill, bounds, _cornerRadius);
            }
            using (Pen border = new Pen(_borderColor, 1f))
            {
                UiGfx.DrawRoundedRect(g, border, bounds, _cornerRadius);
            }

            if (!string.IsNullOrEmpty(_cardTitle))
            {
                using (Font fTitle = new Font("Segoe UI", 10.5f, FontStyle.Bold))
                using (SolidBrush bTitle = new SolidBrush(UiTheme.TextPrimary))
                {
                    g.DrawString(_cardTitle, fTitle, bTitle, new RectangleF(18f, 13f, Width - 36f, 22f));
                }
            }

            if (!string.IsNullOrEmpty(_cardSubtitle))
            {
                using (Font fSub = new Font("Segoe UI", 8.5f))
                using (SolidBrush bSub = new SolidBrush(UiTheme.TextSecondary))
                {
                    g.DrawString(_cardSubtitle, fSub, bSub, new RectangleF(18f, 36f, Width - 36f, 18f));
                }
            }
        }
    }

    public enum ModernButtonVariant
    {
        Primary,
        Secondary,
        Success,
        Danger,
        Ghost
    }

    public sealed class ModernButton : Control
    {
        private ModernButtonVariant _variant = ModernButtonVariant.Secondary;
        private int _cornerRadius = 8;
        private Color _customFillColor = Color.Empty;
        private Color _customBorderColor = Color.Empty;
        private Color _customTextColor = Color.Empty;
        private StringAlignment _textAlignment = StringAlignment.Center;
        private bool _noRestBorder;
        private bool _hover;
        private bool _pressed;

        public ModernButtonVariant Variant
        {
            get { return _variant; }
            set { _variant = value; Invalidate(); }
        }

        public int CornerRadius
        {
            get { return _cornerRadius; }
            set { _cornerRadius = Math.Max(0, value); Invalidate(); }
        }

        public Color CustomFillColor
        {
            get { return _customFillColor; }
            set { _customFillColor = value; Invalidate(); }
        }

        public Color CustomBorderColor
        {
            get { return _customBorderColor; }
            set { _customBorderColor = value; Invalidate(); }
        }

        public Color CustomTextColor
        {
            get { return _customTextColor; }
            set { _customTextColor = value; Invalidate(); }
        }

        public StringAlignment TextAlignment
        {
            get { return _textAlignment; }
            set { _textAlignment = value; Invalidate(); }
        }

        public bool NoRestBorder
        {
            get { return _noRestBorder; }
            set { _noRestBorder = value; Invalidate(); }
        }

        public ModernButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 9.2f, FontStyle.Bold);
            Size = new Size(120, 34);
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            Color outer = Parent != null ? Parent.BackColor : UiTheme.BgSurface;
            pevent.Graphics.Clear(outer);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            _pressed = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && Enabled)
            {
                _pressed = true;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_pressed)
            {
                _pressed = false;
                Invalidate();
            }
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter))
            {
                OnClick(EventArgs.Empty);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color bg;
            Color border;
            Color fg;

            if (!_customFillColor.IsEmpty)
            {
                bg = _customFillColor;
                border = !_customBorderColor.IsEmpty ? _customBorderColor : UiGfx.Blend(_customFillColor, Color.White, 0.14f);
                fg = !_customTextColor.IsEmpty ? _customTextColor : UiTheme.TextPrimary;
            }
            else if (_variant == ModernButtonVariant.Primary)
            {
                bg = UiTheme.AccentBlue;
                border = Color.FromArgb(96, 165, 250);
                fg = Color.White;
            }
            else if (_variant == ModernButtonVariant.Success)
            {
                bg = Color.FromArgb(22, 163, 74);
                border = UiTheme.AccentGreen;
                fg = Color.White;
            }
            else if (_variant == ModernButtonVariant.Danger)
            {
                bg = Color.FromArgb(72, 28, 34);
                border = Color.FromArgb(145, 50, 62);
                fg = Color.FromArgb(254, 202, 202);
            }
            else if (_variant == ModernButtonVariant.Ghost)
            {
                bg = Parent != null ? Parent.BackColor : UiTheme.BgSurface;
                border = _noRestBorder ? bg : UiTheme.BorderHairline;
                fg = UiTheme.TextSecondary;
            }
            else
            {
                bg = UiTheme.BgControl;
                border = UiTheme.BorderHairline;
                fg = !_customTextColor.IsEmpty ? _customTextColor : UiTheme.TextPrimary;
            }

            if (!Enabled)
            {
                if (_customFillColor.IsEmpty)
                {
                    bg = UiGfx.Blend(bg, UiTheme.BgCanvas, 0.55f);
                    border = UiTheme.BorderHairline;
                    fg = UiTheme.TextMuted;
                }
            }
            else if (_pressed)
            {
                bg = UiGfx.Blend(bg, Color.Black, 0.22f);
            }
            else if (_hover)
            {
                if (_variant == ModernButtonVariant.Ghost)
                {
                    bg = UiTheme.BgControl;
                    border = UiTheme.BorderHairline;
                    fg = UiTheme.TextPrimary;
                }
                else
                {
                    bg = UiGfx.Blend(bg, Color.White, 0.10f);
                    border = UiGfx.Blend(border, Color.White, 0.18f);
                }
            }

            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (SolidBrush br = new SolidBrush(bg))
            {
                UiGfx.FillRoundedRect(g, br, rect, _cornerRadius);
            }
            using (Pen pen = new Pen(border, 1f))
            {
                UiGfx.DrawRoundedRect(g, pen, rect, _cornerRadius);
            }

            using (SolidBrush textBr = new SolidBrush(fg))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = _textAlignment;
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                float padX = _textAlignment == StringAlignment.Near ? 10f : 6f;
                g.DrawString(Text, Font, textBr, new RectangleF(padX, 0f, Math.Max(10f, Width - padX - 6f), Height), sf);
            }
        }
    }

    public sealed class ModernToggle : Control
    {
        private bool _checked;
        private bool _hover;

        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked != value)
                {
                    _checked = value;
                    Invalidate();
                    EventHandler handler = CheckedChanged;
                    if (handler != null) handler(this, EventArgs.Empty);
                }
            }
        }

        public ModernToggle()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 9.3f);
            ForeColor = UiTheme.TextPrimary;
            Size = new Size(320, 26);
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            Color outer = Parent != null ? Parent.BackColor : UiTheme.BgSurface;
            pevent.Graphics.Clear(outer);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            Invalidate();
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (Enabled)
            {
                Checked = !Checked;
            }
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            float trackW = 40f;
            float trackH = 22f;
            float trackY = (Height - trackH) * 0.5f;
            RectangleF trackRect = new RectangleF(1f, trackY, trackW, trackH);

            Color trackFill;
            Color trackBorder;
            if (!Enabled)
            {
                trackFill = UiTheme.BgInput;
                trackBorder = UiTheme.BorderHairline;
            }
            else if (_checked)
            {
                trackFill = _hover ? UiGfx.Blend(UiTheme.AccentBlue, Color.White, 0.12f) : UiTheme.AccentBlue;
                trackBorder = Color.FromArgb(96, 165, 250);
            }
            else
            {
                trackFill = _hover ? UiTheme.BgSurfaceElevated : UiTheme.BgControl;
                trackBorder = _hover ? UiTheme.BorderStrong : UiTheme.BorderHairline;
            }

            using (SolidBrush brTrack = new SolidBrush(trackFill))
            using (Pen penTrack = new Pen(trackBorder, 1f))
            {
                UiGfx.FillRoundedRect(g, brTrack, trackRect, trackH * 0.5f);
                UiGfx.DrawRoundedRect(g, penTrack, trackRect, trackH * 0.5f);
            }

            float knobSize = 16f;
            float knobX = _checked ? (trackRect.Right - knobSize - 3f) : (trackRect.X + 3f);
            float knobY = trackRect.Y + (trackH - knobSize) * 0.5f;
            Color knobColor = Enabled ? Color.White : UiTheme.TextMuted;
            using (SolidBrush brKnob = new SolidBrush(knobColor))
            {
                g.FillEllipse(brKnob, knobX, knobY, knobSize, knobSize);
            }

            Color textCol = Enabled ? ForeColor : UiTheme.TextMuted;
            using (SolidBrush brText = new SolidBrush(textCol))
            using (StringFormat sf = new StringFormat())
            {
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(Text, Font, brText, new RectangleF(trackW + 11f, 0f, Math.Max(10f, Width - trackW - 14f), Height), sf);
            }
        }
    }

    public sealed class ModernSlider : Control
    {
        private int _minimum;
        private int _maximum = 255;
        private int _value;
        private Color _accentColor = UiTheme.AccentBlue;
        private bool _dragging;
        private bool _hover;

        public event EventHandler ValueChanged;

        public int Minimum
        {
            get { return _minimum; }
            set
            {
                _minimum = value;
                if (_maximum < _minimum) _maximum = _minimum;
                Value = _value;
                Invalidate();
            }
        }

        public int Maximum
        {
            get { return _maximum; }
            set
            {
                _maximum = Math.Max(_minimum, value);
                Value = _value;
                Invalidate();
            }
        }

        public int Value
        {
            get { return _value; }
            set
            {
                int clamped = Math.Max(_minimum, Math.Min(_maximum, value));
                if (_value != clamped)
                {
                    _value = clamped;
                    Invalidate();
                    EventHandler handler = ValueChanged;
                    if (handler != null) handler(this, EventArgs.Empty);
                }
            }
        }

        public Color AccentColor
        {
            get { return _accentColor; }
            set { _accentColor = value; Invalidate(); }
        }

        public ModernSlider()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Size = new Size(240, 26);
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            Color outer = Parent != null ? Parent.BackColor : UiTheme.BgSurface;
            pevent.Graphics.Clear(outer);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!Enabled || e.Button != MouseButtons.Left) return;
            _dragging = true;
            Capture = true;
            SetValueFromX(e.X);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging && Enabled)
            {
                SetValueFromX(e.X);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_dragging)
            {
                _dragging = false;
                Capture = false;
                Invalidate();
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!Enabled) return;
            int step = Math.Max(1, (_maximum - _minimum) / 25);
            Value = _value + (e.Delta > 0 ? step : -step);
        }

        private void SetValueFromX(int x)
        {
            int pad = 9;
            int trackW = Math.Max(1, Width - pad * 2);
            double ratio = (x - pad) / (double)trackW;
            if (ratio < 0.0) ratio = 0.0;
            if (ratio > 1.0) ratio = 1.0;
            int v = _minimum + (int)Math.Round(ratio * (_maximum - _minimum));
            Value = v;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int pad = 9;
            float trackW = Math.Max(4f, Width - pad * 2);
            float trackH = 6f;
            float trackY = (Height - trackH) * 0.5f;

            RectangleF trackBg = new RectangleF(pad, trackY, trackW, trackH);
            using (SolidBrush brBg = new SolidBrush(Color.FromArgb(40, 52, 76)))
            using (Pen penBg = new Pen(Color.FromArgb(56, 72, 104), 1f))
            {
                UiGfx.FillRoundedRect(g, brBg, trackBg, trackH * 0.5f);
                UiGfx.DrawRoundedRect(g, penBg, trackBg, trackH * 0.5f);
            }

            double ratio = (_maximum > _minimum) ? ((_value - _minimum) / (double)(_maximum - _minimum)) : 0.0;
            float thumbX = pad + (float)(ratio * trackW);
            Color activeCol = Enabled ? _accentColor : UiTheme.TextMuted;

            if (thumbX > pad + 1f)
            {
                RectangleF activeRect = new RectangleF(pad, trackY, thumbX - pad, trackH);
                using (SolidBrush brAct = new SolidBrush(activeCol))
                {
                    UiGfx.FillRoundedRect(g, brAct, activeRect, trackH * 0.5f);
                }
            }

            float cy = Height * 0.5f;
            if (Enabled && (_hover || _dragging))
            {
                using (SolidBrush halo = new SolidBrush(Color.FromArgb(55, activeCol)))
                {
                    g.FillEllipse(halo, thumbX - 11f, cy - 11f, 22f, 22f);
                }
            }

            float thumbR = (_hover || _dragging) ? 7.5f : 6.5f;
            using (SolidBrush thumbFill = new SolidBrush(Enabled ? Color.White : UiTheme.TextSecondary))
            using (Pen thumbBorder = new Pen(activeCol, 2f))
            {
                g.FillEllipse(thumbFill, thumbX - thumbR, cy - thumbR, thumbR * 2f, thumbR * 2f);
                g.DrawEllipse(thumbBorder, thumbX - thumbR, cy - thumbR, thumbR * 2f, thumbR * 2f);
            }
        }
    }

    public sealed class ModernSegmented : Control
    {
        private string[] _items = new string[0];
        private int _selectedIndex;
        private int _hoverIndex = -1;
        private bool _accentActive = true;

        public event EventHandler SelectedIndexChanged;

        public string[] Items
        {
            get { return _items; }
            set
            {
                _items = value ?? new string[0];
                if (_selectedIndex >= _items.Length) _selectedIndex = Math.Max(0, _items.Length - 1);
                Invalidate();
            }
        }

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                if (_items.Length == 0)
                {
                    _selectedIndex = -1;
                    Invalidate();
                    return;
                }
                int clamped = Math.Max(0, Math.Min(_items.Length - 1, value));
                if (_selectedIndex != clamped)
                {
                    _selectedIndex = clamped;
                    Invalidate();
                    EventHandler handler = SelectedIndexChanged;
                    if (handler != null) handler(this, EventArgs.Empty);
                }
            }
        }

        public bool AccentActive
        {
            get { return _accentActive; }
            set { _accentActive = value; Invalidate(); }
        }

        public ModernSegmented()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            Size = new Size(360, 36);
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            Color outer = Parent != null ? Parent.BackColor : UiTheme.BgCanvas;
            pevent.Graphics.Clear(outer);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int idx = HitTestIndex(e.X);
            if (idx != _hoverIndex)
            {
                _hoverIndex = idx;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverIndex != -1)
            {
                _hoverIndex = -1;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!Enabled || e.Button != MouseButtons.Left) return;
            int idx = HitTestIndex(e.X);
            if (idx >= 0 && idx < _items.Length)
            {
                SelectedIndex = idx;
            }
        }

        private int HitTestIndex(int x)
        {
            if (_items.Length == 0 || Width <= 8) return -1;
            float innerW = Width - 8f;
            float segW = innerW / _items.Length;
            int idx = (int)((x - 4f) / segW);
            if (idx < 0 || idx >= _items.Length) return -1;
            return idx;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            RectangleF outer = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (SolidBrush brBg = new SolidBrush(UiTheme.BgInput))
            using (Pen penBg = new Pen(UiTheme.BorderHairline, 1f))
            {
                UiGfx.FillRoundedRect(g, brBg, outer, 9f);
                UiGfx.DrawRoundedRect(g, penBg, outer, 9f);
            }

            if (_items.Length == 0) return;

            float pad = 4f;
            float segW = (Width - pad * 2f) / _items.Length;
            float segH = Height - pad * 2f;

            for (int i = 0; i < _items.Length; i++)
            {
                RectangleF segRect = new RectangleF(pad + i * segW + 1f, pad, segW - 2f, segH);
                bool active = (i == _selectedIndex);
                bool hovered = (!active && i == _hoverIndex && Enabled);

                if (active)
                {
                    Color fill = _accentActive ? UiTheme.AccentBlue : Color.FromArgb(46, 60, 88);
                    Color border = _accentActive ? Color.FromArgb(96, 165, 250) : Color.FromArgb(84, 108, 152);
                    using (SolidBrush brAct = new SolidBrush(fill))
                    using (Pen penAct = new Pen(border, 1f))
                    {
                        UiGfx.FillRoundedRect(g, brAct, segRect, 7f);
                        UiGfx.DrawRoundedRect(g, penAct, segRect, 7f);
                    }
                }
                else if (hovered)
                {
                    using (SolidBrush brHov = new SolidBrush(Color.FromArgb(40, 255, 255, 255)))
                    {
                        UiGfx.FillRoundedRect(g, brHov, segRect, 7f);
                    }
                }

                Color txtColor = active
                    ? Color.White
                    : (hovered ? UiTheme.TextPrimary : UiTheme.TextSecondary);
                using (SolidBrush brTxt = new SolidBrush(txtColor))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    sf.Trimming = StringTrimming.EllipsisCharacter;
                    sf.FormatFlags = StringFormatFlags.NoWrap;
                    g.DrawString(_items[i], Font, brTxt, segRect, sf);
                }
            }
        }
    }

    public sealed class ModernHueBar : Control
    {
        private float _hue = 305f;
        private bool _dragging;

        public event EventHandler HueChanged;

        public float Hue
        {
            get { return _hue; }
            set
            {
                float clamped = Math.Max(0f, Math.Min(360f, value));
                if (Math.Abs(_hue - clamped) > 0.01f)
                {
                    _hue = clamped;
                    Invalidate();
                }
            }
        }

        public ModernHueBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Size = new Size(400, 26);
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            Color outer = Parent != null ? Parent.BackColor : UiTheme.BgSurface;
            pevent.Graphics.Clear(outer);
        }

        public static void HsvToRgb(double h, double s, double v, out byte r, out byte g, out byte b)
        {
            double c = v * s;
            double x = c * (1.0 - Math.Abs((h / 60.0) % 2.0 - 1.0));
            double m = v - c;
            double rr = 0, gg = 0, bb = 0;
            if (h < 60) { rr = c; gg = x; bb = 0; }
            else if (h < 120) { rr = x; gg = c; bb = 0; }
            else if (h < 180) { rr = 0; gg = c; bb = x; }
            else if (h < 240) { rr = 0; gg = x; bb = c; }
            else if (h < 300) { rr = x; gg = 0; bb = c; }
            else { rr = c; gg = 0; bb = x; }

            r = (byte)Math.Round((rr + m) * 255.0);
            g = (byte)Math.Round((gg + m) * 255.0);
            b = (byte)Math.Round((bb + m) * 255.0);
        }

        public static float RgbToHue(byte r, byte g, byte b)
        {
            double rn = r / 255.0;
            double gn = g / 255.0;
            double bn = b / 255.0;
            double max = Math.Max(rn, Math.Max(gn, bn));
            double min = Math.Min(rn, Math.Min(gn, bn));
            double delta = max - min;
            if (delta < 0.0001) return 0f;

            double h;
            if (Math.Abs(max - rn) < 0.0001) h = 60.0 * (((gn - bn) / delta) % 6.0);
            else if (Math.Abs(max - gn) < 0.0001) h = 60.0 * (((bn - rn) / delta) + 2.0);
            else h = 60.0 * (((rn - gn) / delta) + 4.0);

            if (h < 0) h += 360.0;
            return (float)h;
        }

        private void UpdateFromMouseX(int x)
        {
            int pad = 8;
            int w = Math.Max(2, Width - pad * 2);
            float ratio = Math.Max(0f, Math.Min(1f, (x - pad) / (float)w));
            _hue = ratio * 360f;
            Invalidate();
            EventHandler handler = HueChanged;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                _dragging = true;
                Capture = true;
                UpdateFromMouseX(e.X);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging) UpdateFromMouseX(e.X);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_dragging)
            {
                _dragging = false;
                Capture = false;
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            RectangleF barRect = new RectangleF(1f, 3f, Width - 2f, Height - 6f);
            if (barRect.Width <= 4f || barRect.Height <= 4f) return;

            GraphicsState saved = g.Save();
            using (GraphicsPath clip = UiGfx.CreateRoundedRect(barRect, 8f))
            {
                g.SetClip(clip);
                int startX = (int)Math.Floor(barRect.X);
                int endX = (int)Math.Ceiling(barRect.Right);
                for (int x = startX; x <= endX; x++)
                {
                    double hue = ((x - barRect.X) / Math.Max(1.0, barRect.Width)) * 360.0;
                    if (hue < 0) hue = 0;
                    if (hue > 360) hue = 360;
                    byte r, gr, b;
                    HsvToRgb(hue, 1.0, 1.0, out r, out gr, out b);
                    using (Pen p = new Pen(Color.FromArgb(r, gr, b)))
                    {
                        g.DrawLine(p, x, barRect.Y, x, barRect.Bottom);
                    }
                }
            }
            g.Restore(saved);

            using (Pen border = new Pen(UiTheme.BorderStrong, 1f))
            {
                UiGfx.DrawRoundedRect(g, border, barRect, 8f);
            }

            int pad = 8;
            float markerX = pad + (_hue / 360f) * Math.Max(1f, Width - pad * 2f);
            float cy = Height * 0.5f;
            byte cr, cg, cb;
            HsvToRgb(_hue, 1.0, 1.0, out cr, out cg, out cb);

            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(140, 0, 0, 0)))
            {
                g.FillEllipse(shadow, markerX - 10f, cy - 10f, 20f, 20f);
            }
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(cr, cg, cb)))
            using (Pen ring = new Pen(Color.White, 2.5f))
            {
                g.FillEllipse(fill, markerX - 8f, cy - 8f, 16f, 16f);
                g.DrawEllipse(ring, markerX - 8f, cy - 8f, 16f, 16f);
            }
        }
    }

    public sealed class DualSenseHeroPreview : Control
    {
        private Color _previewColor = Color.FromArgb(200, 0, 235);
        private byte _playerLedsMask = 0x04;
        private byte _playerLedBrightness;
        private byte _muteLedMode;
        private string _lightbarMode = "Solid";

        public Color PreviewColor
        {
            get { return _previewColor; }
            set { _previewColor = value; Invalidate(); }
        }

        public byte PlayerLedsMask
        {
            get { return _playerLedsMask; }
            set { _playerLedsMask = value; Invalidate(); }
        }

        public byte PlayerLedBrightness
        {
            get { return _playerLedBrightness; }
            set { _playerLedBrightness = value; Invalidate(); }
        }

        public byte MuteLedMode
        {
            get { return _muteLedMode; }
            set { _muteLedMode = value; Invalidate(); }
        }

        public string LightbarMode
        {
            get { return _lightbarMode; }
            set { _lightbarMode = value ?? "Solid"; Invalidate(); }
        }

        public DualSenseHeroPreview()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(430, 128);
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            Color outer = Parent != null ? Parent.BackColor : UiTheme.BgSurface;
            pevent.Graphics.Clear(outer);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            RectangleF card = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (SolidBrush bg = new SolidBrush(UiTheme.BgInput))
            using (Pen border = new Pen(UiTheme.BorderHairline, 1f))
            {
                UiGfx.FillRoundedRect(g, bg, card, 10f);
                UiGfx.DrawRoundedRect(g, border, card, 10f);
            }

            bool isOff = (_previewColor.R == 0 && _previewColor.G == 0 && _previewColor.B == 0) &&
                         string.Equals(_lightbarMode, "Solid", StringComparison.OrdinalIgnoreCase);

            Color glowColor = _previewColor;
            if (string.Equals(_lightbarMode, "Rainbow", StringComparison.OrdinalIgnoreCase))
            {
                glowColor = Color.FromArgb(168, 85, 247);
            }

            float cx = Math.Max(140f, (Width - 138f) * 0.5f);
            float cy = Height * 0.50f;

            // Resplandor ambiental suave debajo del touchpad (contenido dentro de la tarjeta)
            if (!isOff)
            {
                RectangleF glowRect = new RectangleF(cx - 110f, cy - 42f, 220f, 84f);
                using (GraphicsPath glowPath = new GraphicsPath())
                {
                    glowPath.AddEllipse(glowRect);
                    using (PathGradientBrush pgb = new PathGradientBrush(glowPath))
                    {
                        pgb.CenterColor = Color.FromArgb(92, glowColor);
                        pgb.SurroundColors = new Color[] { Color.FromArgb(0, glowColor) };
                        g.FillPath(pgb, glowPath);
                    }
                }
            }

            // Silueta minimalista DualSense (cuerpo central + grips)
            using (GraphicsPath body = new GraphicsPath())
            {
                body.AddBezier(cx - 72f, cy - 34f, cx - 35f, cy - 40f, cx + 35f, cy - 40f, cx + 72f, cy - 34f);
                body.AddBezier(cx + 72f, cy - 34f, cx + 96f, cy - 26f, cx + 104f, cy + 16f, cx + 92f, cy + 42f);
                body.AddBezier(cx + 92f, cy + 42f, cx + 80f, cy + 50f, cx + 64f, cy + 38f, cx + 52f, cy + 18f);
                body.AddBezier(cx + 52f, cy + 18f, cx + 22f, cy + 22f, cx - 22f, cy + 22f, cx - 52f, cy + 18f);
                body.AddBezier(cx - 52f, cy + 18f, cx - 64f, cy + 38f, cx - 80f, cy + 50f, cx - 92f, cy + 42f);
                body.AddBezier(cx - 92f, cy + 42f, cx - 104f, cy + 16f, cx - 96f, cy - 26f, cx - 72f, cy - 34f);
                body.CloseFigure();

                using (SolidBrush bodyBrush = new SolidBrush(Color.FromArgb(26, 33, 48)))
                using (Pen bodyBorder = new Pen(UiTheme.BorderStrong, 1.4f))
                {
                    g.FillPath(bodyBrush, body);
                    g.DrawPath(bodyBorder, body);
                }
            }

            // D-Pad izquierdo (con borde visible) y botones de accion derechos sutiles
            using (SolidBrush padBrush = new SolidBrush(Color.FromArgb(17, 22, 34)))
            using (Pen padPen = new Pen(Color.FromArgb(62, 76, 108), 1f))
            {
                float dx = cx - 66f;
                float dy = cy - 16f;
                RectangleF dv = new RectangleF(dx - 3.2f, dy - 9f, 6.4f, 18f);
                RectangleF dh = new RectangleF(dx - 9f, dy - 3.2f, 18f, 6.4f);
                UiGfx.DrawRoundedRect(g, padPen, dh, 2f);
                UiGfx.DrawRoundedRect(g, padPen, dv, 2f);
                UiGfx.FillRoundedRect(g, padBrush, dh, 2f);
                UiGfx.FillRoundedRect(g, padBrush, dv, 2f);

                float bx = cx + 66f;
                float by = cy - 16f;
                g.FillEllipse(padBrush, bx - 2.6f, by - 9.5f, 5.2f, 5.2f);
                g.DrawEllipse(padPen, bx - 2.6f, by - 9.5f, 5.2f, 5.2f);
                g.FillEllipse(padBrush, bx - 2.6f, by + 4.3f, 5.2f, 5.2f);
                g.DrawEllipse(padPen, bx - 2.6f, by + 4.3f, 5.2f, 5.2f);
                g.FillEllipse(padBrush, bx - 9.5f, by - 2.6f, 5.2f, 5.2f);
                g.DrawEllipse(padPen, bx - 9.5f, by - 2.6f, 5.2f, 5.2f);
                g.FillEllipse(padBrush, bx + 4.3f, by - 2.6f, 5.2f, 5.2f);
                g.DrawEllipse(padPen, bx + 4.3f, by - 2.6f, 5.2f, 5.2f);
            }

            // Sticks estilizados
            using (SolidBrush stickFill = new SolidBrush(Color.FromArgb(14, 18, 28)))
            using (Pen stickRing = new Pen(Color.FromArgb(62, 76, 106), 1.4f))
            {
                g.FillEllipse(stickFill, cx - 44f, cy + 1f, 20f, 20f);
                g.DrawEllipse(stickRing, cx - 44f, cy + 1f, 20f, 20f);
                g.FillEllipse(stickFill, cx + 24f, cy + 1f, 20f, 20f);
                g.DrawEllipse(stickRing, cx + 24f, cy + 1f, 20f, 20f);
            }

            // Touchpad central y franjas de luz latero-diagonales
            RectangleF tp = new RectangleF(cx - 38f, cy - 34f, 76f, 34f);
            using (SolidBrush tpFill = new SolidBrush(Color.FromArgb(16, 20, 30)))
            using (Pen tpBorder = new Pen(UiTheme.BorderHairline, 1f))
            {
                UiGfx.FillRoundedRect(g, tpFill, tp, 7f);
                UiGfx.DrawRoundedRect(g, tpBorder, tp, 7f);
            }

            if (!isOff)
            {
                Color barLeft = glowColor;
                Color barRight = glowColor;
                if (string.Equals(_lightbarMode, "Rainbow", StringComparison.OrdinalIgnoreCase))
                {
                    barLeft = Color.FromArgb(56, 189, 248);
                    barRight = Color.FromArgb(244, 63, 94);
                }
                using (Pen leftLed = new Pen(barLeft, 3.2f))
                using (Pen rightLed = new Pen(barRight, 3.2f))
                {
                    leftLed.StartCap = LineCap.Round;
                    leftLed.EndCap = LineCap.Round;
                    rightLed.StartCap = LineCap.Round;
                    rightLed.EndCap = LineCap.Round;
                    g.DrawLine(leftLed, tp.X - 3f, tp.Y + 4f, tp.X - 1f, tp.Bottom - 4f);
                    g.DrawLine(rightLed, tp.Right + 3f, tp.Y + 4f, tp.Right + 1f, tp.Bottom - 4f);
                }
            }

            // 5 LEDs inferiores de jugador
            int alphaLed = _playerLedBrightness == 2 ? 95 : (_playerLedBrightness == 1 ? 165 : 245);
            for (int i = 0; i < 5; i++)
            {
                bool on = (_playerLedsMask & (1 << i)) != 0;
                float lx = cx - 14f + i * 7f - 1.5f;
                float ly = tp.Bottom + 4f;
                Color cLed = on ? Color.FromArgb(alphaLed, 196, 232, 255) : Color.FromArgb(46, 56, 78);
                using (SolidBrush brLed = new SolidBrush(cLed))
                {
                    g.FillEllipse(brLed, lx, ly, 3.2f, 3.2f);
                }
            }

            // Boton PS + LED Mute
            using (SolidBrush psBr = new SolidBrush(Color.FromArgb(52, 63, 86)))
            {
                g.FillEllipse(psBr, cx - 4f, tp.Bottom + 11f, 8f, 8f);
            }
            if (_muteLedMode > 0)
            {
                using (SolidBrush muteBr = new SolidBrush(UiTheme.AccentAmber))
                {
                    g.FillRectangle(muteBr, cx - 4f, tp.Bottom + 22f, 8f, 2.2f);
                }
            }

            // Info lateral derecha (Hex + Modo)
            string modeLabel = "Color fijo";
            if (string.Equals(_lightbarMode, "Breathing", StringComparison.OrdinalIgnoreCase)) modeLabel = "Respiración";
            else if (string.Equals(_lightbarMode, "Rainbow", StringComparison.OrdinalIgnoreCase)) modeLabel = "Arcoíris";
            else if (string.Equals(_lightbarMode, "Battery", StringComparison.OrdinalIgnoreCase)) modeLabel = "Según batería";

            string hexText = string.Format("#{0:X2}{1:X2}{2:X2}", _previewColor.R, _previewColor.G, _previewColor.B);
            RectangleF infoRect = new RectangleF(Width - 134f, 18f, 118f, 92f);

            using (SolidBrush swBr = new SolidBrush(_previewColor))
            using (Pen swBorder = new Pen(UiTheme.BorderStrong, 1f))
            {
                RectangleF swRect = new RectangleF(infoRect.X + 44f, infoRect.Y + 4f, 28f, 16f);
                UiGfx.FillRoundedRect(g, swBr, swRect, 5f);
                UiGfx.DrawRoundedRect(g, swBorder, swRect, 5f);
            }

            using (Font fHex = new Font("Consolas", 9.5f, FontStyle.Bold))
            using (Font fMode = new Font("Segoe UI", 8.3f))
            using (SolidBrush bPri = new SolidBrush(UiTheme.TextPrimary))
            using (SolidBrush bSec = new SolidBrush(UiTheme.TextSecondary))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                g.DrawString(hexText, fHex, bPri, new RectangleF(infoRect.X, infoRect.Y + 28f, infoRect.Width, 20f), sf);
                g.DrawString(modeLabel, fMode, bSec, new RectangleF(infoRect.X, infoRect.Y + 50f, infoRect.Width, 18f), sf);
            }
        }
    }

    public sealed class RoundedTextBox : Panel
    {
        private readonly TextBox _inner;
        private bool _focused;

        public event EventHandler ValueTextChanged;

        public TextBox InnerTextBox
        {
            get { return _inner; }
        }

        public string TextValue
        {
            get { return _inner.Text; }
            set { _inner.Text = value ?? ""; }
        }

        public RoundedTextBox()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = UiTheme.BgInput;
            Size = new Size(320, 36);
            Padding = new Padding(12, 7, 12, 6);

            _inner = new TextBox();
            _inner.BorderStyle = BorderStyle.None;
            _inner.BackColor = UiTheme.BgInput;
            _inner.ForeColor = UiTheme.TextPrimary;
            _inner.Font = new Font("Segoe UI", 11.5f, FontStyle.Bold);
            _inner.Dock = DockStyle.Fill;
            _inner.GotFocus += delegate { _focused = true; Invalidate(); };
            _inner.LostFocus += delegate { _focused = false; Invalidate(); };
            _inner.TextChanged += delegate
            {
                EventHandler handler = ValueTextChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            };
            Controls.Add(_inner);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Color outer = Parent != null ? Parent.BackColor : UiTheme.BgSurface;
            e.Graphics.Clear(outer);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (SolidBrush br = new SolidBrush(UiTheme.BgInput))
            using (Pen pen = new Pen(_focused ? UiTheme.AccentBlue : UiTheme.BorderHairline, _focused ? 1.4f : 1f))
            {
                UiGfx.FillRoundedRect(g, br, rect, 8f);
                UiGfx.DrawRoundedRect(g, pen, rect, 8f);
            }
        }
    }

    public sealed class DarkScrollPanel : Control
    {
        private readonly Panel _content;
        private int _scrollY;
        private int _contentHeight;
        private bool _draggingThumb;
        private bool _hoverThumb;
        private int _dragStartY;
        private int _dragStartScroll;

        public Panel ContentPanel
        {
            get { return _content; }
        }

        public int ScrollBarReserveWidth
        {
            get { return NeedsScroll ? 14 : 0; }
        }

        public bool NeedsScroll
        {
            get { return _contentHeight > ClientSize.Height && ClientSize.Height > 10; }
        }

        public DarkScrollPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = UiTheme.BgCanvas;

            _content = new Panel();
            _content.Location = new Point(0, 0);
            _content.Size = new Size(680, 500);
            _content.BackColor = UiTheme.BgCanvas;
            _content.ControlAdded += delegate(object sender, ControlEventArgs e)
            {
                AttachWheelRecursive(e.Control);
                UpdateScrollBounds();
            };
            Controls.Add(_content);
        }

        private void AttachWheelRecursive(Control c)
        {
            if (c == null) return;
            c.MouseWheel += OnChildMouseWheel;
            for (int i = 0; i < c.Controls.Count; i++)
            {
                AttachWheelRecursive(c.Controls[i]);
            }
            c.ControlAdded += delegate(object s, ControlEventArgs args)
            {
                AttachWheelRecursive(args.Control);
            };
        }

        private void OnChildMouseWheel(object sender, MouseEventArgs e)
        {
            ScrollBy(-e.Delta / 3);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            ScrollBy(-e.Delta / 3);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateScrollBounds();
        }

        public void ResetScroll()
        {
            _scrollY = 0;
            ApplyScroll();
        }

        public void UpdateScrollBounds()
        {
            int maxB = 0;
            for (int i = 0; i < _content.Controls.Count; i++)
            {
                Control c = _content.Controls[i];
                if (c.Visible)
                {
                    if (c.Bottom > maxB) maxB = c.Bottom;
                }
            }
            _contentHeight = maxB + 12;
            int reserve = (_contentHeight > ClientSize.Height && ClientSize.Height > 10) ? 14 : 0;
            int targetW = Math.Max(100, ClientSize.Width - reserve);
            int targetH = Math.Max(ClientSize.Height, _contentHeight);
            if (_content.Width != targetW || _content.Height != targetH)
            {
                _content.Size = new Size(targetW, targetH);
            }
            ApplyScroll();
        }

        public void ScrollBy(int delta)
        {
            if (!NeedsScroll) return;
            int maxScroll = Math.Max(0, _contentHeight - ClientSize.Height);
            int next = Math.Max(0, Math.Min(maxScroll, _scrollY + delta));
            if (next != _scrollY)
            {
                _scrollY = next;
                ApplyScroll();
            }
        }

        private void ApplyScroll()
        {
            int maxScroll = Math.Max(0, _contentHeight - ClientSize.Height);
            if (_scrollY > maxScroll) _scrollY = maxScroll;
            if (_scrollY < 0) _scrollY = 0;
            if (_content.Top != -_scrollY)
            {
                _content.Top = -_scrollY;
            }
            Invalidate();
        }

        private RectangleF GetThumbRect()
        {
            if (!NeedsScroll) return RectangleF.Empty;
            float trackH = Math.Max(20f, ClientSize.Height - 8f);
            float ratio = ClientSize.Height / (float)Math.Max(1, _contentHeight);
            float thumbH = Math.Max(34f, trackH * ratio);
            int maxScroll = Math.Max(1, _contentHeight - ClientSize.Height);
            float thumbY = 4f + (_scrollY / (float)maxScroll) * Math.Max(1f, trackH - thumbH);
            return new RectangleF(ClientSize.Width - 9f, thumbY, 6f, thumbH);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!NeedsScroll || e.Button != MouseButtons.Left) return;
            RectangleF thumb = GetThumbRect();
            if (e.X >= ClientSize.Width - 14)
            {
                if (e.Y >= thumb.Top && e.Y <= thumb.Bottom)
                {
                    _draggingThumb = true;
                    _dragStartY = e.Y;
                    _dragStartScroll = _scrollY;
                    Capture = true;
                }
                else
                {
                    float trackH = Math.Max(1f, ClientSize.Height - thumb.Height - 8f);
                    float ratio = Math.Max(0f, Math.Min(1f, (e.Y - thumb.Height * 0.5f - 4f) / trackH));
                    _scrollY = (int)Math.Round(ratio * Math.Max(0, _contentHeight - ClientSize.Height));
                    ApplyScroll();
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_draggingThumb && NeedsScroll)
            {
                RectangleF thumb = GetThumbRect();
                float usableTrack = Math.Max(1f, ClientSize.Height - 8f - thumb.Height);
                int maxScroll = Math.Max(1, _contentHeight - ClientSize.Height);
                int dy = e.Y - _dragStartY;
                _scrollY = _dragStartScroll + (int)Math.Round((dy / usableTrack) * maxScroll);
                ApplyScroll();
                return;
            }

            RectangleF t = GetThumbRect();
            bool over = NeedsScroll && e.X >= ClientSize.Width - 14 && e.Y >= t.Top && e.Y <= t.Bottom;
            if (over != _hoverThumb)
            {
                _hoverThumb = over;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_draggingThumb)
            {
                _draggingThumb = false;
                Capture = false;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverThumb)
            {
                _hoverThumb = false;
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(UiTheme.BgCanvas);

            if (!NeedsScroll) return;

            RectangleF track = new RectangleF(ClientSize.Width - 9f, 4f, 6f, ClientSize.Height - 8f);
            using (SolidBrush brTrack = new SolidBrush(UiTheme.BgInput))
            {
                UiGfx.FillRoundedRect(g, brTrack, track, 3f);
            }

            RectangleF thumb = GetThumbRect();
            Color thumbCol = (_draggingThumb || _hoverThumb)
                ? Color.FromArgb(92, 118, 168)
                : Color.FromArgb(62, 78, 112);
            using (SolidBrush brThumb = new SolidBrush(thumbCol))
            {
                UiGfx.FillRoundedRect(g, brThumb, thumb, 3f);
            }
        }
    }
}
