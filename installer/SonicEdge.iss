; SonicEdge installer — bundles the app and the Equalizer APO audio engine
; so the user only has to run one file. Compile with Inno Setup 6 (ISCC.exe).

#define AppName "SonicEdge"
#define AppVersion "1.0.0"
#define AppPublisher "shhhitsok"
#define AppExe "SonicEdge.exe"
#define EngineExe "EqualizerAPO-x64-1.4.2.exe"

[Setup]
AppId={{7C3A6B2E-9D41-4E7A-9C1B-5F2E8A1D6B90}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
AppSupportURL=https://github.com/shhhitsok/SonicEdge
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\{#AppExe}
OutputDir=output
OutputBaseFilename=SonicEdge-Setup
SetupIconFile=..\Assets\app.ico
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

[Files]
Source: "..\dist\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
; The engine installer is extracted only when the user opts in, then cleaned up.
Source: "assets\{#EngineExe}"; DestDir: "{tmp}"; Flags: deleteafterinstall; Tasks: installengine

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Shortcuts:"
Name: "installengine"; Description: "Install the Equalizer APO audio engine (required — one-time, needs a reboot)"; GroupDescription: "Audio engine:"; Check: not EngineInstalled

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{group}\Uninstall {#AppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
; Launch the engine installer (the user ticks their device and reboots inside it).
Filename: "{tmp}\{#EngineExe}"; StatusMsg: "Installing the Equalizer APO audio engine..."; \
    Tasks: installengine; Check: not EngineInstalled
; Optional launch after install (off by default — the engine needs a reboot first).
Filename: "{app}\{#AppExe}"; Description: "Launch {#AppName} now"; \
    Flags: nowait postinstall skipifsilent unchecked

[Code]
function EngineInstalled: Boolean;
begin
  Result := DirExists('C:\Program Files\EqualizerAPO\config');
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if (CurStep = ssPostInstall) and WizardIsTaskSelected('installengine') then
    MsgBox('The audio engine was installed. Please REBOOT your PC to activate it, then open SonicEdge.'
           + #13#10 + #13#10 + 'SonicEdge will detect the engine automatically after the reboot.',
           mbInformation, MB_OK);
end;
