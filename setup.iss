[Setup]
AppName=QuickBar 11
AppPublisher=TommyLabs77
AppPublisherURL=https://github.com/TommyLabs77/QuickBar11
AppVersion={#AppVersion}
VersionInfoVersion={#AppVersion}.0
VersionInfoProductVersion={#AppVersion}.0
AppId=QuickBar11
AppMutex=Local\QuickBar11.Single
DefaultDirName={localappdata}\Programs\QuickBar11
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
MinVersion=10.0.22000
OutputDir=dist
OutputBaseFilename=QuickBar11-Setup
UninstallDisplayIcon={app}\QuickBar11.exe
WizardStyle=modern
CloseApplications=yes
LanguageDetectionMethod=uilanguage
UsePreviousLanguage=no
ShowLanguageDialog=yes
[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "norwegian"; MessagesFile: "compiler:Languages\Norwegian.isl"
[Messages]
; Credit the translation source without embedding the maintainer's contact address.
norwegian.TranslatorNote=Norsk oversettelse fra Inno Setup (Norwegian.isl) – https://jrsoftware.org/
[CustomMessages]
english.Launch=Launch QuickBar 11
norwegian.Launch=Start QuickBar 11
[Files]
Source: "dist\QuickBar11.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion
[Icons]
Name: "{userprograms}\QuickBar 11"; Filename: "{app}\QuickBar11.exe"
[Run]
; Create the user-owned directory outside the uninstall log and migrate even in silent installs.
Filename: "{app}\QuickBar11.exe"; Parameters: "--prepare"; Flags: waituntilterminated
Filename: "{app}\QuickBar11.exe"; Description: "{cm:Launch}"; Flags: nowait postinstall skipifsilent
[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueName: "QuickBar11"; Flags: uninsdeletevalue
[UninstallDelete]
Type: files; Name: "{localappdata}\QuickBar11\QuickBarRestore.exe"
