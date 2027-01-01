@echo off
setlocal
cd /d "%~dp0"
if not exist "dist" mkdir "dist"
set "COMPILER=%WinDir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%COMPILER%" (
    echo Microsoft .NET Framework x64 compiler was not found.
    exit /b 1
)
"%COMPILER%" /nologo /target:winexe /platform:x64 /codepage:65001 /r:System.ServiceProcess.dll /win32manifest:src\app.manifest /win32icon:src\tray.ico /out:dist\ZapretTray.exe src\Tray.cs src\Pages.cs src\Hosts.cs src\Settings.cs src\Diag.cs src\Versions.cs src\AssemblyInfo.cs
exit /b %errorlevel%
