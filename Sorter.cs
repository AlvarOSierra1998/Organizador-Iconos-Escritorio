using System;
using System.Collections.Generic;

namespace Organizador
{
    /// <summary>Criterios para decidir en qué orden se colocan los iconos dentro de los huecos marcados.</summary>
    public static class Sorter
    {
        public const int ByName = 0;
        public const int ByCreated = 1;
        public const int ByModified = 2;
        public const int BySize = 3;
        public const int ByType = 4;
        public const int ByCategory = 5; // solo en el modo cuadrícula (mezcla todas las categorías)

        public static readonly string[] KeyNames = new string[]
        {
            "Nombre", "Fecha de creación", "Fecha de modificación", "Tamaño", "Tipo (extensión)", "Categoría y nombre"
        };

        /// <summary>Textos de [ascendente, descendente] según el criterio.</summary>
        public static string[] DirNames(int key)
        {
            switch (key)
            {
                case ByCreated:
                case ByModified:
                    return new string[] { "Más antiguos primero", "Más recientes primero" };
                case BySize:
                    return new string[] { "Más pequeños primero", "Más grandes primero" };
                case ByCategory:
                    return new string[] { "Orden normal", "Orden inverso" };
                default:
                    return new string[] { "A → Z", "Z → A" };
            }
        }

        public static int Compare(DesktopItem a, DesktopItem b, int key, bool desc)
        {
            // Los iconos del sistema (sin archivo real) no tienen fechas ni tamaño: van siempre al final
            bool needsMeta = key == ByCreated || key == ByModified || key == BySize || key == ByType;
            if (needsMeta && a.HasMeta != b.HasMeta) return a.HasMeta ? -1 : 1;

            int r = 0;
            switch (key)
            {
                case ByCreated: r = a.Created.CompareTo(b.Created); break;
                case ByModified: r = a.Modified.CompareTo(b.Modified); break;
                case BySize: r = a.Size.CompareTo(b.Size); break;
                case ByType: r = string.Compare(a.Ext, b.Ext, StringComparison.OrdinalIgnoreCase); break;
                case ByCategory: r = a.Cat.CompareTo(b.Cat); break;
                default: r = Natural(a.Name, b.Name); break;
            }
            if (desc) r = -r;

            // Desempate siempre por nombre (A→Z) para que el resultado sea estable
            if (r == 0) r = Natural(a.Name, b.Name);
            if (r == 0) r = a.Index.CompareTo(b.Index);
            return r;
        }

        public static List<DesktopItem> Sorted(List<DesktopItem> items, int key, bool desc)
        {
            List<DesktopItem> list = new List<DesktopItem>(items);
            list.Sort(delegate (DesktopItem x, DesktopItem y) { return Compare(x, y, key, desc); });
            return list;
        }

        /// <summary>Orden "natural" como el del Explorador: foto2 va antes que foto10.</summary>
        public static int Natural(string a, string b)
        {
            a = a ?? "";
            b = b ?? "";
            int i = 0, j = 0;
            while (i < a.Length && j < b.Length)
            {
                if (char.IsDigit(a[i]) && char.IsDigit(b[j]))
                {
                    int si = i, sj = j;
                    while (i < a.Length && char.IsDigit(a[i])) i++;
                    while (j < b.Length && char.IsDigit(b[j])) j++;
                    string na = a.Substring(si, i - si).TrimStart(new char[] { '0' });
                    string nb = b.Substring(sj, j - sj).TrimStart(new char[] { '0' });
                    if (na.Length != nb.Length) return na.Length < nb.Length ? -1 : 1;
                    int c = string.CompareOrdinal(na, nb);
                    if (c != 0) return c;
                }
                else
                {
                    int c = string.Compare(a[i].ToString(), b[j].ToString(), StringComparison.CurrentCultureIgnoreCase);
                    if (c != 0) return c;
                    i++;
                    j++;
                }
            }
            return (a.Length - i).CompareTo(b.Length - j);
        }
    }
}
