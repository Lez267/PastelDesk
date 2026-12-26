@echo off
rem Crea PastelDesk-Instalador.exe: un solo archivo con el programa adentro. No descarga nada.
rem Uso: instalador.bat [carpeta de salida] [opcion extra del compilador]
setlocal enabledelayedexpansion
set "FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
set "HERE=%~dp0"
set "OUT=%~dp0"
if not "%~1"=="" set "OUT=%~1\"
set "TMPD=%TEMP%\pasteldesk-armar"
if not exist "%TMPD%" mkdir "%TMPD%"
del /q "%TMPD%\PastelDesk.exe" 2>nul
call "%HERE%..\compilar.bat" "%TMPD%"
if errorlevel 1 exit /b 1
set "RES="
for %%f in ("%TMPD%\fondos\preparados\*.cso") do set RES=!RES! /resource:"%%f",s/%%~nxf
"%FW%\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ %~2 /win32manifest:"%HERE%Instalador.manifest" /win32icon:"%HERE%..\src\PastelDesk.ico" /codepage:65001 /out:"%OUT%PastelDesk-Instalador.exe" ^
 /r:"%FW%\WPF\PresentationFramework.dll" /r:"%FW%\WPF\PresentationCore.dll" /r:"%FW%\WPF\WindowsBase.dll" /r:"%FW%\System.Xaml.dll" ^
 /resource:"%TMPD%\PastelDesk.exe",app /resource:"%HERE%..\src\PastelDesk.ico",icono !RES! "%HERE%Instalador.cs" "%HERE%..\src\Version.cs"
if errorlevel 1 exit /b 1
exit /b 0
