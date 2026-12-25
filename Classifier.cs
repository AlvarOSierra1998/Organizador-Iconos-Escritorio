using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Organizador
{
    /// <summary>
    /// Decide a qué categoría pertenece cada icono del escritorio mirando la extensión,
    /// el destino de los accesos directos (.lnk / .url) y algunas pistas de nombre/ruta.
    /// </summary>
    public static class Classifier
    {
        static readonly Guid CLSID_ShellLink = new Guid("00021401-0000-0000-C000-000000000046");

        [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellLinkW
        {
            [PreserveSig] int GetPath([MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cch, IntPtr pfd, uint fFlags);
            void GetIDList(out IntPtr ppidl);
            void SetIDList(IntPtr pidl);
            void GetDescription([MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName, int cch);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
            void GetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cch);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
            void GetArguments([MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cch);
        }

        [ComImport, Guid("0000010B-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IPersistFileCom
        {
            void GetClassID(out Guid pClassID);
            [PreserveSig] int IsDirty();
            void Load([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, uint dwMode);
        }

        static readonly HashSet<string> ImgExt = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp", ".svg", ".ico", ".tif", ".tiff",
            ".heic", ".heif", ".avif", ".psd", ".raw", ".cr2", ".nef", ".jfif"
        };

        static readonly HashSet<string> DocExt = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".pdf", ".txt", ".doc", ".docx", ".docm", ".xls", ".xlsx", ".xlsm", ".csv", ".ppt", ".pptx",
            ".odt", ".ods", ".odp", ".rtf", ".md", ".epub", ".json", ".xml", ".log", ".html", ".htm", ".tex"
        };

        static readonly HashSet<string> ProgExt = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".exe", ".msi", ".bat", ".cmd", ".ps1", ".com", ".jar", ".appref-ms", ".scr", ".msix"
        };

        static readonly HashSet<string> BrowserExe = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "chrome", "msedge", "firefox", "brave", "opera", "opera_gx", "vivaldi", "iexplore",
            "chromium", "waterfox", "librewolf", "thorium", "safari", "maxthon", "palemoon"
        };

        static readonly string[] BrowserNames = new string[]
        {
            "google chrome", "microsoft edge", "firefox", "brave", "opera", "vivaldi", "chromium",
            "internet explorer", "waterfox", "librewolf", "tor browser"
        };

        static readonly string[] GamePaths = new string[]
        {
            "\\steamapps\\", "\\epic games\\", "\\gog galaxy\\games\\", "\\gog games\\", "\\riot games\\",
            "\\origin games\\", "\\ea games\\", "\\xboxgames\\", "\\ubisoft game launcher\\games\\", "\\games\\"
        };

        static readonly string[] GameExe = new string[]
        {
            "steam", "epicgameslauncher", "goggalaxy", "galaxyclient", "battle.net", "riotclientservices",
            "eadesktop", "upc", "xboxapp"
        };

        static readonly string[] GameNames = new string[]
        {
            "steam", "epic games", "gog galaxy", "battle.net", "riot client", "league of legends", "valorant",
            "minecraft", "fortnite", "ubisoft connect", "ea app", "xbox"
        };

        /// <summary>Categoría de un icono a partir de su nombre y de su ruta real (vacía en iconos del sistema).</summary>
        public static int Classify(string displayName, string path)
        {
            if (string.IsNullOrEmpty(path)) return Cats.Otros; // Este equipo, Papelera, Panel de control...
            return FromPath(path, displayName);
        }

        // ---------------------------------------------------------------- clasificación

        public static int FromPath(string path, string display)
        {
            try
            {
                if (Directory.Exists(path)) return Cats.Carpetas;
                string ext = Path.GetExtension(path).ToLowerInvariant();

                if (ext == ".lnk")
                {
                    string target, args;
                    if (ResolveLnk(path, out target, out args))
                    {
                        if (string.IsNullOrEmpty(target))
                        {
                            // Acceso directo a una app de la Tienda / protocolo: miramos el nombre
                            string d = display.ToLowerInvariant();
                            if (ContainsAny(d, BrowserNames)) return Cats.Navegadores;
                            if (ContainsAny(d, GameNames)) return Cats.Juegos;
                            return Cats.Programas;
                        }
                        return FromTarget(target, args, display);
                    }
                    return Cats.Programas;
                }

                if (ext == ".url")
                {
                    string url = ReadUrl(path).ToLowerInvariant();
                    if (url.StartsWith("steam://") || url.Contains("epicgames") || url.StartsWith("uplay://") ||
                        url.Contains("goggalaxy") || url.StartsWith("battlenet://"))
                        return Cats.Juegos;
                    return Cats.Otros;
                }

                return FromTarget(path, "", display);
            }
            catch
            {
                return Cats.Otros;
            }
        }

        public static int FromTarget(string target, string args, string display)
        {
            string t = (target ?? "").Replace('/', '\\').ToLowerInvariant();
            string d = (display ?? "").ToLowerInvariant();
            string a = (args ?? "").ToLowerInvariant();
            string file = LastSegment(t);
            string ext = Path.GetExtension(file);
            string noExt = ext.Length > 0 ? file.Substring(0, file.Length - ext.Length) : file;

            if (t.Length > 0 && ext.Length == 0 && Directory.Exists(target)) return Cats.Carpetas;
            if (ImgExt.Contains(ext)) return Cats.Imagenes;
            if (DocExt.Contains(ext)) return Cats.Documentos;

            if (BrowserExe.Contains(noExt)) return Cats.Navegadores;
            if (ContainsAny(d, BrowserNames)) return Cats.Navegadores;

            if (a.Contains("steam://") || a.Contains("-applaunch")) return Cats.Juegos;
            if (ContainsAny(t, GamePaths)) return Cats.Juegos;
            if (Array.IndexOf(GameExe, noExt) >= 0) return Cats.Juegos;
            if (ContainsAny(d, GameNames)) return Cats.Juegos;

            if (ProgExt.Contains(ext)) return Cats.Programas;
            return Cats.Otros;
        }

        static string LastSegment(string p)
        {
            int i = p.LastIndexOf('\\');
            return i >= 0 ? p.Substring(i + 1) : p;
        }

        static bool ContainsAny(string text, string[] tokens)
        {
            for (int i = 0; i < tokens.Length; i++)
                if (text.Contains(tokens[i])) return true;
            return false;
        }

        // ---------------------------------------------------------------- accesos directos

        static bool ResolveLnk(string lnkPath, out string target, out string args)
        {
            target = "";
            args = "";
            try
            {
                object o = Activator.CreateInstance(Type.GetTypeFromCLSID(CLSID_ShellLink));
                ((IPersistFileCom)o).Load(lnkPath, 0);
                IShellLinkW link = (IShellLinkW)o;
                StringBuilder sbT = new StringBuilder(520);
                StringBuilder sbA = new StringBuilder(1100);
                link.GetPath(sbT, sbT.Capacity, IntPtr.Zero, 0);
                link.GetArguments(sbA, sbA.Capacity);
                target = sbT.ToString();
                args = sbA.ToString();
                Marshal.ReleaseComObject(o);
                return true;
            }
            catch
            {
                return false;
            }
        }

        static string ReadUrl(string path)
        {
            try
            {
                foreach (string line in File.ReadAllLines(path))
                    if (line.StartsWith("URL=", StringComparison.OrdinalIgnoreCase))
                        return line.Substring(4).Trim();
            }
            catch { }
            return "";
        }
    }
}
