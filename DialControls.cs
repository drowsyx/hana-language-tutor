using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace KaeliaEnglishTutor
{
    public enum NavTab
    {
        Home,
        Lessons,
        Progress,
        Library
    }

    public static class DialPalette
    {
        public static readonly Color CanvasBg = Color.FromArgb(246, 244, 240);       // Warm alabaster #F6F4F0
        public static readonly Color RailBg = Color.FromArgb(250, 249, 246);         // Soft linen #FAF9F6
        public static readonly Color CardWhite = Color.FromArgb(255, 255, 255);      // Crisp white #FFFFFF
        public static readonly Color PillBg = Color.FromArgb(243, 240, 235);         // Pearl pill #F3F0EB
        public static readonly Color BorderHairline = Color.FromArgb(228, 224, 218); // Warm hairline #E4E0DA
        public static readonly Color HeroGradTop = Color.FromArgb(255, 253, 251);    // Warm cream #FFFDFB
        public static readonly Color HeroGradMid = Color.FromArgb(254, 242, 239);    // Soft blush #FEF2EF
        public static readonly Color HeroGradBot = Color.FromArgb(253, 227, 223);    // Rose tint #FDE3DF
        public static readonly Color Coral = Color.FromArgb(234, 56, 46);            // Vibrant coral-crimson #EA382E
        public static readonly Color CoralHover = Color.FromArgb(212, 42, 34);
        public static readonly Color CoralBorder = Color.FromArgb(236, 72, 62);
        public static readonly Color CoralSoft = Color.FromArgb(253, 234, 231);
        public static readonly Color Ink = Color.FromArgb(24, 24, 27);               // Deep ink #18181B
        public static readonly Color TextMuted = Color.FromArgb(110, 108, 106);      // Warm neutral #6E6C6A
        public static readonly Color TextSubtle = Color.FromArgb(158, 154, 148);     // Muted stone #9E9A94
        public static readonly Color GreenOnline = Color.FromArgb(34, 197, 94);      // Emerald #22C55E
        public static readonly Color TrackGray = Color.FromArgb(235, 231, 225);

        public static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            return RoundedRectF(new RectangleF(r.X, r.Y, r.Width, r.Height), radius);
        }

        public static GraphicsPath RoundedRectF(RectangleF r, float radius)
        {
            GraphicsPath p = new GraphicsPath();
            float d = radius * 2f;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            if (d <= 0.1f)
            {
                p.AddRectangle(r);
                return p;
            }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    public class DialRoundButton : Control
    {
        private bool _hover = false;
        private bool _pressed = false;
        private Color _fillColor = DialPalette.Coral;
        private Color _hoverColor = DialPalette.CoralHover;
        private Color _textColor = Color.White;
        private Color _borderColor = Color.Transparent;
        private Color _outerBackColor = DialPalette.CardWhite;

        public Color FillColor { get { return _fillColor; } set { _fillColor = value; Invalidate(); } }
        public Color HoverColor { get { return _hoverColor; } set { _hoverColor = value; Invalidate(); } }
        public Color TextColor { get { return _textColor; } set { _textColor = value; Invalidate(); } }
        public Color BorderColor { get { return _borderColor; } set { _borderColor = value; Invalidate(); } }
        public Color OuterBackColor { get { return _outerBackColor; } set { _outerBackColor = value; Invalidate(); } }

        public DialRoundButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Size = new Size(88, 34);
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI Semibold", 8.8f);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; _pressed = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); _pressed = true; Invalidate(); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _pressed = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(_outerBackColor);

            RectangleF r = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
            float radius = r.Height / 2f;

            Color bg = !Enabled ? DialPalette.TrackGray : (_pressed ? _hoverColor : (_hover ? _hoverColor : _fillColor));
            Color fg = !Enabled ? DialPalette.TextSubtle : _textColor;

            using (GraphicsPath gp = DialPalette.RoundedRectF(r, radius))
            using (SolidBrush fb = new SolidBrush(bg))
            {
                g.FillPath(fb, gp);
                if (_borderColor != Color.Transparent)
                {
                    using (Pen bp = new Pen(_borderColor, 1f))
                    {
                        g.DrawPath(bp, gp);
                    }
                }
            }

            using (SolidBrush tb = new SolidBrush(fg))
            {
                StringFormat sf = new StringFormat();
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(Text, Font, tb, r, sf);
            }
        }
    }

    public class DialRoundPanel : Panel
    {
        public int CornerRadius { get; set; }
        public Color CardFillColor { get; set; }
        public Color CardBorderColor { get; set; }

        public DialRoundPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            CornerRadius = 22;
            CardFillColor = DialPalette.CardWhite;
            CardBorderColor = DialPalette.BorderHairline;
            BackColor = DialPalette.CanvasBg;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Parent != null ? Parent.BackColor : DialPalette.CanvasBg);

            RectangleF r = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
            using (GraphicsPath gp = DialPalette.RoundedRectF(r, CornerRadius))
            using (SolidBrush bg = new SolidBrush(CardFillColor))
            using (Pen bd = new Pen(CardBorderColor, 1f))
            {
                g.FillPath(bg, gp);
                g.DrawPath(bd, gp);
            }
        }
    }

    public class DialNavRail : Control
    {
        private NavTab _activeTab = NavTab.Home;
        private int _hoverIndex = -1;
        private string _userInitial = "F";

        public event Action<NavTab> TabSelected;
        public event Action SettingsClicked;

        public NavTab ActiveTab
        {
            get { return _activeTab; }
            set { _activeTab = value; Invalidate(); }
        }

        public string UserName
        {
            set
            {
                _userInitial = string.IsNullOrWhiteSpace(value) ? "U" : value.Trim().Substring(0, 1).ToUpperInvariant();
                Invalidate();
            }
        }

        public DialNavRail()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Width = 78;
            BackColor = DialPalette.RailBg;
            Cursor = Cursors.Hand;
        }

        private Rectangle GetItemRect(int index)
        {
            if (index == 4) return new Rectangle(10, 356, Width - 20, 44);
            if (index == 5) return new Rectangle((Width - 42) / 2, Height - 60, 42, 42);
            return new Rectangle(10, 86 + index * 64, Width - 20, 56);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int nextHover = -1;
            for (int i = 0; i <= 5; i++)
            {
                if (GetItemRect(i).Contains(e.Location)) { nextHover = i; break; }
            }
            if (nextHover != _hoverIndex) { _hoverIndex = nextHover; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hoverIndex = -1; Invalidate(); }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            for (int i = 0; i <= 5; i++)
            {
                if (GetItemRect(i).Contains(e.Location))
                {
                    if (i <= 3)
                    {
                        _activeTab = (NavTab)i;
                        Invalidate();
                        Action<NavTab> h = TabSelected;
                        if (h != null) h(_activeTab);
                    }
                    else
                    {
                        Action sh = SettingsClicked;
                        if (sh != null) sh();
                    }
                    return;
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(DialPalette.RailBg);

            using (Pen p = new Pen(DialPalette.BorderHairline, 1f))
            {
                g.DrawLine(p, Width - 1, 0, Width - 1, Height);
            }

            // Twin coral-red semicircle brand mark
            int cx = Width / 2;
            using (SolidBrush coral = new SolidBrush(DialPalette.Coral))
            {
                g.FillPie(coral, cx - 18, 24, 22, 22, -90, 180);
                g.FillPie(coral, cx - 4, 24, 22, 22, -90, 180);
            }

            string[] labels = new string[] { "Home", "Lessons", "Progress", "Library" };
            for (int i = 0; i < 4; i++)
            {
                Rectangle r = GetItemRect(i);
                bool active = ((int)_activeTab == i);
                bool hover = (_hoverIndex == i);

                if (active)
                {
                    using (GraphicsPath ap = DialPalette.RoundedRect(r, 16))
                    using (SolidBrush ab = new SolidBrush(Color.FromArgb(253, 239, 236)))
                    {
                        g.FillPath(ab, ap);
                    }
                }
                else if (hover)
                {
                    using (GraphicsPath hp = DialPalette.RoundedRect(r, 16))
                    using (SolidBrush hb = new SolidBrush(Color.FromArgb(242, 239, 234)))
                    {
                        g.FillPath(hb, hp);
                    }
                }

                Color col = active ? DialPalette.Coral : DialPalette.TextMuted;
                DrawNavIcon(g, i, r.X + r.Width / 2, r.Y + 18, col, active);

                using (Font f = new Font("Segoe UI", 8.2f, active ? FontStyle.Bold : FontStyle.Regular))
                using (SolidBrush tb = new SolidBrush(col))
                {
                    StringFormat sf = new StringFormat();
                    sf.Alignment = StringAlignment.Center;
                    g.DrawString(labels[i], f, tb, new RectangleF(r.X, r.Y + 34, r.Width, 18), sf);
                }
            }

            Rectangle rMore = GetItemRect(4);
            if (_hoverIndex == 4)
            {
                using (GraphicsPath hp = DialPalette.RoundedRect(rMore, 16))
                using (SolidBrush hb = new SolidBrush(Color.FromArgb(242, 239, 234)))
                {
                    g.FillPath(hb, hp);
                }
            }
            using (SolidBrush db = new SolidBrush(DialPalette.TextMuted))
            {
                int my = rMore.Y + rMore.Height / 2;
                int mx = rMore.X + rMore.Width / 2;
                g.FillEllipse(db, mx - 9, my - 2, 4, 4);
                g.FillEllipse(db, mx - 2, my - 2, 4, 4);
                g.FillEllipse(db, mx + 5, my - 2, 4, 4);
            }

            Rectangle rAv = GetItemRect(5);
            using (LinearGradientBrush avBrush = new LinearGradientBrush(rAv, Color.FromArgb(52, 54, 62), Color.FromArgb(28, 30, 36), 45f))
            {
                g.FillEllipse(avBrush, rAv);
            }
            using (Pen avRing = new Pen(_hoverIndex == 5 ? DialPalette.Coral : DialPalette.BorderHairline, 1.5f))
            {
                g.DrawEllipse(avRing, rAv);
            }
            using (Font af = new Font("Segoe UI Semibold", 11.5f))
            using (SolidBrush wb = new SolidBrush(Color.White))
            {
                StringFormat sf = new StringFormat();
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(_userInitial, af, wb, rAv, sf);
            }
            using (SolidBrush gb = new SolidBrush(DialPalette.GreenOnline))
            using (Pen wp = new Pen(DialPalette.RailBg, 2f))
            {
                Rectangle dot = new Rectangle(rAv.Right - 10, rAv.Bottom - 10, 9, 9);
                g.FillEllipse(gb, dot);
                g.DrawEllipse(wp, dot);
            }
        }

        private void DrawNavIcon(Graphics g, int idx, int cx, int cy, Color col, bool filled)
        {
            using (Pen p = new Pen(col, 1.7f))
            using (SolidBrush b = new SolidBrush(col))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                p.LineJoin = LineJoin.Round;

                if (idx == 0)
                {
                    Point[] house = new Point[] {
                        new Point(cx, cy - 9), new Point(cx + 9, cy - 1), new Point(cx + 7, cy - 1),
                        new Point(cx + 7, cy + 8), new Point(cx - 7, cy + 8), new Point(cx - 7, cy - 1),
                        new Point(cx - 9, cy - 1)
                    };
                    if (filled) g.FillPolygon(b, house);
                    else g.DrawPolygon(p, house);
                }
                else if (idx == 1)
                {
                    g.DrawArc(p, cx - 9, cy - 7, 9, 5, 180, 180);
                    g.DrawArc(p, cx, cy - 7, 9, 5, 180, 180);
                    g.DrawLine(p, cx - 9, cy - 4, cx - 9, cy + 6);
                    g.DrawLine(p, cx + 9, cy - 4, cx + 9, cy + 6);
                    g.DrawLine(p, cx, cy - 4, cx, cy + 7);
                    g.DrawLine(p, cx - 9, cy + 6, cx, cy + 7);
                    g.DrawLine(p, cx + 9, cy + 6, cx, cy + 7);
                }
                else if (idx == 2)
                {
                    Point[] pts = new Point[] {
                        new Point(cx - 9, cy + 4), new Point(cx - 4, cy - 4),
                        new Point(cx + 1, cy + 2), new Point(cx + 5, cy - 6), new Point(cx + 9, cy - 1)
                    };
                    g.DrawLines(p, pts);
                }
                else if (idx == 3)
                {
                    using (GraphicsPath gp = DialPalette.RoundedRect(new Rectangle(cx - 8, cy - 7, 16, 14), 3))
                    {
                        g.DrawPath(p, gp);
                    }
                    g.DrawLine(p, cx, cy - 7, cx, cy + 7);
                    g.DrawLine(p, cx - 5, cy - 2, cx - 2, cy - 2);
                    g.DrawLine(p, cx + 2, cy - 2, cx + 5, cy - 2);
                    g.DrawLine(p, cx - 5, cy + 2, cx - 2, cy + 2);
                }
            }
        }
    }

    public class DialTopPill : Control
    {
        private bool _hover = false;
        private bool _showChevron = true;
        private bool _accentStyle = false;

        public bool ShowChevron { get { return _showChevron; } set { _showChevron = value; Invalidate(); } }
        public bool AccentStyle { get { return _accentStyle; } set { _accentStyle = value; Invalidate(); } }

        public DialTopPill()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Height = 36;
            Width = 132;
            Cursor = Cursors.Hand;
            Font = new Font("Meiryo UI", 9f, FontStyle.Regular);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(Parent != null ? Parent.BackColor : DialPalette.CanvasBg);

            RectangleF r = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
            float radius = r.Height / 2f;
            Color fill = _accentStyle
                ? (_hover ? Color.FromArgb(254, 232, 228) : DialPalette.CoralSoft)
                : (_hover ? DialPalette.CardWhite : Color.FromArgb(249, 247, 244));
            Color border = _accentStyle ? Color.FromArgb(244, 184, 178) : DialPalette.BorderHairline;
            Color fg = _accentStyle ? DialPalette.Coral : DialPalette.Ink;

            using (GraphicsPath p = DialPalette.RoundedRectF(r, radius))
            using (SolidBrush fb = new SolidBrush(fill))
            using (Pen bp = new Pen(border, 1f))
            {
                g.FillPath(fb, p);
                g.DrawPath(bp, p);
            }

            RectangleF textRect = new RectangleF(15, 0, Width - (_showChevron ? 35 : 26), Height);
            using (SolidBrush tb = new SolidBrush(fg))
            {
                StringFormat sf = new StringFormat();
                sf.Alignment = _showChevron ? StringAlignment.Near : StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                g.DrawString(Text, Font, tb, textRect, sf);
            }

            if (_showChevron)
            {
                using (Pen cp = new Pen(DialPalette.TextMuted, 1.5f))
                {
                    cp.StartCap = LineCap.Round;
                    cp.EndCap = LineCap.Round;
                    int cx = Width - 18;
                    int cy = Height / 2 - 1;
                    g.DrawLine(cp, cx - 4, cy, cx, cy + 4);
                    g.DrawLine(cp, cx, cy + 4, cx + 4, cy);
                }
            }
        }
    }

    public class DialActionPill : Control
    {
        public string IconKind { get; set; }
        private bool _hover = false;

        public DialActionPill()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Height = 46;
            Width = 140;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            IconKind = "tip";
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(Parent != null ? Parent.BackColor : DialPalette.CanvasBg);

            RectangleF r = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
            float radius = r.Height / 2f; // Full silky capsule pill!
            using (GraphicsPath p = DialPalette.RoundedRectF(r, radius))
            using (SolidBrush bg = new SolidBrush(_hover ? DialPalette.CardWhite : DialPalette.PillBg))
            using (Pen bp = new Pen(_hover ? Color.FromArgb(228, 198, 194) : DialPalette.BorderHairline, 1f))
            {
                g.FillPath(bg, p);
                g.DrawPath(bp, p);
            }

            SizeF textSize = g.MeasureString(Text, Font);
            int totalW = 20 + 6 + (int)textSize.Width;
            int startX = Math.Max(14, (Width - totalW) / 2);
            int cy = Height / 2;

            DrawIcon(g, startX + 8, cy, _hover ? DialPalette.Coral : DialPalette.Ink);

            using (SolidBrush tb = new SolidBrush(DialPalette.Ink))
            {
                g.DrawString(Text, Font, tb, startX + 24, cy - textSize.Height / 2f);
            }
        }

        private void DrawIcon(Graphics g, int cx, int cy, Color col)
        {
            using (Pen p = new Pen(col, 1.5f))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                p.LineJoin = LineJoin.Round;

                if (IconKind == "rephrase")
                {
                    g.DrawLine(p, cx - 6, cy - 3, cx + 5, cy - 3);
                    g.DrawLine(p, cx + 2, cy - 6, cx + 5, cy - 3);
                    g.DrawLine(p, cx + 2, cy, cx + 5, cy - 3);
                    g.DrawLine(p, cx + 6, cy + 3, cx - 5, cy + 3);
                    g.DrawLine(p, cx - 2, cy, cx - 5, cy + 3);
                    g.DrawLine(p, cx - 2, cy + 6, cx - 5, cy + 3);
                }
                else if (IconKind == "slower")
                {
                    g.DrawArc(p, cx - 7, cy - 6, 14, 14, 195, 150);
                    g.DrawLine(p, cx, cy + 2, cx + 4, cy - 3);
                    g.DrawEllipse(p, cx - 1, cy + 1, 2, 2);
                }
                else if (IconKind == "examples")
                {
                    using (GraphicsPath l = DialPalette.RoundedRect(new Rectangle(cx - 7, cy - 5, 7, 10), 2))
                    using (GraphicsPath r = DialPalette.RoundedRect(new Rectangle(cx, cy - 5, 7, 10), 2))
                    {
                        g.DrawPath(p, l);
                        g.DrawPath(p, r);
                    }
                }
                else
                {
                    g.DrawArc(p, cx - 5, cy - 7, 10, 10, 140, 260);
                    g.DrawLine(p, cx - 3, cy + 3, cx + 3, cy + 3);
                    g.DrawLine(p, cx - 2, cy + 6, cx + 2, cy + 6);
                }
            }
        }
    }

    public class DialHeroCard : Panel
    {
        private readonly Timer _animTimer;
        private readonly float[] _waveBars = new float[44];
        private readonly Random _rng = new Random();
        private int _tick = 0;

        private string _eyebrow = "SPEAKING PRACTICE";
        private string _helperLabel = "Say it out loud";
        private string _mainPrompt = "Take your time, there is no rush at all.";
        private string _subLine1 = "";
        private string _subLine2 = "";
        private string _feedbackBanner = "";
        private bool _isRecording = false;
        private bool _isSpeaking = false;
        private bool _isTranscribing = false;
        private float _micLevel = 0f;
        private DateTime _recordStart = DateTime.Now;
        private bool _hoverRecordBtn = false;

        public event Action RecordButtonClicked;

        public string Eyebrow { get { return _eyebrow; } set { _eyebrow = value; Invalidate(); } }
        public string HelperLabel { get { return _helperLabel; } set { _helperLabel = value; Invalidate(); } }
        public string FeedbackBanner { get { return _feedbackBanner; } set { _feedbackBanner = value ?? ""; Invalidate(); } }

        public bool IsRecording
        {
            get { return _isRecording; }
            set
            {
                if (value && !_isRecording) _recordStart = DateTime.Now;
                _isRecording = value;
                Invalidate();
            }
        }

        public bool IsSpeaking { get { return _isSpeaking; } set { _isSpeaking = value; Invalidate(); } }
        public bool IsTranscribing { get { return _isTranscribing; } set { _isTranscribing = value; Invalidate(); } }
        public float MicLevel { get { return _micLevel; } set { _micLevel = Math.Max(0f, Math.Min(1f, value)); } }

        public Rectangle InputCapsuleRect
        {
            get { return new Rectangle(28, Height - 64, Width - 56, 44); }
        }

        public DialHeroCard()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = DialPalette.CanvasBg;

            float[] seed = new float[] {
                0.08f, 0.14f, 0.22f, 0.35f, 0.20f, 0.45f, 0.62f, 0.38f, 0.78f, 0.92f,
                0.55f, 0.30f, 0.65f, 0.85f, 0.48f, 0.26f, 0.72f, 0.95f, 0.60f, 0.32f,
                0.76f, 0.44f, 0.22f, 0.16f, 0.12f, 0.10f, 0.10f, 0.10f, 0.10f, 0.10f,
                0.10f, 0.10f, 0.10f, 0.10f, 0.10f, 0.10f, 0.10f, 0.10f, 0.10f, 0.10f,
                0.10f, 0.10f, 0.10f, 0.10f
            };
            Array.Copy(seed, _waveBars, Math.Min(seed.Length, _waveBars.Length));

            _animTimer = new Timer();
            _animTimer.Interval = 65;
            _animTimer.Tick += OnAnimTick;
            _animTimer.Start();
        }

        public void SetPrompt(string mainText, string romaji, string translation)
        {
            _mainPrompt = (mainText ?? "").Trim();
            _subLine1 = (romaji ?? "").Trim();
            _subLine2 = (translation ?? "").Trim();
            Invalidate();
        }

        private Rectangle GetRecordButtonRect()
        {
            int btnSize = 68;
            int bx = Width - 98;
            int by = Height - 166;
            return new Rectangle(bx, by, btnSize, btnSize);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool over = GetRecordButtonRect().Contains(e.Location);
            if (over != _hoverRecordBtn)
            {
                _hoverRecordBtn = over;
                Cursor = over ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverRecordBtn) { _hoverRecordBtn = false; Cursor = Cursors.Default; Invalidate(); }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (GetRecordButtonRect().Contains(e.Location))
            {
                Action h = RecordButtonClicked;
                if (h != null) h();
            }
        }

        private void OnAnimTick(object sender, EventArgs e)
        {
            _tick++;
            if (_isRecording || _isSpeaking || _isTranscribing)
            {
                int activeCount = 24;
                for (int i = 0; i < activeCount; i++)
                {
                    float target;
                    if (_isRecording)
                    {
                        float env = (float)Math.Sin((double)i / (double)activeCount * Math.PI);
                        float amp = Math.Max(0.24f, _micLevel * 1.15f);
                        float jitter = (float)(0.55 + Math.Abs(Math.Sin(_tick * 0.42 + i * 0.85)) * 0.45);
                        target = Math.Min(1.0f, amp * env * jitter + 0.10f);
                    }
                    else if (_isSpeaking)
                    {
                        float env = (float)Math.Sin((double)i / (double)activeCount * Math.PI);
                        float wave = (float)(0.35 + Math.Abs(Math.Sin(_tick * 0.5 + i * 0.65)) * 0.65);
                        target = Math.Min(1.0f, wave * env * (float)(0.75 + _rng.NextDouble() * 0.25) + 0.08f);
                    }
                    else
                    {
                        target = (float)(0.20 + Math.Abs(Math.Sin(_tick * 0.22 - i * 0.35)) * 0.35);
                    }
                    _waveBars[i] = _waveBars[i] * 0.45f + target * 0.55f;
                }
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(DialPalette.CanvasBg);

            RectangleF card = new RectangleF(1.5f, 1.5f, Width - 3.5f, Height - 3.5f);
            using (GraphicsPath path = DialPalette.RoundedRectF(card, 28f))
            using (LinearGradientBrush bg = new LinearGradientBrush(card, DialPalette.HeroGradTop, DialPalette.HeroGradBot, 135f))
            {
                ColorBlend cb = new ColorBlend(3);
                cb.Colors = new Color[] { DialPalette.HeroGradTop, DialPalette.HeroGradMid, DialPalette.HeroGradBot };
                cb.Positions = new float[] { 0.0f, 0.52f, 1.0f };
                bg.InterpolationColors = cb;
                g.FillPath(bg, path);

                using (Pen border = new Pen(DialPalette.CoralBorder, 1.4f))
                {
                    g.DrawPath(border, path);
                }
            }

            // 1. Header Row
            int padX = 28;
            int topY = 24;
            using (Pen eqPen = new Pen(DialPalette.Coral, 2f))
            {
                eqPen.StartCap = LineCap.Round;
                eqPen.EndCap = LineCap.Round;
                g.DrawLine(eqPen, padX, topY + 4, padX, topY + 12);
                g.DrawLine(eqPen, padX + 5, topY + 1, padX + 5, topY + 15);
                g.DrawLine(eqPen, padX + 10, topY + 5, padX + 10, topY + 11);
            }

            using (Font ef = new Font("Segoe UI Semibold", 8.2f))
            using (SolidBrush eb = new SolidBrush(DialPalette.TextMuted))
            {
                g.DrawString(_eyebrow, ef, eb, padX + 20, topY + 1);
            }

            string timerText = "Ready";
            if (_isRecording)
            {
                TimeSpan el = DateTime.Now - _recordStart;
                timerText = string.Format("{0:00}:{1:00}", (int)el.TotalMinutes, el.Seconds);
            }
            else if (_isTranscribing) timerText = "Whisper...";
            else if (_isSpeaking) timerText = "Speaking";

            using (Font tf = new Font("Segoe UI Semibold", 8.5f))
            {
                SizeF ts = g.MeasureString(timerText, tf);
                int pillW = (int)ts.Width + 34;
                RectangleF timerPill = new RectangleF(Width - padX - pillW, topY - 4, pillW, 26);
                using (GraphicsPath tp = DialPalette.RoundedRectF(timerPill, 13f))
                using (SolidBrush tbg = new SolidBrush(Color.FromArgb(230, 255, 255, 255)))
                using (Pen tbd = new Pen(Color.FromArgb(65, DialPalette.Coral), 1f))
                {
                    g.FillPath(tbg, tp);
                    g.DrawPath(tbd, tp);
                }
                Color dotCol = _isRecording ? DialPalette.Coral : (_isSpeaking ? DialPalette.GreenOnline : Color.FromArgb(234, 120, 112));
                using (SolidBrush db = new SolidBrush(dotCol))
                {
                    g.FillEllipse(db, timerPill.X + 11, timerPill.Y + 9, 8, 8);
                }
                using (SolidBrush ink = new SolidBrush(DialPalette.Ink))
                {
                    g.DrawString(timerText, tf, ink, timerPill.X + 24, timerPill.Y + 5);
                }
            }

            // 2. Editorial Display Prompt
            int promptX = 36;
            int promptY = 72;
            int promptW = Width - 72;

            using (Font hf = new Font("Segoe UI", 9.5f))
            using (SolidBrush hb = new SolidBrush(DialPalette.TextMuted))
            {
                g.DrawString(_helperLabel, hf, hb, promptX, promptY);
            }

            float displayPt = _mainPrompt.Length <= 42 ? 23f : (_mainPrompt.Length <= 88 ? 17.5f : 13.5f);
            string promptFontName = ContainsJapanese(_mainPrompt) ? "Meiryo UI" : "Segoe UI Light";
            float measuredH = 56f;
            using (Font mf = new Font(promptFontName, displayPt, FontStyle.Regular))
            {
                SizeF sz = g.MeasureString(_mainPrompt, mf, promptW);
                measuredH = Math.Min(138f, Math.Max(42f, sz.Height + 6f));
                using (SolidBrush ink = new SolidBrush(DialPalette.Ink))
                {
                    StringFormat sf = new StringFormat();
                    sf.Trimming = StringTrimming.EllipsisWord;
                    g.DrawString(_mainPrompt, mf, ink, new RectangleF(promptX, promptY + 26, promptW, measuredH), sf);
                }
            }

            int subY = promptY + 26 + (int)measuredH + 8;
            if (!string.IsNullOrWhiteSpace(_subLine1))
            {
                using (Font rf = new Font("Segoe UI", 9.2f, FontStyle.Italic))
                using (SolidBrush rb = new SolidBrush(Color.FromArgb(124, 96, 94)))
                {
                    g.DrawString(_subLine1, rf, rb, new RectangleF(promptX, subY, promptW, 24));
                }
                subY += 22;
            }
            if (!string.IsNullOrWhiteSpace(_subLine2))
            {
                using (Font enf = new Font("Segoe UI", 9.2f))
                using (SolidBrush enb = new SolidBrush(DialPalette.TextMuted))
                {
                    g.DrawString(_subLine2, enf, enb, new RectangleF(promptX, subY, promptW, 38));
                }
            }

            // Smooth full-capsule Feedback Banner
            if (!string.IsNullOrWhiteSpace(_feedbackBanner))
            {
                RectangleF fbRect = new RectangleF(promptX, Height - 216, Width - promptX * 2, 34);
                using (GraphicsPath fbp = DialPalette.RoundedRectF(fbRect, 17f))
                using (SolidBrush fbg = new SolidBrush(Color.FromArgb(218, 255, 255, 255)))
                using (Pen fbd = new Pen(Color.FromArgb(88, DialPalette.Coral), 1f))
                using (Font fbf = new Font("Meiryo UI", 8.4f))
                using (SolidBrush fbt = new SolidBrush(DialPalette.Ink))
                {
                    g.FillPath(fbg, fbp);
                    g.DrawPath(fbd, fbp);
                    StringFormat sf = new StringFormat();
                    sf.LineAlignment = StringAlignment.Center;
                    sf.Trimming = StringTrimming.EllipsisCharacter;
                    g.DrawString(_feedbackBanner, fbf, fbt, new RectangleF(fbRect.X + 16, fbRect.Y, fbRect.Width - 32, fbRect.Height), sf);
                }
            }

            // 3. Split Waveform + Concentric Circular Button
            Rectangle btnRect = GetRecordButtonRect();
            int waveLeft = 38;
            int waveRight = btnRect.X - 28;
            int waveCy = btnRect.Y + btnRect.Height / 2;
            int waveW = Math.Max(140, waveRight - waveLeft);
            int barCount = _waveBars.Length;
            float step = (float)waveW / (float)barCount;
            int playheadIdx = 24;

            for (int i = 0; i < barCount; i++)
            {
                float x = waveLeft + i * step;
                bool isActiveSide = (i < playheadIdx);
                float maxH = isActiveSide ? 44f : 14f;
                float bh = Math.Max(isActiveSide ? 4f : 3f, _waveBars[i] * maxH);
                Color barCol = isActiveSide
                    ? (_isRecording ? DialPalette.Coral : Color.FromArgb(215, DialPalette.Coral))
                    : Color.FromArgb(196, 186, 182);

                using (Pen bp = new Pen(barCol, 2.7f))
                {
                    bp.StartCap = LineCap.Round;
                    bp.EndCap = LineCap.Round;
                    g.DrawLine(bp, x, waveCy - bh / 2f, x, waveCy + bh / 2f);
                }
            }

            float phX = waveLeft + playheadIdx * step - step * 0.45f;
            using (Pen phPen = new Pen(Color.FromArgb(150, 150, 146), 1.2f))
            {
                g.DrawLine(phPen, phX, waveCy - 26, phX, waveCy + 26);
            }

            using (SolidBrush outerHalo = new SolidBrush(Color.FromArgb(_hoverRecordBtn ? 36 : 20, DialPalette.Coral)))
            using (Pen outerRing = new Pen(_isRecording ? DialPalette.Coral : Color.FromArgb(215, DialPalette.Coral), 1.6f))
            {
                g.FillEllipse(outerHalo, btnRect);
                g.DrawEllipse(outerRing, btnRect);
            }

            if (_isRecording)
            {
                RectangleF sq = new RectangleF(btnRect.X + 22, btnRect.Y + 22, 24, 24);
                using (GraphicsPath sqp = DialPalette.RoundedRectF(sq, 7f))
                using (SolidBrush sb = new SolidBrush(_hoverRecordBtn ? DialPalette.CoralHover : DialPalette.Coral))
                {
                    g.FillPath(sb, sqp);
                }
            }
            else if (_isTranscribing)
            {
                using (SolidBrush sb = new SolidBrush(DialPalette.Coral))
                {
                    int mx = btnRect.X + btnRect.Width / 2;
                    int my = btnRect.Y + btnRect.Height / 2;
                    g.FillEllipse(sb, mx - 11, my - 3, 6, 6);
                    g.FillEllipse(sb, mx - 3, my - 3, 6, 6);
                    g.FillEllipse(sb, mx + 5, my - 3, 6, 6);
                }
            }
            else
            {
                Rectangle inner = new Rectangle(btnRect.X + 10, btnRect.Y + 10, btnRect.Width - 20, btnRect.Height - 20);
                using (SolidBrush sb = new SolidBrush(_hoverRecordBtn ? DialPalette.CoralHover : DialPalette.Coral))
                {
                    g.FillEllipse(sb, inner);
                }
                DrawWhiteMicGlyph(g, btnRect.X + btnRect.Width / 2, btnRect.Y + btnRect.Height / 2);
            }

            string cap = _isRecording ? "Tap to stop" : (_isTranscribing ? "Transcribing..." : "Tap to speak");
            using (Font cf = new Font("Segoe UI", 8.2f))
            using (SolidBrush cb = new SolidBrush(DialPalette.TextMuted))
            {
                StringFormat sf = new StringFormat();
                sf.Alignment = StringAlignment.Center;
                g.DrawString(cap, cf, cb, new RectangleF(btnRect.X - 14, btnRect.Bottom + 5, btnRect.Width + 28, 18), sf);
            }

            // 4. Seamless Anti-Aliased Full-Capsule White Input Bar painted directly onto blush gradient!
            RectangleF capRect = InputCapsuleRect;
            using (GraphicsPath capPath = DialPalette.RoundedRectF(capRect, capRect.Height / 2f))
            using (SolidBrush whiteFill = new SolidBrush(Color.White))
            using (Pen softBorder = new Pen(Color.FromArgb(236, 206, 202), 1.1f))
            {
                g.FillPath(whiteFill, capPath);
                g.DrawPath(softBorder, capPath);
            }
        }

        private bool ContainsJapanese(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            for (int i = 0; i < s.Length; i++) { if (s[i] >= 0x3000) return true; }
            return false;
        }

        private void DrawWhiteMicGlyph(Graphics g, int cx, int cy)
        {
            using (SolidBrush wb = new SolidBrush(Color.White))
            using (Pen wp = new Pen(Color.White, 1.8f))
            {
                wp.StartCap = LineCap.Round;
                wp.EndCap = LineCap.Round;
                RectangleF capsule = new RectangleF(cx - 4, cy - 10, 8, 13);
                using (GraphicsPath cp = DialPalette.RoundedRectF(capsule, 4f))
                {
                    g.FillPath(wb, cp);
                }
                g.DrawArc(wp, cx - 8, cy - 6, 16, 14, 0, 180);
                g.DrawLine(wp, cx, cy + 8, cx, cy + 12);
                g.DrawLine(wp, cx - 4, cy + 12, cx + 4, cy + 12);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _animTimer != null)
            {
                _animTimer.Stop();
                _animTimer.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    public class DialTutorCard : Control
    {
        private Image _portrait = null;
        private string _tutorName = "Hana";
        private string _roleSubtitle = "Language Tutor";
        private string _cropMode = "Top";
        private bool _isSpeaking = false;
        private bool _isRecording = false;
        private bool _isHoverCard = false;
        private bool _isDragOver = false;
        private int _hoverBtn = -1; // 0=topChangePill, 1=mic, 2=audio, 3=bottomMore

        public event Action ChangePictureClicked;
        public event Action<string> ImageFileDropped;
        public event Action MicClicked;
        public event Action AudioReplayClicked;
        public event Action SettingsClicked;

        public string TutorName { get { return _tutorName; } set { _tutorName = string.IsNullOrWhiteSpace(value) ? "Hana" : value; Invalidate(); } }
        public string RoleSubtitle { get { return _roleSubtitle; } set { _roleSubtitle = value; Invalidate(); } }
        public string CropMode { get { return _cropMode; } set { _cropMode = string.IsNullOrWhiteSpace(value) ? "Top" : value; Invalidate(); } }
        public bool IsSpeaking { get { return _isSpeaking; } set { _isSpeaking = value; Invalidate(); } }
        public bool IsRecording { get { return _isRecording; } set { _isRecording = value; Invalidate(); } }

        public DialTutorCard()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = DialPalette.CanvasBg;
            AllowDrop = true;
            LoadBuiltInPreset("daylight");
        }

        public void LoadDefaultEmbeddedImage()
        {
            LoadBuiltInPreset("daylight");
        }

        public void LoadBuiltInPreset(string presetName)
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                string primary = string.Equals(presetName, "night", StringComparison.OrdinalIgnoreCase) ? "hana_avatar.png" : "hana_daylight.png";
                string fallback = (primary == "hana_daylight.png") ? "hana_avatar.png" : "hana_daylight.png";

                string[] resNames = new string[] { primary, fallback };
                for (int i = 0; i < resNames.Length; i++)
                {
                    using (Stream s = asm.GetManifestResourceStream(resNames[i]))
                    {
                        if (s != null)
                        {
                            using (Image tmp = Image.FromStream(s))
                            {
                                ReplacePortrait(new Bitmap(tmp));
                                return;
                            }
                        }
                    }
                }
                string p = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", primary);
                if (File.Exists(p)) LoadImageFromFile(p);
            }
            catch { }
        }

        public bool LoadImageFromFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath)) return false;
            try
            {
                byte[] bytes = File.ReadAllBytes(filePath);
                using (MemoryStream ms = new MemoryStream(bytes))
                using (Image tmp = Image.FromStream(ms))
                {
                    ReplacePortrait(new Bitmap(tmp));
                    return true;
                }
            }
            catch { return false; }
        }

        private void ReplacePortrait(Image next)
        {
            Image old = _portrait;
            _portrait = next;
            if (old != null) { try { old.Dispose(); } catch { } }
            Invalidate();
        }

        private Rectangle GetBtnRect(int id)
        {
            if (id == 0) return new Rectangle(Width - 118, 16, 102, 30); // Smooth "Change Pic" pill
            int by = Height - 54;
            int size = 38;
            int gap = 8;
            int rightEdge = Width - 16;
            if (id == 3) return new Rectangle(rightEdge - size, by, size, size);
            if (id == 2) return new Rectangle(rightEdge - size * 2 - gap, by, size, size);
            return new Rectangle(rightEdge - size * 3 - gap * 2, by, size, size);
        }

        protected override void OnDragEnter(DragEventArgs drgevent)
        {
            base.OnDragEnter(drgevent);
            if (drgevent.Data.GetDataPresent(DataFormats.FileDrop))
            {
                drgevent.Effect = DragDropEffects.Copy;
                _isDragOver = true;
                Invalidate();
            }
        }

        protected override void OnDragLeave(EventArgs e)
        {
            base.OnDragLeave(e);
            _isDragOver = false;
            Invalidate();
        }

        protected override void OnDragDrop(DragEventArgs drgevent)
        {
            base.OnDragDrop(drgevent);
            _isDragOver = false;
            Invalidate();
            string[] files = drgevent.Data.GetData(DataFormats.FileDrop) as string[];
            if (files != null && files.Length > 0)
            {
                Action<string> h = ImageFileDropped;
                if (h != null) h(files[0]);
            }
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _isHoverCard = true; Invalidate(); }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int h = -1;
            for (int i = 0; i <= 3; i++)
            {
                if (GetBtnRect(i).Contains(e.Location)) { h = i; break; }
            }
            if (h != _hoverBtn)
            {
                _hoverBtn = h;
                Cursor = Cursors.Hand;
                Invalidate();
            }
            else if (Cursor != Cursors.Hand)
            {
                Cursor = Cursors.Hand;
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _isHoverCard = false;
            _hoverBtn = -1;
            Cursor = Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (GetBtnRect(1).Contains(e.Location)) { Action h = MicClicked; if (h != null) h(); return; }
            if (GetBtnRect(2).Contains(e.Location)) { Action h = AudioReplayClicked; if (h != null) h(); return; }
            if (GetBtnRect(3).Contains(e.Location)) { Action h = SettingsClicked; if (h != null) h(); return; }
            // Clicking "Change Pic" pill OR anywhere on the photo lets you swap to your own AI/anime picture!
            Action cp = ChangePictureClicked;
            if (cp != null) cp();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(DialPalette.CanvasBg);

            RectangleF card = new RectangleF(1.5f, 1.5f, Width - 3.5f, Height - 3.5f);
            using (GraphicsPath clip = DialPalette.RoundedRectF(card, 26f))
            {
                GraphicsState st = g.Save();
                g.SetClip(clip);

                using (SolidBrush bgFill = new SolidBrush(Color.FromArgb(236, 232, 226)))
                {
                    g.FillRectangle(bgFill, card);
                }

                if (_portrait != null)
                {
                    DrawPortraitImage(g, _portrait, Rectangle.Round(card));
                }

                // Soft bottom scrim
                Rectangle scrim = new Rectangle((int)card.X, (int)card.Bottom - 122, (int)card.Width + 2, 124);
                using (LinearGradientBrush sb = new LinearGradientBrush(scrim, Color.FromArgb(0, 22, 18, 16), Color.FromArgb(168, 22, 18, 16), 90f))
                {
                    g.FillRectangle(sb, scrim);
                }

                // Speaking badge (top-left)
                if (_isSpeaking)
                {
                    RectangleF livePill = new RectangleF(16, 16, 94, 28);
                    using (GraphicsPath lp = DialPalette.RoundedRectF(livePill, 14f))
                    using (SolidBrush lbg = new SolidBrush(Color.FromArgb(220, 255, 255, 255)))
                    using (SolidBrush dot = new SolidBrush(DialPalette.Coral))
                    using (Font lf = new Font("Segoe UI Semibold", 8f))
                    using (SolidBrush txt = new SolidBrush(DialPalette.Ink))
                    {
                        g.FillPath(lbg, lp);
                        g.FillEllipse(dot, livePill.X + 10, livePill.Y + 10, 8, 8);
                        g.DrawString("Speaking...", lf, txt, livePill.X + 23, livePill.Y + 7);
                    }
                }

                // Smooth frosted "Change Pic" pill (top-right — always visible gently, brightens on hover)
                Rectangle rChg = GetBtnRect(0);
                using (GraphicsPath cp = DialPalette.RoundedRectF(rChg, rChg.Height / 2f))
                using (SolidBrush cbg = new SolidBrush(Color.FromArgb((_hoverBtn == 0 || _isHoverCard) ? 235 : 175, 255, 255, 255)))
                using (Font cf = new Font("Segoe UI Semibold", 8f))
                using (SolidBrush ctxt = new SolidBrush(_hoverBtn == 0 ? DialPalette.Coral : DialPalette.Ink))
                {
                    g.FillPath(cbg, cp);
                    StringFormat sf = new StringFormat();
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    g.DrawString("Change Pic", cf, ctxt, rChg, sf);
                }

                // Drag-and-drop overlay feedback
                if (_isDragOver)
                {
                    using (SolidBrush ov = new SolidBrush(Color.FromArgb(150, 24, 24, 27)))
                    using (Pen dash = new Pen(Color.White, 2f))
                    using (Font df = new Font("Segoe UI Semibold", 11f))
                    using (SolidBrush wb = new SolidBrush(Color.White))
                    {
                        g.FillRectangle(ov, card);
                        dash.DashStyle = DashStyle.Dash;
                        using (GraphicsPath dp = DialPalette.RoundedRectF(new RectangleF(card.X + 16, card.Y + 16, card.Width - 32, card.Height - 32), 18f))
                        {
                            g.DrawPath(dash, dp);
                        }
                        StringFormat sf = new StringFormat();
                        sf.Alignment = StringAlignment.Center;
                        sf.LineAlignment = StringAlignment.Center;
                        g.DrawString("Drop your anime / AI\npicture here", df, wb, card, sf);
                    }
                }

                // Bottom-left Name + Green presence dot + Role
                using (Font nf = new Font("Segoe UI Semibold", 11.5f))
                using (Font rf = new Font("Segoe UI", 8.5f))
                using (SolidBrush wb = new SolidBrush(Color.White))
                using (SolidBrush sub = new SolidBrush(Color.FromArgb(228, 255, 255, 255)))
                using (SolidBrush green = new SolidBrush(DialPalette.GreenOnline))
                {
                    g.DrawString(_tutorName, nf, wb, 18, Height - 54);
                    g.FillEllipse(green, 19, Height - 28, 7, 7);
                    g.DrawString(_roleSubtitle, rf, sub, 30, Height - 32);
                }

                // Bottom-right 3 smooth circular call controls
                Rectangle rMic = GetBtnRect(1);
                DrawFrostedCircleButton(g, rMic, _hoverBtn == 1, _isRecording);
                DrawCallMicIcon(g, rMic, _isRecording ? Color.White : DialPalette.Ink);

                Rectangle rAud = GetBtnRect(2);
                DrawFrostedCircleButton(g, rAud, _hoverBtn == 2, _isSpeaking);
                DrawSpeakerIcon(g, rAud, _isSpeaking ? Color.White : DialPalette.Ink);

                Rectangle rMore = GetBtnRect(3);
                DrawFrostedCircleButton(g, rMore, _hoverBtn == 3, false);
                DrawThreeDots(g, rMore, DialPalette.Ink);

                g.Restore(st);

                using (Pen border = new Pen(_isSpeaking ? DialPalette.Coral : Color.FromArgb(38, 0, 0, 0), _isSpeaking ? 2f : 1f))
                {
                    g.DrawPath(border, clip);
                }
            }
        }

        private void DrawPortraitImage(Graphics g, Image img, Rectangle dest)
        {
            float srcRatio = (float)img.Width / (float)img.Height;
            float dstRatio = (float)dest.Width / (float)dest.Height;

            if (string.Equals(_cropMode, "Fit", StringComparison.OrdinalIgnoreCase))
            {
                Rectangle fitRect;
                if (srcRatio > dstRatio)
                {
                    int h = (int)(dest.Width / srcRatio);
                    fitRect = new Rectangle(dest.X, dest.Y + (dest.Height - h) / 2, dest.Width, h);
                }
                else
                {
                    int w = (int)(dest.Height * srcRatio);
                    fitRect = new Rectangle(dest.X + (dest.Width - w) / 2, dest.Y, w, dest.Height);
                }
                g.DrawImage(img, fitRect);
                return;
            }

            Rectangle srcRect;
            if (srcRatio > dstRatio)
            {
                int newW = (int)(img.Height * dstRatio);
                srcRect = new Rectangle((img.Width - newW) / 2, 0, newW, img.Height);
            }
            else
            {
                int newH = (int)(img.Width / dstRatio);
                int y = string.Equals(_cropMode, "Center", StringComparison.OrdinalIgnoreCase)
                    ? Math.Max(0, (img.Height - newH) / 2)
                    : Math.Max(0, (img.Height - newH) / 6); // Top bias keeps face centered!
                srcRect = new Rectangle(0, y, img.Width, newH);
            }
            g.DrawImage(img, dest, srcRect, GraphicsUnit.Pixel);
        }

        private void DrawFrostedCircleButton(Graphics g, Rectangle r, bool hover, bool activeCoral)
        {
            Color fill = activeCoral
                ? DialPalette.Coral
                : (hover ? Color.FromArgb(250, 255, 255, 255) : Color.FromArgb(220, 245, 243, 240));
            using (SolidBrush b = new SolidBrush(fill))
            {
                g.FillEllipse(b, r);
            }
        }

        private void DrawThreeDots(Graphics g, Rectangle r, Color col)
        {
            int cx = r.X + r.Width / 2;
            int cy = r.Y + r.Height / 2;
            using (SolidBrush b = new SolidBrush(col))
            {
                g.FillEllipse(b, cx - 7, cy - 1.5f, 3, 3);
                g.FillEllipse(b, cx - 1.5f, cy - 1.5f, 3, 3);
                g.FillEllipse(b, cx + 4, cy - 1.5f, 3, 3);
            }
        }

        private void DrawCallMicIcon(Graphics g, Rectangle r, Color col)
        {
            int cx = r.X + r.Width / 2;
            int cy = r.Y + r.Height / 2;
            using (SolidBrush b = new SolidBrush(col))
            using (Pen p = new Pen(col, 1.5f))
            {
                using (GraphicsPath cp = DialPalette.RoundedRect(new Rectangle(cx - 3, cy - 7, 6, 9), 3))
                {
                    g.FillPath(b, cp);
                }
                g.DrawArc(p, cx - 6, cy - 4, 12, 10, 0, 180);
                g.DrawLine(p, cx, cy + 6, cx, cy + 9);
            }
        }

        private void DrawSpeakerIcon(Graphics g, Rectangle r, Color col)
        {
            int cx = r.X + r.Width / 2;
            int cy = r.Y + r.Height / 2;
            using (SolidBrush b = new SolidBrush(col))
            using (Pen p = new Pen(col, 1.5f))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                Point[] cone = new Point[] {
                    new Point(cx - 7, cy - 3), new Point(cx - 3, cy - 3),
                    new Point(cx + 2, cy - 7), new Point(cx + 2, cy + 7),
                    new Point(cx - 3, cy + 3), new Point(cx - 7, cy + 3)
                };
                g.FillPolygon(b, cone);
                g.DrawArc(p, cx + 1, cy - 4, 6, 8, -55, 110);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _portrait != null) { _portrait.Dispose(); _portrait = null; }
            base.Dispose(disposing);
        }
    }

    public class DialPronunciationCard : Control
    {
        private int _scorePercent = 78;
        private string _title = "Pronunciation";
        private bool _hover = false;

        public int ScorePercent { get { return _scorePercent; } set { _scorePercent = Math.Max(0, Math.Min(100, value)); Invalidate(); } }
        public string Title { get { return _title; } set { _title = value; Invalidate(); } }

        public DialPronunciationCard()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Height = 76;
            BackColor = DialPalette.CanvasBg;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(DialPalette.CanvasBg);

            RectangleF card = new RectangleF(1.5f, 1.5f, Width - 3.5f, Height - 3.5f);
            using (GraphicsPath p = DialPalette.RoundedRectF(card, 22f))
            using (SolidBrush bg = new SolidBrush(_hover ? Color.FromArgb(255, 253, 251) : DialPalette.CardWhite))
            using (Pen bd = new Pen(_hover ? Color.FromArgb(228, 170, 165) : DialPalette.BorderHairline, 1f))
            {
                g.FillPath(bg, p);
                g.DrawPath(bd, p);
            }

            using (Font tf = new Font("Segoe UI Semibold", 9.5f))
            using (SolidBrush ink = new SolidBrush(DialPalette.Ink))
            {
                g.DrawString(_title, tf, ink, 18, 14);
            }

            int barX = 18;
            int barY = 44;
            int barW = Math.Max(60, Width - 104);
            int barH = 8;
            RectangleF track = new RectangleF(barX, barY, barW, barH);
            using (GraphicsPath tp = DialPalette.RoundedRectF(track, 4f))
            using (SolidBrush tb = new SolidBrush(DialPalette.TrackGray))
            {
                g.FillPath(tb, tp);
            }

            float fillW = Math.Max(10f, (float)(barW * (_scorePercent / 100.0)));
            RectangleF fill = new RectangleF(barX, barY, fillW, barH);
            using (GraphicsPath fp = DialPalette.RoundedRectF(fill, 4f))
            using (SolidBrush fb = new SolidBrush(DialPalette.Coral))
            {
                g.FillPath(fb, fp);
            }

            using (Font pf = new Font("Segoe UI Semibold", 10f))
            using (SolidBrush ink = new SolidBrush(DialPalette.Ink))
            {
                g.DrawString(_scorePercent.ToString() + "%", pf, ink, Width - 74, 38);
            }

            using (Pen cp = new Pen(DialPalette.TextMuted, 1.6f))
            {
                cp.StartCap = LineCap.Round;
                cp.EndCap = LineCap.Round;
                int cx = Width - 22;
                int cy = 47;
                g.DrawLine(cp, cx - 3, cy - 5, cx + 2, cy);
                g.DrawLine(cp, cx + 2, cy, cx - 3, cy + 5);
            }
        }
    }
}
