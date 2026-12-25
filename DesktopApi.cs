using System;
using System.Collections.Generic;
using System.Drawing;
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

        public static DesktopSnapshot Read()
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

                POINT sp;
                fv.GetSpacing(out sp);
                s.SX = sp.X;
                s.SY = sp.Y;
                if (s.SX < 20 || s.SY < 20) { s.SX = 80; s.SY = 100; }

                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                Rectangle vs = SystemInformation.VirtualScreen;
                s.BaseX = wa.Left - vs.Left;
                s.BaseY = wa.Top - vs.Top;
                s.Cols = Math.Max(1, wa.Width / s.SX);
                s.Rows = Math.Max(1, wa.Height / s.SY);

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
                    item.Cat = Classifier.Classify(name, path);
                    item.Col = Clamp((int)Math.Round((double)(pt.X - s.BaseX) / s.SX), 0, s.Cols - 1);
                    item.Row = Clamp((int)Math.Round((double)(pt.Y - s.BaseY) / s.SY), 0, s.Rows - 1);
                    s.Items.Add(item);
                }
                return s;
            }
            catch (COMException ex)
            {
                throw new Exception("Windows rechazó la lectura del escritorio (código 0x" + ex.ErrorCode.ToString("X8") + ").");
            }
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
