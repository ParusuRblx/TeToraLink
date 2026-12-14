#ifndef AppVersion
  #define AppVersion "1.1.0"
#endif

#ifndef PackageDir
  #define PackageDir AddBackslash(SourcePath) + "..\build\package\tetoralink"
#endif

#ifndef OutputDir
  #define OutputDir AddBackslash(SourcePath) + "..\dist"
#endif

#define AppName "TeToraLink"

[Setup]
AppId={{D268E425-E1B1-4D35-9FB6-2D7FA82B95A9}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=TeToraLink
DefaultDirName={localappdata}\Programs\TeToraLink
DefaultGroupName={#AppName}
UninstallDisplayName={#AppName}
UninstallDisplayIcon={app}\TeToraLink.exe
SetupIconFile=..\assets\TeToraLink.ico
OutputDir={#OutputDir}
OutputBaseFilename=TeToraLink-Setup
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
WizardStyle=modern
Compression=lzma2/ultra64
SolidCompression=yes
SetupLogging=yes
UsePreviousAppDir=yes
CloseApplications=yes
RestartApplications=no
Uninstallable=yes

[Languages]
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"

[Tasks]
Name: "desktopicon"; Description: "デスクトップにショートカットを作成する"; GroupDescription: "追加のショートカット:"; Flags: unchecked

[Files]
Source: "..\tools\migrate-driver.ps1"; Flags: dontcopy
Source: "{#PackageDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[InstallDelete]
Type: files; Name: "{app}\bin\win64\driver_handtracker_override_bridge.dll"

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\TeToraLink.exe"; WorkingDir: "{app}"; IconFilename: "{app}\TeToraLink.exe"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\TeToraLink.exe"; WorkingDir: "{app}"; IconFilename: "{app}\TeToraLink.exe"; Tasks: desktopicon

[Run]
Filename: "{sys}\WindowsPowerShell\v1.0\powershell.exe"; Parameters: "-NoProfile -STA -ExecutionPolicy Bypass -File ""{app}\tools\register-driver-for-installer.ps1"""; StatusMsg: "SteamVRドライバーを登録しています..."; Flags: runhidden waituntilterminated

[Code]
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Code: Integer;
begin
  Result := 'SteamVR設定を移行できませんでした。既存の設定と書き込み権限を確認してください。';
  ExtractTemporaryFile('migrate-driver.ps1');
  if Exec(ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe'),
      '-NoProfile -ExecutionPolicy Bypass -File "' + ExpandConstant('{tmp}\migrate-driver.ps1') + '"',
      ExpandConstant('{tmp}'), SW_HIDE, ewWaitUntilTerminated, Code) then
  begin
    if Code = 0 then Result := ''
    else if Code = 10 then Result := 'TeToraLinkとSteamVRを終了してから再試行してください。';
  end;
end;

function InitializeUninstall(): Boolean;
begin
  Result := MsgBox('アンインストールの前に、アプリでオーバーライドを無効化し、アプリとSteamVRを終了してください。続行しますか？', mbConfirmation, MB_YESNO) = IDYES;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  ResultCode: Integer;
  PowerShellPath: String;
  CheckScript: String;
  RemoveScript: String;
begin
  if CurUninstallStep <> usUninstall then
    exit;

  PowerShellPath := ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe');
  CheckScript := ExpandConstant('{app}\tools\check-uninstall-preconditions.ps1');
  RemoveScript := ExpandConstant('{app}\tools\remove-driver.ps1');

  if not Exec(PowerShellPath, '-NoProfile -ExecutionPolicy Bypass -File "' + CheckScript + '"',
      ExpandConstant('{app}'), SW_HIDE, ewWaitUntilTerminated, ResultCode) then
  begin
    MsgBox('終了状態を確認できませんでした。アプリとSteamVRを終了してから再試行してください。', mbError, MB_OK);
    Abort;
  end;
  if ResultCode <> 0 then
  begin
    MsgBox('アプリまたはSteamVRが起動中です。終了後にアンインストールを再試行してください。', mbError, MB_OK);
    Abort;
  end;

  if not Exec(PowerShellPath, '-NoProfile -ExecutionPolicy Bypass -File "' + RemoveScript + '"',
      ExpandConstant('{app}'), SW_HIDE, ewWaitUntilTerminated, ResultCode) then
  begin
    MsgBox('SteamVRドライバーの解除処理を起動できません。アプリは削除されていません。', mbError, MB_OK);
    Abort;
  end;
  if ResultCode <> 0 then
  begin
    MsgBox('SteamVRドライバーを解除できませんでした。アプリは削除されていません。SteamVRのインストール状態を確認して再試行してください。', mbError, MB_OK);
    Abort;
  end;
end;
