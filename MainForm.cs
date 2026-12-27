using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Organizador
{
    public class MainForm : Form
    {
        const int MODE_NONE = 0, MODE_GRID = 1, MODE_BLOCKS = 2;
        const int SLOT_GRID = Cats.Count; // ajustes de orden del modo cuadrícula (los de bloques usan 0..6)

        // ---- paleta: fondo, texto y líneas vienen de Theme (cambian en modo oscuro); los acentos son fijos
        static Color Bg { get { return Theme.Bg; } }
        static Color Muted { get { return Theme.Muted; } }
        static Color Line { get { return Theme.Line; } }
        static readonly Color Blue = Color.FromArgb(37, 99, 235);
        static readonly Color Teal = Color.FromArgb(13, 148, 136);
        static readonly Color Amber = Color.FromArgb(217, 119, 6);
        static readonly Color Green = Color.FromArgb(22, 163, 74);
        static readonly Color Slate = Color.FromArgb(71, 85, 105);

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        class Placement
        {
            public DesktopItem Item;
            public int Col, Row;
        }

        GridPanel grid;
        Panel pnlRight, pnlLeft, sortBar;
        FlowLayoutPanel monFlow;
        Label lblStatus, lblSort, lblMonitor;
        ComboBox cmbKey, cmbDir;
        UiButton btnRandom, btnGrid, btnBlocks, btnTemplates, btnApply, btnClear, btnUndo, btnCancelEdit, btnTheme;
        Label lblSteps;
        readonly TemplateStore store = new TemplateStore();
        LayoutTemplate editing;   // plantilla que se está configurando (null si no se está editando ninguna)
        UiButton[] catBtns = new UiButton[Cats.Count];
        LinkLabel lnkSettings;
        ContextMenuStrip menu;
        Timer flashTimer, geoTimer;

        DesktopSnapshot snap;
        int monitorNumber = 0;   // pantalla elegida (0 = la principal, hasta que se elija otra)
        string monSig;
        int mode = MODE_NONE;
        int active = -1;
        int[] owner;
        int[] cellMask;
        int[] rank;
        string[] labels;
        bool[] blocked;
        bool[] hasIcon;
        int[] catCount = new int[Cats.Count];
        int[] sortKey = new int[Cats.Count + 1];
        bool[] sortDesc = new bool[Cats.Count + 1];
        bool updatingSort, checkingGeo;
        Dictionary<string, Point> undo;
        string pendingNote;
        Random rnd = new Random();

        public MainForm()
        {
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 10F);
            Text = "Organizador de iconos del escritorio";
            ClientSize = new Size(1260, 800);
            MinimumSize = new Size(1040, 660);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Bg;

            sortKey[SLOT_GRID] = Sorter.ByCategory; // por defecto: agrupado por categoría y luego por nombre

            BuildLayout();

            flashTimer = new Timer();
            flashTimer.Interval = 550;
            flashTimer.Tick += delegate
            {
                flashTimer.Stop();
                if (grid.Flash != null) Array.Clear(grid.Flash, 0, grid.Flash.Length);
                grid.Invalidate();
            };

            // Reajuste automático cuando cambian las pantallas (resolución, escala, monitores conectados, barra de tareas)
            geoTimer = new Timer();
            geoTimer.Interval = 600;
            geoTimer.Tick += delegate { geoTimer.Stop(); CheckGeometry(); };
            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
            Activated += delegate { CheckGeometry(); };

            Shown += delegate { Reload(); };
        }

        // ------------------------------------------------------------------ construcción de la interfaz

        void BuildLayout()
        {
            // --- centro: tarjeta blanca con los pasos y la cuadrícula
            Panel center = new Panel();
            center.Dock = DockStyle.Fill;
            center.Padding = new Padding(6, 6, 6, 10);
            center.Name = "bg";

            Panel card = new Panel();
            card.Dock = DockStyle.Fill;
            card.Name = "surface";
            card.Padding = new Padding(14, 8, 14, 14);
            card.Paint += PaintBorder;

            lblSteps = new Label();
            lblSteps.Dock = DockStyle.Top;
            lblSteps.Height = 34;
            lblSteps.TextAlign = ContentAlignment.MiddleLeft;
            lblSteps.Name = "muted";
            lblSteps.AutoEllipsis = true;
            lblSteps.Text = StepsText;

            grid = new GridPanel();
            grid.Dock = DockStyle.Fill;
            grid.CellsPicked += OnCellsPicked;

            card.Controls.Add(grid);
            card.Controls.Add(lblSteps);
            center.Controls.Add(card);

            // --- izquierda: pantallas
            pnlLeft = new Panel();
            pnlLeft.Dock = DockStyle.Left;
            pnlLeft.Width = 262;
            pnlLeft.Padding = new Padding(14, 6, 6, 10);
            pnlLeft.Name = "bg";

            Label monTitle = SectionLabel("PANTALLAS");
            monFlow = new FlowLayoutPanel();
            monFlow.Dock = DockStyle.Fill;
            monFlow.FlowDirection = FlowDirection.TopDown;
            monFlow.WrapContents = false;
            monFlow.AutoScroll = true;
            Label monTip = new Label();
            monTip.Dock = DockStyle.Bottom;
            monTip.Height = 74;
            monTip.Name = "muted";
            monTip.Font = new Font(Font.FontFamily, 9f);
            monTip.Text = "Pulsa la pantalla cuyos iconos quieres ordenar. Solo se tocarán los iconos de esa pantalla.";
            pnlLeft.Controls.Add(monFlow);
            pnlLeft.Controls.Add(monTip);
            pnlLeft.Controls.Add(monTitle);

            // --- derecha: categorías (solo en modo bloques)
            pnlRight = new Panel();
            pnlRight.Dock = DockStyle.Right;
            pnlRight.Width = 270;
            pnlRight.Padding = new Padding(6, 6, 14, 10);
            pnlRight.Name = "bg";
            pnlRight.Visible = false;
            Label catTitle = SectionLabel("CATEGORÍAS");
            FlowLayoutPanel catFlow = new FlowLayoutPanel();
            catFlow.Dock = DockStyle.Fill;
            catFlow.FlowDirection = FlowDirection.TopDown;
            catFlow.WrapContents = false;
            catFlow.AutoScroll = true;
            for (int c = 0; c < Cats.Count; c++)
            {
                UiButton b = new UiButton();
                b.Text = Cats.Names[c];
                b.Accent = Cats.Colors[c];
                b.Stripe = Cats.Colors[c];
                b.SubRight = true;
                b.Width = 242;
                b.Height = 48;
                b.Margin = new Padding(0, 0, 0, 8);
                b.Tag = c;
                b.Click += OnCategoryClick;
                catBtns[c] = b;
                catFlow.Controls.Add(b);
            }
            pnlRight.Controls.Add(catFlow);
            pnlRight.Controls.Add(catTitle);

            // --- abajo: mensajes y acciones
            Panel bottom = new Panel();
            bottom.Dock = DockStyle.Bottom;
            bottom.Height = 76;
            bottom.Padding = new Padding(16, 10, 16, 10);
            bottom.Name = "surface";
            bottom.Paint += delegate (object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Line)) e.Graphics.DrawLine(p, 0, 0, bottom.Width, 0);
            };

            lblStatus = new Label();
            lblStatus.Dock = DockStyle.Fill;
            lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            lblStatus.Name = "text";
            lblStatus.AutoEllipsis = true;

            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Dock = DockStyle.Right;
            actions.AutoSize = true;
            actions.FlowDirection = FlowDirection.LeftToRight;
            actions.WrapContents = false;
            btnCancelEdit = new UiButton(); btnCancelEdit.Text = "Cancelar"; btnCancelEdit.Accent = Slate; btnCancelEdit.Width = 130; btnCancelEdit.Visible = false;
            btnUndo = new UiButton(); btnUndo.Text = "Deshacer"; btnUndo.Accent = Slate; btnUndo.Width = 120;
            btnClear = new UiButton(); btnClear.Text = "Limpiar selección"; btnClear.Accent = Slate; btnClear.Width = 176;
            btnApply = new UiButton(); btnApply.Text = "Aplicar"; btnApply.Accent = Green; btnApply.Filled = true; btnApply.Width = 150;
            foreach (UiButton b in new UiButton[] { btnCancelEdit, btnUndo, btnClear, btnApply }) b.Margin = new Padding(6, 3, 0, 3);
            btnCancelEdit.Click += delegate { CancelEditing(); };
            btnUndo.Click += delegate { DoUndo(); };
            btnClear.Click += delegate { ClearSelection(); };
            btnApply.Click += delegate { Apply(); };
            actions.Controls.Add(btnCancelEdit);
            actions.Controls.Add(btnUndo);
            actions.Controls.Add(btnClear);
            actions.Controls.Add(btnApply);
            bottom.Controls.Add(lblStatus);
            bottom.Controls.Add(actions);

            // --- barra de orden (aparece al elegir cuadrícula o bloques)
            sortBar = new Panel();
            sortBar.Dock = DockStyle.Top;
            sortBar.Height = 56;
            sortBar.Visible = false;
            sortBar.Name = "surface";
            sortBar.Paint += delegate (object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Line)) e.Graphics.DrawLine(p, 0, sortBar.Height - 1, sortBar.Width, sortBar.Height - 1);
            };
            FlowLayoutPanel sf = new FlowLayoutPanel();
            sf.Dock = DockStyle.Fill;
            sf.Padding = new Padding(16, 9, 8, 4);
            sf.WrapContents = false;
            lblSort = new Label();
            lblSort.AutoSize = true;
            lblSort.Name = "text";
            lblSort.Margin = new Padding(0, 8, 8, 0);
            lblSort.Text = "Ordenar por:";
            cmbKey = new ComboBox();
            cmbKey.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbKey.FlatStyle = FlatStyle.Flat;
            cmbKey.Width = 240;
            cmbKey.Margin = new Padding(0, 4, 10, 0);
            cmbDir = new ComboBox();
            cmbDir.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbDir.FlatStyle = FlatStyle.Flat;
            cmbDir.Width = 230;
            cmbDir.Margin = new Padding(0, 4, 0, 0);
            cmbKey.SelectedIndexChanged += OnSortKeyChanged;
            cmbDir.SelectedIndexChanged += OnSortDirChanged;
            sf.Controls.Add(lblSort);
            sf.Controls.Add(cmbKey);
            sf.Controls.Add(cmbDir);
            sortBar.Controls.Add(sf);

            // --- botones de modo
            Panel toolbar = new Panel();
            toolbar.Dock = DockStyle.Top;
            toolbar.Height = 70;
            toolbar.Name = "bg";
            FlowLayoutPanel tf = new FlowLayoutPanel();
            tf.Dock = DockStyle.Fill;
            tf.Padding = new Padding(14, 10, 8, 6);
            tf.WrapContents = false;
            btnRandom = new UiButton(); btnRandom.Text = "Organizar aleatorio"; btnRandom.Accent = Amber; btnRandom.Width = 220;
            btnGrid = new UiButton(); btnGrid.Text = "Organizar cuadrícula"; btnGrid.Accent = Blue; btnGrid.Width = 220;
            btnBlocks = new UiButton(); btnBlocks.Text = "Organizar por bloques"; btnBlocks.Accent = Teal; btnBlocks.Width = 240;
            btnTemplates = new UiButton(); btnTemplates.Text = "Plantillas"; btnTemplates.Accent = Color.FromArgb(99, 102, 241); btnTemplates.Width = 170;
            foreach (UiButton b in new UiButton[] { btnRandom, btnGrid, btnBlocks, btnTemplates }) { b.Height = 48; b.Margin = new Padding(0, 0, 12, 0); }
            btnTemplates.Click += delegate { OpenTemplates(); };
            btnRandom.Click += delegate { RandomOrganize(); };
            btnGrid.Click += delegate { SetMode(MODE_GRID); };
            btnBlocks.Click += delegate { SetMode(MODE_BLOCKS); };
            tf.Controls.Add(btnRandom);
            tf.Controls.Add(btnGrid);
            tf.Controls.Add(btnBlocks);
            tf.Controls.Add(btnTemplates);
            toolbar.Controls.Add(tf);

            // --- cabecera oscura: Ajustes · título · pantalla actual
            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 76;
            header.Name = "header";
            Panel titleBox = new Panel();
            titleBox.Dock = DockStyle.Fill;
            titleBox.Name = "header";
            Label title = new Label();
            title.Text = "Organizador";
            title.Dock = DockStyle.Top;
            title.Height = 46;
            title.TextAlign = ContentAlignment.BottomCenter;
            title.Name = "hdr";
            title.Font = new Font("Segoe UI", 22F, FontStyle.Bold);
            Label sub = new Label();
            sub.Text = "Ordena los iconos de tu escritorio en un clic";
            sub.Dock = DockStyle.Fill;
            sub.TextAlign = ContentAlignment.TopCenter;
            sub.Name = "hdrMuted";
            sub.Font = new Font("Segoe UI", 9.5F);
            titleBox.Controls.Add(sub);
            titleBox.Controls.Add(title);

            lnkSettings = new LinkLabel();
            lnkSettings.Text = "Ajustes";
            lnkSettings.Dock = DockStyle.Left;
            lnkSettings.Width = 120;
            lnkSettings.TextAlign = ContentAlignment.MiddleCenter;
            lnkSettings.LinkColor = Color.White;
            lnkSettings.ActiveLinkColor = Color.FromArgb(186, 230, 253);
            lnkSettings.LinkBehavior = LinkBehavior.HoverUnderline;
            lnkSettings.Cursor = Cursors.Hand;
            lnkSettings.Click += delegate { menu.Show(lnkSettings, new Point(0, lnkSettings.Height)); };

            lblMonitor = new Label();
            lblMonitor.Dock = DockStyle.Right;
            lblMonitor.Width = 420;
            lblMonitor.TextAlign = ContentAlignment.MiddleRight;
            lblMonitor.Padding = new Padding(0, 0, 18, 0);
            lblMonitor.Name = "hdrMuted";

            Panel themeBox = new Panel();
            themeBox.Name = "header";
            themeBox.Dock = DockStyle.Right;
            themeBox.Width = 176;
            themeBox.Padding = new Padding(8, 17, 16, 17);
            btnTheme = new UiButton();
            btnTheme.Dock = DockStyle.Fill;
            btnTheme.Text = "Modo oscuro";
            btnTheme.Accent = Color.FromArgb(148, 163, 184);
            btnTheme.Click += delegate { ToggleTheme(); };
            themeBox.Controls.Add(btnTheme);

            header.Controls.Add(titleBox);
            header.Controls.Add(lnkSettings);
            header.Controls.Add(lblMonitor);
            header.Controls.Add(themeBox);

            menu = new ContextMenuStrip();
            menu.Items.Add("Deshacer último orden", null, delegate { DoUndo(); });
            menu.Items.Add("Releer escritorio", null, delegate { Reload(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Acerca de", null, delegate
            {
                MessageBox.Show(this,
                    "Organizador de iconos del escritorio\n\n" +
                    "Funciona sin internet, sin cuenta y sin servicios en segundo plano.\n" +
                    "Solo mueve la posición de los iconos; nunca borra, renombra ni mueve archivos.\n" +
                    "Si creas plantillas, las guarda en un archivo de texto en tu carpeta AppData (OrganizadorIconos).",
                    "Acerca de", MessageBoxButtons.OK, MessageBoxIcon.Information);
            });

            // el control central se añade primero; los de borde después (el último en añadirse acopla antes)
            Controls.Add(center);
            Controls.Add(pnlRight);
            Controls.Add(pnlLeft);
            Controls.Add(bottom);
            Controls.Add(sortBar);
            Controls.Add(toolbar);
            Controls.Add(header);

            ApplyTheme();
        }

        // ------------------------------------------------------------------ modo claro / oscuro

        void ToggleTheme()
        {
            Theme.Apply(!Theme.Dark);
            ApplyTheme();
            UpdateUI();
        }

        /// <summary>Aplica la paleta actual (clara u oscura) a toda la ventana.</summary>
        void ApplyTheme()
        {
            BackColor = Theme.Bg;
            Recolor(this);
            lnkSettings.LinkColor = Color.White;
            lnkSettings.ActiveLinkColor = Color.FromArgb(186, 230, 253);
            btnTheme.Text = Theme.Dark ? "Modo claro" : "Modo oscuro";

            menu.BackColor = Theme.Surface;
            menu.ForeColor = Theme.Text;
            foreach (ToolStripItem it in menu.Items)
            {
                it.BackColor = Theme.Surface;
                it.ForeColor = Theme.Text;
            }
            if (IsHandleCreated) SetTitleBarDark(Theme.Dark);
            if (grid != null) grid.Invalidate();
            Invalidate(true);
        }

        void Recolor(Control root)
        {
            foreach (Control c in root.Controls)
            {
                string n = c.Name;
                if (n == "bg") c.BackColor = Theme.Bg;
                else if (n == "surface") c.BackColor = Theme.Surface;
                else if (n == "header") c.BackColor = Theme.Header;
                else if (n == "text") c.ForeColor = Theme.Text;
                else if (n == "muted") c.ForeColor = Theme.Muted;
                else if (n == "hdr") c.ForeColor = Color.White;
                else if (n == "hdrMuted") c.ForeColor = Theme.HeaderMuted;

                if (c is ComboBox)
                {
                    c.BackColor = Theme.Field;
                    c.ForeColor = Theme.Text;
                }
                Recolor(c);
                c.Invalidate();
            }
        }

        /// <summary>Barra de título oscura (Windows 10 versión 1809 o posterior y Windows 11). Si no existe, no pasa nada.</summary>
        void SetTitleBarDark(bool dark)
        {
            try
            {
                int v = dark ? 1 : 0;
                if (DwmSetWindowAttribute(Handle, 20, ref v, 4) != 0)
                    DwmSetWindowAttribute(Handle, 19, ref v, 4);
            }
            catch { }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (Theme.Dark) SetTitleBarDark(true);
        }

        const string StepsText = "1 · Elige la pantalla      2 · Elige un modo      3 · Marca los huecos      4 · Pulsa Aplicar";

        static Label SectionLabel(string text)
        {
            Label l = new Label();
            l.Text = text;
            l.Dock = DockStyle.Top;
            l.Height = 34;
            l.TextAlign = ContentAlignment.MiddleLeft;
            l.Name = "muted";
            l.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            return l;
        }

        void PaintBorder(object sender, PaintEventArgs e)
        {
            Control c = (Control)sender;
            using (Pen p = new Pen(Line)) e.Graphics.DrawRectangle(p, 0, 0, c.Width - 1, c.Height - 1);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            base.OnFormClosed(e);
        }

        void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            // Este evento llega desde otro hilo
            if (IsHandleCreated && !IsDisposed)
                BeginInvoke(new MethodInvoker(delegate { geoTimer.Stop(); geoTimer.Start(); }));
        }

        // ------------------------------------------------------------------ pantallas

        void BuildMonitorButtons()
        {
            if (snap == null) return;
            string sig = "";
            foreach (MonitorInfo m in snap.Monitors)
                sig += m.Number + ":" + m.Width + "x" + m.Height + ":" + m.ScalePct + (m.Primary ? "P" : "") + ";";

            if (sig != monSig)
            {
                monSig = sig;
                monFlow.SuspendLayout();
                List<Control> old = new List<Control>();
                foreach (Control c in monFlow.Controls) old.Add(c);
                monFlow.Controls.Clear();
                foreach (Control c in old) c.Dispose();

                // un botón por cada pantalla conectada
                foreach (MonitorInfo m in snap.Monitors)
                {
                    UiButton b = new UiButton();
                    b.Accent = Blue;
                    b.Glyph = m.Number;
                    b.Text = "Pantalla " + m.Number + (m.Primary ? "  ·  principal" : "");
                    b.SubText = m.Width + "×" + m.Height + "  ·  escala " + m.ScalePct + "%";
                    b.Width = 232;
                    b.Height = 66;
                    b.Margin = new Padding(0, 0, 0, 10);
                    b.Tag = m.Number;
                    b.Click += OnMonitorClick;
                    monFlow.Controls.Add(b);
                }
                monFlow.ResumeLayout();
            }

            foreach (Control c in monFlow.Controls)
            {
                UiButton b = (UiButton)c;
                b.Marked = ((int)b.Tag == snap.Monitor.Number);
                b.Invalidate();
            }
        }

        void OnMonitorClick(object sender, EventArgs e)
        {
            SelectMonitor((int)((UiButton)sender).Tag);
        }

        /// <summary>Cambia de pantalla: la cuadrícula pasa a ser la de esa pantalla y solo se tocarán sus iconos.</summary>
        void SelectMonitor(int number)
        {
            if (snap != null && snap.Monitor != null && snap.Monitor.Number == number) return;
            monitorNumber = number;
            if (!LoadDesktop()) { UpdateUI(); return; }
            if (mode == MODE_BLOCKS && (active < 0 || catCount[active] == 0)) active = FirstCategoryWithItems();
            RefreshBlocked();
            pendingNote = "Ahora trabajas en la Pantalla " + snap.Monitor.Number + " (" + snap.Monitor.Width + "×" + snap.Monitor.Height +
                          "). Solo se organizarán sus iconos.";
            UpdateUI();
        }

        // ------------------------------------------------------------------ carga

        bool LoadDesktop()
        {
            try
            {
                snap = DesktopApi.Read(monitorNumber, false);
            }
            catch (Exception ex)
            {
                snap = null;
                MessageBox.Show(this, ex.Message, "No se pudo leer el escritorio", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            monitorNumber = snap.Monitor.Number;

            int n = snap.Cols * snap.Rows;
            owner = new int[n];
            for (int i = 0; i < n; i++) owner[i] = -1;
            cellMask = new int[n];
            rank = new int[n];
            labels = new string[n];
            blocked = new bool[n];
            hasIcon = new bool[n];
            Array.Clear(catCount, 0, catCount.Length);
            foreach (DesktopItem it in snap.Items)
            {
                catCount[it.Cat]++;
                if (!it.OnMonitor) continue;
                int idx = it.Row * snap.Cols + it.Col;
                cellMask[idx] |= 1 << it.Cat;
                hasIcon[idx] = true;
            }
            grid.SetData(snap.Cols, snap.Rows, snap.SX, snap.SY, owner, blocked, hasIcon);
            grid.Rank = rank;
            grid.Labels = labels;

            Text = "Organizador de iconos del escritorio   ·   " + snap.MonitorLabel;
            lblMonitor.Text = snap.MonitorLabel + "  ·  cuadrícula " + snap.Cols + "×" + snap.Rows;
            BuildMonitorButtons();
            return true;
        }

        void Reload()
        {
            if (!LoadDesktop()) { UpdateUI(); return; }
            if (mode == MODE_BLOCKS && (active < 0 || catCount[active] == 0)) active = FirstCategoryWithItems();
            RefreshBlocked();
            UpdateUI();
        }

        /// <summary>Si cambió algo en las pantallas (resolución, escala, monitores conectados, barra de tareas o tamaño
        /// de iconos), vuelve a calcular la cuadrícula y reinicia la selección, que ya no sería válida.</summary>
        void CheckGeometry()
        {
            if (snap == null || checkingGeo) return;
            checkingGeo = true;
            try
            {
                string key = DesktopApi.GeometryKey(monitorNumber);
                if (key != null && key != snap.GeoKey)
                {
                    if (!LoadDesktop()) { UpdateUI(); return; }
                    if (mode == MODE_BLOCKS && (active < 0 || catCount[active] == 0)) active = FirstCategoryWithItems();
                    RefreshBlocked();
                    pendingNote = "Tus pantallas cambiaron (resolución, escala, monitores o barra de tareas): cuadrícula actualizada.";
                    UpdateUI();
                }
            }
            finally { checkingGeo = false; }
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
            active = (int)((UiButton)sender).Tag;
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

        // ------------------------------------------------------------------ orden

        int CurrentSlot()
        {
            if (mode == MODE_GRID) return SLOT_GRID;
            if (mode == MODE_BLOCKS && active >= 0) return active;
            return -1;
        }

        void OnSortKeyChanged(object sender, EventArgs e)
        {
            if (updatingSort) return;
            int slot = CurrentSlot();
            if (slot < 0 || cmbKey.SelectedIndex < 0) return;
            sortKey[slot] = cmbKey.SelectedIndex;
            updatingSort = true;
            FillDirItems(sortKey[slot]);
            cmbDir.SelectedIndex = sortDesc[slot] ? 1 : 0;
            updatingSort = false;
            ComputeOrder();
            grid.Invalidate();
            UpdateUI();
        }

        void OnSortDirChanged(object sender, EventArgs e)
        {
            if (updatingSort) return;
            int slot = CurrentSlot();
            if (slot < 0 || cmbDir.SelectedIndex < 0) return;
            sortDesc[slot] = (cmbDir.SelectedIndex == 1);
            ComputeOrder();
            grid.Invalidate();
            UpdateUI();
        }

        void FillDirItems(int key)
        {
            string[] d = Sorter.DirNames(key);
            if (cmbDir.Items.Count != 2 || cmbDir.Items[0].ToString() != d[0])
            {
                cmbDir.Items.Clear();
                cmbDir.Items.Add(d[0]);
                cmbDir.Items.Add(d[1]);
            }
        }

        void SyncSortBar()
        {
            int slot = CurrentSlot();
            sortBar.Visible = slot >= 0;
            if (slot < 0) return;

            updatingSort = true;
            int want = (mode == MODE_GRID) ? Sorter.KeyNames.Length : Sorter.KeyNames.Length - 1;
            if (cmbKey.Items.Count != want)
            {
                cmbKey.Items.Clear();
                for (int i = 0; i < want; i++) cmbKey.Items.Add(Sorter.KeyNames[i]);
            }
            cmbKey.SelectedIndex = Math.Min(sortKey[slot], want - 1);
            FillDirItems(sortKey[slot]);
            cmbDir.SelectedIndex = sortDesc[slot] ? 1 : 0;
            lblSort.Text = (mode == MODE_GRID)
                ? "Ordenar todos los iconos por:"
                : "Ordenar «" + Cats.Names[slot] + "» por:";
            updatingSort = false;
        }

        List<DesktopItem> SortedItems(List<DesktopItem> source, int slot)
        {
            return SortedItems(source, slot, sortKey, sortDesc);
        }

        static List<DesktopItem> SortedItems(List<DesktopItem> source, int slot, int[] sKey, bool[] sDesc)
        {
            List<DesktopItem> list = new List<DesktopItem>();
            foreach (DesktopItem it in source)
                if (slot == SLOT_GRID || it.Cat == slot) list.Add(it);
            return Sorter.Sorted(list, sKey[slot], sDesc[slot]);
        }

        /// <summary>Calcula qué icono irá en cada hueco marcado (para los números y los avisos al pasar el ratón).</summary>
        void ComputeOrder()
        {
            if (snap == null || owner == null) return;
            Array.Clear(rank, 0, rank.Length);
            for (int i = 0; i < labels.Length; i++) labels[i] = null;
            ComputeOrderFor(Cats.All, SLOT_GRID);
            for (int c = 0; c < Cats.Count; c++) ComputeOrderFor(c, c);
        }

        void ComputeOrderFor(int ownerValue, int slot)
        {
            List<int> cells = CellsOf(ownerValue);
            if (cells.Count == 0) return;
            List<DesktopItem> items = SortedItems(snap.Items, slot);
            for (int k = 0; k < cells.Count && k < items.Count; k++)
            {
                rank[cells[k]] = k + 1;
                labels[cells[k]] = (k + 1) + ".  " + items[k].Name;
            }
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
                if (mode == MODE_BLOCKS && editing == null)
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
                blocked[i] = (mode == MODE_BLOCKS) && editing == null && IsBlocked(i, active, has);
            grid.Active = active;
            ComputeOrder();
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

        /// <summary>Huecos marcados en orden de lectura: de izquierda a derecha y de arriba hacia abajo.</summary>
        List<int> CellsOf(int cat)
        {
            return CellsIn(owner, snap.Cols, snap.Rows, cat);
        }

        static List<int> CellsIn(int[] own, int cols, int rows, int cat)
        {
            List<int> cells = new List<int>();
            for (int row = 0; row < rows; row++)
                for (int col = 0; col < cols; col++)
                {
                    int idx = row * cols + col;
                    if (own[idx] == cat) cells.Add(idx);
                }
            return cells;
        }

        // ------------------------------------------------------------------ plantillas

        void OpenTemplates()
        {
            if (snap == null && !LoadDesktop()) { UpdateUI(); return; }
            using (TemplatesForm f = new TemplatesForm(store, snap.Monitors, snap.Monitor.Number))
            {
                f.ShowDialog(this);
                if (f.ResultAction == TemplatesForm.ActionSet) ApplyTemplate(f.ResultTemplate);
                else if (f.ResultAction == TemplatesForm.ActionConfigure) StartEditing(f.ResultTemplate);
            }
        }

        /// <summary>Adapta los huecos de una plantilla a la cuadrícula actual (por si cambió la resolución o la escala).</summary>
        static int[] AdaptCells(int[] cells, int oldCols, int oldRows, int cols, int rows)
        {
            int[] result = new int[cols * rows];
            for (int i = 0; i < result.Length; i++) result[i] = -1;
            for (int r = 0; r < rows && r < oldRows; r++)
                for (int c = 0; c < cols && c < oldCols; c++)
                {
                    int src = r * oldCols + c;
                    if (src < cells.Length) result[r * cols + c] = cells[src];
                }
            return result;
        }

        /// <summary>"Establecer plantilla": vuelve a colocar los iconos de esa pantalla según la plantilla.</summary>
        void ApplyTemplate(LayoutTemplate t)
        {
            if (t == null || !t.Configured) return;
            monitorNumber = t.Screen;
            DesktopSnapshot s = ReadFresh();
            if (s == null) return;

            int[] own = AdaptCells(t.Cells, t.Cols, t.Rows, s.Cols, s.Rows);
            List<Placement> moves = new List<Placement>();
            string error, warn, unmoved;
            BuildMoves(s, own, t.Mode, t.SortKey, t.SortDesc, moves, out error, out warn, out unmoved);
            if (error.Length > 0)
            {
                MessageBox.Show(this, error, "No se pudo establecer la plantilla", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (warn.Length > 0 &&
                MessageBox.Show(this, "Faltan huecos en algunos grupos:\n\n" + warn + "\n¿Establecer la plantilla de todos modos?",
                    "Plantillas", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            string note = "Plantilla «" + (t.Initial ? "inicial" : t.Name) + "» establecida en la Pantalla " + s.Monitor.Number +
                          " (" + moves.Count + " iconos).";
            if (t.Cols != s.Cols || t.Rows != s.Rows)
                note += " Se adaptó a la cuadrícula actual (" + s.Cols + "×" + s.Rows + ").";
            if (unmoved.Length > 0) note += " Sin mover: " + unmoved + ".";
            Commit(s, moves, note);
        }

        /// <summary>Entra en el modo de configuración de una plantilla: se marcan los huecos igual que siempre
        /// y al final se guarda en la plantilla en lugar de aplicarse.</summary>
        void StartEditing(LayoutTemplate t)
        {
            if (t == null) return;
            monitorNumber = t.Screen;
            editing = t;
            if (!LoadDesktop()) { editing = null; UpdateUI(); return; }

            mode = (t.Configured && (t.Mode == MODE_GRID || t.Mode == MODE_BLOCKS)) ? t.Mode : MODE_BLOCKS;
            pnlRight.Visible = (mode == MODE_BLOCKS);
            if (t.Configured)
            {
                for (int i = 0; i < sortKey.Length && i < t.SortKey.Length; i++) { sortKey[i] = t.SortKey[i]; sortDesc[i] = t.SortDesc[i]; }
                int[] cells = AdaptCells(t.Cells, t.Cols, t.Rows, snap.Cols, snap.Rows);
                Array.Copy(cells, owner, Math.Min(cells.Length, owner.Length));
            }
            active = (mode == MODE_GRID) ? Cats.All : FirstCategoryWithItems();
            RefreshBlocked();
            UpdateUI();
        }

        void SaveEditing()
        {
            if (editing == null || snap == null) return;
            bool any = false;
            for (int i = 0; i < owner.Length; i++) if (owner[i] != -1) { any = true; break; }
            if (!any)
            {
                MessageBox.Show(this, "Marca al menos un hueco antes de guardar la plantilla.", "Plantillas",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            LayoutTemplate t = editing;
            t.Configured = true;
            t.Mode = mode;
            t.Cols = snap.Cols;
            t.Rows = snap.Rows;
            t.ResW = snap.Monitor.Width;
            t.ResH = snap.Monitor.Height;
            t.Cells = (int[])owner.Clone();
            t.SortKey = (int[])sortKey.Clone();
            t.SortDesc = (bool[])sortDesc.Clone();

            string name = t.Initial ? "inicial" : t.Name;
            bool ok = store.Save();
            editing = null;
            Reload();
            pendingNote = ok ? "Plantilla «" + name + "» guardada. Puedes establecerla desde Plantillas."
                             : "No se pudo guardar la plantilla en el disco: " + store.LastError;
            UpdateUI();
        }

        void CancelEditing()
        {
            if (editing == null) return;
            editing = null;
            Reload();
            pendingNote = "Configuración de la plantilla cancelada.";
            UpdateUI();
        }

        // ------------------------------------------------------------------ interfaz

        void UpdateUI()
        {
            SyncSortBar();
            btnGrid.Filled = (mode == MODE_GRID);
            btnBlocks.Filled = (mode == MODE_BLOCKS);
            btnGrid.Invalidate();
            btnBlocks.Invalidate();
            bool ed = editing != null;
            btnRandom.Enabled = snap != null && !ed;
            btnTemplates.Enabled = snap != null && !ed;
            btnUndo.Enabled = undo != null;
            btnUndo.Visible = !ed;
            btnCancelEdit.Visible = ed;
            btnApply.Text = ed ? "Guardar plantilla" : "Aplicar";
            btnApply.Width = ed ? 200 : 150;
            foreach (Control mc in monFlow.Controls) mc.Enabled = !ed; // mientras se configura una plantilla no se cambia de pantalla
            lblSteps.Text = ed
                ? "Configurando la plantilla «" + (editing.Initial ? "Plantilla inicial" : editing.Name) + "» de la Pantalla " + editing.Screen +
                  ": marca los huecos y pulsa Guardar plantilla."
                : StepsText;

            int total = 0;
            for (int c = 0; c < Cats.Count; c++)
            {
                int cells = CountCells(c);
                total += cells;
                UiButton b = catBtns[c];
                b.SubText = cells + " / " + catCount[c];
                b.Enabled = catCount[c] > 0;
                b.Marked = (active == c);
                b.Invalidate();
            }
            int allCells = CountCells(Cats.All);
            btnApply.Enabled = (mode == MODE_GRID && allCells > 0) || (mode == MODE_BLOCKS && total > 0);
            btnClear.Enabled = (allCells + total) > 0;

            string text;
            if (snap == null)
                text = "No se pudo leer el escritorio. Pulsa Ajustes › Releer escritorio.";
            else if (mode == MODE_NONE)
                text = "Pantalla " + snap.Monitor.Number + ": " + snap.Items.Count + " iconos, cuadrícula de " + snap.Cols + " × " + snap.Rows +
                       ". Elige un modo para empezar.";
            else if (mode == MODE_GRID)
                text = "Arrastra o haz clic para marcar dónde irán tus " + snap.Items.Count + " iconos (de izquierda a derecha y de arriba abajo).  Marcados: " +
                       allCells + " / " + snap.Items.Count + (allCells >= snap.Items.Count ? "  ✔" : "");
            else if (active >= 0)
                text = Cats.Names[active] + ": marca huecos libres (azul); rojo = ocupado.  Marcados: " +
                       CountCells(active) + " / " + catCount[active] + (CountCells(active) >= catCount[active] ? "  ✔" : "");
            else
                text = "No hay iconos que organizar en esta pantalla.";

            if (!string.IsNullOrEmpty(pendingNote))
            {
                text = pendingNote + "   —   " + text;
                pendingNote = null;
            }
            lblStatus.Text = text;
        }

        // ------------------------------------------------------------------ acciones

        DesktopSnapshot ReadFresh()
        {
            try { return DesktopApi.Read(monitorNumber, false); }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "No se pudo leer el escritorio", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return null;
            }
        }

        /// <summary>Organización rápida: todos los iconos de la pantalla elegida, en orden aleatorio, pegados desde
        /// arriba a la izquierda (de izquierda a derecha y de arriba hacia abajo).</summary>
        void RandomOrganize()
        {
            DesktopSnapshot s = ReadFresh();
            if (s == null) return;
            int n = s.Items.Count;
            if (n == 0) { MessageBox.Show(this, "No hay iconos en esta pantalla.", "Organizador"); return; }
            if (n > s.Cols * s.Rows)
            {
                MessageBox.Show(this, "Hay " + n + " iconos y en esta pantalla solo caben " + (s.Cols * s.Rows) + ".", "Organizador");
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
                m.Col = i % s.Cols;
                m.Row = i / s.Cols;
                moves.Add(m);
            }
            Commit(s, moves, "Organización rápida completada (" + n + " iconos).");
        }

        void Apply()
        {
            if (editing != null) { SaveEditing(); return; }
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
            string error, warn, unmoved;
            BuildMoves(s, owner, mode, sortKey, sortDesc, moves, out error, out warn, out unmoved);
            if (error.Length > 0)
            {
                MessageBox.Show(this, error, "Faltan huecos", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (warn.Length > 0 &&
                MessageBox.Show(this, "Faltan huecos en algunos grupos:\n\n" + warn + "\n¿Continuar de todos modos?",
                    "Organizador", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            Commit(s, moves, "Listo: " + moves.Count + " iconos colocados en la Pantalla " + s.Monitor.Number + ".");
        }

        /// <summary>Calcula a dónde va cada icono según una disposición (huecos marcados + criterios de orden).
        /// Se usa tanto al pulsar Aplicar como al establecer una plantilla.</summary>
        void BuildMoves(DesktopSnapshot s, int[] own, int modeValue, int[] sKey, bool[] sDesc,
                        List<Placement> moves, out string error, out string warn, out string unmoved)
        {
            error = "";
            warn = "";
            unmoved = "";
            if (modeValue == MODE_GRID)
            {
                List<int> cells = CellsIn(own, s.Cols, s.Rows, Cats.All);
                List<DesktopItem> items = SortedItems(s.Items, SLOT_GRID, sKey, sDesc);
                if (cells.Count < items.Count)
                {
                    error = "Hay " + cells.Count + " huecos marcados pero tienes " + items.Count + " iconos.\nHacen falta " +
                            (items.Count - cells.Count) + " huecos más.";
                    return;
                }
                for (int i = 0; i < items.Count; i++) AddMove(moves, items[i], cells[i], s.Cols);
                return;
            }

            for (int c = 0; c < Cats.Count; c++)
            {
                List<int> cells = CellsIn(own, s.Cols, s.Rows, c);
                List<DesktopItem> items = SortedItems(s.Items, c, sKey, sDesc);
                if (cells.Count == 0)
                {
                    if (items.Count > 0) unmoved += (unmoved.Length > 0 ? ", " : "") + Cats.Names[c] + " (" + items.Count + ")";
                    continue;
                }
                if (cells.Count < items.Count)
                    warn += "• " + Cats.Names[c] + ": " + cells.Count + " huecos para " + items.Count +
                            " iconos (" + (items.Count - cells.Count) + " se quedarán donde están)\n";
                int k = Math.Min(cells.Count, items.Count);
                for (int i = 0; i < k; i++) AddMove(moves, items[i], cells[i], s.Cols);
            }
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
            // El deshacer guarda la posición de TODOS los iconos del escritorio (de todas las pantallas)
            List<string> keys = DesktopApi.Keys(s.AllItems);
            undo = new Dictionary<string, Point>();
            for (int i = 0; i < keys.Count; i++) undo[keys[i]] = s.AllItems[i].Pos;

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
            DesktopSnapshot s;
            try { s = DesktopApi.Read(monitorNumber, true); }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "No se pudo leer el escritorio", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            List<string> keys = DesktopApi.Keys(s.AllItems);
            DesktopApi.DisableAutoArrange(s);
            List<DesktopItem> its = new List<DesktopItem>();
            List<Point> pts = new List<Point>();
            for (int i = 0; i < keys.Count; i++)
            {
                Point p;
                if (undo.TryGetValue(keys[i], out p)) { its.Add(s.AllItems[i]); pts.Add(p); }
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
