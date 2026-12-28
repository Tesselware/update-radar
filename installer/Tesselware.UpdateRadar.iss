#define MyAppName "Tesselware Update Radar"
#define MyAppPublisher "Tesselware Labs"
#ifndef AppVersion
  #define AppVersion "0.3.0"
#endif

[Setup]
AppId={{A4D62F0D-8E0C-4D0A-9D31-5A5D6A3A0F10}
AppName={#MyAppName}
AppVersion={#AppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\Tesselware Labs\Tesselware Update Radar
DefaultGroupName={#MyAppName}
OutputDir=..\release\installer
OutputBaseFilename=Tesselware.UpdateRadar-{#AppVersion}-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayName={#MyAppName}
Uninstallable=yes

[Files]
Source: "..\release\publish\win-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\Tesselware.UpdateRadar.exe"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\Tesselware.UpdateRadar.exe"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional icons:"

[Run]
Filename: "{app}\Tesselware.UpdateRadar.exe"; Description: "Launch {#MyAppName}"; Flags: nowait postinstall skipifsilent




