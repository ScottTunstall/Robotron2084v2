# Developer tools

[Back to the README](../README.md)


**WARNING: THIS PAGE CONTAINS SPOILERS ABOUT THE GAME.**



The developer tools are a port-only page for jumping to any screen in the game and for testing sprites, sounds and speech. They are not part of the original arcade game, and what they offer is subject to change.

## Opening and closing

- Press `F10` from any screen, including in the middle of a game, to open the **DEVELOPER TOOLS** page. It is also a row on the [main menu](main-menu.md). Any sound or speech that was playing, or waiting to play, stops when the page opens.
- On the page, press `F10` again, or the controller's B button, to go back to the title. `Esc` goes back to the page you came from instead, or to the title if you came from a game.
- `Esc` on any screen opened from this page comes back here, with the cursor on the same line. That includes the title pages, the story, the demo and the high score tables.
- The settings, define inputs, sound test and speech test pages also close with `F10`, which takes you back to the developer tools page. The sprite test closes with `F10` as well. On a controller, the B button closes the sprite, sound and speech test pages. The settings and the control definitions are saved on the way out, and the sound test silences the sound board.

## Choosing a page

- `Up` / `Down` (or the controller's pad or left stick) move the cursor, and it wraps at either end of the list. The list is longer than the page, so it scrolls with the cursor.
- `Enter` (or the controller's A button) opens the highlighted page.
- The number keys `1` to `9`, then `0` for the tenth, open a line directly. The lines after the tenth have no number key.

## The pages

| Page | What it shows |
|---|---|
| **NOT AI SLOP** | The screen the program starts on the first time. It goes on to the title page as soon as you press or push anything except ESC, which comes back to this page |
| **MAIN MENU** | The [main menu](main-menu.md), where a game is started and the game style chosen |
| **TITLE PAGE 1** | The title page as the cabinet prints it |
| **TITLE PAGE 2** | The title page with the port's credit |
| **STORY** | The storyline movie |
| **DEMO (SINGLE PLAYER CLASSIC)** | The CLASSIC demo game, with one player |
| **DEMO (TWO PLAYER SIMULTANEOUS, EXTENDED)** | The EXTENDED demo game, with two players together on a wave with doors |
| **HIGH SCORE (CLASSIC)** | The CLASSIC high score table |
| **HIGH SCORE (EXTENDED)** | The EXTENDED high score table |
| **HIGH SCORE (FIREWORKS)** | The EXTENDED high score table as it looks after a game that put a score into it, with fireworks behind it |
| **DEFINE INPUTS** | Where the keys, buttons and sticks are chosen. See [Define inputs](define-inputs.md) |
| **GAME ADJUSTMENT** | The adjustable settings. See [Settings](settings.md). They are saved to `%LocalAppData%\Robotron2084\gameSettings.ini` |
| **SPRITE TEST** | Every sprite, animating as it does in the game |
| **SOUND TEST** | Plays every sound |
| **GORF SPEECH TEST** | Plays the Gorf speech lines |
| **BERZERK SPEECH TEST** | Plays the Berzerk robot's speech lines |
| **GENERAL SPEECH TEST** | Plays the general speech lines: the game's own, which no robot says |

## Sprite test keys

| To do this | Keyboard | Controller |
|---|---|---|
| Choose a sprite | `Up` / `Down` (or `Backspace` / `Enter`) | Shoulder buttons |
| Move 5 sprites at a time | `Page Up` / `Page Down` | Triggers |
| Make the sprite walk or face a way | Hold `Ctrl` with the arrow keys | Left stick or pad |
| Go back to the developer tools page | `F10` | B |

Leave everything alone for 10 seconds, and a sprite that walks in the game walks on from the right.

## Sound test and speech test keys

The sound test and both speech tests play their lines one at a time:

| To do this | Keyboard | Controller |
|---|---|---|
| Play the next one | `Enter`, `Space`, `Right` or `Down` | A, or the left stick or pad right or down |
| Go back one | `Left` or `Up` | Left stick or pad left or up |
| Switch auto-up on and off | `A` | Y |
| Go back to the developer tools page | `F10` | B |

## Starting at a wave

The program can be started straight into a game at any wave, without the menu or the waves before it. It is meant for whoever tests the game, an AI included:

```
Robotron2084.exe --wave 8 --style extended --invincible
```

| Option | What it does |
|---|---|
| `--wave <1-255>` | The wave to start at. The other options need it |
| `--style classic` or `extended` | The game style. Without it, the one chosen on the main menu |
| `--players one`, `alternate` or `simultaneous` | The player mode. Without it, one player. `simultaneous` needs `--style extended` |
| `--invincible` | The players cannot be killed |

A game started this way leaves your settings alone, and keeps its high scores in files of its own. If an option is wrong, the program writes what is wrong to its error output and ends with exit code 2.

## Attract sequence keys

Keys for jumping around the attract sequence are listed in the [technical details](technical/technical-details.md#attract-dev-keys).
