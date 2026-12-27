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

; Offers to install .NET when it is missing.
#define DotNetProgram "game"
#define DotNetRuntime "Runtime"
#define DotNetFrameworkFolder "Microsoft.NETCore.App"
#define DotNetInstallerName "dotnet-runtime-win-x64.exe"
#define DotNetDownloadSize "30 MB"
#include "..\Shared\DotNet.iss"

[Tasks]
Name: "desktopicon"; Description: "Create a &desktop shortcut"; GroupDescription: "Shortcuts:"

[Files]
Source: "{#GamePublishFolder}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#GameName}"; Filename: "{app}\{#GameExe}"; WorkingDir: "{app}"
Name: "{autodesktop}\{#GameName}"; Filename: "{app}\{#GameExe}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#GameExe}"; WorkingDir: "{app}"; Description: "Play {#GameName} now"; Flags: nowait postinstall skipifsilent; Check: IsDotNetInstalled

[Code]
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
end;
