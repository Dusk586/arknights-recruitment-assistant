; 公開求人アシスタント Windows x64向けインストーラー

#define AppName "公開求人アシスタント"
#define AppPublisher "Dusk586"
#define AppExecutable "RecruitmentAssistant.App.exe"

#ifndef AppVersion
  #error AppVersion must be supplied by the build script.
#endif

[Setup]
AppId={{56B63A42-BB2C-4DD4-9045-B7FD5913241E}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
AppMutex=Dusk586.ArknightsRecruitmentAssistant.InstallerVersion
DefaultDirName={localappdata}\Programs\RecruitmentAssistant
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=..\artifacts\installer
OutputBaseFilename=RecruitmentAssistant-Setup-{#AppVersion}-win-x64
SetupIconFile=..\RecruitmentAssistant.App\Assets\app-icon.ico
UninstallDisplayIcon={app}\{#AppExecutable}
UninstallDisplayName={#AppName}
CreateUninstallRegKey=yes
Uninstallable=yes
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"

[Files]
Source: "..\artifacts\publish\win-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExecutable}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExecutable}"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "デスクトップにショートカットを作成する"; GroupDescription: "追加するショートカット:"; Flags: unchecked

[Registry]
Root: HKCU; Subkey: "Software\RecruitmentAssistant"; ValueType: string; ValueName: "InstalledExecutable"; ValueData: "{app}\{#AppExecutable}"; Flags: uninsdeletevalue uninsdeletekeyifempty
Root: HKCU; Subkey: "Software\RecruitmentAssistant"; ValueType: string; ValueName: "UninstallerExecutable"; ValueData: "{uninstallexe}"; Flags: uninsdeletevalue uninsdeletekeyifempty

[UninstallDelete]
Type: files; Name: "{userstartup}\公開求人アシスタント.lnk"

[Run]
Filename: "{app}\{#AppExecutable}"; Description: "{#AppName}を起動する"; Flags: nowait postinstall skipifsilent
