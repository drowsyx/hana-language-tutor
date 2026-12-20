using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace KaeliaEnglishTutor
{
    public class AvatarControl : Control
    {
        private readonly Timer _animTimer;
        private AvatarMood _mood = AvatarMood.Idle;
        private float _micLevel = 0f;
        private int _tick = 0;
        private readonly float[] _bars = new float[9];
        private readonly Random _rng = new Random();
        private Image _portraitImage = null;
        private string _tutorName = "Hana";
        private bool _hovering = false;

        public string TutorName
        {
            get { return _tutorName; }
            set
            {
                _tutorName = string.IsNullOrWhiteSpace(value) ? "Hana" : value.Trim();
                Invalidate();
            }
        }

        public float MicLevel
        {
            get { return _micLevel; }
            set { _micLevel = Math.Max(0f, Math.Min(1f, value)); }
        }

        public AvatarMood Mood
        {
            get { return _mood; }
            set
            {
                _mood = value;
                Invalidate();
            }
        }

        public AvatarControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Size = new Size(234, 174);
            BackColor = Color.FromArgb(24, 26, 34);
            Cursor = Cursors.Hand;

            LoadDefaultEmbeddedImage();

            _animTimer = new Timer();
            _animTimer.Interval = 70;
            _animTimer.Tick += OnAnimTick;
            _animTimer.Start();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hovering = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hovering = false;
            Invalidate();
        }

        public void LoadDefaultEmbeddedImage()
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream s = asm.GetManifestResourceStream("hana_avatar.png"))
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

                string localPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", "hana_avatar.png");
                if (File.Exists(localPath))
                {
                    LoadImageFromFile(localPath);
                }
            }
            catch { }
        }

        public bool LoadImageFromFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            {
                return false;
            }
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
            catch
            {
                return false;
            }
        }

        private void ReplacePortrait(Image next)
        {
            Image old = _portraitImage;
            _portraitImage = next;
            if (old != null)
            {
                try { old.Dispose(); } catch { }
            }
            Invalidate();
        }

        private void OnAnimTick(object sender, EventArgs e)
        {
            _tick++;

            for (int i = 0; i < _bars.Length; i++)
            {
                float target;
                if (_mood == AvatarMood.Speaking)
                {
                    float wave = (float)(Math.Sin(_tick * 0.45 + i * 0.7) * 0.45 + 0.55);
                    target = 0.25f + wave * (float)(0.45 + _rng.NextDouble() * 0.3);
                }
                else if (_mood == AvatarMood.Listening)
                {
                    float wave = (float)(Math.Sin(_tick * 0.45 + i * 0.65) * 0.25 + 0.75);
                    float boost = Math.Max(0.16f, _micLevel * 0.95f);
                    target = Math.Min(1.0f, boost * wave);
                }
                else if (_mood == AvatarMood.Thinking)
                {
                    float wave = (float)(Math.Sin(_tick * 0.25 - i * 0.6) * 0.3 + 0.35);
                    target = 0.15f + wave * 0.3f;
                }
                else
                {
                    target = 0.12f;
                }

                _bars[i] = _bars[i] * 0.55f + target * 0.45f;
            }

            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(BackColor);

            int w = Width;
            int h = Height;
            Color accent = GetAccentColor();

            // Outer card container
            Rectangle cardRect = new Rectangle(3, 3, w - 7, h - 7);
            using (GraphicsPath cardPath = CreateRoundedRect(cardRect, 14))
            using (LinearGradientBrush bgBrush = new LinearGradientBrush(cardRect, Color.FromArgb(30, 33, 44), Color.FromArgb(19, 21, 29), 90f))
            {
                g.FillPath(bgBrush, cardPath);
                using (Pen borderPen = new Pen(Color.FromArgb(_mood == AvatarMood.Idle ? 85 : 190, accent), 1.8f))
                {
                    g.DrawPath(borderPen, cardPath);
                }
            }

            // Centered circular anime portrait with animated aura ring
            int imgSize = 104;
            int imgX = (w - imgSize) / 2;
            int imgY = 12;
            Rectangle imgRect = new Rectangle(imgX, imgY, imgSize, imgSize);

            // Subtle pulsing aura behind circle when active
            if (_mood != AvatarMood.Idle)
            {
                int pulse = (int)(Math.Sin(_tick * 0.35) * 3.0 + 4.0);
                Rectangle glowRect = new Rectangle(imgX - pulse, imgY - pulse, imgSize + pulse * 2, imgSize + pulse * 2);
                using (Pen glowPen = new Pen(Color.FromArgb(95, accent), 3.2f))
                {
                    g.DrawEllipse(glowPen, glowRect);
                }
            }

            // Draw clipped anime image
            if (_portraitImage != null)
            {
                GraphicsState state = g.Save();
                using (GraphicsPath clipPath = new GraphicsPath())
                {
                    clipPath.AddEllipse(imgRect);
                    g.SetClip(clipPath);
                    DrawImageCover(g, _portraitImage, imgRect);
                }
                g.Restore(state);
            }
            else
            {
                using (SolidBrush fallbackBrush = new SolidBrush(Color.FromArgb(46, 50, 66)))
                {
                    g.FillEllipse(fallbackBrush, imgRect);
                }
            }

            // Crisp ring border around portrait
            using (Pen ringPen = new Pen(Color.FromArgb(_hovering ? 245 : 185, accent), _hovering ? 2.4f : 2.0f))
            {
                g.DrawEllipse(ringPen, imgRect);
            }

            // Subtle hover hint overlay
            if (_hovering)
            {
                using (Font hf = new Font("Segoe UI Semibold", 7.5f))
                using (SolidBrush overlay = new SolidBrush(Color.FromArgb(155, 16, 18, 24)))
                using (SolidBrush txt = new SolidBrush(Color.White))
                {
                    RectangleF badge = new RectangleF(imgX + 12, imgY + imgSize - 22, imgSize - 24, 18);
                    using (GraphicsPath bp = CreateRoundedRectF(badge, 8f))
                    {
                        g.FillPath(overlay, bp);
                    }
                    StringFormat sf = new StringFormat();
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    g.DrawString("Change Pic", hf, txt, badge, sf);
                }
            }

            // Mood status pill
            string statusText = GetMoodLabel();
            using (Font f = new Font("Segoe UI Semibold", 8.3f))
            {
                SizeF textSize = g.MeasureString(statusText, f);
                float pillW = Math.Min(w - 20, textSize.Width + 20);
                float pillH = 20;
                float pillX = (w - pillW) / 2f;
                float pillY = h - 46;

                RectangleF pillRect = new RectangleF(pillX, pillY, pillW, pillH);
                using (GraphicsPath pillPath = CreateRoundedRectF(pillRect, 10f))
                using (SolidBrush pillBg = new SolidBrush(Color.FromArgb(42, accent)))
                using (Pen pillBorder = new Pen(Color.FromArgb(145, accent), 1f))
                using (SolidBrush txtBrush = new SolidBrush(Color.FromArgb(245, 246, 250)))
                {
                    g.FillPath(pillBg, pillPath);
                    g.DrawPath(pillBorder, pillPath);
                    StringFormat sf = new StringFormat();
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    g.DrawString(statusText, f, txtBrush, pillRect, sf);
                }
            }

            // Audio visualizer bars at bottom
            int barCount = _bars.Length;
            int barW = 8;
            int gap = 6;
            int totalW = barCount * barW + (barCount - 1) * gap;
            int startX = (w - totalW) / 2;
            int baseY = h - 12;
            int maxBarH = 14;

            using (SolidBrush barBrush = new SolidBrush(accent))
            {
                for (int i = 0; i < barCount; i++)
                {
                    int bh = Math.Max(3, (int)(_bars[i] * maxBarH));
                    Rectangle barRect = new Rectangle(startX + i * (barW + gap), baseY - bh, barW, bh);
                    using (GraphicsPath bp = CreateRoundedRect(barRect, 3))
                    {
                        g.FillPath(barBrush, bp);
                    }
                }
            }
        }

        private void DrawImageCover(Graphics g, Image img, Rectangle dest)
        {
            float srcRatio = (float)img.Width / (float)img.Height;
            float dstRatio = (float)dest.Width / (float)dest.Height;

            Rectangle srcRect;
            if (srcRatio > dstRatio)
            {
                int newW = (int)(img.Height * dstRatio);
                int x = (img.Width - newW) / 2;
                srcRect = new Rectangle(x, 0, newW, img.Height);
            }
            else
            {
                int newH = (int)(img.Width / dstRatio);
                int y = (img.Height - newH) / 4; // Bias slightly toward top for portraits
                srcRect = new Rectangle(0, y, img.Width, newH);
            }
            g.DrawImage(img, dest, srcRect, GraphicsUnit.Pixel);
        }

        private Color GetAccentColor()
        {
            switch (_mood)
            {
                case AvatarMood.Speaking: return Color.FromArgb(245, 185, 75);
                case AvatarMood.Listening: return Color.FromArgb(232, 92, 102);
                case AvatarMood.Thinking: return Color.FromArgb(168, 132, 245);
                case AvatarMood.Encouraging: return Color.FromArgb(116, 224, 136);
                default: return Color.FromArgb(228, 174, 82);
            }
        }

        private string GetMoodLabel()
        {
            switch (_mood)
            {
                case AvatarMood.Speaking: return _tutorName + " · Speaking";
                case AvatarMood.Listening: return _tutorName + " · Listening...";
                case AvatarMood.Thinking: return _tutorName + " · Thinking...";
                case AvatarMood.Encouraging: return _tutorName + " · Nice Job!";
                default: return _tutorName + " · Ready to Study";
            }
        }

        private GraphicsPath CreateRoundedRect(Rectangle r, int radius)
        {
            return CreateRoundedRectF(new RectangleF(r.X, r.Y, r.Width, r.Height), radius);
        }

        private GraphicsPath CreateRoundedRectF(RectangleF r, float radius)
        {
            GraphicsPath p = new GraphicsPath();
            float d = radius * 2f;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_animTimer != null)
                {
                    _animTimer.Stop();
                    _animTimer.Dispose();
                }
                if (_portraitImage != null)
                {
                    _portraitImage.Dispose();
                    _portraitImage = null;
                }
            }
            base.Dispose(disposing);
        }
    }
}
