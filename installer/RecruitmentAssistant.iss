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

[Registry]
Root: HKCU; Subkey: "Software\RecruitmentAssistant"; ValueType: string; ValueName: "InstalledExecutable"; ValueData: "{app}\{#AppExecutable}"; Flags: uninsdeletevalue uninsdeletekeyifempty
Root: HKCU; Subkey: "Software\RecruitmentAssistant"; ValueType: string; ValueName: "UninstallerExecutable"; ValueData: "{uninstallexe}"; Flags: uninsdeletevalue uninsdeletekeyifempty

[UninstallDelete]
Type: files; Name: "{userstartup}\公開求人アシスタント.lnk"
Type: files; Name: "{autodesktop}\{#AppName}.lnk"

[Run]
Filename: "{app}\{#AppExecutable}"; Description: "{#AppName}を起動する"; Flags: nowait postinstall skipifsilent

[Code]
var
  DesktopShortcutCheckBox: TNewCheckBox;

procedure InitializeWizard;
begin
  { インストール完了画面にデスクトップショートカットの選択項目を追加します。 }
  DesktopShortcutCheckBox := TNewCheckBox.Create(WizardForm);
  DesktopShortcutCheckBox.Parent := WizardForm.FinishedPage;
  DesktopShortcutCheckBox.Left := WizardForm.RunList.Left;
  DesktopShortcutCheckBox.Top := WizardForm.RunList.Top;
  DesktopShortcutCheckBox.Width := WizardForm.RunList.Width;
  DesktopShortcutCheckBox.Caption :=
    'デスクトップにショートカットを作成する';
  DesktopShortcutCheckBox.Checked := False;

  { 既存の「アプリを起動する」項目と重ならないよう位置を下げます。 }
  WizardForm.IncTopDecHeight(WizardForm.RunList, ScaleY(24));
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if (CurPageID = wpFinished) and DesktopShortcutCheckBox.Checked then
  begin
    CreateShellLink(
      ExpandConstant('{autodesktop}\{#AppName}.lnk'),
      '{#AppName}',
      ExpandConstant('{app}\{#AppExecutable}'),
      '',
      ExpandConstant('{app}'),
      ExpandConstant('{app}\{#AppExecutable}'),
      0,
      SW_SHOWNORMAL);
  end;
end;
