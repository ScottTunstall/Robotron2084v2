# Developer tools

[Back to the README](../README.md)


**WARNING: THIS PAGE CONTAINS SPOILERS ABOUT THE GAME.**



The developer tools are a port-only page for jumping to any screen in the game and for testing sprites, sounds and speech. They are not part of the original arcade game, and what they offer is subject to change.

## Opening and closing

- Press `F10` from any screen, including in the middle of a game, to open the **DEVELOPER TOOLS** page. It is also a row on the [main menu](main-menu.md). Any sound or speech that was playing, or waiting to play, stops when the page opens.
- On the page, press `F10` again to go back to the title.
- The settings, define inputs, sound test and speech test pages also close with `F10`, which takes you back to the developer tools page. The settings and the control definitions are saved on the way out, and the sound test silences the sound board.

## Choosing a page

- `Up` / `Down` (or the controller's pad) move the cursor, and it wraps at either end of the list.
- `Enter` (or the controller's A button) opens the highlighted page.
- The number keys `1` to `9`, then `0` for the tenth, open a line directly. The lines after the tenth have no number key.

## The pages

| Page | What it shows |
|---|---|
| **MAIN MENU** | The [main menu](main-menu.md), where a game is started and the game style chosen |
| **TITLE PAGE 1** | The title page as the cabinet prints it |
| **TITLE PAGE 2** | The title page with the port's credit |
| **STORY** | The storyline movie |
| **DEMO** | The demo game |
| **HIGH SCORE (CLASSIC)** | The CLASSIC high score table |
| **HIGH SCORE (EXTENDED)** | The EXTENDED high score table |
| **HIGH SCORE (FIREWORKS)** | The EXTENDED high score table as it looks after a game that put a score into it, with fireworks behind it |
| **DEFINE INPUTS** | Where the keys, buttons and sticks are chosen. See [Define inputs](define-inputs.md) |
| **GAME ADJUSTMENT** | The adjustable settings. See [Settings](settings.md). They are saved to `%LocalAppData%\Robotron2084\gameSettings.ini` |
| **SPRITE TEST** | Every sprite, animating as it does in the game |
| **SOUND TEST** | Plays every sound |
| **GORF SPEECH TEST** | Plays the Gorf speech lines |
| **BERZERK SPEECH TEST** | Plays the Berzerk robot's speech lines |

## Sprite test keys

- `Enter` moves to the next sprite and `Backspace` to the previous one.
- `Page Down` and `Page Up` move a page at a time.
- The arrow keys move the sprite around the screen.
- On a controller, the shoulder buttons step one sprite and the triggers step a page.

## Sound test and speech test keys

The sound test and both speech tests play their lines one at a time:

- `Enter`, `Space`, `Right` or `Down` play the next one.
- `Left` or `Up` go back.
- `A` switches auto-up on and off.

## Attract sequence keys

Keys for jumping around the attract sequence are listed in the [technical details](technical/technical-details.md#attract-dev-keys).
