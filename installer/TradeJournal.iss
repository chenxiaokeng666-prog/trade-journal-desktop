; Inno Setup script. Built in release.yml:
;   ISCC /DAppVersion=1.0.0 /DSourceDir=<publish folder> installer\TradeJournal.iss
; Per-user install (no admin rights), Start menu shortcut, optional desktop icon, uninstaller.
; The journal folder in %LOCALAPPDATA%\TradeJournal is left alone on uninstall: it holds your trades.

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\publish"
#endif

[Setup]
AppId={{6A3C2E58-8C1B-4B7E-9E5B-7D1E4F0C2A91}
AppName=Trade Journal
AppVersion={#AppVersion}
AppPublisher=Stanišić (stanisic-dev)
AppPublisherURL=https://github.com/stanisic-dev/trade-journal-desktop
DefaultDirName={localappdata}\Programs\TradeJournal
DefaultGroupName=Trade Journal
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputBaseFilename=TradeJournal-{#AppVersion}-setup
SetupIconFile=..\src\TradeJournal.App\Assets\app.ico
UninstallDisplayIcon={app}\TradeJournal.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
LicenseFile=..\LICENSE

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked

[Files]
Source: "{#SourceDir}\TradeJournal.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\Trade Journal"; Filename: "{app}\TradeJournal.exe"
Name: "{autodesktop}\Trade Journal"; Filename: "{app}\TradeJournal.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\TradeJournal.exe"; Description: "Start Trade Journal"; Flags: nowait postinstall skipifsilent
