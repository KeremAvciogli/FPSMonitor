; FPSMonitor installer (Inno Setup 6). Build with build.ps1, which publishes the app first
; and passes the version from FPSMonitor.csproj:  ISCC /DAppVer=1.0.0 installer\FPSMonitor.iss

#ifndef AppVer
  #define AppVer "0.0.0"
#endif

[Setup]
; Never change AppId: it is how Windows recognises upgrades and uninstalls of this app.
AppId={{A6B019A4-7301-4BBF-B033-7373274DB7B2}
AppName=FPSMonitor
AppVersion={#AppVer}
AppVerName=FPSMonitor {#AppVer}
AppPublisher=FPSMonitor
DefaultDirName={autopf}\FPSMonitor
DefaultGroupName=FPSMonitor
DisableProgramGroupPage=yes
; The app needs admin anyway (PresentMon/ETW and the PawnIO sensor driver).
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir=..\dist
OutputBaseFilename=FPSMonitor-Setup-{#AppVer}
SetupIconFile=..\src\FPSMonitor\Assets\icon.ico
UninstallDisplayIcon={app}\FPSMonitor.exe
UninstallDisplayName=FPSMonitor
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
; Ask to close a running FPSMonitor before installing over it or uninstalling it.
AppMutex=FPSMonitor.SingleInstance
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "..\publish\FPSMonitor.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\publish\Assets\PresentMon.exe"; DestDir: "{app}\Assets"; Flags: ignoreversion
Source: "..\README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion
Source: "..\THIRD-PARTY-NOTICES.md"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\FPSMonitor"; Filename: "{app}\FPSMonitor.exe"
Name: "{autodesktop}\FPSMonitor"; Filename: "{app}\FPSMonitor.exe"; Tasks: desktopicon

[Run]
; shellexec: the exe's manifest asks for admin, which a plain CreateProcess cannot satisfy.
Filename: "{app}\FPSMonitor.exe"; Description: "{cm:LaunchProgram,FPSMonitor}"; Flags: nowait postinstall skipifsilent shellexec

[UninstallRun]
; Remove the "start with Windows" scheduled task the app may have created.
Filename: "{sys}\schtasks.exe"; Parameters: "/delete /f /tn FPSMonitor"; Flags: runhidden; RunOnceId: "DeleteAutostartTask"
