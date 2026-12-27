@echo off
rem Crea PastelDesk.exe con el compilador incluido en Windows. No descarga nada.
setlocal
set "FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
set "WM=%WINDIR%\System32\WinMetadata"
rem Con una carpeta como parametro, lo crea ahi
set "OUT=%~dp0"
if not "%~1"=="" set "OUT=%~1\"
"%FW%\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /win32manifest:"%~dp0src\PastelDesk.manifest" /win32icon:"%~dp0src\PastelDesk.ico" /codepage:65001 /out:"%OUT%PastelDesk.exe" ^
 /r:"%FW%\WPF\PresentationFramework.dll" /r:"%FW%\WPF\PresentationCore.dll" /r:"%FW%\WPF\WindowsBase.dll" ^
 /r:"%FW%\System.Xaml.dll" /r:"%FW%\System.Web.Extensions.dll" /r:"%FW%\System.Windows.Forms.dll" /r:"%FW%\System.Drawing.dll" /r:"%FW%\System.Management.dll" ^
 /r:"%FW%\System.Runtime.dll" /r:"%FW%\System.Runtime.InteropServices.WindowsRuntime.dll" /r:"%FW%\System.IO.dll" /r:"%FW%\System.Threading.Tasks.dll" ^
 /r:"%WM%\Windows.Foundation.winmd" /r:"%WM%\Windows.Media.winmd" /r:"%WM%\Windows.Storage.winmd" /r:"%WM%\Windows.Devices.winmd" /r:"%WM%\Windows.UI.winmd" /r:"%WM%\Windows.Networking.winmd" /r:"%WM%\Windows.ApplicationModel.winmd" ^
 "%~dp0src\PastelDesk.cs" "%~dp0src\App.cs" "%~dp0src\Inicio.cs" "%~dp0src\Panel.cs" "%~dp0src\Fondos.cs" "%~dp0src\Barra.cs" "%~dp0src\Animacion.cs" "%~dp0src\Avisos.cs" "%~dp0src\Emergentes.cs" "%~dp0src\Grafica.cs" "%~dp0src\Escenas.cs" "%~dp0src\Vivo.cs" "%~dp0src\Ciudad.cs" "%~dp0src\Carpetas.cs" "%~dp0src\Orden.cs" "%~dp0src\Ventanas.cs" "%~dp0src\Pronostico.cs" "%~dp0src\Respaldo.cs" "%~dp0src\Nueva.cs" "%~dp0src\Bateria.cs" "%~dp0src\Recordatorios.cs" "%~dp0src\Arranque.cs" "%~dp0src\Version.cs" "%~dp0src\Bandeja.cs" "%~dp0src\Acomodo.cs" "%~dp0src\Ajustes.cs" "%~dp0src\Rapido.cs" "%~dp0src\Sonido.cs" "%~dp0src\Redes.cs"
if errorlevel 1 exit /b 1
rem Prepara los fondos para que abran rapido
"%OUT%PastelDesk.exe" --preparar
exit /b 0
