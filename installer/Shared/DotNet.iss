; Offers to download .NET from Microsoft and install it, on a computer that does not have it. An installer's script includes
; this after it has defined:
;   DotNetProgram          what is being installed, such as "game"
;   DotNetRuntime          which of Microsoft's runtimes it needs: "Runtime", or "Desktop Runtime" for a WPF program
;   DotNetFrameworkFolder  the folder that runtime has in .NET's "shared" folder
;   DotNetInstallerName    the name of Microsoft's installer for it
;   DotNetDownloadSize     about how big the download is

; The .NET version in the TargetFramework of the programs. They must be changed together.
#define DotNetMajorVersion "10"
#define DotNetName ".NET " + DotNetMajorVersion + " " + DotNetRuntime
; Microsoft's permanent link to the newest release of that version.
#define DotNetInstallerUrl "https://aka.ms/dotnet/" + DotNetMajorVersion + ".0/" + DotNetInstallerName
#define DotNetDownloadPageUrl "https://dotnet.microsoft.com/download/dotnet/" + DotNetMajorVersion + ".0"

[Tasks]
Name: "installdotnet"; Description: "Download and install the {#DotNetName} from Microsoft (about {#DotNetDownloadSize})"; GroupDescription: "The {#DotNetProgram} needs the {#DotNetName}, which is not installed on this computer:"; Check: not IsDotNetInstalled

[Code]
const
  DotNetInstallerFileName = 'dotnet-runtime.exe';

var
  DotNetDownloadPage: TDownloadWizardPage;

{ Runs as well as any InitializeWizard in the installer's own script. }
<event('InitializeWizard')>
procedure CreateDotNetDownloadPage;
begin
  DotNetDownloadPage := CreateDownloadPage('Installing the {#DotNetName}', 'The {#DotNetProgram} needs this before it can run.', nil);
  DotNetDownloadPage.ShowBaseNameInsteadOfUrl := True;
end;

{ The folder that holds the 64-bit .NET, found the way the program's own .exe finds it. }
function GetDotNetFolder: String;
begin
  if RegQueryStringValue(HKLM32, 'SOFTWARE\dotnet\Setup\InstalledVersions\x64', 'InstallLocation', Result) then
    Exit;

  Result := ExpandConstant('{commonpf64}\dotnet');
  if IsArm64 then
    Result := Result + '\x64';
end;

{ True for a finished release the program can run on: this version of .NET or later. A preview, such as 10.0.0-rc.1, does not count. }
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
  if not FindFirst(AddBackslash(GetDotNetFolder) + 'shared\{#DotNetFrameworkFolder}\*', RuntimeFolder) then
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

{ Asks whether to carry on when the user has chosen not to have .NET installed. }
function ConfirmInstallWithoutDotNet: Boolean;
begin
  Result := SuppressibleMsgBox('The {#DotNetProgram} will not start until the {#DotNetName} is installed. You can get it later from:' + #13#10#13#10 +
    '{#DotNetDownloadPageUrl}' + #13#10#13#10 + 'Continue without it?', mbConfirmation, MB_YESNO or MB_DEFBUTTON2, IDYES) = IDYES;
end;

{ Installs .NET, and explains what to do when that fails. Returns whether the program can now be installed. }
function TryInstallDotNet: Boolean;
var
  Problem: String;
begin
  Problem := InstallDotNet;
  Result := Problem = '';
  if Result then
    Exit;

  SuppressibleMsgBox('The {#DotNetName} was not installed.' + #13#10#13#10 + Problem + #13#10#13#10 +
    'Click Install to try again. To install the {#DotNetProgram} without .NET, click Back and clear its box.', mbError, MB_OK, IDOK);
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
