; Gimbo Defragger - Setup (Inno Setup 6)
; Gebaut im GitHub-Workflow nach "dotnet publish":
;   iscc /DAppVersion=2.2.0 /DSourceDir=..\publish installer\GimboDefragger.iss
; Ergebnis: setup-out\Gimbo-Defragger-Setup.exe (der Workflow benennt sie mit Version um).
; Die AppId ist fest: sie steht auch in app\src\GimboDefragger.App\Services\InstallInfo.cs und im winget-Manifest (ProductCode).

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\publish"
#endif
#define AppName "Gimbo Defragger"
#define AppExe "Gimbo Defragger.exe"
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
VersionInfoVersion={#AppVersion}
VersionInfoDescription={#AppName} Setup
; Gimbo braucht ohnehin Administratorrechte: fuer alle Benutzer nach "Programme"
PrivilegesRequired=admin
DefaultDirName={autopf}\{#AppName}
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
; Laeuft Gimbo noch (z. B. im Infobereich bei "winget upgrade"), schliesst Setup es ueber den Restart Manager:
; Gimbo haelt dabei laufende Laeufe sicher an (wie beim Abmelden)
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
Source: "{#SourceDir}\LICENSE.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourceDir}\THIRD-PARTY-NOTICES.txt"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Registry]
; "gimbo-defragger" ueber Win+R und Start-Process (wie frueher der Befehl aus dem portablen winget-Paket)
Root: HKLM; Subkey: "SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\gimbo-defragger.exe"; ValueType: string; ValueName: ""; ValueData: "{app}\{#AppExe}"; Flags: uninsdeletekey
Root: HKLM; Subkey: "SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\gimbo-defragger.exe"; ValueType: string; ValueName: "Path"; ValueData: "{app}"

[Run]
; Gimbo verlangt Administratorrechte: mit den Rechten des Setups starten. Als urspruenglicher Benutzer (Vorgabe bei
; postinstall) scheiterte der Start mit Fehler 740 ("Der angeforderte Vorgang erfordert erhoehte Rechte").
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent runascurrentuser

[UninstallRun]
; laufendes Gimbo sicher beenden, Aufgaben (Zeitplan, Autostart, Fortsetzen) und Explorer-Menue entfernen,
; Laufwerksoptimierung von Windows wieder einschalten. Einstellungen und Verlauf bleiben.
Filename: "{app}\{#AppExe}"; Parameters: "--deinstallieren"; Flags: runhidden waituntilterminated; RunOnceId: "GimboAufraeumen"

[UninstallDelete]
; Reste eines Updates aus dem Programm heraus
Type: files; Name: "{app}\{#AppExe}.old"
Type: files; Name: "{app}\{#AppExe}.new"
