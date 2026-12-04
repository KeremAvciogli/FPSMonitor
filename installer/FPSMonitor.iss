; PeekFPS installer (Inno Setup 6). Build with build.ps1, which publishes the app first
; and passes the version from FPSMonitor.csproj:  ISCC /DAppVer=1.0.0 installer\FPSMonitor.iss

#ifndef AppVer
  #define AppVer "0.0.0"
#endif

[Setup]
; Never change AppId: it is how Windows recognises upgrades and uninstalls of this app. It is the one of the
; versions named FPSMonitor, so this setup installs over them (into their folder) and keeps one uninstall entry.
AppId={{A6B019A4-7301-4BBF-B033-7373274DB7B2}
AppName=PeekFPS
AppVersion={#AppVer}
AppVerName=PeekFPS {#AppVer}
AppPublisher=PeekFPS
DefaultDirName={autopf}\PeekFPS
DefaultGroupName=PeekFPS
DisableProgramGroupPage=yes
; The app needs admin anyway (PresentMon/ETW and the PawnIO sensor driver).
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir=..\dist
OutputBaseFilename=PeekFPS-Setup-{#AppVer}
SetupIconFile=..\src\FPSMonitor\Assets\icon.ico
UninstallDisplayIcon={app}\PeekFPS.exe
UninstallDisplayName=PeekFPS
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
; Pick the Windows display language automatically; ask only when it is not one of ours.
ShowLanguageDialog=auto
; Ask to close a running app before installing over it or uninstalling it. The mutex kept the old name.
AppMutex=FPSMonitor.SingleInstance
CloseApplications=yes
RestartApplications=no

[Languages]
; English first: it is the fallback for Windows languages not listed here (e.g. Chinese).
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"
Name: "german"; MessagesFile: "compiler:Languages\German.isl"
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "french"; MessagesFile: "compiler:Languages\French.isl"
Name: "italian"; MessagesFile: "compiler:Languages\Italian.isl"
Name: "portuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"

[CustomMessages]
english.PawnIoStatus=Installing the PawnIO driver...
turkish.PawnIoStatus=PawnIO sürücüsü kuruluyor...
german.PawnIoStatus=PawnIO-Treiber wird installiert...
spanish.PawnIoStatus=Instalando el controlador PawnIO...
french.PawnIoStatus=Installation du pilote PawnIO...
italian.PawnIoStatus=Installazione del driver PawnIO...
portuguese.PawnIoStatus=Instalando o driver PawnIO...
russian.PawnIoStatus=Установка драйвера PawnIO...
japanese.PawnIoStatus=PawnIO ドライバーをインストールしています...

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "..\publish\PeekFPS.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\publish\Assets\PresentMon.exe"; DestDir: "{app}\Assets"; Flags: ignoreversion
Source: "..\README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion
Source: "..\THIRD-PARTY-NOTICES.md"; DestDir: "{app}"; Flags: ignoreversion

[InstallDelete]
; Left by the versions named FPSMonitor.
Type: files; Name: "{app}\FPSMonitor.exe"
Type: files; Name: "{autoprograms}\FPSMonitor.lnk"
Type: files; Name: "{autodesktop}\FPSMonitor.lnk"

[Icons]
Name: "{autoprograms}\PeekFPS"; Filename: "{app}\PeekFPS.exe"
Name: "{autodesktop}\PeekFPS"; Filename: "{app}\PeekFPS.exe"; Tasks: desktopicon

[Run]
; .NET and the C++ runtime are inside the self-contained exe; the only external prerequisite is PawnIO,
; installed on every setup without asking (CPU temperature on Intel and AMD needs it).
; Its licence is freeware/proprietary, so it is not bundled: winget fetches the official signed build.
; Skipped silently when winget is missing; the app then offers its own "PawnIO'yu kur" button.
Filename: "{localappdata}\Microsoft\WindowsApps\winget.exe"; \
  Parameters: "install namazso.PawnIO -e --silent --accept-package-agreements --accept-source-agreements --disable-interactivity"; \
  StatusMsg: "{cm:PawnIoStatus}"; Flags: runhidden waituntilterminated skipifdoesntexist
; Moves settings, startup task and ETW sessions from the old name FPSMonitor now (also in a silent update), so
; start with Windows does not point at the deleted FPSMonitor.exe until the app is opened. Runs as Setup (elevated).
Filename: "{app}\PeekFPS.exe"; Parameters: "--migrate"; Flags: runhidden waituntilterminated
; shellexec: the exe's manifest asks for admin, which a plain CreateProcess cannot satisfy.
Filename: "{app}\PeekFPS.exe"; Description: "{cm:LaunchProgram,PeekFPS}"; Flags: nowait postinstall skipifsilent shellexec

[UninstallRun]
; Remove the "start with Windows" scheduled task the app may have created (FPSMonitor: an old one never moved).
; The uninstall log keeps the entries of earlier versions, so the FPSMonitor one keeps its RunOnceId and the new one has its own.
Filename: "{sys}\schtasks.exe"; Parameters: "/delete /f /tn PeekFPS"; Flags: runhidden; RunOnceId: "DeletePeekFpsTask"
Filename: "{sys}\schtasks.exe"; Parameters: "/delete /f /tn FPSMonitor"; Flags: runhidden; RunOnceId: "DeleteAutostartTask"
