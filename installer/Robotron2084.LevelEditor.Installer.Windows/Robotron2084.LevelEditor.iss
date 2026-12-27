; The installer for the Robotron 2084 level editor. Robotron2084.LevelEditor.Installer.Windows.csproj publishes the editor
; and then compiles this script with Inno Setup. See docs/installer.md.

#ifndef EditorPublishFolder
  #error Build this script with Robotron2084.LevelEditor.Installer.Windows.csproj, which publishes the editor first.
#endif

#define EditorName "Robotron 2084 Level Editor"
#define EditorExe "Robotron2084.LevelEditor.exe"
#define EditorUrl "https://github.com/ScottTunstall/Robotron2084v2"

; The version is the editor's own, from its .csproj, without the last of its four numbers.
#define EditorVersion RemoveFileExt(GetVersionNumbersString(EditorPublishFolder + "\" + EditorExe))

[Setup]
; Windows knows the installed editor by this id. If it changes, a new version no longer replaces the old one.
AppId={{94B53A40-8A53-4558-A163-E7AF0109E811}
AppName={#EditorName}
AppVersion={#EditorVersion}
AppVerName={#EditorName}
AppPublisher=Scott Tunstall
AppPublisherURL={#EditorUrl}
AppSupportURL={#EditorUrl}
VersionInfoVersion={#EditorVersion}
OutputBaseFilename=Robotron2084-LevelEditor-Setup-{#EditorVersion}

; Setup asks whether to install for one user or for all users. Only all users needs an administrator.
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog

; {autopf} is Program Files for all users, and the user's own programs folder for one user.
DefaultDirName={autopf}\{#EditorName}
DisableDirPage=no
DisableProgramGroupPage=yes

ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.14393

DisableWelcomePage=no
WizardStyle=modern dark
UninstallDisplayIcon={app}\{#EditorExe}

Compression=lzma2/max
SolidCompression=yes

; Offers to install .NET when it is missing. The editor is a WPF program, so it needs the Desktop Runtime.
#define DotNetProgram "level editor"
#define DotNetRuntime "Desktop Runtime"
#define DotNetFrameworkFolder "Microsoft.WindowsDesktop.App"
#define DotNetInstallerName "windowsdesktop-runtime-win-x64.exe"
#define DotNetDownloadSize "60 MB"
#include "..\Shared\DotNet.iss"

[Tasks]
Name: "desktopicon"; Description: "Create a &desktop shortcut"; GroupDescription: "Shortcuts:"

[Files]
Source: "{#EditorPublishFolder}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#EditorName}"; Filename: "{app}\{#EditorExe}"; WorkingDir: "{app}"
Name: "{autodesktop}\{#EditorName}"; Filename: "{app}\{#EditorExe}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#EditorExe}"; WorkingDir: "{app}"; Description: "Start the level editor now"; Flags: nowait postinstall skipifsilent; Check: IsDotNetInstalled
