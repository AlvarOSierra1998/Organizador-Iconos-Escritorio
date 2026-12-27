using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Organizador
{
    /// <summary>Paleta de colores del programa, en modo claro u oscuro.</summary>
    public static class Theme
    {
        public static bool Dark;
        public static Color Bg, Surface, Text, Muted, Line, Header, HeaderMuted, Field;
        public static Color CellFill, CellLine, ScreenFill, ScreenFrame, Blocked, BlockedDot, IconRing;
        public static Color ActiveFill, ActiveLine, ActiveText;

        static Theme() { Apply(false); }

        public static void Apply(bool dark)
        {
            Dark = dark;
            if (!dark)
            {
                Bg = Color.FromArgb(241, 245, 249);
                Surface = Color.White;
                Text = Color.FromArgb(30, 41, 59);
                Muted = Color.FromArgb(100, 116, 139);
                Line = Color.FromArgb(203, 213, 225);
                Header = Color.FromArgb(30, 41, 59);
                HeaderMuted = Color.FromArgb(148, 163, 184);
                Field = Color.White;
                CellFill = Color.White;
                CellLine = Color.FromArgb(176, 186, 204);
                ScreenFill = Color.FromArgb(226, 232, 242);
                ScreenFrame = Color.FromArgb(30, 41, 59);
                Blocked = Color.FromArgb(205, 205, 208);
                BlockedDot = Color.FromArgb(105, 105, 105);
                IconRing = Color.FromArgb(120, 110, 110, 120);
                ActiveFill = Color.FromArgb(130, 200, 255);
                ActiveLine = Color.FromArgb(25, 118, 210);
                ActiveText = Color.FromArgb(10, 40, 110);
            }
            else
            {
                Bg = Color.FromArgb(15, 23, 42);
                Surface = Color.FromArgb(30, 41, 59);
                Text = Color.FromArgb(226, 232, 240);
                Muted = Color.FromArgb(148, 163, 184);
                Line = Color.FromArgb(51, 65, 85);
                Header = Color.FromArgb(2, 6, 23);
                HeaderMuted = Color.FromArgb(148, 163, 184);
                Field = Color.FromArgb(51, 65, 85);
                CellFill = Color.FromArgb(38, 50, 72);
                CellLine = Color.FromArgb(71, 85, 105);
                ScreenFill = Color.FromArgb(20, 30, 50);
                ScreenFrame = Color.FromArgb(100, 116, 139);
                Blocked = Color.FromArgb(71, 85, 105);
                BlockedDot = Color.FromArgb(203, 213, 225);
                IconRing = Color.FromArgb(150, 148, 163, 184);
                ActiveFill = Color.FromArgb(59, 115, 220);
                ActiveLine = Color.FromArgb(147, 197, 253);
                ActiveText = Color.White;
            }
        }
    }

    /// <summary>
    /// Botón con esquinas redondeadas y varios estilos: relleno de color (acción principal o modo activo),
    /// contorno (secundario), marcado (elemento elegido), franja de color lateral (categorías)
    /// e icono de monitor con su número (pantallas).
    /// </summary>
    public class UiButton : Button
    {
        public Color Accent = Color.FromArgb(37, 99, 235);
        public bool Filled;                 // relleno de color
        public bool Marked;                 // elemento elegido
        public Color Stripe = Color.Empty;  // franja de color a la izquierda
        public string SubText = "";
        public bool SubRight;               // el texto secundario va a la derecha (si no, en una segunda línea)
        public int Glyph;                   // >0: dibuja un monitor con este número

        bool hover, down;
        Font boldFont, subFont;

        public UiButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            Height = 46;
        }

        protected override bool ShowFocusCues { get { return false; } }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (boldFont != null) boldFont.Dispose();
                if (subFont != null) subFont.Dispose();
            }
            base.Dispose(disposing);
        }

        static Color Mix(Color a, Color b, float t)
        {
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        static GraphicsPath Round(Rectangle r, int radius)
        {
            int d = radius * 2;
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Color.White);

            Rectangle r = new Rectangle(1, 1, Width - 3, Height - 3);
            Color bg, fg, border;
            float bw = 1f;

            bool dk = Theme.Dark;
            if (!Enabled)
            {
                bg = dk ? Color.FromArgb(36, 47, 66) : Color.FromArgb(236, 239, 244);
                fg = dk ? Color.FromArgb(100, 116, 139) : Color.FromArgb(150, 160, 175);
                border = dk ? Color.FromArgb(51, 65, 85) : Color.FromArgb(222, 227, 235);
            }
            else if (Filled)
            {
                bg = down ? Mix(Accent, Color.Black, 0.18f) : (hover ? Mix(Accent, Color.Black, 0.08f) : Accent);
                fg = Color.White;
                border = bg;
            }
            else if (Marked)
            {
                bg = Mix(Theme.Surface, Accent, dk ? 0.32f : 0.13f);
                fg = Theme.Text;
                border = Accent;
                bw = 2f;
            }
            else
            {
                bg = down ? Mix(Theme.Surface, Accent, dk ? 0.34f : 0.16f)
                          : (hover ? Mix(Theme.Surface, Accent, dk ? 0.20f : 0.07f) : Theme.Surface);
                fg = Theme.Text;
                border = hover ? Mix(Theme.Line, Accent, 0.5f) : Theme.Line;
            }

            using (GraphicsPath path = Round(r, 10))
            {
                using (Brush b = new SolidBrush(bg)) g.FillPath(b, path);
                if (!Stripe.IsEmpty)
                {
                    g.SetClip(path);
                    using (Brush sb = new SolidBrush(Enabled ? Stripe : Theme.Line))
                        g.FillRectangle(sb, r.X, r.Y, 8, r.Height + 1);
                    g.ResetClip();
                }
                using (Pen p = new Pen(border, bw)) g.DrawPath(p, path);
            }

            int left = r.X + 16;
            if (!Stripe.IsEmpty) left = r.X + 22;
            if (Glyph > 0)
            {
                DrawMonitor(g, new Rectangle(r.X + 12, r.Y + (r.Height - 28) / 2, 36, 28), Glyph.ToString(),
                    Enabled && (Marked || Filled) ? (Theme.Dark ? Mix(Accent, Color.White, 0.45f) : Accent) : Theme.Muted, Marked || Filled);
                left = r.X + 58;
            }

            if (boldFont == null || boldFont.Size != Font.Size) boldFont = new Font(Font, FontStyle.Bold);
            if (subFont == null || subFont.Size > Font.Size) subFont = new Font(Font.FontFamily, Math.Max(7f, Font.Size - 1.5f), FontStyle.Regular);
            Font mainFont = (Marked || Filled) ? boldFont : Font;
            Color subColor = Enabled ? (Filled ? Color.FromArgb(235, 240, 255) : Theme.Muted) : fg;

            TextFormatFlags fl = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;
            int width = r.Right - left - 10;

            if (!string.IsNullOrEmpty(SubText) && SubRight)
            {
                Size sz = TextRenderer.MeasureText(SubText, subFont);
                Rectangle sr = new Rectangle(r.Right - sz.Width - 14, r.Y, sz.Width + 6, r.Height);
                TextRenderer.DrawText(g, SubText, subFont, sr, subColor, fl | TextFormatFlags.Right);
                width -= sz.Width + 12;
                TextRenderer.DrawText(g, Text, mainFont, new Rectangle(left, r.Y, width, r.Height), fg, fl | TextFormatFlags.Left);
            }
            else if (!string.IsNullOrEmpty(SubText))
            {
                int half = r.Height / 2;
                TextRenderer.DrawText(g, Text, mainFont, new Rectangle(left, r.Y + 4, width, half - 2), fg, fl | TextFormatFlags.Left | TextFormatFlags.Bottom);
                TextRenderer.DrawText(g, SubText, subFont, new Rectangle(left, r.Y + half, width, half - 4), subColor, fl | TextFormatFlags.Left | TextFormatFlags.Top);
            }
            else
            {
                TextRenderer.DrawText(g, Text, mainFont, new Rectangle(left, r.Y, width + 10, r.Height), fg,
                    fl | ((Glyph > 0 || !Stripe.IsEmpty) ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter));
            }
        }

        static void DrawMonitor(Graphics g, Rectangle r, string number, Color color, bool solid)
        {
            Rectangle screen = new Rectangle(r.X, r.Y, r.Width, r.Height - 6);
            using (GraphicsPath p = Round(screen, 4))
            {
                using (Brush b = new SolidBrush(solid ? color : Theme.Bg)) g.FillPath(b, p);
                using (Pen pen = new Pen(color, 2f)) g.DrawPath(pen, p);
            }
            using (Pen stand = new Pen(color, 2f))
            {
                g.DrawLine(stand, r.X + r.Width / 2, screen.Bottom, r.X + r.Width / 2, r.Bottom - 1);
                g.DrawLine(stand, r.X + r.Width / 2 - 7, r.Bottom - 1, r.X + r.Width / 2 + 7, r.Bottom - 1);
            }
            using (Font f = new Font("Segoe UI", 10f, FontStyle.Bold))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                using (Brush tb = new SolidBrush(solid ? Color.White : color))
                    g.DrawString(number, f, tb, new RectangleF(screen.X, screen.Y, screen.Width, screen.Height + 1), sf);
            }
        }
    }
}
