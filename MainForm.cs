using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Organizador
{
    public class MainForm : Form
    {
        const int MODE_NONE = 0, MODE_GRID = 1, MODE_BLOCKS = 2;

        class Placement
        {
            public DesktopItem Item;
            public int Col, Row;
        }

        GridPanel grid;
        Panel pnlRight;
        Label lblStatus;
        Button btnRandom, btnGrid, btnBlocks, btnApply, btnClear, btnUndo;
        Button[] catBtns = new Button[Cats.Count];
        LinkLabel lnkSettings;
        ContextMenuStrip menu;
        Timer flashTimer;

        DesktopSnapshot snap;
        int mode = MODE_NONE;
        int active = -1;
        int[] owner;
        int[] cellMask;
        bool[] blocked;
        bool[] hasIcon;
        int[] catCount = new int[Cats.Count];
        Dictionary<string, Point> undo;
        string pendingNote;
        Random rnd = new Random();
        Font fontBold;

        static readonly Color Ink = Color.FromArgb(30, 30, 30);
        static readonly Color ModeOn = Color.FromArgb(190, 220, 250);

        public MainForm()
        {
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 10F);
            fontBold = new Font(Font, FontStyle.Bold);
            Text = "Organizador de iconos del escritorio";
            ClientSize = new Size(1120, 740);
            MinimumSize = new Size(860, 580);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.White;

            // --- cuadrícula (centro)
            grid = new GridPanel();
            grid.Dock = DockStyle.Fill;
            grid.CellsPicked += OnCellsPicked;

            // --- panel derecho: categorías (solo en modo bloques)
            pnlRight = new Panel();
            pnlRight.Dock = DockStyle.Right;
            pnlRight.Width = 250;
            pnlRight.Padding = new Padding(10);
            pnlRight.Visible = false;
            FlowLayoutPanel fl = new FlowLayoutPanel();
            fl.Dock = DockStyle.Fill;
            fl.FlowDirection = FlowDirection.TopDown;
            fl.WrapContents = false;
            fl.AutoScroll = true;
            for (int c = 0; c < Cats.Count; c++)
            {
                Button b = MakeButton(Cats.Names[c], 215);
                b.Tag = c;
                b.Height = 46;
                b.Click += OnCategoryClick;
                catBtns[c] = b;
                fl.Controls.Add(b);
            }
            pnlRight.Controls.Add(fl);

            // --- barra inferior
            Panel bottom = new Panel();
            bottom.Dock = DockStyle.Bottom;
            bottom.Height = 66;
            bottom.Padding = new Padding(12, 8, 12, 8);
            bottom.BackColor = Color.FromArgb(246, 247, 250);

            lblStatus = new Label();
            lblStatus.Dock = DockStyle.Fill;
            lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            lblStatus.AutoEllipsis = true;

            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Dock = DockStyle.Right;
            actions.AutoSize = true;
            actions.FlowDirection = FlowDirection.LeftToRight;
            actions.WrapContents = false;
            btnUndo = MakeButton("Deshacer", 120);
            btnClear = MakeButton("Limpiar selección", 170);
            btnApply = MakeButton("Aplicar", 130);
            btnApply.Font = fontBold;
            btnUndo.Click += delegate { DoUndo(); };
            btnClear.Click += delegate { ClearSelection(); };
            btnApply.Click += delegate { Apply(); };
            actions.Controls.Add(btnUndo);
            actions.Controls.Add(btnClear);
            actions.Controls.Add(btnApply);
            bottom.Controls.Add(lblStatus);
            bottom.Controls.Add(actions);

            // --- botones de modo (como en el diseño)
            FlowLayoutPanel toolbar = new FlowLayoutPanel();
            toolbar.Dock = DockStyle.Top;
            toolbar.Height = 64;
            toolbar.Padding = new Padding(14, 8, 8, 4);
            btnRandom = MakeButton("Organizar aleatorio", 200);
            btnGrid = MakeButton("Organizar cuadrícula", 200);
            btnBlocks = MakeButton("Organizar por bloques", 220);
            btnRandom.Click += delegate { RandomOrganize(); };
            btnGrid.Click += delegate { SetMode(MODE_GRID); };
            btnBlocks.Click += delegate { SetMode(MODE_BLOCKS); };
            toolbar.Controls.Add(btnRandom);
            toolbar.Controls.Add(btnGrid);
            toolbar.Controls.Add(btnBlocks);

            // --- cabecera: Ajustes + título
            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 62;
            Label title = new Label();
            title.Text = "Organizador";
            title.Dock = DockStyle.Fill;
            title.TextAlign = ContentAlignment.MiddleCenter;
            title.Font = new Font("Segoe UI", 22F, FontStyle.Bold);
            lnkSettings = new LinkLabel();
            lnkSettings.Text = "Ajustes";
            lnkSettings.Dock = DockStyle.Left;
            lnkSettings.Width = 110;
            lnkSettings.TextAlign = ContentAlignment.MiddleCenter;
            lnkSettings.LinkColor = Ink;
            lnkSettings.LinkBehavior = LinkBehavior.HoverUnderline;
            lnkSettings.Cursor = Cursors.Hand;
            lnkSettings.Click += delegate { menu.Show(lnkSettings, new Point(0, lnkSettings.Height)); };
            header.Controls.Add(title);
            header.Controls.Add(lnkSettings);

            menu = new ContextMenuStrip();
            menu.Items.Add("Deshacer último orden", null, delegate { DoUndo(); });
            menu.Items.Add("Releer escritorio", null, delegate { Reload(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Acerca de", null, delegate
            {
                MessageBox.Show(this,
                    "Organizador de iconos del escritorio\n\n" +
                    "Funciona sin internet, sin cuenta y sin servicios en segundo plano.\n" +
                    "Solo mueve la posición de los iconos; nunca borra, renombra ni mueve archivos.",
                    "Acerca de", MessageBoxButtons.OK, MessageBoxIcon.Information);
            });

            // el control central se añade primero; los de borde después (el último en añadirse acopla antes)
            Controls.Add(grid);
            Controls.Add(pnlRight);
            Controls.Add(bottom);
            Controls.Add(toolbar);
            Controls.Add(header);

            flashTimer = new Timer();
            flashTimer.Interval = 550;
            flashTimer.Tick += delegate
            {
                flashTimer.Stop();
                if (grid.Flash != null) Array.Clear(grid.Flash, 0, grid.Flash.Length);
                grid.Invalidate();
            };

            Shown += delegate { Reload(); };
        }

        Button MakeButton(string text, int width)
        {
            Button b = new Button();
            b.Text = text;
            b.Width = width;
            b.Height = 42;
            b.Margin = new Padding(6);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = Ink;
            b.FlatAppearance.BorderSize = 1;
            b.BackColor = Color.White;
            b.ForeColor = Ink;
            b.UseVisualStyleBackColor = false;
            b.Cursor = Cursors.Hand;
            return b;
        }

        // ------------------------------------------------------------------ carga

        bool LoadDesktop()
        {
            try
            {
                snap = DesktopApi.Read();
            }
            catch (Exception ex)
            {
                snap = null;
                MessageBox.Show(this, ex.Message, "No se pudo leer el escritorio", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            int n = snap.Cols * snap.Rows;
            owner = new int[n];
            for (int i = 0; i < n; i++) owner[i] = -1;
            cellMask = new int[n];
            blocked = new bool[n];
            hasIcon = new bool[n];
            Array.Clear(catCount, 0, catCount.Length);
            foreach (DesktopItem it in snap.Items)
            {
                catCount[it.Cat]++;
                int idx = it.Row * snap.Cols + it.Col;
                cellMask[idx] |= 1 << it.Cat;
                hasIcon[idx] = true;
            }
            grid.SetData(snap.Cols, snap.Rows, snap.SX, snap.SY, owner, blocked, hasIcon);
            return true;
        }

        void Reload()
        {
            if (!LoadDesktop()) { UpdateUI(); return; }
            if (mode == MODE_BLOCKS && (active < 0 || catCount[active] == 0)) active = FirstCategoryWithItems();
            RefreshBlocked();
            UpdateUI();
        }

        int FirstCategoryWithItems()
        {
            for (int c = 0; c < Cats.Count; c++) if (catCount[c] > 0) return c;
            return -1;
        }

        // ------------------------------------------------------------------ modos

        void SetMode(int m)
        {
            if (!LoadDesktop()) { UpdateUI(); return; }
            mode = m;
            pnlRight.Visible = (m == MODE_BLOCKS);
            active = (m == MODE_GRID) ? Cats.All : (m == MODE_BLOCKS ? FirstCategoryWithItems() : -1);
            RefreshBlocked();
            UpdateUI();
        }

        void OnCategoryClick(object sender, EventArgs e)
        {
            active = (int)((Button)sender).Tag;
            RefreshBlocked();
            UpdateUI();
        }

        void ClearSelection()
        {
            if (owner == null) return;
            for (int i = 0; i < owner.Length; i++) owner[i] = -1;
            RefreshBlocked();
            UpdateUI();
        }

        // ------------------------------------------------------------------ selección de huecos

        bool IsBlocked(int cell, int forCat, bool[] hasCells)
        {
            int mask = cellMask[cell];
            if (mask == 0) return false;
            for (int c = 0; c < Cats.Count; c++)
                if (((mask >> c) & 1) == 1 && c != forCat && !hasCells[c]) return true;
            return false;
        }

        /// <summary>Un hueco está ocupado si contiene un icono cuya categoría todavía no se ha movido
        /// (no tiene huecos asignados). Los iconos de categorías ya asignadas se irán de su sitio.</summary>
        void RefreshBlocked()
        {
            if (owner == null) return;
            bool[] has = new bool[Cats.Count];
            for (int pass = 0; pass < 8; pass++)
            {
                Array.Clear(has, 0, has.Length);
                for (int i = 0; i < owner.Length; i++)
                    if (owner[i] >= 0 && owner[i] < Cats.Count) has[owner[i]] = true;

                bool changed = false;
                if (mode == MODE_BLOCKS)
                {
                    for (int i = 0; i < owner.Length; i++)
                        if (owner[i] >= 0 && owner[i] < Cats.Count && IsBlocked(i, owner[i], has))
                        {
                            owner[i] = -1; // una categoría vaciada dejó un icono "pisado": se libera la selección
                            changed = true;
                        }
                }
                if (!changed) break;
            }
            for (int i = 0; i < blocked.Length; i++)
                blocked[i] = (mode == MODE_BLOCKS) && IsBlocked(i, active, has);
            grid.Active = active;
            grid.Invalidate();
        }

        void OnCellsPicked(Rectangle r, bool erase)
        {
            if (mode == MODE_NONE || snap == null)
            {
                lblStatus.Text = "Elige primero \"Organizar cuadrícula\" u \"Organizar por bloques\".";
                return;
            }
            if (active < 0) return;

            bool anyFlash = false;
            for (int row = r.Top; row < r.Top + r.Height; row++)
            {
                for (int col = r.Left; col < r.Left + r.Width; col++)
                {
                    int idx = row * snap.Cols + col;
                    if (erase)
                    {
                        if (owner[idx] == active) owner[idx] = -1;
                    }
                    else
                    {
                        if (owner[idx] == active) continue;
                        if (blocked[idx] || owner[idx] != -1) { grid.Flash[idx] = true; anyFlash = true; }
                        else owner[idx] = active;
                    }
                }
            }
            RefreshBlocked();
            UpdateUI();
            if (anyFlash) { flashTimer.Stop(); flashTimer.Start(); }
        }

        int CountCells(int cat)
        {
            int n = 0;
            if (owner != null)
                for (int i = 0; i < owner.Length; i++) if (owner[i] == cat) n++;
            return n;
        }

        List<int> CellsOf(int cat)
        {
            // Orden de lectura de Windows: de arriba abajo y luego de izquierda a derecha
            List<int> cells = new List<int>();
            for (int col = 0; col < snap.Cols; col++)
                for (int row = 0; row < snap.Rows; row++)
                {
                    int idx = row * snap.Cols + col;
                    if (owner[idx] == cat) cells.Add(idx);
                }
            return cells;
        }

        // ------------------------------------------------------------------ interfaz

        void UpdateUI()
        {
            btnGrid.BackColor = (mode == MODE_GRID) ? ModeOn : Color.White;
            btnBlocks.BackColor = (mode == MODE_BLOCKS) ? ModeOn : Color.White;
            btnRandom.Enabled = snap != null;
            btnUndo.Enabled = undo != null;

            int total = 0;
            for (int c = 0; c < Cats.Count; c++)
            {
                int cells = CountCells(c);
                total += cells;
                Button b = catBtns[c];
                b.Text = Cats.Names[c] + "     " + cells + " / " + catCount[c];
                b.Enabled = catCount[c] > 0;
                b.BackColor = (active == c) ? Color.FromArgb(130, 200, 255) : Blend(Color.White, Cats.Colors[c], 0.18f);
                b.Font = (active == c) ? fontBold : Font;
            }
            int allCells = CountCells(Cats.All);
            btnApply.Enabled = (mode == MODE_GRID && allCells > 0) || (mode == MODE_BLOCKS && total > 0);
            btnClear.Enabled = (allCells + total) > 0;

            string text;
            if (snap == null)
                text = "No se pudo leer el escritorio. Pulsa Ajustes › Releer escritorio.";
            else if (mode == MODE_NONE)
                text = "Escritorio: " + snap.Items.Count + " iconos, cuadrícula de " + snap.Cols + " × " + snap.Rows +
                       ". Elige un modo para empezar.";
            else if (mode == MODE_GRID)
                text = "Arrastra o haz clic para marcar dónde irán tus " + snap.Items.Count + " iconos.  Marcados: " +
                       allCells + " / " + snap.Items.Count + (allCells >= snap.Items.Count ? "  ✔" : "");
            else if (active >= 0)
                text = Cats.Names[active] + ": marca huecos libres (azul). Si el hueco está ocupado se pone en rojo.  Marcados: " +
                       CountCells(active) + " / " + catCount[active] + (CountCells(active) >= catCount[active] ? "  ✔" : "");
            else
                text = "No hay iconos que organizar.";

            if (snap != null && !snap.Visible)
                text = "⚠ Los iconos del escritorio están ocultos (clic derecho › Ver › Mostrar iconos del escritorio).  " + text;
            if (!string.IsNullOrEmpty(pendingNote))
            {
                text = pendingNote + "   —   " + text;
                pendingNote = null;
            }
            lblStatus.Text = text;
        }

        static Color Blend(Color a, Color b, float t)
        {
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        // ------------------------------------------------------------------ acciones

        DesktopSnapshot ReadFresh()
        {
            try { return DesktopApi.Read(); }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "No se pudo leer el escritorio", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return null;
            }
        }

        static int CompareItems(DesktopItem a, DesktopItem b)
        {
            if (a.Cat != b.Cat) return a.Cat.CompareTo(b.Cat);
            return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
        }

        /// <summary>Organización rápida: todos los iconos, en orden aleatorio, pegados desde arriba a la izquierda.</summary>
        void RandomOrganize()
        {
            DesktopSnapshot s = ReadFresh();
            if (s == null) return;
            int n = s.Items.Count;
            if (n == 0) { MessageBox.Show(this, "No hay iconos en el escritorio.", "Organizador"); return; }
            if (n > s.Cols * s.Rows)
            {
                MessageBox.Show(this, "Hay " + n + " iconos y solo caben " + (s.Cols * s.Rows) + " en la pantalla.", "Organizador");
                return;
            }

            List<DesktopItem> list = new List<DesktopItem>(s.Items);
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rnd.Next(i + 1);
                DesktopItem t = list[i]; list[i] = list[j]; list[j] = t;
            }
            List<Placement> moves = new List<Placement>();
            for (int i = 0; i < list.Count; i++)
            {
                Placement m = new Placement();
                m.Item = list[i];
                m.Col = i / s.Rows;
                m.Row = i % s.Rows;
                moves.Add(m);
            }
            Commit(s, moves, "Organización rápida completada (" + n + " iconos).");
        }

        void Apply()
        {
            if (snap == null || mode == MODE_NONE) return;
            DesktopSnapshot s = ReadFresh();
            if (s == null) return;

            if (s.Cols != snap.Cols || s.Rows != snap.Rows || s.Items.Count != snap.Items.Count)
            {
                LoadDesktop();
                RefreshBlocked();
                pendingNote = "El escritorio cambió mientras trabajabas; vuelve a marcar los huecos.";
                UpdateUI();
                return;
            }

            List<Placement> moves = new List<Placement>();
            if (mode == MODE_GRID)
            {
                List<int> cells = CellsOf(Cats.All);
                List<DesktopItem> items = new List<DesktopItem>(s.Items);
                items.Sort(CompareItems);
                if (cells.Count < items.Count)
                {
                    MessageBox.Show(this,
                        "Has marcado " + cells.Count + " huecos pero tienes " + items.Count + " iconos.\nMarca " +
                        (items.Count - cells.Count) + " huecos más.", "Faltan huecos", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                for (int i = 0; i < items.Count; i++) AddMove(moves, items[i], cells[i], s.Cols);
            }
            else
            {
                string warn = "";
                for (int c = 0; c < Cats.Count; c++)
                {
                    List<int> cells = CellsOf(c);
                    if (cells.Count == 0) continue;
                    List<DesktopItem> items = new List<DesktopItem>();
                    foreach (DesktopItem it in s.Items) if (it.Cat == c) items.Add(it);
                    items.Sort(CompareItems);
                    if (cells.Count < items.Count)
                        warn += "• " + Cats.Names[c] + ": " + cells.Count + " huecos para " + items.Count +
                                " iconos (" + (items.Count - cells.Count) + " se quedarán donde están)\n";
                    int k = Math.Min(cells.Count, items.Count);
                    for (int i = 0; i < k; i++) AddMove(moves, items[i], cells[i], s.Cols);
                }
                if (warn.Length > 0 &&
                    MessageBox.Show(this, "Faltan huecos en algunos grupos:\n\n" + warn + "\n¿Continuar de todos modos?",
                        "Organizador", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;
            }
            Commit(s, moves, "Listo: " + moves.Count + " iconos colocados.");
        }

        static void AddMove(List<Placement> moves, DesktopItem it, int cellIndex, int cols)
        {
            Placement m = new Placement();
            m.Item = it;
            m.Col = cellIndex % cols;
            m.Row = cellIndex / cols;
            moves.Add(m);
        }

        void Commit(DesktopSnapshot s, List<Placement> moves, string note)
        {
            List<string> keys = DesktopApi.Keys(s.Items);
            undo = new Dictionary<string, Point>();
            for (int i = 0; i < keys.Count; i++) undo[keys[i]] = s.Items[i].Pos;

            DesktopApi.DisableAutoArrange(s);
            List<DesktopItem> its = new List<DesktopItem>();
            List<Point> pts = new List<Point>();
            foreach (Placement m in moves)
            {
                its.Add(m.Item);
                pts.Add(s.CellToPos(m.Col, m.Row));
            }
            try { DesktopApi.PlaceItems(s, its, pts); }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "No se pudieron mover los iconos", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            pendingNote = note;
            Reload();
        }

        void DoUndo()
        {
            if (undo == null) return;
            DesktopSnapshot s = ReadFresh();
            if (s == null) return;
            List<string> keys = DesktopApi.Keys(s.Items);
            DesktopApi.DisableAutoArrange(s);
            List<DesktopItem> its = new List<DesktopItem>();
            List<Point> pts = new List<Point>();
            for (int i = 0; i < keys.Count; i++)
            {
                Point p;
                if (undo.TryGetValue(keys[i], out p)) { its.Add(s.Items[i]); pts.Add(p); }
            }
            try { DesktopApi.PlaceItems(s, its, pts); }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "No se pudo deshacer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            undo = null;
            pendingNote = "Se restauró la disposición anterior.";
            Reload();
        }
    }
}
