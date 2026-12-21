; The installer for Robotron: 2084. Robotron2084.Installer.Windows.csproj publishes the game and then compiles this
; script with Inno Setup. See docs/installer.md.

#ifndef GamePublishFolder
  #error Build this script with Robotron2084.Installer.Windows.csproj, which publishes the game first.
#endif

#define GameName "Robotron 2084"
#define GameExe "Robotron2084.exe"
#define GameUrl "https://github.com/ScottTunstall/Robotron2084v2"

; The version is the game's own, from its .csproj, without the last of its four numbers.
#define GameVersion RemoveFileExt(GetVersionNumbersString(GamePublishFolder + "\" + GameExe))

; The .NET version in the game's TargetFramework. The two must be changed together.
#define DotNetMajorVersion "10"
; Microsoft's permanent link to the newest .NET 10 Runtime.
#define DotNetInstallerUrl "https://aka.ms/dotnet/" + DotNetMajorVersion + ".0/dotnet-runtime-win-x64.exe"
#define DotNetDownloadPageUrl "https://dotnet.microsoft.com/download/dotnet/" + DotNetMajorVersion + ".0"

[Setup]
; Windows knows the installed game by this id. If it changes, a new version no longer replaces the old one.
AppId={{27A222C0-0C1B-48EC-BF0C-FDACEE32420B}
AppName={#GameName}
AppVersion={#GameVersion}
AppVerName={#GameName}
AppPublisher=Scott Tunstall
AppPublisherURL={#GameUrl}
AppSupportURL={#GameUrl}
VersionInfoVersion={#GameVersion}
OutputBaseFilename=Robotron2084-Setup-{#GameVersion}

; Setup asks whether to install for one user or for all users. Only all users needs an administrator.
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog

; {autopf} is Program Files for all users, and the user's own programs folder for one user.
DefaultDirName={autopf}\{#GameName}
DisableDirPage=no
DisableProgramGroupPage=yes

ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.14393

DisableWelcomePage=no
WizardStyle=modern dark
WizardImageFile=Images\TitleImage.png
UninstallDisplayIcon={app}\{#GameExe}

Compression=lzma2/max
SolidCompression=yes

[Messages]
; The text of the title screen: its heading, and the words below.
WelcomeLabel1=Welcome to Robotron: 2084
WelcomeLabel2=Save the last human family from the Robotrons.%n%nThis will install [name] on your computer.

[Tasks]
Name: "installdotnet"; Description: "Download and install the .NET {#DotNetMajorVersion} Runtime from Microsoft (about 30 MB)"; GroupDescription: "The game needs .NET {#DotNetMajorVersion}, which is not installed on this computer:"; Check: not IsDotNetInstalled
Name: "desktopicon"; Description: "Create a &desktop shortcut"; GroupDescription: "Shortcuts:"

[Files]
Source: "{#GamePublishFolder}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#GameName}"; Filename: "{app}\{#GameExe}"; WorkingDir: "{app}"
Name: "{autodesktop}\{#GameName}"; Filename: "{app}\{#GameExe}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#GameExe}"; WorkingDir: "{app}"; Description: "Play {#GameName} now"; Flags: nowait postinstall skipifsilent; Check: IsDotNetInstalled

[Code]
const
  DotNetInstallerFileName = 'dotnet-runtime.exe';

var
  DotNetDownloadPage: TDownloadWizardPage;

{ ---- The title screen ---- }

{ Puts the title image across the top of a page, as large as fits in the top half without changing its shape. }
procedure PlaceTitleImage(TitleImage: TBitmapImage; Page: TNewNotebookPage);
var
  ImageWidth, ImageHeight, LargestHeight: Integer;
begin
  ImageWidth := TitleImage.PngImage.Width;
  ImageHeight := TitleImage.PngImage.Height;
  LargestHeight := Page.ClientHeight div 2;

  TitleImage.Anchors := [akLeft, akTop];
  TitleImage.Stretch := True;
  TitleImage.Width := Page.ClientWidth;
  TitleImage.Height := MulDiv(ImageHeight, TitleImage.Width, ImageWidth);
  if TitleImage.Height > LargestHeight then
  begin
    TitleImage.Height := LargestHeight;
    TitleImage.Width := MulDiv(ImageWidth, LargestHeight, ImageHeight);
  end;

  TitleImage.Left := (Page.ClientWidth - TitleImage.Width) div 2;
  TitleImage.Top := 0;
end;

{ Puts a page's heading and text below its title image, across the whole width of the page. }
procedure PlaceTextBelow(TitleImage: TBitmapImage; Heading, BodyText: TNewStaticText; Page: TNewNotebookPage);
var
  Margin: Integer;
begin
  Margin := ScaleX(24);

  Heading.Left := Margin;
  Heading.Top := TitleImage.Top + TitleImage.Height + ScaleY(16);
  Heading.Width := Page.ClientWidth - 2 * Margin;
  WizardForm.AdjustLabelHeight(Heading);

  BodyText.Left := Margin;
  BodyText.Top := Heading.Top + Heading.Height + ScaleY(12);
  BodyText.Width := Heading.Width;
  BodyText.Height := Page.ClientHeight - BodyText.Top;
end;

procedure InitializeWizard;
begin
  PlaceTitleImage(WizardForm.WizardBitmapImage, WizardForm.WelcomePage);
  PlaceTextBelow(WizardForm.WizardBitmapImage, WizardForm.WelcomeLabel1, WizardForm.WelcomeLabel2, WizardForm.WelcomePage);

  WizardForm.WizardBitmapImage2.PngImage := WizardForm.WizardBitmapImage.PngImage;
  PlaceTitleImage(WizardForm.WizardBitmapImage2, WizardForm.FinishedPage);
  PlaceTextBelow(WizardForm.WizardBitmapImage2, WizardForm.FinishedHeadingLabel, WizardForm.FinishedLabel, WizardForm.FinishedPage);
  WizardForm.RunList.Left := WizardForm.FinishedLabel.Left;
  WizardForm.RunList.Width := WizardForm.FinishedLabel.Width;

  DotNetDownloadPage := CreateDownloadPage('Installing .NET {#DotNetMajorVersion}', 'The game needs this before it can run.', nil);
  DotNetDownloadPage.ShowBaseNameInsteadOfUrl := True;
end;

{ ---- .NET ---- }

{ The folder that holds the 64-bit .NET, found the way the game's own .exe finds it. }
function GetDotNetFolder: String;
begin
  if RegQueryStringValue(HKLM32, 'SOFTWARE\dotnet\Setup\InstalledVersions\x64', 'InstallLocation', Result) then
    Exit;

  Result := ExpandConstant('{commonpf64}\dotnet');
  if IsArm64 then
    Result := Result + '\x64';
end;

{ True for a finished release the game can run on: .NET 10 or later. A preview, such as 10.0.0-rc.1, does not count. }
function IsUsableDotNetVersion(const Version: String): Boolean;
var
  MajorVersion: Integer;
begin
  MajorVersion := StrToIntDef(Copy(Version, 1, Pos('.', Version) - 1), 0);
  Result := (Pos('-', Version) = 0) and (MajorVersion >= {#DotNetMajorVersion});
end;

function IsDotNetInstalled: Boolean;
var
  RuntimeFolder: TFindRec;
begin
  Result := False;
  if not FindFirst(AddBackslash(GetDotNetFolder) + 'shared\Microsoft.NETCore.App\*', RuntimeFolder) then
    Exit;

  try
    repeat
      if IsUsableDotNetVersion(RuntimeFolder.Name) then
        Result := True;
    until Result or not FindNext(RuntimeFolder);
  finally
    FindClose(RuntimeFolder);
  end;
end;

{ Downloads and runs Microsoft's installer. Returns what went wrong, or an empty string when .NET is ready to use. }
function InstallDotNet: String;
var
  ExitCode: Integer;
begin
  Result := '';
  DotNetDownloadPage.Clear;
  DotNetDownloadPage.Add('{#DotNetInstallerUrl}', DotNetInstallerFileName, '');
  DotNetDownloadPage.Show;
  try
    try
      DotNetDownloadPage.Download;
      DotNetDownloadPage.SetText('Waiting for the .NET installer to finish...', '');
      if not Exec(ExpandConstant('{tmp}\') + DotNetInstallerFileName, '/install /passive /norestart', '', SW_SHOWNORMAL, ewWaitUntilTerminated, ExitCode) then
        Result := SysErrorMessage(ExitCode)
      else if not IsDotNetInstalled then
        Result := Format('The .NET installer stopped with code %d.', [ExitCode]);
    except
      Result := GetExceptionMessage;
    end;
  finally
    DotNetDownloadPage.Hide;
  end;
end;

{ Asks whether to carry on when the player has chosen not to have .NET installed. }
function ConfirmInstallWithoutDotNet: Boolean;
begin
  Result := SuppressibleMsgBox('The game will not start until .NET {#DotNetMajorVersion} is installed. You can get it later from:' + #13#10#13#10 +
    '{#DotNetDownloadPageUrl}' + #13#10#13#10 + 'Continue without it?', mbConfirmation, MB_YESNO or MB_DEFBUTTON2, IDYES) = IDYES;
end;

{ Installs .NET, and explains what to do when that fails. Returns whether the game can now be installed. }
function TryInstallDotNet: Boolean;
var
  Problem: String;
begin
  Problem := InstallDotNet;
  Result := Problem = '';
  if Result then
    Exit;

  SuppressibleMsgBox('.NET {#DotNetMajorVersion} was not installed.' + #13#10#13#10 + Problem + #13#10#13#10 +
    'Click Install to try again. To install the game without .NET, click Back and clear its box.', mbError, MB_OK, IDOK);
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if IsDotNetInstalled then
    Exit;

  if (CurPageID = wpSelectTasks) and not WizardIsTaskSelected('installdotnet') then
    Result := ConfirmInstallWithoutDotNet;

  if (CurPageID = wpReady) and WizardIsTaskSelected('installdotnet') then
    Result := TryInstallDotNet;
end;
