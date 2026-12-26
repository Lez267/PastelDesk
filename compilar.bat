@echo off
rem Crea PastelDesk.exe con el compilador incluido en Windows. No descarga nada.
setlocal
set "FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
set "WM=%WINDIR%\System32\WinMetadata"
rem Con una carpeta como parametro, lo crea ahi
set "OUT=%~dp0"
if not "%~1"=="" set "OUT=%~1\"
"%FW%\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /win32manifest:"%~dp0PastelDesk.manifest" /win32icon:"%~dp0PastelDesk.ico" /codepage:65001 /out:"%OUT%PastelDesk.exe" ^
 /r:"%FW%\WPF\PresentationFramework.dll" /r:"%FW%\WPF\PresentationCore.dll" /r:"%FW%\WPF\WindowsBase.dll" ^
 /r:"%FW%\System.Xaml.dll" /r:"%FW%\System.Web.Extensions.dll" /r:"%FW%\System.Windows.Forms.dll" /r:"%FW%\System.Drawing.dll" /r:"%FW%\System.Management.dll" ^
 /r:"%FW%\System.Runtime.dll" /r:"%FW%\System.Runtime.InteropServices.WindowsRuntime.dll" /r:"%FW%\System.IO.dll" /r:"%FW%\System.Threading.Tasks.dll" ^
 /r:"%WM%\Windows.Foundation.winmd" /r:"%WM%\Windows.Media.winmd" /r:"%WM%\Windows.Storage.winmd" /r:"%WM%\Windows.Devices.winmd" /r:"%WM%\Windows.UI.winmd" /r:"%WM%\Windows.ApplicationModel.winmd" ^
 "%~dp0PastelDesk.cs" "%~dp0App.cs" "%~dp0Inicio.cs" "%~dp0Panel.cs" "%~dp0Fondos.cs" "%~dp0Barra.cs" "%~dp0Animacion.cs" "%~dp0Avisos.cs" "%~dp0Emergentes.cs" "%~dp0Grafica.cs" "%~dp0Escenas.cs" "%~dp0Vivo.cs" "%~dp0Ciudad.cs" "%~dp0Carpetas.cs" "%~dp0Bateria.cs" "%~dp0Recordatorios.cs" "%~dp0Arranque.cs" "%~dp0Version.cs" "%~dp0Bandeja.cs" "%~dp0Acomodo.cs"
if errorlevel 1 exit /b 1
rem Prepara los fondos para que abran rapido
"%OUT%PastelDesk.exe" --preparar
exit /b 0
