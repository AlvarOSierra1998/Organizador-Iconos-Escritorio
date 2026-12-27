# Organizador de iconos del escritorio / Desktop Icon Organizer

**[Español](#español)** · **[English](#english)**

---

## Español

Programa para Windows que ordena los iconos del escritorio con un clic. Muestra un simulador de tu pantalla con una cuadrícula y tú decides dónde va cada cosa, o lo dejas en modo automático.

### Qué hace

- **Organizar aleatorio:** coloca todos los iconos en orden aleatorio, juntos y sin huecos, empezando arriba a la izquierda.
- **Organizar cuadrícula:** marcas zonas de la cuadrícula (arrastrando o haciendo clic en cada recuadro) y todos los iconos se colocan ahí.
- **Organizar por bloques:** eliges una categoría (Imágenes, Carpetas, Ejecutables, Documentos, Navegadores, Otros) y marcas sus huecos. Las celdas que marcas se pintan del color de la categoría (carpetas en amarillo, navegadores en rojo, ejecutables en morado…) y, si intentas usar un hueco ocupado, parpadea con una cruz roja.
- **Plantillas:** el botón **Plantillas** (junto a "Organizar por bloques") guarda cómo quieres tener cada pantalla. Cada pantalla tiene una **plantilla inicial**, que es tu base: la configuras una vez y puedes volver a ella con un clic cuando el escritorio se desordene (no se puede borrar). Además puedes añadir todas las plantillas que quieras, con el nombre que prefieras, y establecerlas, editarlas, renombrarlas o borrarlas.
- **Orden de colocación:** en los modos cuadrícula y bloques puedes elegir cómo se ordenan los iconos (por nombre, fecha de creación, fecha de modificación, tamaño o tipo de archivo, ascendente o descendente). Cada categoría tiene su propio criterio: por ejemplo, los PDF por nombre y las imágenes por fecha. Los huecos marcados se rellenan **de izquierda a derecha y de arriba hacia abajo**, y cada hueco muestra su número; al pasar el ratón ves qué icono irá ahí.
- **Una pantalla, un botón:** a la izquierda de la cuadrícula aparece un botón por cada pantalla conectada (2, 3, 4 o las que tengas, iguales o de distinto tamaño). Al pulsar uno, la cuadrícula pasa a ser la de esa pantalla, con su resolución, su escala de Windows (100 %, 125 %, 150 %…), su barra de tareas y el tamaño de tus iconos, y **solo se organizan los iconos de esa pantalla**. No hace falta arrastrar la ventana. Si conectas o desconectas un monitor o cambias la resolución, se actualiza sola.
- **Interfaz sencilla y a color:** botones grandes, pasos numerados (1 · pantalla, 2 · modo, 3 · huecos, 4 · Aplicar) y un color distinto para cada categoría. Incluye **modo oscuro** (botón arriba a la derecha).
- **Deshacer:** restaura la disposición anterior (mientras la ventana siga abierta).

Los iconos se clasifican por extensión de archivo y por el destino de los accesos directos. **Ejecutables** agrupa programas, juegos, lanzadores de juegos, instaladores y scripts o código de cualquier lenguaje (`.exe`, `.bat`, `.ps1`, `.py`, `.js`…), para que no se mezclen con las demás categorías.

### Cómo usarlo

1. Ve a **[Releases](../../releases)** y descarga `Organizador.exe`.
2. Haz doble clic. No necesita instalación.
3. Elige un modo y pulsa **Aplicar** (el modo aleatorio actúa al momento).

**Requisitos:** Windows 10 u 11 (usa .NET Framework 4.x, que ya viene incluido). Funciona con varios monitores. Ejecútalo con normalidad, **sin** "Ejecutar como administrador".

### ⚠️ Aviso sobre VirusTotal / antivirus

Si subes el `.exe` a VirusTotal verás algunas detecciones (en mis pruebas, unas 4 de 69). **Es una opinión mía basada en cómo funcionan esas detecciones, no una garantía:** creo que son falsos positivos, y te explico por qué para que puedas comprobarlo tú mismo.

- **Son detecciones genéricas, no virus concretos.** Los avisos son del tipo `ML.Attribute`, `moderate.ml.score` o `Trojan.Gen`: son motores de aprendizaje automático que dicen "se parece a algo sospechoso". Ninguno identifica un malware conocido.
- **El programa es nuevo y no tiene firma digital.** Firmar un `.exe` cuesta dinero cada año. Sin firma ni historial de uso, los motores heurísticos desconfían por defecto de cualquier programa pequeño y poco conocido.
- **Hace algo que se parece a lo que hace el malware.** Para mover los iconos tiene que hablar con el Explorador de Windows (mediante la interfaz oficial COM `IFolderView2`) y leer a dónde apuntan los accesos directos. Es la única forma de hacerlo, pero un detector automático no distingue la intención, solo el patrón.

**Qué hace el programa y qué no:**

| Hace | No hace |
|---|---|
| Lee los nombres y posiciones de los iconos | No usa internet ni abre conexiones de red |
| Lee tu carpeta Escritorio y los accesos directos para clasificarlos | No borra, renombra, mueve ni modifica archivos |
| Cambia la posición de los iconos | No toca el registro de Windows |
| Guarda tus plantillas (solo si las creas) en `%AppData%\OrganizadorIconos\plantillas.txt` | No escribe en ningún otro sitio |
| Desactiva "Organizar automáticamente" del escritorio al aplicar (si estaba activo) | No se instala ni se queda en segundo plano |

**No tienes que fiarte de mí.** El código fuente está completo en este repositorio (son unos pocos archivos `.cs`):

1. Léelo, o pásaselo a alguien de confianza o a una IA para que lo revise. La parte que toca el sistema está en `DesktopApi.cs` y `Classifier.cs`.
2. Compílalo tú mismo con `compilar.bat` (usa el compilador que ya trae Windows; no hay que instalar nada). Así sabes que el `.exe` sale del código que has leído.
3. Si tu antivirus lo bloquea, puedes añadir una excepción, o simplemente no usarlo. Está bien desconfiar.

Si eres de los fabricantes de antivirus, o quieres ayudar, puedes enviar el archivo como falso positivo desde la web de cada fabricante.

### Compilar desde el código fuente

Descarga el repositorio y ejecuta `compilar.bat` (Windows). Se genera `Organizador.exe` en la misma carpeta.

### Limitaciones conocidas

- En monitores con una escala distinta a la principal, la ventana puede verse algo borrosa (Windows la reescala); la cuadrícula se calcula igualmente con la resolución real de cada pantalla.
- El "Deshacer" se pierde al cerrar la ventana.
- Windows puede reajustar los iconos si cambias la resolución o si reactivas "Organizar automáticamente".
- Si cambias la escala de Windows con el programa abierto y la cuadrícula no coincide, ciérralo y ábrelo de nuevo.

### Licencia

MIT. Consulta [LICENSE](LICENSE).

---

## English

A Windows program that tidies up your desktop icons with one click. It shows a screen simulator with a grid where you choose where things go, or you can let it run automatically.

### What it does

- **Random layout:** places all icons in random order, packed together with no gaps, starting at the top left.
- **Grid layout:** you mark areas of the grid (by dragging or clicking each cell) and all icons are placed there.
- **Block layout:** pick a category (Images, Folders, Executables, Documents, Browsers, Other) and mark its cells. The cells you mark are painted in the category colour (folders in yellow, browsers in red, executables in purple…) and, if you try to use an occupied cell, it flashes with a red cross.
- **Templates:** the **Plantillas** ("Templates") button (next to "Organizar por bloques") saves how you want each screen to look. Every screen has an **initial template**, which is your base: you set it up once and can go back to it with one click whenever the desktop gets messy (it can't be deleted). You can also add as many templates as you like, with any name, and apply, edit, rename or delete them.
- **Placement order:** in grid and block modes you can choose how icons are sorted (by name, creation date, modified date, size or file type, ascending or descending). Each category has its own criterion: for example, PDFs by name and images by date. Marked cells are filled **left to right, top to bottom**, each cell shows its number, and hovering over it tells you which icon will go there.
- **One screen, one button:** to the left of the grid there is one button per connected screen (2, 3, 4 or however many you have, of the same or different sizes). Pressing one turns the grid into that screen's grid, with its resolution, Windows display scale (100%, 125%, 150%…), taskbar and your icon size, and **only the icons on that screen are organized**. No need to drag the window. If you plug or unplug a monitor or change the resolution, it updates itself.
- **Simple, colourful interface:** large buttons, numbered steps (1 · screen, 2 · mode, 3 · cells, 4 · Apply) and a different colour for each category. Includes a **dark mode** (button at the top right).
- **Undo:** restores the previous layout (while the window stays open).

Icons are classified by file extension and by the target of shortcuts. **Executables** groups programs, games, game launchers, installers and scripts or code in any language (`.exe`, `.bat`, `.ps1`, `.py`, `.js`…), so they don't get mixed with the other categories.

### How to use it

1. Go to **[Releases](../../releases)** and download `Organizador.exe`.
2. Double-click it. No installation needed.
3. Pick a mode and press **Aplicar** ("Apply"). The random mode acts immediately.

**Requirements:** Windows 10 or 11 (uses .NET Framework 4.x, which is already included). Works with multiple monitors. Run it normally, **not** as administrator. The interface is currently in Spanish.

### ⚠️ Note about VirusTotal / antivirus

If you upload the `.exe` to VirusTotal you will see a few detections (about 4 out of 69 in my tests). **This is my own assessment based on how these detections work, not a guarantee:** I believe they are false positives, and I explain why so you can check it yourself.

- **They are generic detections, not specific viruses.** The labels look like `ML.Attribute`, `moderate.ml.score` or `Trojan.Gen`: machine-learning engines saying "this looks similar to something suspicious". None of them identifies a known malware family.
- **The program is new and not digitally signed.** Code signing certificates cost money every year. With no signature and no usage history, heuristic engines distrust small, little-known programs by default.
- **It does something that resembles what malware does.** To move your icons it has to talk to Windows Explorer (through the official `IFolderView2` COM interface) and read where shortcuts point. That is the only way to do it, but an automatic detector can't tell intent apart, only patterns.

**What the program does and does not do:**

| Does | Does not |
|---|---|
| Reads icon names and positions | Does not use the internet or open network connections |
| Reads your Desktop folder and shortcuts to classify them | Does not delete, rename, move or modify files |
| Changes icon positions | Does not touch the Windows registry |
| Saves your templates (only if you create any) in `%AppData%\OrganizadorIconos\plantillas.txt` | Does not write anywhere else |
| Turns off the desktop's "Auto arrange" when applying (if it was on) | Does not install itself or run in the background |

**You don't have to take my word for it.** The full source code is in this repository (just a few `.cs` files):

1. Read it, or ask someone you trust or an AI to review it. The parts that touch the system are `DesktopApi.cs` and `Classifier.cs`.
2. Build it yourself with `compilar.bat` (it uses the compiler that already ships with Windows; nothing to install). That way you know the `.exe` comes from the code you read.
3. If your antivirus blocks it, you can add an exception, or simply not use it. Being cautious is fine.

If you work for an antivirus vendor, or want to help, you can submit the file as a false positive on each vendor's website.

### Build from source

Download the repository and run `compilar.bat` (Windows). `Organizador.exe` is created in the same folder.

### Known limitations

- On monitors with a different scale than the main one, the window may look slightly blurry (Windows rescales it); the grid is still calculated from each screen's real resolution.
- Undo is lost when the window is closed.
- Windows may rearrange icons if you change resolution or turn "Auto arrange" back on.
- If you change the Windows display scale while the program is open and the grid doesn't match, close and reopen it.

### License

MIT. See [LICENSE](LICENSE).
