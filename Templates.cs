using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Organizador
{
    /// <summary>
    /// Una plantilla guarda cómo quiere el usuario tener una pantalla: qué huecos de la cuadrícula
    /// corresponden a cada categoría (o a "todos" en modo cuadrícula) y cómo se ordenan los iconos.
    /// Al establecerla, los iconos actuales se vuelven a colocar según esa disposición.
    /// </summary>
    public class LayoutTemplate
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Name = "";
        public int Screen;              // número de pantalla (el de Windows)
        public bool Initial;            // la plantilla inicial: base de la pantalla, no se puede borrar
        public bool Configured;
        public int Mode;                // 1 = cuadrícula, 2 = bloques
        public int Cols, Rows;          // cuadrícula para la que se creó
        public int ResW, ResH;
        public int[] Cells = new int[0];   // por hueco: -1 libre, 0..n categoría, 99 todos
        public int[] SortKey = new int[Cats.Count + 1];
        public bool[] SortDesc = new bool[Cats.Count + 1];
    }

    /// <summary>
    /// Guarda las plantillas en un archivo de texto en la carpeta AppData del usuario:
    /// %AppData%\OrganizadorIconos\plantillas.txt. Solo se escribe cuando se crea, edita, renombra o borra una plantilla.
    /// </summary>
    public class TemplateStore
    {
        public List<LayoutTemplate> Items = new List<LayoutTemplate>();
        public string LastError = "";
        readonly string dir;
        readonly string path;

        public TemplateStore()
        {
            dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "OrganizadorIconos");
            path = Path.Combine(dir, "plantillas.txt");
            Load();
        }

        public string FilePath { get { return path; } }

        public static string CleanName(string s)
        {
            s = (s ?? "").Replace('\r', ' ').Replace('\n', ' ').Trim();
            if (s.Length > 40) s = s.Substring(0, 40).Trim();
            return s;
        }

        /// <summary>Plantillas de una pantalla: primero la inicial (se crea vacía si aún no existe) y luego las demás.</summary>
        public List<LayoutTemplate> ForScreen(int screen)
        {
            EnsureInitial(screen);
            List<LayoutTemplate> list = new List<LayoutTemplate>();
            foreach (LayoutTemplate t in Items) if (t.Screen == screen && t.Initial) list.Add(t);
            foreach (LayoutTemplate t in Items) if (t.Screen == screen && !t.Initial) list.Add(t);
            return list;
        }

        public LayoutTemplate EnsureInitial(int screen)
        {
            foreach (LayoutTemplate t in Items) if (t.Screen == screen && t.Initial) return t;
            LayoutTemplate n = new LayoutTemplate();
            n.Screen = screen;
            n.Initial = true;
            n.Name = "Plantilla inicial";
            Items.Add(n);
            return n;
        }

        public LayoutTemplate Add(int screen, string name)
        {
            LayoutTemplate t = new LayoutTemplate();
            t.Screen = screen;
            t.Name = CleanName(name);
            if (t.Name.Length == 0) t.Name = "Plantilla";
            Items.Add(t);
            return t;
        }

        public void Remove(LayoutTemplate t)
        {
            if (t != null && !t.Initial) Items.Remove(t);
        }

        public bool Save()
        {
            try
            {
                Directory.CreateDirectory(dir);
                List<string> lines = new List<string>();
                lines.Add("OrganizadorPlantillas=1");
                foreach (LayoutTemplate t in Items)
                {
                    lines.Add("[T]");
                    lines.Add("id=" + t.Id);
                    lines.Add("screen=" + t.Screen);
                    lines.Add("name=" + CleanName(t.Name));
                    lines.Add("initial=" + (t.Initial ? 1 : 0));
                    lines.Add("configured=" + (t.Configured ? 1 : 0));
                    lines.Add("mode=" + t.Mode);
                    lines.Add("cols=" + t.Cols);
                    lines.Add("rows=" + t.Rows);
                    lines.Add("res=" + t.ResW + "x" + t.ResH);

                    string[] sort = new string[t.SortKey.Length];
                    for (int i = 0; i < sort.Length; i++) sort[i] = t.SortKey[i] + ":" + (t.SortDesc[i] ? 1 : 0);
                    lines.Add("sort=" + string.Join(";", sort));

                    string[] cells = new string[t.Cells.Length];
                    for (int i = 0; i < cells.Length; i++) cells[i] = t.Cells[i].ToString();
                    lines.Add("cells=" + string.Join(",", cells));
                    lines.Add("[/T]");
                }
                File.WriteAllLines(path, lines.ToArray(), Encoding.UTF8);
                LastError = "";
                return true;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                return false;
            }
        }

        void Load()
        {
            try
            {
                if (!File.Exists(path)) return;
                LayoutTemplate cur = null;
                foreach (string raw in File.ReadAllLines(path, Encoding.UTF8))
                {
                    string line = raw.TrimEnd(new char[] { '\r', '\n' });
                    if (line == "[T]") { cur = new LayoutTemplate(); continue; }
                    if (line == "[/T]")
                    {
                        if (cur != null) { Validate(cur); Items.Add(cur); }
                        cur = null;
                        continue;
                    }
                    if (cur == null) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq);
                    string v = line.Substring(eq + 1);
                    int n;
                    switch (k)
                    {
                        case "id": if (v.Length > 0) cur.Id = v; break;
                        case "screen": if (int.TryParse(v, out n)) cur.Screen = n; break;
                        case "name": cur.Name = CleanName(v); break;
                        case "initial": cur.Initial = (v == "1"); break;
                        case "configured": cur.Configured = (v == "1"); break;
                        case "mode": if (int.TryParse(v, out n)) cur.Mode = n; break;
                        case "cols": if (int.TryParse(v, out n)) cur.Cols = n; break;
                        case "rows": if (int.TryParse(v, out n)) cur.Rows = n; break;
                        case "res":
                            string[] wh = v.Split(new char[] { 'x' });
                            if (wh.Length == 2) { int.TryParse(wh[0], out cur.ResW); int.TryParse(wh[1], out cur.ResH); }
                            break;
                        case "sort": ParseSort(v, cur); break;
                        case "cells": cur.Cells = ParseCells(v); break;
                    }
                }
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
            }
        }

        static void ParseSort(string v, LayoutTemplate t)
        {
            string[] parts = v.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length && i < t.SortKey.Length; i++)
            {
                string[] kd = parts[i].Split(new char[] { ':' });
                int key;
                if (kd.Length == 2 && int.TryParse(kd[0], out key) && key >= 0 && key <= Sorter.ByCategory)
                {
                    t.SortKey[i] = key;
                    t.SortDesc[i] = (kd[1] == "1");
                }
            }
        }

        static int[] ParseCells(string v)
        {
            string[] parts = v.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            int[] cells = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                int n;
                if (!int.TryParse(parts[i], out n)) n = -1;
                if (n != Cats.All && (n < 0 || n >= Cats.Count)) n = -1; // categoría que ya no existe
                cells[i] = n;
            }
            return cells;
        }

        static void Validate(LayoutTemplate t)
        {
            if (t.Configured && (t.Cols < 1 || t.Rows < 1 || t.Cells.Length != t.Cols * t.Rows || (t.Mode != 1 && t.Mode != 2)))
                t.Configured = false; // archivo dañado: se trata como sin configurar
            if (t.Initial) t.Name = "Plantilla inicial";
            if (t.Name.Length == 0) t.Name = "Plantilla";
        }
    }

    // =====================================================================================================
    //  Ventana de plantillas (según el diseño: pantallas a la izquierda, plantillas en el centro,
    //  "añadir plantilla" al final y los botones Borrar / Establecer plantilla abajo a la derecha)
    // =====================================================================================================

    public class TemplatesForm : Form
    {
        public const int ActionNone = 0, ActionSet = 1, ActionConfigure = 2;
        public int ResultAction;
        public LayoutTemplate ResultTemplate;

        static readonly Color Red = Color.FromArgb(225, 29, 72);
        static readonly Color Green = Color.FromArgb(22, 163, 74);
        static readonly Color Blue = Color.FromArgb(37, 99, 235);
        static readonly Color Slate = Color.FromArgb(71, 85, 105);

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        readonly TemplateStore store;
        readonly List<MonitorInfo> monitors;
        int screen;
        string selectedId;

        FlowLayoutPanel monFlow, cardFlow;
        Label lblCaption, lblHint;
        UiButton btnEdit, btnRename, btnDelete, btnSet;

        public TemplatesForm(TemplateStore store, List<MonitorInfo> monitors, int currentScreen)
        {
            this.store = store;
            this.monitors = monitors;
            screen = currentScreen;

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 10F);
            Text = "Plantillas";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(1040, 660);
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;

            Build();
            BuildMonitorButtons();
            RefreshCards();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (Theme.Dark)
            {
                try
                {
                    int v = 1;
                    if (DwmSetWindowAttribute(Handle, 20, ref v, 4) != 0) DwmSetWindowAttribute(Handle, 19, ref v, 4);
                }
                catch { }
            }
        }

        void Build()
        {
            // centro: plantillas
            Panel center = new Panel();
            center.Dock = DockStyle.Fill;
            center.Padding = new Padding(8, 6, 18, 10);
            center.BackColor = Theme.Bg;
            lblCaption = new Label();
            lblCaption.Dock = DockStyle.Top;
            lblCaption.Height = 36;
            lblCaption.TextAlign = ContentAlignment.MiddleLeft;
            lblCaption.ForeColor = Theme.Muted;
            lblCaption.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            cardFlow = new FlowLayoutPanel();
            cardFlow.Dock = DockStyle.Fill;
            cardFlow.AutoScroll = true;
            cardFlow.WrapContents = true;
            cardFlow.Padding = new Padding(0, 6, 0, 0);
            center.Controls.Add(cardFlow);
            center.Controls.Add(lblCaption);

            // izquierda: pantallas
            Panel left = new Panel();
            left.Dock = DockStyle.Left;
            left.Width = 270;
            left.Padding = new Padding(18, 6, 6, 10);
            left.BackColor = Theme.Bg;
            Label monCaption = new Label();
            monCaption.Text = "PANTALLAS";
            monCaption.Dock = DockStyle.Top;
            monCaption.Height = 36;
            monCaption.TextAlign = ContentAlignment.MiddleLeft;
            monCaption.ForeColor = Theme.Muted;
            monCaption.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            Label monTip = new Label();
            monTip.Dock = DockStyle.Bottom;
            monTip.Height = 96;
            monTip.ForeColor = Theme.Muted;
            monTip.Font = new Font("Segoe UI", 9F);
            monTip.Text = "Cada pantalla tiene su plantilla inicial y las que tú añadas. Una plantilla es una disposición guardada de tus iconos.";
            monFlow = new FlowLayoutPanel();
            monFlow.Dock = DockStyle.Fill;
            monFlow.FlowDirection = FlowDirection.TopDown;
            monFlow.WrapContents = false;
            monFlow.AutoScroll = true;
            left.Controls.Add(monFlow);
            left.Controls.Add(monTip);
            left.Controls.Add(monCaption);

            // abajo: aviso y acciones
            Panel bottom = new Panel();
            bottom.Dock = DockStyle.Bottom;
            bottom.Height = 78;
            bottom.Padding = new Padding(18, 10, 18, 10);
            bottom.BackColor = Theme.Surface;
            bottom.Paint += delegate (object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Theme.Line)) e.Graphics.DrawLine(p, 0, 0, bottom.Width, 0);
            };
            lblHint = new Label();
            lblHint.Dock = DockStyle.Fill;
            lblHint.TextAlign = ContentAlignment.MiddleLeft;
            lblHint.ForeColor = Theme.Muted;
            lblHint.AutoEllipsis = true;
            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Dock = DockStyle.Right;
            actions.AutoSize = true;
            actions.WrapContents = false;
            btnEdit = Action("Editar", Slate, 110, false);
            btnRename = Action("Renombrar", Slate, 130, false);
            btnDelete = Action("Borrar", Red, 110, false);
            btnSet = Action("Establecer plantilla", Green, 220, true);
            btnEdit.Click += delegate { DoEdit(); };
            btnRename.Click += delegate { DoRename(); };
            btnDelete.Click += delegate { DoDelete(); };
            btnSet.Click += delegate { DoSet(); };
            actions.Controls.Add(btnEdit);
            actions.Controls.Add(btnRename);
            actions.Controls.Add(btnDelete);
            actions.Controls.Add(btnSet);
            bottom.Controls.Add(lblHint);
            bottom.Controls.Add(actions);

            // cabecera
            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 76;
            header.BackColor = Theme.Header;
            Label title = new Label();
            title.Text = "Plantillas";
            title.ForeColor = Color.White;
            title.Font = new Font("Segoe UI", 20F, FontStyle.Bold);
            title.Dock = DockStyle.Top;
            title.Height = 46;
            title.Padding = new Padding(22, 0, 0, 0);
            title.TextAlign = ContentAlignment.BottomLeft;
            Label sub = new Label();
            sub.Text = "Guarda cómo quieres tener cada pantalla y recupéralo con un clic";
            sub.ForeColor = Theme.HeaderMuted;
            sub.Font = new Font("Segoe UI", 9.5F);
            sub.Dock = DockStyle.Fill;
            sub.Padding = new Padding(24, 0, 0, 0);
            sub.TextAlign = ContentAlignment.TopLeft;
            header.Controls.Add(sub);
            header.Controls.Add(title);

            Controls.Add(center);
            Controls.Add(left);
            Controls.Add(bottom);
            Controls.Add(header);
        }

        static UiButton Action(string text, Color accent, int width, bool filled)
        {
            UiButton b = new UiButton();
            b.Text = text;
            b.Accent = accent;
            b.Filled = filled;
            b.Width = width;
            b.Height = 46;
            b.Margin = new Padding(8, 3, 0, 3);
            return b;
        }

        // ------------------------------------------------------------------ pantallas

        void BuildMonitorButtons()
        {
            monFlow.Controls.Clear();
            foreach (MonitorInfo m in monitors)
            {
                UiButton b = new UiButton();
                b.Accent = Blue;
                b.Glyph = m.Number;
                b.Text = "Pantalla " + m.Number + (m.Primary ? "  ·  principal" : "");
                b.SubText = m.Width + "×" + m.Height;
                b.Width = 232;
                b.Height = 66;
                b.Margin = new Padding(0, 0, 0, 10);
                b.Tag = m.Number;
                b.Marked = (m.Number == screen);
                b.Click += delegate (object s, EventArgs e)
                {
                    screen = (int)((UiButton)s).Tag;
                    selectedId = null;
                    foreach (Control c in monFlow.Controls)
                    {
                        UiButton mb = (UiButton)c;
                        mb.Marked = ((int)mb.Tag == screen);
                        mb.Invalidate();
                    }
                    RefreshCards();
                };
                monFlow.Controls.Add(b);
            }
        }

        // ------------------------------------------------------------------ tarjetas de plantillas

        LayoutTemplate Selected()
        {
            foreach (LayoutTemplate t in store.ForScreen(screen)) if (t.Id == selectedId) return t;
            return null;
        }

        void RefreshCards()
        {
            List<LayoutTemplate> list = store.ForScreen(screen);
            bool found = false;
            foreach (LayoutTemplate t in list) if (t.Id == selectedId) found = true;
            if (!found) selectedId = list[0].Id;

            cardFlow.SuspendLayout();
            List<Control> old = new List<Control>();
            foreach (Control c in cardFlow.Controls) old.Add(c);
            cardFlow.Controls.Clear();
            foreach (Control c in old) c.Dispose();

            foreach (LayoutTemplate t in list)
            {
                UiButton b = new UiButton();
                b.Width = 250;
                b.Height = 88;
                b.Margin = new Padding(0, 0, 16, 16);
                b.Accent = t.Initial ? Red : Green;
                b.Stripe = b.Accent;
                b.Text = t.Initial ? "Plantilla inicial" : t.Name;
                if (t.Configured)
                    b.SubText = (t.Mode == 1 ? "Cuadrícula" : "Por bloques") + "  ·  " + t.Cols + "×" + t.Rows + " huecos";
                else
                    b.SubText = t.Initial ? "Base de tu pantalla  ·  sin configurar" : "Sin configurar";
                b.Marked = (t.Id == selectedId);
                b.Tag = t.Id;
                b.Click += delegate (object s, EventArgs e)
                {
                    selectedId = (string)((UiButton)s).Tag;
                    foreach (Control c in cardFlow.Controls)
                    {
                        UiButton cb = c as UiButton;
                        if (cb != null && cb.Tag is string) { cb.Marked = ((string)cb.Tag == selectedId); cb.Invalidate(); }
                    }
                    UpdateButtons();
                };
                cardFlow.Controls.Add(b);
            }

            UiButton add = new UiButton();
            add.Width = 250;
            add.Height = 88;
            add.Margin = new Padding(0, 0, 16, 16);
            add.Accent = Blue;
            add.Text = "+   Añadir plantilla";
            add.Click += delegate { DoAdd(); };
            cardFlow.Controls.Add(add);
            cardFlow.ResumeLayout();

            lblCaption.Text = "PLANTILLAS DE LA PANTALLA " + screen;
            UpdateButtons();
        }

        void UpdateButtons()
        {
            LayoutTemplate t = Selected();
            bool has = t != null;
            btnEdit.Enabled = has;
            btnSet.Enabled = has;
            btnRename.Enabled = has && !t.Initial;
            btnDelete.Enabled = has && !t.Initial;
            btnEdit.Text = (has && !t.Configured) ? "Configurar" : "Editar";

            if (!has) lblHint.Text = "";
            else if (t.Initial && !t.Configured)
                lblHint.Text = "La plantilla inicial es la base de esta pantalla: configúrala una vez y podrás volver a ella con un clic.";
            else if (t.Initial)
                lblHint.Text = "La plantilla inicial no se puede borrar. Sirve para volver a la base de esta pantalla.";
            else if (!t.Configured)
                lblHint.Text = "Esta plantilla aún no está configurada. Pulsa Configurar para marcar los huecos.";
            else
                lblHint.Text = "Se guardan en tu carpeta AppData (OrganizadorIconos).";
        }

        // ------------------------------------------------------------------ acciones

        void Finish(int action, LayoutTemplate t)
        {
            ResultAction = action;
            ResultTemplate = t;
            DialogResult = DialogResult.OK;
            Close();
        }

        void DoAdd()
        {
            int n = 0;
            foreach (LayoutTemplate x in store.ForScreen(screen)) if (!x.Initial) n++;
            string name = PromptForm.Ask(this, "Nueva plantilla", "Ponle un nombre a la plantilla:", "Plantilla " + (n + 1));
            if (name == null) return;
            LayoutTemplate t = store.Add(screen, name);
            if (!store.Save())
                MessageBox.Show(this, "No se pudo guardar la plantilla:\n" + store.LastError, "Plantillas", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            Finish(ActionConfigure, t); // lo siguiente es configurarla
        }

        void DoEdit()
        {
            LayoutTemplate t = Selected();
            if (t != null) Finish(ActionConfigure, t);
        }

        void DoSet()
        {
            LayoutTemplate t = Selected();
            if (t == null) return;
            if (!t.Configured)
            {
                if (MessageBox.Show(this, "Esta plantilla aún no está configurada.\n¿Quieres configurarla ahora?", "Plantillas",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    Finish(ActionConfigure, t);
                return;
            }
            Finish(ActionSet, t);
        }

        void DoRename()
        {
            LayoutTemplate t = Selected();
            if (t == null || t.Initial) return;
            string name = PromptForm.Ask(this, "Renombrar plantilla", "Nuevo nombre:", t.Name);
            if (name == null) return;
            t.Name = TemplateStore.CleanName(name);
            if (t.Name.Length == 0) t.Name = "Plantilla";
            if (!store.Save())
                MessageBox.Show(this, "No se pudo guardar el cambio:\n" + store.LastError, "Plantillas", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            RefreshCards();
        }

        void DoDelete()
        {
            LayoutTemplate t = Selected();
            if (t == null || t.Initial) return; // la inicial no se puede borrar
            if (MessageBox.Show(this, "¿Borrar la plantilla «" + t.Name + "»?\nLos iconos del escritorio no se tocan.", "Borrar plantilla",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            store.Remove(t);
            if (!store.Save())
                MessageBox.Show(this, "No se pudo guardar el cambio:\n" + store.LastError, "Plantillas", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            selectedId = null;
            RefreshCards();
        }
    }

    /// <summary>Ventanita para escribir un nombre.</summary>
    public class PromptForm : Form
    {
        TextBox txt;

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        public static string Ask(IWin32Window owner, string title, string label, string initial)
        {
            using (PromptForm f = new PromptForm(title, label, initial))
                return f.ShowDialog(owner) == DialogResult.OK ? TemplateStore.CleanName(f.txt.Text) : null;
        }

        PromptForm(string title, string label, string initial)
        {
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 10F);
            Text = title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(480, 190);
            BackColor = Theme.Surface;
            ForeColor = Theme.Text;

            Label l = new Label();
            l.Text = label;
            l.AutoSize = true;
            l.Location = new Point(20, 20);
            l.ForeColor = Theme.Text;

            txt = new TextBox();
            txt.Text = initial;
            txt.MaxLength = 40;
            txt.Location = new Point(22, 54);
            txt.Width = 436;
            txt.BackColor = Theme.Field;
            txt.ForeColor = Theme.Text;
            txt.BorderStyle = BorderStyle.FixedSingle;

            UiButton ok = new UiButton();
            ok.Text = "Aceptar";
            ok.Accent = Color.FromArgb(22, 163, 74);
            ok.Filled = true;
            ok.Width = 130;
            ok.Location = new Point(190, 118);
            ok.DialogResult = DialogResult.OK;

            UiButton cancel = new UiButton();
            cancel.Text = "Cancelar";
            cancel.Accent = Color.FromArgb(71, 85, 105);
            cancel.Width = 130;
            cancel.Location = new Point(328, 118);
            cancel.DialogResult = DialogResult.Cancel;

            Controls.Add(l);
            Controls.Add(txt);
            Controls.Add(ok);
            Controls.Add(cancel);
            AcceptButton = ok;
            CancelButton = cancel;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            txt.SelectAll();
            txt.Focus();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (Theme.Dark)
            {
                try
                {
                    int v = 1;
                    if (DwmSetWindowAttribute(Handle, 20, ref v, 4) != 0) DwmSetWindowAttribute(Handle, 19, ref v, 4);
                }
                catch { }
            }
        }
    }
}
