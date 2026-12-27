#ifndef AppVersion
  #error AppVersion tanımlı değil
#endif

[Setup]
AppId={{7C1E0B52-4C0B-4B0E-9D55-6B0B9C3E7F21}
AppName=Kargonomi Desktop
AppVersion={#AppVersion}
AppVerName=Kargonomi Desktop {#AppVersion}
AppPublisher=Hamza Deniz Yılmaz
AppPublisherURL=https://github.com/hamzadenizyilmaz/Kargonomi-Deskop
AppSupportURL=https://github.com/hamzadenizyilmaz/Kargonomi-Deskop/issues
AppUpdatesURL=https://github.com/hamzadenizyilmaz/Kargonomi-Deskop/releases
VersionInfoVersion={#AppVersion}
DefaultDirName={localappdata}\Programs\Kargonomi Desktop
DisableProgramGroupPage=yes
DisableDirPage=auto
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
OutputDir={#OutputDir}
OutputBaseFilename=Kargonomi-Setup
SetupIconFile=..\Assets\icon.ico
UninstallDisplayIcon={app}\Kargonomi.Desktop.exe
LicenseFile=..\..\LICENSE
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
SetupLogging=yes
UninstallLogging=yes
CloseApplications=no

[Languages]
Name: "tr"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: recursesubdirs createallsubdirs ignoreversion

[Icons]
Name: "{autoprograms}\Kargonomi Desktop"; Filename: "{app}\Kargonomi.Desktop.exe"
Name: "{autodesktop}\Kargonomi Desktop"; Filename: "{app}\Kargonomi.Desktop.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\Kargonomi.Desktop.exe"; Description: "{cm:LaunchProgram,Kargonomi Desktop}"; Flags: nowait postinstall; Check: ShouldLaunch

[Code]
const
  InstanceMutex = 'Kargonomi.Desktop';
  WebView2Client = 'Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}';
  UninstallKey = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{7C1E0B52-4C0B-4B0E-9D55-6B0B9C3E7F21}_is1';

function ShouldLaunch: Boolean;
begin
  Result := (not WizardSilent) or (ExpandConstant('{param:RELAUNCH|0}') = '1');
end;

function WaitForApp: Boolean;
var
  Attempt: Integer;
begin
  Attempt := 0;
  while CheckForMutexes(InstanceMutex) and (Attempt < 60) do
  begin
    Sleep(250);
    Attempt := Attempt + 1;
  end;
  Result := not CheckForMutexes(InstanceMutex);
  if not Result then
    SuppressibleMsgBox('Kargonomi Desktop açık. Uygulamayı kapatıp yeniden deneyin.', mbError, MB_OK, IDOK);
end;

function InitializeSetup: Boolean;
var
  Installed: String;
  InstalledVersion, NewVersion: Int64;
begin
  Result := False;
  if RegQueryStringValue(HKCU, UninstallKey, 'DisplayVersion', Installed)
    and StrToVersion(Installed, InstalledVersion) and StrToVersion('{#AppVersion}', NewVersion)
    and (ComparePackedVersion(InstalledVersion, NewVersion) > 0) then
  begin
    SuppressibleMsgBox('Daha yeni bir sürüm yüklü: ' + Installed, mbError, MB_OK, IDOK);
    Exit;
  end;
  Result := WaitForApp;
end;

function InitializeUninstall: Boolean;
begin
  Result := WaitForApp;
end;

function HasWebView2: Boolean;
var
  Version: String;
begin
  Result := (RegQueryStringValue(HKLM32, 'SOFTWARE\' + WebView2Client, 'pv', Version) and (Version <> '') and (Version <> '0.0.0.0'))
    or (RegQueryStringValue(HKCU, 'Software\' + WebView2Client, 'pv', Version) and (Version <> '') and (Version <> '0.0.0.0'));
end;

function IsSignedByMicrosoft(Path: String): Boolean;
var
  Code: Integer;
begin
  StringChangeEx(Path, '''', '''''', True);
  Result := Exec(ExpandConstant('{sysnative}\WindowsPowerShell\v1.0\powershell.exe'),
    '-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command "$s = Get-AuthenticodeSignature -LiteralPath ''' + Path + '''; ' +
    'if ($s.Status -eq ''Valid'' -and $s.SignerCertificate.Subject -match ''(^|, )O=Microsoft Corporation(,|$)'') { exit 0 } else { exit 3 }"',
    '', SW_HIDE, ewWaitUntilTerminated, Code) and (Code = 0);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Path: String;
  Code: Integer;
begin
  Result := '';
  if HasWebView2 then
    Exit;
  Path := ExpandConstant('{tmp}\MicrosoftEdgeWebview2Setup.exe');
  try
    DownloadTemporaryFile('https://go.microsoft.com/fwlink/p/?LinkId=2124703', 'MicrosoftEdgeWebview2Setup.exe', '', nil);
  except
    Log('WebView2 indirilemedi: ' + GetExceptionMessage);
    Result := 'Kurulum tamamlanamadı. WebView2 indirilemedi.' + #13#10 + 'KGD-INS-001';
    Exit;
  end;
  if not IsSignedByMicrosoft(Path) then
  begin
    Log('WebView2 imzası doğrulanamadı.');
    DeleteFile(Path);
    Result := 'Kurulum tamamlanamadı. WebView2 doğrulanamadı.' + #13#10 + 'KGD-INS-001';
    Exit;
  end;
  if not Exec(Path, '/silent /install', '', SW_HIDE, ewWaitUntilTerminated, Code) or (Code <> 0) or not HasWebView2 then
  begin
    Log('WebView2 kurulum kodu: ' + IntToStr(Code));
    Result := 'Kurulum tamamlanamadı. WebView2 kurulamadı.' + #13#10 + 'KGD-INS-001';
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Data: String;
begin
  if CurUninstallStep <> usPostUninstall then
    Exit;
  Data := ExpandConstant('{localappdata}\Kargonomi Desktop');
  if DirExists(Data) and (SuppressibleMsgBox('Ayarlar, taslaklar ve API anahtarı da silinsin mi?', mbConfirmation, MB_YESNO or MB_DEFBUTTON2, IDNO) = IDYES) then
    DelTree(Data, True, True, True);
end;
