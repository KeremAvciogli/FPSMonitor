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

[CustomMessages]
turkish.PawnIoTask=CPU sıcaklığı için PawnIO sürücüsünü kur (önerilir, internet gerekir)
english.PawnIoTask=Install the PawnIO driver for CPU temperature (recommended, needs internet)
turkish.PawnIoStatus=PawnIO sürücüsü kuruluyor...
english.PawnIoStatus=Installing the PawnIO driver...
turkish.Drivers=Sürücüler:
english.Drivers=Drivers:

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"
Name: "pawnio"; Description: "{cm:PawnIoTask}"; GroupDescription: "{cm:Drivers}"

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
; .NET and the C++ runtime are inside the self-contained exe; the only external prerequisite is PawnIO.
; Its licence is freeware/proprietary, so it is not bundled: winget fetches the official signed build.
; Skipped silently when winget is missing; the app then offers its own "PawnIO'yu kur" button.
Filename: "{localappdata}\Microsoft\WindowsApps\winget.exe"; \
  Parameters: "install namazso.PawnIO -e --silent --accept-package-agreements --accept-source-agreements --disable-interactivity"; \
  StatusMsg: "{cm:PawnIoStatus}"; Tasks: pawnio; Flags: runhidden waituntilterminated skipifdoesntexist
; shellexec: the exe's manifest asks for admin, which a plain CreateProcess cannot satisfy.
Filename: "{app}\FPSMonitor.exe"; Description: "{cm:LaunchProgram,FPSMonitor}"; Flags: nowait postinstall skipifsilent shellexec

[UninstallRun]
; Remove the "start with Windows" scheduled task the app may have created.
Filename: "{sys}\schtasks.exe"; Parameters: "/delete /f /tn FPSMonitor"; Flags: runhidden; RunOnceId: "DeleteAutostartTask"
