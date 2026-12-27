; Inno Setup 6, gebaut im Workflow: iscc /DAppVersion=<Version> /DSourceDir=..\publish-setup
; AppId steht auch in Services\InstallInfo.cs.

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\publish-setup"
#endif
; VersionInfoVersion nimmt nur Zahlen: "3.1.0-beta" wird zu "3.1.0"
#define NumVersion Copy(AppVersion, 1, Pos("-", AppVersion + "-") - 1)
#define AppName "Gimbo Defragger"
#define AppExe "Gimbo Defragger.exe"
; startet Gimbo ohne die .NET-Variablen des Benutzers (app\starter); alle Verknüpfungen und Starts gehen darüber
#define AppStart "Gimbo Defragger Start.exe"
; Kennung in der Taskleiste, steht auch in StarterLinks.cs
#define AppUserModel "Hiarni.GimboDefragger"
#define RepoUrl "https://github.com/Hiarni/Gimbo-Defragger"

[Setup]
AppId={{6F8941C1-033D-4F16-AFE7-988FF9C15F78}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=Hiarni
AppPublisherURL=https://github.com/Hiarni
AppSupportURL={#RepoUrl}/issues
AppUpdatesURL={#RepoUrl}/releases
AppCopyright=Copyright (c) 2026 Hiarni
VersionInfoVersion={#NumVersion}
VersionInfoDescription={#AppName} Setup
PrivilegesRequired=admin
DefaultDirName={autopf}\{#AppName}
; fest unter Programme: Zeitplan und Autostart starten Gimbo mit Adminrechten nur aus einem Admin-Ordner
DisableDirPage=yes
UsePreviousAppDir=no
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
WizardStyle=modern
SetupIconFile=..\app\src\GimboDefragger.App\Assets\GimboDefragger.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
OutputDir=..\setup-out
OutputBaseFilename=Gimbo-Defragger-Setup
Compression=lzma2/max
SolidCompression=yes
; Restart Manager: Gimbo haelt laufende Laeufe dabei sicher an
CloseApplications=force
RestartApplications=no
ShowLanguageDialog=auto

[Languages]
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#SourceDir}\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\app\starter\bin\GimboStart.exe"; DestDir: "{app}"; DestName: "{#AppStart}"; Flags: ignoreversion
; native DLLs neben der EXE: die installierte Fassung entpackt nichts nach %TEMP%
Source: "{#SourceDir}\*.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourceDir}\runtimes\*"; DestDir: "{app}\runtimes"; Flags: ignoreversion recursesubdirs
Source: "{#SourceDir}\LICENSE.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourceDir}\THIRD-PARTY-NOTICES.txt"; DestDir: "{app}"; Flags: ignoreversion

[InstallDelete]
; Reste eines abgebrochenen Updates aus dem Programm heraus: der erste Start hielte sie fuer den noch offenen Tausch und ersetzte
; die neuen DLLs durch aeltere (runtimes kommt gleich aus [Files] neu)
Type: files; Name: "{app}\{#AppExe}.old"
Type: files; Name: "{app}\{#AppExe}.new"
Type: files; Name: "{app}\*.dll.new"
Type: filesandordirs; Name: "{app}\runtimes"

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppStart}"; IconFilename: "{app}\{#AppExe}"; AppUserModelID: "{#AppUserModel}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppStart}"; IconFilename: "{app}\{#AppExe}"; AppUserModelID: "{#AppUserModel}"; Tasks: desktopicon

[Registry]
; "gimbo-defragger" ueber Win+R und Start-Process
Root: HKLM; Subkey: "SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\gimbo-defragger.exe"; ValueType: string; ValueName: ""; ValueData: "{app}\{#AppStart}"; Flags: uninsdeletekey
Root: HKLM; Subkey: "SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\gimbo-defragger.exe"; ValueType: string; ValueName: "Path"; ValueData: "{app}"

[Run]
; mit den Rechten des Setups starten, als normaler Benutzer kaeme Fehler 740
Filename: "{app}\{#AppStart}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent runascurrentuser

[UninstallRun]
; Aufgaben und Explorer-Menue entfernen, Windows-Optimierung wieder an; Einstellungen bleiben
Filename: "{app}\{#AppStart}"; Parameters: "--deinstallieren"; Flags: runhidden waituntilterminated; RunOnceId: "GimboAufraeumen"

[UninstallDelete]
; Reste eines Updates aus dem Programm heraus
Type: files; Name: "{app}\{#AppExe}.old"
Type: files; Name: "{app}\{#AppExe}.new"
; gesperrte alte Version und abgebrochener Download
Type: files; Name: "{app}\{#AppExe}.old.*"
Type: files; Name: "{app}\.gimbo-update-*"
Type: files; Name: "{app}\.gimbo-schreibtest-*"
; DLLs, die erst ein Update gebracht hat, und ihre Reste
Type: files; Name: "{app}\*.dll"
Type: files; Name: "{app}\*.dll.old"
Type: files; Name: "{app}\*.dll.old.*"
Type: files; Name: "{app}\*.dll.new"
Type: filesandordirs; Name: "{app}\runtimes"

[Code]
var
  OldDir, OldUninst: String;

function InitializeSetup(): Boolean;
var
  Key: String;
begin
  // frueher gewaehlter eigener Ordner und sein Deinstaller: vor dem Ueberschreiben des Uninstall-Eintrags merken
  Key := 'SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{6F8941C1-033D-4F16-AFE7-988FF9C15F78}_is1';
  if not RegQueryStringValue(HKLM64, Key, 'InstallLocation', OldDir) then OldDir := '';
  if not RegQueryStringValue(HKLM64, Key, 'UninstallString', OldUninst) then OldUninst := '';
  // die installierte Fassung stellt den Eintrag auf den Starter um ("...\Gimbo Defragger Start.exe" --uninstaller): der Deinstaller liegt daneben
  if Pos('--uninstaller', OldUninst) > 0 then
    OldUninst := AddBackslash(ExtractFileDir(RemoveQuotes(Trim(Copy(OldUninst, 1, Pos('--uninstaller', OldUninst) - 1))))) + 'unins000.exe'
  else
    OldUninst := RemoveQuotes(OldUninst);
  Result := True;
end;

procedure RegisterExtraCloseApplicationsResources;
begin
  // laeuft die alte Kopie im alten Ordner (Infobereich), sie wie die im neuen Ordner schliessen: sonst bliebe ihre EXE belegt
  // und die neue Version meldete sich nach dem Setup nur bei der alten
  if (OldDir <> '') and (CompareText(RemoveBackslashUnlessRoot(OldDir), RemoveBackslashUnlessRoot(ExpandConstant('{app}'))) <> 0) then
    RegisterExtraCloseApplicationsResource(False, AddBackslash(OldDir) + '{#AppExe}');
end;

// nur unter Programme aufraeumen: anderswo (z. B. direkt unter C:\) darf jedes Konto den Ordner aendern und ihn zwischen zwei
// Loeschschritten auf einen fremden Ordner umlenken, das Setup loeschte dann mit Adminrechten dort
function UnderProgramFiles(const D: String): Boolean;
var
  P: String;
begin
  P := AddBackslash(ExpandConstant('{commonpf}'));
  Result := CompareText(Copy(D, 1, Length(P)), P) = 0;
  if not Result then
  begin
    P := AddBackslash(ExpandConstant('{commonpf32}'));
    Result := CompareText(Copy(D, 1, Length(P)), P) = 0;
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  D: String;
begin
  // alte Kopie dort entfernen: angeheftete Verknuepfungen starteten sie sonst weiter und sie truege unsichere Aufgaben wieder ein.
  // Nur Gimbos eigene Dateien: der Ordner kann mit anderen Programmen geteilt sein (deren unins000 gehoert dann nicht Gimbo)
  if (CurStep <> ssPostInstall) or (OldDir = '') then Exit;
  D := RemoveBackslashUnlessRoot(OldDir);
  if CompareText(D, RemoveBackslashUnlessRoot(ExpandConstant('{app}'))) = 0 then Exit;
  D := AddBackslash(D);
  if not FileExists(D + '{#AppExe}') then Exit;
  if not UnderProgramFiles(D) then
  begin
    if ActiveLanguage = 'de' then
      SuppressibleMsgBox('Gimbo Defragger lag fr' + #$00FC + 'her in ' + #$201E + RemoveBackslash(D) + #$201C + '. Diesen Ordner r' + #$00E4 + 'umt das Setup aus Sicherheitsgr' + #$00FC + 'nden nicht selbst auf (er liegt nicht unter ' + #$201E + 'Programme' + #$201C + '). Bitte die alte Kopie dort selbst l' + #$00F6 + 'schen.', mbInformation, MB_OK, IDOK)
    else
      SuppressibleMsgBox('Gimbo Defragger used to be in ' + #$201C + RemoveBackslash(D) + #$201D + '. For safety, Setup does not clean up this folder itself (it is not under ' + #$201C + 'Program Files' + #$201D + '). Please delete the old copy there yourself.', mbInformation, MB_OK, IDOK);
    Exit;
  end;
  DeleteFile(D + '{#AppExe}');
  DeleteFile(D + '{#AppExe}.old');
  DeleteFile(D + '{#AppExe}.new');
  // den Starter legt Gimbo nach einem Update selbst ab, dazu Reste von Updates
  DeleteFile(D + '{#AppStart}');
  DelTree(D + '.gimbo-update-*', False, True, False);
  DelTree(D + '{#AppExe}.old.*', False, True, False);
  DelTree(D + '.gimbo-schreibtest-*', False, True, False);
  // der Deinstaller aus dem alten Eintrag, nur wenn er wirklich in diesem Ordner liegt
  if (OldUninst <> '') and (CompareText(AddBackslash(ExtractFileDir(OldUninst)), D) = 0) then
  begin
    DeleteFile(OldUninst);
    DeleteFile(ChangeFileExt(OldUninst, '.dat'));
  end;
  // Lizenztexte nur im eigenen Ordner, in einem geteilten koennten sie einem anderen Programm gehoeren
  if CompareText(ExtractFileName(RemoveBackslash(D)), '{#AppName}') = 0 then
  begin
    DeleteFile(D + 'LICENSE.txt');
    DeleteFile(D + 'THIRD-PARTY-NOTICES.txt');
    // DLLs, die ein Update aus dem Programm dorthin gebracht hat
    DelTree(D + '*.dll', False, True, False);
    DelTree(D + '*.dll.old', False, True, False);
    DelTree(D + '*.dll.old.*', False, True, False);
    DelTree(D + '*.dll.new', False, True, False);
    DelTree(D + 'runtimes', True, True, True);
  end;
  RemoveDir(D);
end;
