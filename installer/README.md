# Installer

The installer source is `installer/Tesselware.UpdateRadar.iss` for Inno Setup.

## Build

Run from the project root:

```powershell
pwsh -File scripts/build-installer.ps1
```

The script publishes `win-x64`, creates the portable ZIP, then calls `ISCC.exe` when Inno Setup is installed. Without Inno Setup it leaves the `.iss` source and exits successfully after the portable package step.

## Installation

The default per-user path is:

```text
%LOCALAPPDATA%\Programs\Tesselware Labs\Tesselware Update Radar
```

The installer requests no administrator privileges. Uninstall is available from Windows Installed apps and removes the installed application files.

## Known limitations

- The installer is unsigned.
- WinGet must be available on the target Windows installation.
- MVP installation of discovered packages remains disabled.
