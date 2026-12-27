# The Windows installers

There are two, and neither needs the other: [the game's](#build-it), and [the level editor's](#the-level-editors-installer).

## The game's installer

`installer/Robotron2084.Installer.Windows` builds one setup program that installs the game on Windows (64-bit, Windows 10 or later).

There is no Linux installer yet. The plan is a Flatpak, in a project of its own beside this one: `Robotron2084.Installer.Linux`.

## Build it

```
dotnet build installer/Robotron2084.Installer.Windows -c Release
```

The setup program is `installer/Robotron2084.Installer.Windows/bin/Release/Robotron2084-Setup-<version>.exe`. The build publishes
the game itself, and gets the Inno Setup compiler from NuGet, so nothing else has to be installed first.

Building the whole solution in the Release configuration builds the installer too. A Debug build leaves it out, to stay quick.

## Change it

| To change | Edit |
|---|---|
| The title screen's image | Replace `Images/TitleImage.png`. Any size or shape works: it is shrunk to fit the top half of the page. A wide image about 1200 pixels across fills the page best. It must be a PNG |
| The title screen's text | `WelcomeLabel1` (the heading) and `WelcomeLabel2` (the words below) in `Robotron2084.iss`. `%n` starts a new line |
| The version number | `<Version>` in `src/Robotron2084/Robotron2084.csproj`. The installer reads it from the built game. Without one it is 1.0.0 |
| The .NET version | `DotNetMajorVersion` in `installer/Shared/DotNet.iss`, together with the `<TargetFramework>` of the game and of the level editor. Both installers use that file to offer .NET |

Do not change `AppId`. Windows uses it to see that a new version replaces the old one.

## What the player sees

1. **Who to install for:** only them, or all users. All users needs an administrator.
2. **The title screen.**
3. **Where to install.** The usual folder is `Program Files\Robotron 2084` for all users, or
   `%LocalAppData%\Programs\Robotron 2084` for one user.
4. **Extra tasks:** a desktop shortcut, and .NET 10 if it is missing.
5. **Install**, then an offer to play.

Uninstalling leaves the player's settings and high scores in `%LocalAppData%\Robotron2084`.

## .NET

The offer appears only when the computer has no 64-bit .NET Runtime of version 10 or later. A later version counts because
the game can run on it (`RollForward` in its `.csproj`). The installer downloads the newest .NET 10 Runtime from Microsoft
and runs it. Windows asks for an administrator at that point, even when the game is being installed for one user, because
Microsoft's installer always installs for the whole computer.

A player who turns the offer down is warned that the game will not start without .NET, and can carry on.

## Install without the wizard

`Robotron2084-Setup-<version>.exe /VERYSILENT /CURRENTUSER` installs with the usual choices. Use `/ALLUSERS` for all users,
`/DIR="..."` for the folder and `/TASKS="desktopicon"` to choose the extra tasks.

## The level editor's installer

`installer/Robotron2084.LevelEditor.Installer.Windows` builds a setup program for the [level editor](level-editor.md) alone:

```
dotnet build installer/Robotron2084.LevelEditor.Installer.Windows -c Release
```

The setup program is `installer/Robotron2084.LevelEditor.Installer.Windows/bin/Release/Robotron2084-LevelEditor-Setup-<version>.exe`.
A Release build of the whole solution builds it too.

- **It is standalone:** it needs neither the game nor the game's installer.
- **.NET is not in it**, which keeps it small (about 2.5 MB). When the computer has no .NET 10 Desktop Runtime or later, setup offers
  to download it from Microsoft (about 60 MB) and install it, as the game's installer does. A computer with only the plain Runtime
  that the game uses gets the offer too, because the editor's window needs the Desktop one.
- **It works as the game's installer does** in the other ways: who to install for, where to install, a desktop shortcut, and
  `/VERYSILENT` to install without the wizard. The usual folder is `Robotron 2084 Level Editor`.
- **The game is not in it.** The editor needs a folder of wave tables to open, and those come with the game.
- **The version** is `<Version>` in `tools/Robotron2084.LevelEditor/Robotron2084.LevelEditor.csproj`. Without one it is 1.0.0.
- **Do not change `AppId`** in `Robotron2084.LevelEditor.iss`, for the reason given above. It is not the game's.
