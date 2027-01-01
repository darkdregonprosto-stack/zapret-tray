# Zapret Tray

A Windows system tray application that makes an existing Zapret installation easier to manage.

Zapret Tray brings service controls, common settings, strategy tests, and maintenance actions into a single window. It is intended for people who frequently switch Zapret on and off, including when switching to a VPN.

**Current release — v0.1.0**

## Features

- Start a selected strategy and stop Zapret from the main window or system tray.
- Left-click the tray icon to toggle Zapret. Right-click to open its menu.
- Keep the application in the tray when closing its window.
- Detect installation folders, browse for a folder, or select service.bat directly.
- Remember the selected installation and strategy.
- Configure the game filter, TCP and UDP ports, IPSet, YouTube WS, and active UDP fake files.
- Choose dark, light, or graphite themes, or customize the interface colors.
- Run the existing strategy tests inside the panel, choose strategies, view progress, request cancellation, and inspect saved reports.
- Compare strategies by successful checks. HTTP mode uses successful pings as a tie-breaker. Equal results share a rank.
- Update hosts entries with a backup while preserving unrelated entries.
- Update IPSet and check the upstream Zapret version.
- View service status and diagnostic output inside the panel, with confirmations for system changes and cache cleanup.

## Requirements and compatibility

Windows x64, .NET Framework 4.8, and administrator privileges are required. Install and extract [Flowseal's zapret-discord-youtube](https://github.com/Flowseal/zapret-discord-youtube) separately.

Integrated controls currently support one specific Service script revision from Zapret 2.0.0. Older or newer installations can be selected, but their commands open their original Service menu if the script differs. Embedded testing also checks the original test script revision.

| File | Supported SHA-256 |
| --- | --- |
| service.bat | B3882E9B22B4015C0415CF7A6541A9C9378E4E86F43ED3A3F82C5CF396F01ACB |
| utils/test zapret.ps1 | 4A514CACEBC58547677DF5A931D673C2C906E96875F9692100148349389B5C0E |

The application interface currently uses Russian. Repository documentation and release notes are in English.

## Getting started

1. Download ZapretTray.exe from the [latest release](https://github.com/darkdregonprosto-stack/zapret-tray/releases/latest).
2. Run it and accept the Windows administrator prompt.
3. If prompted, select service.bat inside an extracted Zapret installation with a bin directory.
4. To switch installations, use the middle button at the bottom of the main window. Select a folder or service.bat, then confirm the selection.
5. Choose a strategy and use the main toggle to start or stop Zapret.

Installation discovery checks C:\Zapret, the current installation's parent, and the panel's directory, including immediate subdirectories. Installations elsewhere can be selected manually.

## Service behavior

Enabling Zapret installs its Windows service with automatic startup, following the supported Service script. Stopping performs its Remove Services operation, including WinDivert cleanup. This may affect other programs using the same driver services.

Exiting the panel leaves the service in its current state. Saved filter settings apply on the next start or after reinstalling the running service from the panel.

## Strategy tests

Disable your VPN and remove the Zapret service before starting tests. Choose HTTP/ping or DPI mode and select the strategies to check.

The panel uses the installation's original PowerShell test logic. Cancellation takes effect after the current strategy. DPI tests can temporarily change IPSet mode and contact the upstream DPI test suite.

Rankings reflect the checks performed on the current connection. They do not measure download speed or guarantee performance in every application.

## Files and preferences

- Panel preferences are stored under HKEY_CURRENT_USER\Software\ZapretTray.
- Zapret configuration remains in the selected installation's utils, lists, and bin directories.
- Reports are saved under utils\test results.
- Hosts backups are saved beside the system hosts file with a hosts.zapret-*.bak name.
- The hosts updater maintains a marked block, preserves unrelated entries, and skips domains with custom entries outside its block.
- Update actions contact Flowseal's repository. Strategy tests contact their configured targets and, in DPI mode, the upstream test suite.

## Building

Run build.cmd from the repository directory on Windows. The script uses the x64 .NET Framework C# compiler and creates dist\ZapretTray.exe. No NuGet packages are required.

## Release status

v0.1.0 is an initial release. Configuration changes, report parsing, and file-update logic were checked using local fixtures and copies of configuration files. Full integration with other Service script revisions remains future work.

The executable is unsigned. The interface currently has no English localization.

## Credits

- [Flowseal/zapret-discord-youtube](https://github.com/Flowseal/zapret-discord-youtube) provides the managed installation, Service commands, and strategy tests.
- [ValdikSS/zapret](https://github.com/ValdikSS/zapret) is the upstream Zapret project.

This independently maintained panel is not affiliated with the upstream maintainers. Obtain Zapret binaries, strategies, lists, and test scripts from their upstream project.
