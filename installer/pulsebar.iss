#define AppName "pulsebar"
#define AppId "{{80CCDA1B-3C88-499C-9578-5FEFA80B9FD6}"
#define ServiceName "pulsebar-sensors"
#define ServiceKey "SYSTEM\CurrentControlSet\Services\" + ServiceName
#define EventSourceKey "SYSTEM\CurrentControlSet\Services\EventLog\Application\pulsebar"
#define BarExe "{app}\bar\Pulsebar.Bar.exe"
#define ServiceExe "{app}\sensors\Pulsebar.SensorService.exe"

[Setup]
AppId={#AppId}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppName}
VersionInfoVersion={#AppVersion}
DefaultDirName={autopf}\{#AppName}
UsePreviousAppDir=no
DisableDirPage=yes
DisableProgramGroupPage=yes
DisableWelcomePage=no
PrivilegesRequired=admin
SetupArchitecture=x64
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
MinVersion=10.0.22000
SetupMutex=Global\pulsebar-setup
CloseApplications=no
AllowCancelDuringInstall=no
Compression=lzma2/max
SolidCompression=yes
LZMANumBlockThreads=1
OutputBaseFilename=pulsebar-setup-{#AppVersion}
SetupIconFile=..\src\Pulsebar.Bar\pulsebar.ico
UninstallDisplayIcon={#BarExe}
UninstallDisplayName={#AppName}
WizardStyle=modern

[Languages]
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"

[Files]
Source: "{#PublishFolder}\bar\*"; DestDir: "{app}\bar"; Flags: ignoreversion recursesubdirs
Source: "{#PublishFolder}\sensors\*"; DestDir: "{app}\sensors"; Flags: ignoreversion recursesubdirs
Source: "{#PawnIoSetup}"; DestName: "PawnIO_setup.exe"; Flags: dontcopy

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{#BarExe}"

[Registry]
Root: HKLM; Subkey: "{#EventSourceKey}"; Flags: uninsdeletekey
Root: HKLM; Subkey: "{#EventSourceKey}"; ValueType: string; ValueName: "EventMessageFile"; ValueData: "{app}\sensors\System.Diagnostics.EventLog.Messages.dll"
Root: HKLM; Subkey: "{#EventSourceKey}"; ValueType: dword; ValueName: "TypesSupported"; ValueData: "7"

[Code]
const
  WM_CLOSE = $10;
  BarMutex = 'Local\pulsebar';
  ServiceKey = '{#ServiceKey}';
  UninstallKey = 'SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\';
  ProfilesKey = 'SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList\';
  RunKey = '\Software\Microsoft\Windows\CurrentVersion\Run';
  RestartRequired = 3010;
  SetupFailed = 10;
  PreviousSuffix = '.previous';

var
  IsUpdate: Boolean;
  MustRestart: Boolean;
  HasServiceFailure: Boolean;
  MustRestore: Boolean;

function GetFileAttributes(Name: String): DWORD;
external 'GetFileAttributesW@kernel32.dll stdcall';

function RunHidden(Name, Parameters: String): Integer;
begin
  if not Exec(ExpandConstant('{sys}\') + Name, Parameters, ExpandConstant('{sys}'), SW_HIDE, ewWaitUntilTerminated, Result) then
    Result := -1;
end;

function InitializeSetup: Boolean;
var
  Text: String;
  Installed, Current: Int64;
begin
  Result := True;
  IsUpdate := RegQueryStringValue(HKLM, UninstallKey + '{#emit Copy(AppId, 2)}_is1', 'DisplayVersion', Text);

  if IsUpdate and StrToVersion(Text, Installed) and StrToVersion('{#AppVersion}', Current)
    and (ComparePackedVersion(Installed, Current) > 0) then
  begin
    SuppressibleMsgBox('Ya está instalada la versión ' + Text + ' de pulsebar, que es más nueva que la {#AppVersion}. No se cambió nada.',
      mbError, MB_OK, IDOK);
    Result := False;
  end;
end;

procedure CloseBar;
var
  Attempt: Integer;
  Window: HWND;
begin
  Window := FindWindowByWindowName('pulsebar-tray');

  if Window <> 0 then
    PostMessage(Window, WM_CLOSE, 0, 0);

  for Attempt := 1 to 50 do
  begin
    if not CheckForMutexes(BarMutex) then
      Break;
    Sleep(100);
  end;

  RunHidden('taskkill.exe', '/F /IM Pulsebar.Bar.exe');
end;

function IsServiceStopped: Boolean;
begin
  Result := RunHidden('cmd.exe', '/D /C sc.exe query {#ServiceName} | findstr.exe /R /C:": 1 " /C:"1060"') = 0;
end;

function StopService: Boolean;
var
  Attempt: Integer;
begin
  if RegKeyExists(HKLM, ServiceKey) then
  begin
    RunHidden('sc.exe', 'config {#ServiceName} start= disabled');
    RunHidden('net.exe', 'stop {#ServiceName}');

    if not IsServiceStopped then
      RunHidden('taskkill.exe', '/F /IM Pulsebar.SensorService.exe');
  end;

  for Attempt := 1 to 20 do
  begin
    Result := IsServiceStopped;
    if Result then
      Break;
    Sleep(250);
  end;
end;

procedure OpenBar;
var
  ExitCode: Integer;
begin
  ExecAsOriginalUser(ExpandConstant('{win}\explorer.exe'), ExpandConstant('"{#BarExe}"'), '', SW_SHOWNORMAL, ewNoWait, ExitCode);
end;

function MoveFolder(Source, Destination: String): Boolean;
var
  Attempt: Integer;
begin
  Result := not DirExists(Source);

  for Attempt := 1 to 20 do
  begin
    if Result then
      Break;
    Result := RenameFile(Source, Destination);
    if not Result then
      Sleep(250);
  end;
end;

function SetAsidePreviousFolder(Name: String): Boolean;
var
  Folder: String;
begin
  Folder := ExpandConstant('{app}\') + Name;

  if DirExists(Folder) then
    DelTree(Folder + PreviousSuffix, True, True, True);

  Result := MoveFolder(Folder, Folder + PreviousSuffix);
end;

procedure RestorePreviousFolder(Name: String);
var
  Folder: String;
begin
  Folder := ExpandConstant('{app}\') + Name;

  if DirExists(Folder + PreviousSuffix) then
  begin
    DelTree(Folder, True, True, True);
    MoveFolder(Folder + PreviousSuffix, Folder);
  end;
end;

procedure RestorePreviousVersion;
begin
  MustRestore := False;
  RestorePreviousFolder('bar');
  RestorePreviousFolder('sensors');

  if IsUpdate then
  begin
    RunHidden('sc.exe', 'config {#ServiceName} start= auto');
    RunHidden('net.exe', 'start {#ServiceName}');
    OpenBar;
  end;
end;

procedure RemovePreviousVersion;
begin
  MustRestore := False;
  DelTree(ExpandConstant('{app}\bar') + PreviousSuffix, True, True, True);
  DelTree(ExpandConstant('{app}\sensors') + PreviousSuffix, True, True, True);
end;

function IsPawnIoCurrent: Boolean;
var
  Text: String;
  Installed, Needed: Int64;
begin
  Result := RegQueryStringValue(HKLM, UninstallKey + 'PawnIO', 'DisplayVersion', Text)
    and StrToVersion(Text, Installed)
    and StrToVersion('{#PawnIoVersion}', Needed)
    and (ComparePackedVersion(Installed, Needed) >= 0);
end;

function InstallPawnIo: Boolean;
var
  ExitCode: Integer;
begin
  ExtractTemporaryFile('PawnIO_setup.exe');
  Result := Exec(ExpandConstant('{tmp}\PawnIO_setup.exe'), '-install -silent', '', SW_HIDE, ewWaitUntilTerminated, ExitCode)
    and ((ExitCode = 0) or (ExitCode = RestartRequired));
  MustRestart := Result and (ExitCode = RestartRequired);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';

  if CompareText(ExpandConstant('{app}'), ExpandConstant('{autopf}\{#AppName}')) <> 0 then
  begin
    Result := 'pulsebar solo se puede instalar en Archivos de programa.';
    Exit;
  end;

  MustRestore := True;
  CloseBar;

  if not StopService then
    Result := 'No se pudo detener el servicio de pulsebar. Reinicia el equipo y vuelve a intentarlo.'
  else if not IsPawnIoCurrent and not InstallPawnIo then
    Result := 'No se pudo instalar PawnIO, que hace falta para leer la temperatura de la CPU.'
  else if not SetAsidePreviousFolder('bar') or not SetAsidePreviousFolder('sensors') then
    Result := 'Otro programa está usando los archivos de pulsebar. Ciérralo y vuelve a intentarlo.';

  if Result <> '' then
    RestorePreviousVersion;
end;

function RegisterService: Boolean;
var
  Command: String;
begin
  Command := 'binPath= "\"' + ExpandConstant('{#ServiceExe}') + '\"" start= disabled obj= LocalSystem DisplayName= "pulsebar: lector de sensores"';

  if RegKeyExists(HKLM, ServiceKey) then
    Command := 'config {#ServiceName} ' + Command
  else
    Command := 'create {#ServiceName} ' + Command;

  Result := (RunHidden('sc.exe', Command) = 0)
    and (RunHidden('sc.exe', 'description {#ServiceName} "Lee la temperatura de la CPU y de la RAM para pulsebar."') = 0)
    and (RunHidden('sc.exe', 'privs {#ServiceName} SeChangeNotifyPrivilege') = 0)
    and (RunHidden('sc.exe', 'failure {#ServiceName} reset= 86400 actions= restart/5000/restart/30000/restart/60000') = 0)
    and (RunHidden('sc.exe', 'failureflag {#ServiceName} 1') = 0)
    and RegWriteMultiStringValue(HKLM, ServiceKey, 'Environment', 'DOTNET_EnableDiagnostics=0' + #0)
    and (RunHidden('sc.exe', 'config {#ServiceName} start= auto') = 0)
    and (RunHidden('net.exe', 'start {#ServiceName}') = 0);
end;

procedure EnableStartWithWindows;
var
  ExitCode: Integer;
begin
  ExecAsOriginalUser(ExpandConstant('{#BarExe}'), '--start-with-windows', '', SW_HIDE, ewWaitUntilTerminated, ExitCode);
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
  begin
    RemovePreviousVersion;
    HasServiceFailure := not RegisterService;

    if HasServiceFailure then
      SuppressibleMsgBox('No se pudo iniciar el servicio que lee las temperaturas. pulsebar funcionará sin las de CPU y RAM. Reinicia el equipo o repite la instalación.',
        mbError, MB_OK, IDOK);

    if not IsUpdate then
      EnableStartWithWindows;

    OpenBar;
  end;
end;

procedure DeinitializeSetup;
begin
  if MustRestore then
    RestorePreviousVersion;
end;

function NeedRestart: Boolean;
begin
  Result := MustRestart;
end;

function GetCustomSetupExitCode: Integer;
begin
  if HasServiceFailure then
    Result := SetupFailed
  else
    Result := 0;
end;

procedure RemoveStartupEntries;
var
  Users: TArrayOfString;
  Index: Integer;
  Command: String;
begin
  if RegGetSubkeyNames(HKU, '', Users) then
    for Index := 0 to GetArrayLength(Users) - 1 do
      if RegQueryStringValue(HKU, Users[Index] + RunKey, 'pulsebar', Command)
        and (CompareText(Command, ExpandConstant('"{#BarExe}"')) = 0) then
        RegDeleteValue(HKU, Users[Index] + RunKey, 'pulsebar');
end;

procedure RemoveSettings;
var
  Users: TArrayOfString;
  Index: Integer;
  Folder: String;
begin
  if not RegGetSubkeyNames(HKLM, ProfilesKey, Users) then
    Exit;

  for Index := 0 to GetArrayLength(Users) - 1 do
    if RegQueryStringValue(HKLM, ProfilesKey + Users[Index], 'ProfileImagePath', Folder) then
    begin
      StringChangeEx(Folder, '%SystemDrive%', ExpandConstant('{sd}'), True);
      Folder := Folder + '\AppData\Local\pulsebar';

      if DirExists(Folder) and ((GetFileAttributes(Folder) and FILE_ATTRIBUTE_REPARSE_POINT) = 0) then
      begin
        DeleteFile(Folder + '\settings.json');
        DeleteFile(Folder + '\settings.json.bak');
        DeleteFile(Folder + '\settings.json.tmp');
        RemoveDir(Folder);
      end;
    end;
end;

procedure RemovePawnIo;
var
  Folder: String;
  ExitCode: Integer;
begin
  if RegQueryStringValue(HKLM, UninstallKey + 'PawnIO', 'InstallLocation', Folder)
    and (not Exec(Folder + '\uninstall.exe', '-uninstall -silent', '', SW_HIDE, ewWaitUntilTerminated, ExitCode)
      or ((ExitCode <> 0) and (ExitCode <> RestartRequired))) then
    SuppressibleMsgBox('No se pudo quitar PawnIO. Puedes hacerlo desde Aplicaciones instaladas.', mbError, MB_OK, IDOK);
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
  begin
    CloseBar;

    if not StopService or (RegKeyExists(HKLM, ServiceKey) and (RunHidden('sc.exe', 'delete {#ServiceName}') <> 0)) then
    begin
      SuppressibleMsgBox('No se pudo quitar el servicio de pulsebar. Reinicia el equipo y vuelve a desinstalarlo.', mbError, MB_OK, IDOK);
      Abort;
    end;

    RemoveStartupEntries;
  end
  else if CurUninstallStep = usPostUninstall then
  begin
    if SuppressibleMsgBox('¿Quitar también la configuración de pulsebar?', mbConfirmation, MB_YESNO or MB_DEFBUTTON2, IDNO) = IDYES then
      RemoveSettings;

    if RegKeyExists(HKLM, UninstallKey + 'PawnIO')
      and (SuppressibleMsgBox('¿Quitar también PawnIO? Otros programas podrían usarlo.', mbConfirmation, MB_YESNO or MB_DEFBUTTON2, IDNO) = IDYES) then
      RemovePawnIo;
  end;
end;
