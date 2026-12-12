# Robotron: 2084 — a from-source port in MonoGame

<img width="1916" height="1200" alt="title page 1" src="https://github.com/user-attachments/assets/ad77ae6d-e5de-407f-a417-c2a1043a598c" />

## About this project

Next to GORF, Robotron: 2084 is my favourite arcade game of all time. Thanks to the advent of AI coding, I thought I'd create something I always dreamt of: my own version.

I wanted to extend the original game with new gameplay elements and surprises. My roadmap isn't set in stone, but I'm aiming for:

1. New gameplay modes (incl. 2 player simultaneous)
2. New robots
3. Extras that make the player smile

### Arcade accuracy

**I have an advantage most other developers don't** - I know how the original game works internally, at a very low level. I reverse engineered the Robotron: 2084 Blue Label Arcade ROM back in 2014.

- **CLASSIC mode** should be quite arcade accurate.
- **EXTENDED mode** - anything goes.

### Is this AI slop?

Oh yes: in case you think this is AI slop, check my [coding standards](docs/coding-standards.md) and my [code review documents](docs/code-review/). I keep hands on in the code and review it myself. I **aggressively refactor** the code I deem unacceptable.

## Quick start

### Build and run

1. If you haven't already, install the [.NET 10 SDK](https://dotnet.microsoft.com/download).
2. Open the solution with VS Code or Visual Studio 2026, then run.

> **I will be creating an installer for this game soon, when I feel it's ready to release.**

### Start a game

1. From any title or attract page, press `Enter` or press a fire/start button to open the [main menu](docs/main-menu.md).
2. Use `Up` / `Down` to select **PLAYER MODE**, then `Left` / `Right` to choose one player, two player alternate, or two player simultaneous.
3. Optionally, use `Up` / `Down` to select **GAME STYLE**, then `Left` / `Right` to switch between gameplay modes:
   - `CLASSIC` gives you the original Robotron 2084.
   - `EXTENDED`? Well, find out for yourself.
4. To start the game, select **PLAYER MODE** again, then press `Enter`. Alternatively, use the shortcut keys:
   - `F1` for one player
   - `F2` for two player alternate
   - `F3` for two player simultaneous

   The simultaneous mode is offered but is not fully implemented yet.

### Play

- `WASD` moves.
- `IJKL` aims and fires.
- `P` pauses and `Esc` quits.

The keys, buttons and sticks can be changed on the [Define inputs](docs/define-inputs.md) page, which is a row on the [main menu](docs/main-menu.md).

## Menus and settings

| Page | What it covers |
|---|---|
| [Main menu](docs/main-menu.md) | Starting a game, the player modes, the game style and the other menu rows |
| [Define inputs](docs/define-inputs.md) | Choosing the keys, controller buttons and sticks for both players |
| [Settings](docs/settings.md) | Every adjustable setting, with a page for each one explaining what it does |

## Shortcut keys (subject to change)

| Key | Where it takes you |
|---|---|
| `F1` | Starts a one player game |
| `F2` | Starts a two player game, players taking turns |
| `F3` | Starts a two player simultaneous game (not fully implemented yet) |
| `F10` | Opens the **DEVELOPER TOOLS** page from any screen, including mid-game. Press `F10` again to go back to the title |

`F1` to `F3` work from the main menu and every attract screen.

The **DEVELOPER TOOLS** page lists:

- the main menu, the story and the high scores
- [Define inputs](docs/define-inputs.md)
- game adjustment (the [settings](docs/settings.md))
- sprite test
- sound test
- Gorf and Berzerk speech tests

`F10` also leaves the settings, define inputs, sound test and speech test pages, saving your settings on the way out.

Keys for jumping around the attract sequence are listed in the
[technical details](docs/technical/technical-details.md#attract-dev-keys).

## Technical details

How the port is built, how it was checked against the original, the decode log and
the repository layout are on a separate page:
[Technical details](docs/technical/technical-details.md).

## Credits

(Claude generated these. It wrote a lot of crap about rights etc. NOT impressed, Anthropic)

**Robotron: 2084** was designed by Eugene Jarvis and Larry DeMar (Vid Kidz) and
released by **Williams Electronics in 1982**. This repository is not affiliated with or endorsed by the rights
holders - although Eugene and Larry are aware I reverse engineered the original game ROMs. The ROM image and the original source listings are **not** distributed here;
you need your own copy of the ROM to regenerate assets.

