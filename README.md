# Robotron: 2084 — a from-source port in MonoGame

<img width="1916" height="1200" alt="title page 1" src="https://github.com/user-attachments/assets/ad77ae6d-e5de-407f-a417-c2a1043a598c" />

## About this project

Next to GORF, Robotron: 2084 is my favourite arcade game of all time.

Thanks to the advent of AI coding, I thought I'd create something I always dreamt of: my own version. 

I wanted to extend the original game but add new gameplay elements and surprises. 

My roadmap isn't set in stone, but I'm aiming for:

1. New gameplay modes (incl 2 player simultaneous)
2. New robots
3. Extras that make the player smile


**I have an advantage most other developers don't** - I know how the original game works internally, at a very low level. I reverse engineered the Robotron: 2084 Blue Label Arcade ROM back in 2014.

So, if anything, the game (in CLASSIC mode) should be quite arcade accurate. In EXTENDED mode - anything goes.


Oh yes: in case you think this is AI slop, you might want to check my [coding standards](docs/coding-standards.md) and my [code review documents](docs/code-review/). I keep hands on in the code and review it myself. I **aggressively refactor** the code I deem unacceptable.


## Quick start

1. If you haven't already, install the [.NET 10 SDK](https://dotnet.microsoft.com/download).
2. Open the solution with VS Code or Visual Studio 2026, then run.  **I will be creating an installer for this game soon, when I feel its ready to release.**
3. From any title or attract page, press `Enter` or press a fire/start button to open the [main menu](docs/main-menu.md).
4. On the menu, use `Up` / `Down` to select **PLAYER MODE** and `Left` / `Right` to choose one player, two player alternate, or two player simultaneous. 
5. Optionally, use 'Up' / 'Down' to select **GAME STYLE** then `Left` / `Right` if you want to switch between `CLASSIC` and `EXTENDED` gameplay mode.
   - CLASSIC gives you Original Robotron 2084.
   - EXTENDED? Well find out for yourself.
7. To start the game. select **PLAYER MODE** again, then press ENTER. Alternatively you can use shortcut keys: `F1` for one player, `F2` for two player alternate, or `F3` for two player simultaneous. The simultaneous mode is offered but is not fully implemented yet.
8. Play:
   - `WASD` moves.
   - `IJKL` aims and fires. You can change the controls on the [Define inputs](docs/define-inputs.md) page.
   - `P` pauses and `Esc` quits.

The keys, buttons and sticks can be changed on the [Define inputs](docs/define-inputs.md) page,
which is a row on the [main menu](docs/main-menu.md) 


## Menus and settings

| Page | What it covers |
|---|---|
| [Main menu](docs/main-menu.md) | Starting a game, the player modes, the game style and the other menu rows |
| [Define inputs](docs/define-inputs.md) | Choosing the keys, controller buttons and sticks for both players |
| [Settings](docs/settings.md) | Every adjustable setting, with a page for each one explaining what it does |

The settings that reproduce arcade secrets and bugs have their own pages:

**WARNING: READING THESE PAGES MAY SPOIL YOUR ENJOYMENT OF THE GAME** 

- [Bozo mode](docs/settings/bozo-mode.md),
- [Brain bug](docs/settings/brains-chase-mikey-bug.md) and
- [Tank bug](docs/settings/tank-shell-bug.md).

## Controls



**Screens and function keys (SUBJECT TO CHANGE AS USED FOR DEVELOPMENT):**

- The [main menu](docs/main-menu.md) starts a game and chooses the game style.
- `F5` opens the [settings](docs/settings.md), which are saved to `%LocalAppData%\Robotron2084\gameSettings.ini`.
- `F4` sound test and `F6` speech test play every sound or speech line one at a time
  (`Enter`, `Space`, `Right` or `Down` advance, `Left` or `Up` go back, `A` is auto-up).
- `F10` opens the developer tools: the attract screens, [`DEFINE INPUTS`](docs/define-inputs.md), `GAME ADJUSTMENT`,
  `SOUND TEST` and `SPEECH TEST`.
- `F1` to `F6` work from every attract screen, and `F10` from every screen.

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

