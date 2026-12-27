using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Organizador
{
    /// <summary>
    /// Simulador de pantalla: dibuja la cuadrícula del escritorio y permite marcar huecos
    /// haciendo clic o arrastrando un rectángulo de selección.
    /// </summary>
    public class GridPanel : Control
    {
        public int Cols = 1, Rows = 1, SX = 80, SY = 100;
        public int[] Owner;       // -1 = libre, 0..6 = categoría, 99 = todos
        public bool[] Blocked;    // hueco ocupado por un icono que no se mueve
        public bool[] HasIcon;    // hay un icono ahora mismo en ese hueco
        public bool[] Flash;      // parpadeo rojo (intento de colocar en hueco ocupado)
        public int Active = -1;
        public int[] Rank;        // nº de orden (1, 2, 3...) que tendrá cada hueco marcado
        public string[] Labels;   // nombre del icono que irá en cada hueco marcado

        /// <summary>Rectángulo en celdas (X,Y,ancho,alto) y si la acción es borrar.</summary>
        public event Action<Rectangle, bool> CellsPicked;

        float cw = 1, ch = 1, ox, oy;
        bool dragging, eraseMode;
        Point startCell, curCell;
        ToolTip tip = new ToolTip();
        int lastTipCell = -1;

        public GridPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        public void SetData(int cols, int rows, int sx, int sy, int[] owner, bool[] blocked, bool[] hasIcon)
        {
            Cols = cols; Rows = rows; SX = sx; SY = sy;
            Owner = owner; Blocked = blocked; HasIcon = hasIcon;
            Flash = new bool[cols * rows];
            ComputeLayout();
            Invalidate();
        }

        void ComputeLayout()
        {
            float pad = 18;
            float aw = Width - 2 * pad, ah = Height - 2 * pad;
            if (aw < 10 || ah < 10) { cw = ch = 1; return; }
            float scale = Math.Min(aw / (Cols * SX), ah / (Rows * SY));
            cw = SX * scale;
            ch = SY * scale;
            ox = (Width - cw * Cols) / 2f;
            oy = (Height - ch * Rows) / 2f;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ComputeLayout();
            Invalidate();
        }

        Point CellAt(int x, int y)
        {
            int c = (int)Math.Floor((x - ox) / cw);
            int r = (int)Math.Floor((y - oy) / ch);
            c = Math.Max(0, Math.Min(Cols - 1, c));
            r = Math.Max(0, Math.Min(Rows - 1, r));
            return new Point(c, r);
        }

        bool Inside(int x, int y)
        {
            return x >= ox && y >= oy && x < ox + cw * Cols && y < oy + ch * Rows;
        }

        // ------------------------------------------------------------------ ratón

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || Owner == null || !Inside(e.X, e.Y)) return;
            startCell = curCell = CellAt(e.X, e.Y);
            eraseMode = Active != -1 && Owner[startCell.Y * Cols + startCell.X] == Active;
            dragging = true;
            Capture = true;
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!dragging)
            {
                int cell = -1;
                if (Owner != null && Inside(e.X, e.Y))
                {
                    Point p = CellAt(e.X, e.Y);
                    cell = p.Y * Cols + p.X;
                }
                if (cell != lastTipCell)
                {
                    lastTipCell = cell;
                    string txt = (cell >= 0 && Labels != null && cell < Labels.Length) ? Labels[cell] : null;
                    tip.SetToolTip(this, txt ?? "");
                }
                return;
            }
            Point c = CellAt(e.X, e.Y);
            if (c != curCell) { curCell = c; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            lastTipCell = -1;
            tip.SetToolTip(this, "");
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!dragging) return;
            dragging = false;
            Capture = false;
            Rectangle r = DragRect();
            Invalidate();
            if (CellsPicked != null) CellsPicked(r, eraseMode);
        }

        Rectangle DragRect()
        {
            int x1 = Math.Min(startCell.X, curCell.X), x2 = Math.Max(startCell.X, curCell.X);
            int y1 = Math.Min(startCell.Y, curCell.Y), y2 = Math.Max(startCell.Y, curCell.Y);
            return new Rectangle(x1, y1, x2 - x1 + 1, y2 - y1 + 1);
        }

        // ------------------------------------------------------------------ dibujo

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            if (Owner == null || Owner.Length != Cols * Rows) return;

            RectangleF screen = new RectangleF(ox - 8, oy - 8, cw * Cols + 16, ch * Rows + 16);
            using (Brush b = new SolidBrush(Theme.ScreenFill))
                g.FillRectangle(b, screen);
            using (Pen p = new Pen(Theme.ScreenFrame, 3f))
                g.DrawRectangle(p, screen.X, screen.Y, screen.Width, screen.Height);

            float rad = Math.Min(cw, ch) * 0.13f;
            Color activeFill = Theme.ActiveFill;
            Color activeLine = Theme.ActiveLine;

            using (Brush dotBrush = new SolidBrush(Theme.BlockedDot))
            using (Pen grid = new Pen(Theme.CellLine, 1f))
            using (StringFormat sf = new StringFormat())
            using (Font letter = new Font("Segoe UI", Math.Max(6f, Math.Min(cw, ch) * 0.26f), FontStyle.Bold, GraphicsUnit.Pixel))
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;

                for (int row = 0; row < Rows; row++)
                {
                    for (int col = 0; col < Cols; col++)
                    {
                        int i = row * Cols + col;
                        RectangleF rc = new RectangleF(ox + col * cw + 1.5f, oy + row * ch + 1.5f, cw - 3f, ch - 3f);
                        Color fill = Theme.CellFill;
                        Color line = Theme.CellLine;
                        int o = Owner[i];

                        bool flashing = Flash != null && Flash[i];
                        float lineW = 1.2f;
                        Color textColor = Color.White;

                        if (flashing)
                        {
                            // intento de usar un hueco ocupado: aviso claro con una cruz roja
                            fill = Theme.Dark ? Color.FromArgb(90, 30, 40) : Color.FromArgb(255, 228, 230);
                            line = Color.FromArgb(220, 38, 38);
                            lineW = 2.5f;
                        }
                        else if (o >= 0 && o < Cats.Count)
                        {
                            // cada categoría se ve con su color: carpetas amarillas, navegadores rojos, ejecutables morados...
                            Color cc = Cats.Colors[o];
                            fill = Color.FromArgb(o == Active ? 235 : 150, cc);
                            line = (o == Active) ? Darker(cc) : cc;
                            lineW = (o == Active) ? 2.2f : 1.2f;
                            textColor = TextOn(Over(Theme.CellFill, fill));
                        }
                        else if (o != -1 && o == Active) { fill = activeFill; line = activeLine; textColor = Theme.ActiveText; }
                        else if (Blocked != null && Blocked[i]) { fill = Theme.Blocked; }

                        using (GraphicsPath path = Rounded(rc, Math.Min(cw, ch) * 0.14f))
                        {
                            using (Brush b = new SolidBrush(fill)) g.FillPath(b, path);
                            using (Pen p = new Pen(line, lineW)) g.DrawPath(p, path);
                        }

                        if (flashing)
                        {
                            using (Brush xb = new SolidBrush(Color.FromArgb(220, 38, 38)))
                                g.DrawString("×", letter, xb, rc, sf);
                        }
                        else if (o != -1 && Rank != null && Rank[i] > 0 && cw > 20)
                        {
                            using (Brush tb = new SolidBrush(textColor))
                                g.DrawString(Rank[i].ToString(), letter, tb, rc, sf);
                        }

                        if (HasIcon != null && HasIcon[i] && rad >= 2f)
                        {
                            float cx = rc.X + rc.Width / 2f, cy = rc.Y + rc.Height / 2f;
                            if (Blocked != null && Blocked[i])
                                g.FillEllipse(dotBrush, cx - rad, cy - rad, rad * 2, rad * 2);
                            else
                                using (Pen p = new Pen(Theme.IconRing, 1.5f))
                                    g.DrawEllipse(p, cx - rad, cy - rad, rad * 2, rad * 2);
                        }
                    }
                }
            }

            if (dragging)
            {
                Rectangle d = DragRect();
                RectangleF pr = new RectangleF(ox + d.X * cw, oy + d.Y * ch, d.Width * cw, d.Height * ch);
                Color baseC = (Active >= 0 && Active < Cats.Count) ? Cats.Colors[Active] : Color.FromArgb(30, 120, 255);
                Color c = eraseMode ? Color.FromArgb(110, 90, 90, 90) : Color.FromArgb(95, baseC);
                using (Brush b = new SolidBrush(c)) g.FillRectangle(b, pr);
                using (Pen p = new Pen(eraseMode ? Color.DimGray : Darker(baseC), 2f))
                    g.DrawRectangle(p, pr.X, pr.Y, pr.Width, pr.Height);
            }
        }

        static Color Darker(Color c)
        {
            return Color.FromArgb((int)(c.R * 0.65), (int)(c.G * 0.65), (int)(c.B * 0.65));
        }

        /// <summary>Color resultante de dibujar "top" (con transparencia) encima de "under".</summary>
        static Color Over(Color under, Color top)
        {
            float a = top.A / 255f;
            return Color.FromArgb((int)(under.R + (top.R - under.R) * a), (int)(under.G + (top.G - under.G) * a),
                                  (int)(under.B + (top.B - under.B) * a));
        }

        /// <summary>Texto oscuro sobre colores claros (amarillo) y blanco sobre colores oscuros.</summary>
        static Color TextOn(Color bg)
        {
            double lum = 0.299 * bg.R + 0.587 * bg.G + 0.114 * bg.B;
            return lum > 165 ? Color.FromArgb(30, 41, 59) : Color.White;
        }

        static GraphicsPath Rounded(RectangleF r, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = Math.Max(1f, radius * 2);
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
