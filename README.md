# Organizador de iconos del escritorio / Desktop Icon Organizer

**[Español](#español)** · **[English](#english)**

---

## Español

Programa para Windows que ordena los iconos del escritorio con un clic. Muestra un simulador de tu pantalla con una cuadrícula y tú decides dónde va cada cosa, o lo dejas en modo automático.

### Qué hace

- **Organizar aleatorio:** coloca todos los iconos en orden aleatorio, juntos y sin huecos, empezando arriba a la izquierda.
- **Organizar cuadrícula:** marcas zonas de la cuadrícula (arrastrando o haciendo clic en cada recuadro) y todos los iconos se colocan ahí.
- **Organizar por bloques:** eliges una categoría (Imágenes, Carpetas, Programas, Documentos, Juegos, Navegadores, Otros) y marcas sus huecos. Los huecos libres salen en azul y, si intentas usar uno ocupado, parpadea en rojo.
- **Deshacer:** restaura la disposición anterior (mientras la ventana siga abierta).

Los iconos se clasifican por extensión de archivo y por el destino de los accesos directos.

### Cómo usarlo

1. Ve a **[Releases](../../releases)** y descarga `Organizador.zip`.
2. Haz doble clic. No necesita instalación.
3. Elige un modo y pulsa **Aplicar** (el modo aleatorio actúa al momento).

**Requisitos:** Windows 10 u 11 (usa .NET Framework 4.x, que ya viene incluido). Solo funciona con el monitor principal. Ejecútalo con normalidad, **sin** "Ejecutar como administrador".

### ⚠️ Aviso sobre VirusTotal / antivirus

Esta app esta realizada con claude asi que es segura, pero aun asi es importante lo siguiente:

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
| Desactiva "Organizar automáticamente" del escritorio al aplicar (si estaba activo) | No se instala ni se queda en segundo plano |

**No tienes que fiarte de mí.** El código fuente está completo en este repositorio (son unos pocos archivos `.cs`):

1. Léelo, o pásaselo a alguien de confianza o a una IA para que lo revise. La parte que toca el sistema está en `DesktopApi.cs` y `Classifier.cs`.
2. Compílalo tú mismo con `compilar.bat` (usa el compilador que ya trae Windows; no hay que instalar nada). Así sabes que el `.exe` sale del código que has leído.
3. Si tu antivirus lo bloquea, puedes añadir una excepción, o simplemente no usarlo. Está bien desconfiar.

Si eres de los fabricantes de antivirus, o quieres ayudar, puedes enviar el archivo como falso positivo desde la web de cada fabricante.

### Compilar desde el código fuente

Descarga el repositorio y ejecuta `compilar.bat` (Windows). Se genera `Organizador.exe` en la misma carpeta.

### Limitaciones conocidas

- Solo el monitor principal.
- El "Deshacer" se pierde al cerrar la ventana.
- Windows puede reajustar los iconos si cambias la resolución o si reactivas "Organizar automáticamente".

### Licencia

MIT. Consulta [LICENSE](LICENSE).

---

## English

A Windows program that tidies up your desktop icons with one click. It shows a screen simulator with a grid where you choose where things go, or you can let it run automatically.

### What it does

- **Random layout:** places all icons in random order, packed together with no gaps, starting at the top left.
- **Grid layout:** you mark areas of the grid (by dragging or clicking each cell) and all icons are placed there.
- **Block layout:** pick a category (Images, Folders, Programs, Documents, Games, Browsers, Other) and mark its cells. Free cells show in blue; if you try to use an occupied one, it flashes red.
- **Undo:** restores the previous layout (while the window stays open).

Icons are classified by file extension and by the target of shortcuts.

### How to use it

1. Go to **[Releases](../../releases)** and download `Organizador.exe`.
2. Double-click it. No installation needed.
3. Pick a mode and press **Aplicar** ("Apply"). The random mode acts immediately.

**Requirements:** Windows 10 or 11 (uses .NET Framework 4.x, which is already included). Primary monitor only. Run it normally, **not** as administrator. The interface is currently in Spanish.

### ⚠️ Note about VirusTotal / antivirus

This app was built with Claude, so it is safe—even so, the following is important:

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
| Turns off the desktop's "Auto arrange" when applying (if it was on) | Does not install itself or run in the background |

**You don't have to take my word for it.** The full source code is in this repository (just a few `.cs` files):

1. Read it, or ask someone you trust or an AI to review it. The parts that touch the system are `DesktopApi.cs` and `Classifier.cs`.
2. Build it yourself with `compilar.bat` (it uses the compiler that already ships with Windows; nothing to install). That way you know the `.exe` comes from the code you read.
3. If your antivirus blocks it, you can add an exception, or simply not use it. Being cautious is fine.

If you work for an antivirus vendor, or want to help, you can submit the file as a false positive on each vendor's website.

### Build from source

Download the repository and run `compilar.bat` (Windows). `Organizador.exe` is created in the same folder.

### Known limitations

- Primary monitor only.
- Undo is lost when the window is closed.
- Windows may rearrange icons if you change resolution or turn "Auto arrange" back on.

### License

MIT. See [LICENSE](LICENSE).
