using System;
using System.Collections.Generic;
using System.Drawing;

namespace Organizador
{
    public static class Cats
    {
        public const int Imagenes = 0;
        public const int Carpetas = 1;
        public const int Programas = 2;
        public const int Documentos = 3;
        public const int Juegos = 4;
        public const int Navegadores = 5;
        public const int Otros = 6;
        public const int Count = 7;

        // Valor especial de "propietario de celda" para el modo cuadrícula (todos los iconos)
        public const int All = 99;

        public static readonly string[] Names = new string[]
        {
            "Imágenes", "Carpetas", "Programas", "Documentos", "Juegos", "Navegadores", "Otros"
        };

        public static readonly Color[] Colors = new Color[]
        {
            Color.FromArgb(0, 150, 136),
            Color.FromArgb(255, 193, 7),
            Color.FromArgb(156, 39, 176),
            Color.FromArgb(255, 112, 67),
            Color.FromArgb(76, 175, 80),
            Color.FromArgb(233, 30, 99),
            Color.FromArgb(121, 134, 139)
        };
    }

    public class DesktopItem
    {
        public int Index;
        public string Name;
        public Point Pos;
        public int Cat;
        public int Col;
        public int Row;
        public IntPtr Pidl;
    }

    public class DesktopSnapshot
    {
        public object View;   // IFolderView2 del escritorio
        public List<DesktopItem> Items = new List<DesktopItem>();
        public int Cols, Rows;     // tamaño de la cuadrícula (huecos)
        public int SX, SY;         // separación entre iconos en píxeles
        public int BaseX, BaseY;   // origen de la cuadrícula dentro del ListView
        public bool AutoArrange;
        public bool Visible;

        public Point CellToPos(int col, int row)
        {
            return new Point(BaseX + col * SX, BaseY + row * SY);
        }
    }
}
