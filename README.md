# RoundScreen

A tiny Windows 11 utility that makes rectangular monitors look like they have rounded display corners.

RoundScreen draws small anti-aliased masks into the four corners of every monitor. The masks are
always on top, click-through, never take focus and never receive keyboard or mouse input.

## Features

- Rounded corners on every monitor, including mixed-DPI setups (radius scales with each monitor's DPI)
- Reacts automatically when monitors are connected, removed or rearranged
- Settings: enable/disable, corner radius (5–100 px, default 24; presets Small 16, Medium 24, Large 36, OLED 48), corner color, per-monitor selection, Start with Windows
- Tray icon with **Enable**, **Disable**, **Settings** and **Exit**
- Built-in native settings window: no extra runtime, opens from the tray or by running `RoundScreen.exe` again
- Overlay is a single self-contained executable (~3 MB), no runtime required
- No redraw loop: corners are redrawn when settings or monitor layout change

## Requirements

Windows 11 or a supported Windows 10 LTSC/Enterprise release (version 2004 or later), x64.

## Install

Choose one:

- **MSI** – `RoundScreen-<version>-win-x64.msi`. Installs to `C:\Program Files\RoundScreen` and adds a Start menu
  shortcut. Start RoundScreen from the Start menu after installing.
- **Portable** – `RoundScreen-<version>-win-x64.zip`. Extract `RoundScreen.exe` anywhere and run it.

### Upgrade

Install the newer MSI over the old one. Settings are kept. Windows Installer's Restart Manager may close and
restart a running RoundScreen after the upgrade; it does not start an instance that was already stopped.
If an upgrade fails, Windows Installer can restore the previous version when rollback is enabled.
Restart is best effort and depends on installer UI, administrator policy, and the user's session. Windows
requires the app to have been running for at least 60 seconds before it can restart it. If it does not restart,
launch RoundScreen from the Start menu. Restart after a system reboot is not registered.

The PowerToys Command Palette extension is no longer distributed. If an earlier extension is installed, remove
**RoundScreen for Command Palette** from Windows **Settings › Apps › Installed apps**; upgrading the MSI does not
uninstall that separate package.

### Uninstall

Use **Settings › Apps › Installed apps** (or `msiexec /x RoundScreen-<version>-win-x64.msi`). This stops RoundScreen and
removes its Start with Windows entry. Settings in `%LOCALAPPDATA%\RoundScreen` are left in place; delete that folder to
remove them.

If the installer is elevated with a *different* administrator account, the Start with Windows entry of the signed-in user
cannot be reached. Turn off **Start with Windows** before uninstalling in that case.
Uninstall cleanup is best effort. If stopping the app or removing its startup entry fails, uninstall still continues;
check `%LOCALAPPDATA%\RoundScreen\roundscreen.log` for details.

For the portable version, turn off **Start with Windows** in the settings, exit RoundScreen and delete the executable.

## Configuration

Open **Settings** from the tray icon (or run `RoundScreen.exe` again). Changes apply immediately and are stored in
`%LOCALAPPDATA%\RoundScreen\config.json`:

```json
{
  "enabled": true,
  "radius": 24,
  "startWithWindows": true,
  "color": "#000000",
  "excludedMonitors": []
}
```

| Setting            | Meaning                                                                |
|--------------------|------------------------------------------------------------------------|
| `enabled`          | Draw the corners                                                       |
| `radius`           | Corner radius in pixels at 100% scaling, 5–100                         |
| `startWithWindows` | Start at sign-in (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`) |
| `color`            | Corner color as `#RRGGBB`                                              |
| `excludedMonitors` | Monitors without corners; new monitors get corners by default          |

Invalid values are repaired on load. Errors are written to `%LOCALAPPDATA%\RoundScreen\roundscreen.log`
(rotated at 512 KB).
If settings cannot be saved, RoundScreen warns once, keeps changes active in memory and retries on a later save.

## How it works

For each monitor RoundScreen creates four small layered windows, one per corner
(`WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW | WS_EX_TOPMOST`). Each corner is rendered
once with Direct2D into a premultiplied-alpha bitmap and handed to `UpdateLayeredWindow`; there is no render loop.
The process is per-monitor DPI aware (PerMonitorV2) and rebuilds the corners on `WM_DISPLAYCHANGE`, `WM_DPICHANGED`
and similar notifications.

The overlay is native Win32 through P/Invoke, published with .NET Native AOT. It has no third-party dependencies.
Monitor DPI is queried using temporary hidden, non-activating windows and refreshed when corners are enabled or a monitor
is re-included.

## Limitations

- Windows shell surfaces in a higher z-order band (Start menu, Search, notification center, the secure desktop such as UAC and
  the lock screen) can draw over the corners.
- Exclusive full-screen games bypass the desktop compositor and hide the corners while running.
- Corners are excluded from screenshots, recordings and screen sharing.

## Build

Requirements:

- .NET 10 SDK
- Visual Studio 2022 or Build Tools with the **Desktop development with C++** workload (needed by Native AOT)

Build the release artifacts (ZIP, MSI and `SHA256SUMS.txt`) into `artifacts\`:

```powershell
./build.ps1 -Version 1.2.0
```

Or build the pieces by hand:

```powershell
# Debug build
dotnet build RoundScreen.sln

# Unit tests
dotnet test RoundScreen.sln -c Release

# Single-file Native AOT executable
dotnet publish src\RoundScreen\RoundScreen.csproj -c Release -r win-x64 -p:Version=1.2.0 -p:DebugType=none -o artifacts\publish

# MSI (WiX Toolset 5, restored automatically as an MSBuild SDK)
dotnet build installer\RoundScreen.Installer.wixproj -c Release -p:Version=1.2.0 -o artifacts --no-incremental
```

The installer project is not part of `RoundScreen.sln` because it needs the published executable first.

### Project layout

| Path                    | Contents                                                       |
|-------------------------|----------------------------------------------------------------|
| `src/RoundScreen`            | Win32 app: overlays, Direct2D rendering, tray and settings window |
| `src/RoundScreen.Core`       | Settings, corner geometry, startup registration and logging  |
| `tests/RoundScreen.Core.Tests` | Focused configuration and geometry tests                   |
| `tests/RoundScreen.App.Tests` | Isolated application state and failure-handling tests        |
| `installer`                  | WiX MSI                                                        |
| `build.ps1`                  | Release build script                                           |
| `.github/workflows`          | Release workflow                                               |

## Release

Push a tag such as `v1.2.0`. The [release workflow](.github/workflows/release.yml) builds the executable, ZIP and MSI
and publishes them with checksums as a GitHub release. The workflow can also be run manually to build
artifacts without publishing.

Command-line switches: `--settings` opens the settings window (starting RoundScreen if needed); `--start` enables and
starts it; `--stop` closes a running instance; `--uninstall` also removes the Start with Windows entry.
