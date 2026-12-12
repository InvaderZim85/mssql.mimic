#define MyAppName "MsSql.Mimic"
#define MyAppExeName "MsSql.Mimic.exe"
#define MyAppPublisher "InvaderZim85"
#define MyAppUrl "https://github.com/InvaderZim85/mssql.mimic"
#define MyAppVersion GetEnv("APP_VERSION")

; Folder with the published files (build.ps1 passes the absolute path via /DPublishDir=...)
#ifndef PublishDir
  #define PublishDir AddBackslash(SourcePath) + "..\publish\Release"
#endif

; Fallback: read the version from the published exe, if APP_VERSION is not set
#if MyAppVersion == ""
  #define MyAppVersion GetVersionNumbersString(AddBackslash(PublishDir) + MyAppExeName)
#endif

[Setup]
AppId={{05CE347E-AEEB-4399-B13A-D9EC9A713ADF}
AppName={#MyAppName}
; Fix: was {#MyAppExeName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
VersionInfoVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppUrl}
AppSupportURL={#MyAppUrl}
AppUpdatesURL={#MyAppUrl}/releases
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
OutputDir=..\installer-output
; The file name must stay the same for every version, the update check looks for "*setup*.exe" in the release assets
OutputBaseFilename={#MyAppName}-Setup
Compression=lzma
SolidCompression=yes
WizardStyle=dark
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
SetupIconFile=..\MsSql.Mimic\Assets\AppIcon.ico
; Fix: was {app}\{#MyAppName} (folder instead of the exe)
UninstallDisplayIcon={app}\{#MyAppExeName}
; Update: skip the wizard pages, which are already answered (folder, start menu, tasks)
DisableDirPage=auto
DisableProgramGroupPage=auto
UsePreviousTasks=yes
; Update: close a running instance (the app closes itself, this is the safety net)
CloseApplications=force
RestartApplications=no

[Languages]
Name: "german"; MessagesFile: "compiler:Languages\German.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create desktop shortcut"; GroupDescription: "Options"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
; Normal installation: checkbox "Start MsSql.Mimic" on the last page
Filename: "{app}\{#MyAppExeName}"; Description: "Start {#MyAppName}"; Flags: nowait postinstall skipifsilent
; Update (started by the app with /SILENT): start the new version automatically
Filename: "{app}\{#MyAppExeName}"; Flags: nowait skipifnotsilent
