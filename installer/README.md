# Installer

The installer source is `installer/Tesselware.UpdateRadar.iss` for Inno Setup.

## Build

Run from the project root:

```powershell
pwsh -File scripts/build-installer.ps1
```

The script publishes `win-x64`, creates the portable ZIP, then calls `ISCC.exe` when Inno Setup is installed. Without Inno Setup it builds `release/installer/Tesselware.UpdateRadar.Setup.exe`, a self-contained per-user bootstrapper that extracts the portable payload.

## Installation

The default per-user path is:

```text
%LOCALAPPDATA%\Programs\Tesselware Labs\Tesselware Update Radar
```

The installer requests no administrator privileges. Uninstall is available from Windows Installed apps and removes the installed application files.

## Known limitations

- The installer is unsigned.
- WinGet must be available on the target Windows installation.
- Installation is available in 0.3.0 through a confirmation preview. WinGet must be available and the user may cancel while the process is running.


