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

    /// <summary>Una pantalla conectada (coordenadas reales, en píxeles).</summary>
    public class MonitorInfo
    {
        public IntPtr Handle;
        public int Number;          // el número que Windows le da en Configuración › Pantalla
        public bool Primary;
        public int Width, Height;
        public int ScalePct;
        public Rectangle Bounds;    // en coordenadas del escritorio (origen = esquina del escritorio virtual)
        public Rectangle Work;      // zona útil (sin la barra de tareas)
        public string Label;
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

        // Datos del archivo real (para poder ordenar)
        public string Path = "";
        public string Ext = "";
        public DateTime Created;
        public DateTime Modified;
        public long Size;
        public bool HasMeta;       // false en iconos del sistema (Este equipo, Papelera...)
        public bool OnMonitor;     // el icono está dentro de la pantalla que se está organizando
    }

    public class DesktopSnapshot
    {
        public object View;   // IFolderView2 del escritorio
        public List<DesktopItem> Items = new List<DesktopItem>();     // iconos que se van a organizar (los de la pantalla actual, o todos)
        public List<DesktopItem> AllItems = new List<DesktopItem>();  // todos los iconos del escritorio, de todas las pantallas
        public int Cols, Rows;     // tamaño de la cuadrícula (huecos)
        public int SX, SY;         // separación entre iconos en píxeles
        public int BaseX, BaseY;   // origen de la cuadrícula dentro del ListView
        public bool AutoArrange;
        public bool Visible;
        public int PhysW, PhysH;   // resolución real de la pantalla principal
        public int ScalePct;       // escala de Windows (100, 125, 150...)
        public List<MonitorInfo> Monitors = new List<MonitorInfo>();
        public MonitorInfo Monitor;  // la pantalla que se está organizando
        public string MonitorLabel; // por ejemplo: "Pantalla 2 · 1920×1080 · 100%"
        public int MonitorCount;
        public Rectangle MonBounds; // la pantalla actual, en coordenadas del escritorio
        public string GeoKey;      // huella de la geometría, para detectar cambios

        public Point CellToPos(int col, int row)
        {
            return new Point(BaseX + col * SX, BaseY + row * SY);
        }
    }
}
