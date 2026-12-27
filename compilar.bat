@echo off
rem Recompila Organizador.exe con el compilador que ya trae Windows (no hace falta instalar nada).
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
"%CSC%" /nologo /target:winexe /platform:anycpu /optimize+ /win32manifest:app.manifest /out:Organizador.exe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll Model.cs Classifier.cs Sorter.cs DesktopApi.cs GridPanel.cs UiKit.cs Templates.cs MainForm.cs Program.cs
if errorlevel 1 (echo Error al compilar) else (echo Listo: Organizador.exe)
pause
