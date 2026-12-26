using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Organizador
{
    /// <summary>
    /// Lee y mueve los iconos del escritorio usando la interfaz oficial del shell de Windows
    /// (IShellWindows -> IShellBrowser -> IFolderView2). No abre el proceso del Explorador ni
    /// toca su memoria: todo va por COM, como hacen otros programas legítimos.
    /// </summary>
    public static class DesktopApi
    {
        // ------------------------------------------------------------------ constantes

        const int SWC_DESKTOP = 0x8;
        const int SWFO_NEEDDISPATCH = 0x1;
        const uint SVGIO_ALLVIEW = 0x2;
        const uint SVSI_POSITIONITEM = 0x80;
        const uint FWF_AUTOARRANGE = 0x1;
        const uint SIGDN_NORMALDISPLAY = 0x0;
        const uint SIGDN_FILESYSPATH = 0x80058000;

        static readonly Guid CLSID_ShellWindows = new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39");
        static readonly Guid SID_STopLevelBrowser = new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837");
        static readonly Guid IID_IShellBrowser = new Guid("000214E2-0000-0000-C000-000000000046");
        static readonly Guid IID_IShellFolder = new Guid("000214E6-0000-0000-C000-000000000046");
        static readonly Guid IID_IShellItem = new Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE");

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        // ------------------------------------------------------------------ interfaces COM

        [ComImport, Guid("85CB6900-4D95-11CF-960C-0080C7F4EE85"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
        interface IShellWindows
        {
            // Los 8 primeros métodos no se usan, pero deben estar para respetar el orden de la tabla virtual.
            void Reserved1(); void Reserved2(); void Reserved3(); void Reserved4();
            void Reserved5(); void Reserved6(); void Reserved7(); void Reserved8();

            void FindWindowSW(
                [MarshalAs(UnmanagedType.Struct)] ref object pvarLoc,
                [MarshalAs(UnmanagedType.Struct)] ref object pvarLocRoot,
                int swClass,
                out int pHWND,
                int swfwOptions,
                [MarshalAs(UnmanagedType.IDispatch)] out object ppdispOut);
        }

        [ComImport, Guid("6D5140C1-7436-11CE-8034-00AA006009FA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IServiceProviderCom
        {
            void QueryService(ref Guid guidService, ref Guid riid,
                [MarshalAs(UnmanagedType.IUnknown)] out object ppvObject);
        }

        [ComImport, Guid("000214E2-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellBrowser
        {
            void Reserved0(); void Reserved1(); void Reserved2(); void Reserved3();
            void Reserved4(); void Reserved5(); void Reserved6(); void Reserved7();
            void Reserved8(); void Reserved9(); void Reserved10(); void Reserved11();

            void QueryActiveShellView([MarshalAs(UnmanagedType.IUnknown)] out object ppshv);
        }

        [ComImport, Guid("1AF3A467-214F-4298-908E-06B03E0B39F9"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IFolderView2
        {
            // --- IFolderView
            void GetCurrentViewMode(out uint pViewMode);
            void SetCurrentViewMode(uint viewMode);
            void GetFolder(ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object ppv);
            void Item(int iItemIndex, out IntPtr ppidl);
            void ItemCount(uint uFlags, out int pcItems);
            void Items(uint uFlags, ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object ppv);
            void GetSelectionMarkedItem(out int piItem);
            void GetFocusedItem(out int piItem);
            void GetItemPosition(IntPtr pidl, out POINT ppt);
            void GetSpacing(out POINT ppt);
            void GetDefaultSpacing(out POINT ppt);
            [PreserveSig] int GetAutoArrange();
            void SelectItem(int iItem, uint dwFlags);
            void SelectAndPositionItems(uint cidl,
                [MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 0)] IntPtr[] apidl,
                [MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 0)] POINT[] apt,
                uint dwFlags);

            // --- IFolderView2 (solo hasta SetCurrentFolderFlags)
            void SetGroupBy(IntPtr key, int fAscending);
            void GetGroupBy(IntPtr key, IntPtr pfAscending);
            void SetViewProperty(IntPtr pidl, IntPtr propkey, IntPtr propvar);
            void GetViewProperty(IntPtr pidl, IntPtr propkey, IntPtr propvar);
            void SetTileViewProperties(IntPtr pidl, [MarshalAs(UnmanagedType.LPWStr)] string props);
            void SetExtendedTileViewProperties(IntPtr pidl, [MarshalAs(UnmanagedType.LPWStr)] string props);
            void SetText(int type, [MarshalAs(UnmanagedType.LPWStr)] string text);
            void SetCurrentFolderFlags(uint dwMask, uint dwFlags);
        }

        // Solo se usa para pasarlo como parámetro (no se llama a ninguno de sus métodos)
        [ComImport, Guid("000214E6-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellFolder { }

        [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellItem
        {
            void BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppv);
            void GetParent([MarshalAs(UnmanagedType.Interface)] out IShellItem ppsi);
            [PreserveSig] int GetDisplayName(uint sigdnName, out IntPtr ppszName);
            void GetAttributes(uint sfgaoMask, out uint psfgaoAttribs);
            void Compare([MarshalAs(UnmanagedType.Interface)] IShellItem psi, uint hint, out int piOrder);
        }

        [DllImport("shell32.dll", PreserveSig = true)]
        static extern int SHCreateItemWithParent(IntPtr pidlParent,
            [MarshalAs(UnmanagedType.Interface)] IShellFolder psfParent,
            IntPtr pidl, ref Guid riid,
            [MarshalAs(UnmanagedType.Interface)] out IShellItem ppv);

        [DllImport("ole32.dll")]
        static extern void CoTaskMemFree(IntPtr p);

        [DllImport("user32.dll")]
        static extern IntPtr GetDC(IntPtr hwnd);
        [DllImport("user32.dll")]
        static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);
        [DllImport("gdi32.dll")]
        static extern int GetDeviceCaps(IntPtr hdc, int index);
        [StructLayout(LayoutKind.Sequential)]
        struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct MONITORINFOEX
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string szDevice;
        }

        delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdc, ref RECT r, IntPtr data);

        [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW", CharSet = CharSet.Unicode)]
        static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFOEX mi);
        [DllImport("user32.dll")]
        static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonitorEnumProc cb, IntPtr data);
        [DllImport("user32.dll")]
        static extern int GetSystemMetrics(int index);
        [DllImport("user32.dll")]
        static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
        [DllImport("shcore.dll")]
        static extern int GetDpiForMonitor(IntPtr hMonitor, int dpiType, out uint dpiX, out uint dpiY);

        // ------------------------------------------------------------------ vista del escritorio

        static IFolderView2 GetDesktopView()
        {
            Type t = Type.GetTypeFromCLSID(CLSID_ShellWindows);
            IShellWindows sw = (IShellWindows)Activator.CreateInstance(t);

            object loc = 0;        // CSIDL_DESKTOP
            object empty = null;   // VT_EMPTY
            int hwnd;
            object disp;
            sw.FindWindowSW(ref loc, ref empty, SWC_DESKTOP, out hwnd, SWFO_NEEDDISPATCH, out disp);

            IServiceProviderCom sp = (IServiceProviderCom)disp;
            Guid sid = SID_STopLevelBrowser;
            Guid iid = IID_IShellBrowser;
            object browserObj;
            sp.QueryService(ref sid, ref iid, out browserObj);

            IShellBrowser browser = (IShellBrowser)browserObj;
            object viewObj;
            browser.QueryActiveShellView(out viewObj);
            return (IFolderView2)viewObj;
        }

        static string ItemName(IShellItem si, uint sigdn)
        {
            IntPtr p;
            if (si.GetDisplayName(sigdn, out p) != 0 || p == IntPtr.Zero) return "";
            string s = Marshal.PtrToStringUni(p);
            CoTaskMemFree(p);
            return s ?? "";
        }

        // ------------------------------------------------------------------ lectura

        public static DesktopSnapshot Read(int monitorNumber, bool includeAllScreens)
        {
            IFolderView2 fv;
            try
            {
                fv = GetDesktopView();
            }
            catch (Exception ex)
            {
                throw new Exception("No se pudo conectar con el escritorio de Windows mediante la interfaz oficial del Explorador.\n\n" +
                    ex.Message);
            }

            try
            {
                DesktopSnapshot s = new DesktopSnapshot();
                s.View = fv;
                s.Visible = true;
                s.AutoArrange = (fv.GetAutoArrange() == 0);

                Measure(fv, s, monitorNumber);

                int count;
                fv.ItemCount(SVGIO_ALLVIEW, out count);
                if (count <= 0) return s;

                Guid iidFolder = IID_IShellFolder;
                object folderObj;
                fv.GetFolder(ref iidFolder, out folderObj);
                IShellFolder folder = (IShellFolder)folderObj;

                for (int i = 0; i < count; i++)
                {
                    IntPtr pidl;
                    fv.Item(i, out pidl);
                    POINT pt;
                    fv.GetItemPosition(pidl, out pt);

                    string name = "";
                    string path = "";
                    IShellItem si;
                    Guid iidItem = IID_IShellItem;
                    if (SHCreateItemWithParent(IntPtr.Zero, folder, pidl, ref iidItem, out si) == 0 && si != null)
                    {
                        name = ItemName(si, SIGDN_NORMALDISPLAY);
                        path = ItemName(si, SIGDN_FILESYSPATH);
                        Marshal.ReleaseComObject(si);
                    }

                    DesktopItem item = new DesktopItem();
                    item.Index = i;
                    item.Pidl = pidl;
                    item.Name = name;
                    item.Pos = new Point(pt.X, pt.Y);
                    item.Path = path;
                    FillMeta(item);
                    item.Cat = Classifier.Classify(name, path);
                    item.Col = Clamp((int)Math.Round((double)(pt.X - s.BaseX) / s.SX), 0, s.Cols - 1);
                    item.Row = Clamp((int)Math.Round((double)(pt.Y - s.BaseY) / s.SY), 0, s.Rows - 1);
                    item.OnMonitor = s.MonBounds.Contains(pt.X + s.SX / 2, pt.Y + s.SY / 2);
                    s.AllItems.Add(item);
                    if (includeAllScreens || item.OnMonitor) s.Items.Add(item);
                }
                return s;
            }
            catch (COMException ex)
            {
                throw new Exception("Windows rechazó la lectura del escritorio (código 0x" + ex.ErrorCode.ToString("X8") + ").");
            }
        }

        // ------------------------------------------------------------------ resolución y escala (por monitor)

        static uint SystemDpi()
        {
            uint dpi = 96;
            IntPtr dc = GetDC(IntPtr.Zero);
            if (dc != IntPtr.Zero)
            {
                int v = GetDeviceCaps(dc, 88); // LOGPIXELSX
                ReleaseDC(IntPtr.Zero, dc);
                if (v > 0) dpi = (uint)v;
            }
            return dpi;
        }

        /// <summary>Durante la medición pedimos a Windows las coordenadas reales (píxeles físicos) de todas las pantallas,
        /// aunque cada una tenga una escala distinta. Solo afecta a este hilo y se restaura al terminar.</summary>
        static IntPtr EnterPhysical()
        {
            try { return SetThreadDpiAwarenessContext(new IntPtr(-4)); } // PER_MONITOR_AWARE_V2
            catch { return IntPtr.Zero; }                                // Windows anterior a 10 (1607)
        }

        static void Leave(IntPtr previous)
        {
            if (previous == IntPtr.Zero) return;
            try { SetThreadDpiAwarenessContext(previous); } catch { }
        }

        /// <summary>Lista todas las pantallas conectadas, con su resolución real, su escala y su zona útil.
        /// Funciona con cualquier número de pantallas, iguales o distintas.</summary>
        public static List<MonitorInfo> GetMonitors()
        {
            List<MonitorInfo> list = new List<MonitorInfo>();
            IntPtr prev = EnterPhysical();
            try
            {
                int vsL = GetSystemMetrics(76); // SM_XVIRTUALSCREEN
                int vsT = GetSystemMetrics(77); // SM_YVIRTUALSCREEN

                List<IntPtr> handles = new List<IntPtr>();
                EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero,
                    delegate (IntPtr m, IntPtr dc, ref RECT r, IntPtr d) { handles.Add(m); return true; }, IntPtr.Zero);

                for (int i = 0; i < handles.Count; i++)
                {
                    MONITORINFOEX mi = new MONITORINFOEX();
                    mi.cbSize = Marshal.SizeOf(typeof(MONITORINFOEX));
                    if (!GetMonitorInfo(handles[i], ref mi)) continue;

                    MonitorInfo m = new MonitorInfo();
                    m.Handle = handles[i];
                    m.Primary = (mi.dwFlags & 1) != 0;
                    m.Width = mi.rcMonitor.Right - mi.rcMonitor.Left;
                    m.Height = mi.rcMonitor.Bottom - mi.rcMonitor.Top;
                    m.Bounds = new Rectangle(mi.rcMonitor.Left - vsL, mi.rcMonitor.Top - vsT, m.Width, m.Height);
                    m.Work = new Rectangle(mi.rcWork.Left - vsL, mi.rcWork.Top - vsT,
                        mi.rcWork.Right - mi.rcWork.Left, mi.rcWork.Bottom - mi.rcWork.Top);

                    uint dpiX = 0, dpiY = 0;
                    try { if (GetDpiForMonitor(handles[i], 0, out dpiX, out dpiY) != 0) dpiX = 0; }
                    catch { dpiX = 0; } // Windows anterior a 8.1
                    if (dpiX == 0) dpiX = SystemDpi();
                    m.ScalePct = (int)Math.Round(dpiX * 100.0 / 96.0);

                    m.Number = DeviceNumber(mi.szDevice, i + 1);
                    list.Add(m);
                }
            }
            finally { Leave(prev); }

            // Si Windows repitiera algún número, numeramos por orden para que cada botón sea único
            HashSet<int> seen = new HashSet<int>();
            bool dup = false;
            foreach (MonitorInfo m in list) if (!seen.Add(m.Number)) dup = true;
            if (dup) for (int i = 0; i < list.Count; i++) list[i].Number = i + 1;

            list.Sort(delegate (MonitorInfo x, MonitorInfo y) { return x.Number.CompareTo(y.Number); });
            foreach (MonitorInfo m in list)
                m.Label = "Pantalla " + m.Number + (m.Primary ? " (principal)" : "") +
                          "  ·  " + m.Width + "×" + m.Height + "  ·  escala " + m.ScalePct + "%";
            return list;
        }

        /// <summary>"\\.\DISPLAY2" -> 2 (el mismo número que enseña Windows al pulsar "Identificar").</summary>
        static int DeviceNumber(string device, int fallback)
        {
            if (string.IsNullOrEmpty(device)) return fallback;
            int i = device.Length;
            while (i > 0 && char.IsDigit(device[i - 1])) i--;
            int n;
            if (i < device.Length && int.TryParse(device.Substring(i), out n) && n > 0) return n;
            return fallback;
        }

        /// <summary>Mide la pantalla elegida (resolución, escala, zona útil) y el tamaño de los iconos,
        /// y con ello calcula la cuadrícula de ESA pantalla.</summary>
        static void Measure(IFolderView2 fv, DesktopSnapshot s, int monitorNumber)
        {
            POINT sp;
            fv.GetSpacing(out sp);
            s.SX = sp.X;
            s.SY = sp.Y;
            if (s.SX < 20 || s.SY < 20) { s.SX = 80; s.SY = 100; }

            List<MonitorInfo> mons = GetMonitors();
            if (mons.Count == 0) throw new Exception("No se pudo leer la lista de pantallas.");
            MonitorInfo m = null;
            foreach (MonitorInfo x in mons) if (x.Number == monitorNumber) m = x;
            if (m == null) foreach (MonitorInfo x in mons) if (x.Primary) m = x;
            if (m == null) m = mons[0];

            s.Monitors = mons;
            s.Monitor = m;
            s.MonitorCount = mons.Count;
            s.MonitorLabel = m.Label;
            s.ScalePct = m.ScalePct;
            s.PhysW = m.Width;
            s.PhysH = m.Height;
            s.MonBounds = m.Bounds;
            s.BaseX = m.Work.Left;
            s.BaseY = m.Work.Top;
            s.Cols = Math.Max(1, m.Work.Width / s.SX);
            s.Rows = Math.Max(1, m.Work.Height / s.SY);

            string key = s.SX + "x" + s.SY + "|sel" + m.Number;
            foreach (MonitorInfo x in mons)
                key += "|" + x.Number + ":" + x.Width + "x" + x.Height + "@" + x.Bounds.Left + "," + x.Bounds.Top +
                       ":" + x.Work.Left + "," + x.Work.Top + "," + x.Work.Width + "," + x.Work.Height + ":" + x.ScalePct;
            s.GeoKey = key;
        }

        /// <summary>Huella de la configuración de pantallas actual (cuántas hay, resolución, escala, barra de tareas
        /// y tamaño de iconos). Sirve para saber si hay que recalcular la cuadrícula. Devuelve null si no se pudo leer.</summary>
        public static string GeometryKey(int monitorNumber)
        {
            try
            {
                IFolderView2 fv = GetDesktopView();
                DesktopSnapshot s = new DesktopSnapshot();
                Measure(fv, s, monitorNumber);
                return s.GeoKey;
            }
            catch { return null; }
        }

        static void FillMeta(DesktopItem it)
        {
            it.Ext = "";
            if (string.IsNullOrEmpty(it.Path)) return;
            try
            {
                if (Directory.Exists(it.Path))
                {
                    DirectoryInfo d = new DirectoryInfo(it.Path);
                    it.Created = d.CreationTime;
                    it.Modified = d.LastWriteTime;
                    it.HasMeta = true;
                }
                else if (File.Exists(it.Path))
                {
                    FileInfo f = new FileInfo(it.Path);
                    it.Created = f.CreationTime;
                    it.Modified = f.LastWriteTime;
                    it.Size = f.Length;
                    it.Ext = f.Extension.ToLowerInvariant();
                    it.HasMeta = true;
                }
            }
            catch { }
        }

        static int Clamp(int v, int lo, int hi)
        {
            return v < lo ? lo : (v > hi ? hi : v);
        }

        // ------------------------------------------------------------------ escritura

        /// <summary>Mueve varios iconos de una vez a las posiciones indicadas (en píxeles).</summary>
        public static void PlaceItems(DesktopSnapshot s, List<DesktopItem> items, List<Point> positions)
        {
            if (items.Count == 0) return;
            IFolderView2 fv = (IFolderView2)s.View;
            IntPtr[] pidls = new IntPtr[items.Count];
            POINT[] pts = new POINT[items.Count];
            for (int i = 0; i < items.Count; i++)
            {
                pidls[i] = items[i].Pidl;
                pts[i].X = positions[i].X;
                pts[i].Y = positions[i].Y;
            }
            try
            {
                fv.SelectAndPositionItems((uint)items.Count, pidls, pts, SVSI_POSITIONITEM);
            }
            catch (COMException ex)
            {
                throw new Exception("Windows no permitió mover los iconos (código 0x" + ex.ErrorCode.ToString("X8") + ").");
            }
        }

        /// <summary>Si el escritorio tiene "Organizar automáticamente" activo, Windows recoloca los iconos
        /// por su cuenta; lo desactivamos para que se queden donde se ponen.</summary>
        public static void DisableAutoArrange(DesktopSnapshot s)
        {
            if (!s.AutoArrange) return;
            try { ((IFolderView2)s.View).SetCurrentFolderFlags(FWF_AUTOARRANGE, 0); }
            catch { }
        }

        /// <summary>Claves únicas por icono (nombre + nº de repetición) para poder deshacer.</summary>
        public static List<string> Keys(List<DesktopItem> items)
        {
            Dictionary<string, int> seen = new Dictionary<string, int>();
            List<string> keys = new List<string>();
            foreach (DesktopItem it in items)
            {
                int n;
                seen.TryGetValue(it.Name, out n);
                seen[it.Name] = n + 1;
                keys.Add(it.Name + "|" + n);
            }
            return keys;
        }
    }
}
