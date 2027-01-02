@echo off
setlocal
cd /d "%~dp0"
if not exist "dist" mkdir "dist"
"%WinDir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /codepage:65001 /r:Microsoft.CSharp.dll /r:System.ServiceProcess.dll /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /win32manifest:src\app.manifest /win32icon:src\tray.ico /out:dist\ZapretTray.exe src\Tray.cs src\Pages.cs src\Hosts.cs src\Settings.cs src\Diag.cs src\Versions.cs src\OfficialUpdate.cs src\AutoStart.cs src\PanelUpdates.cs src\UpgradeHandoff.cs src\AssemblyInfo.cs
exit /b %errorlevel%

