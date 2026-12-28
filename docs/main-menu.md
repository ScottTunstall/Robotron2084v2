# The main menu

[Back to the README](../README.md)

The main menu is the page from which a game is started. It shows the "ROBOTRON: 2084" logo from the title page, with five rows below it. Each row has a name on the left and, where it has one, a value on the right.

| Row | Value | What it does |
|---|---|---|
| **GAME STYLE** | CLASSIC or EXTENDED | Chooses which game is played, and with it which player modes there are. The choice is saved as soon as it changes. |
| **PLAYER MODE** | One player, two player alternate, or two player simultaneous (EXTENDED only) | Chooses how the next game is played. `Enter` starts it. |
| **DEFINE INPUTS** | none | Opens the page where the keys, controller buttons and sticks for both players are chosen. See [Define inputs](define-inputs.md). |
| **SETTINGS** | none | Opens the [settings pages](settings.md). |
| **F10 - DEVELOPER TOOLS** | none | Opens the developer tools (attract screens, input definitions, sound test, speech test). |

## Controls

- `Up` / `Down` (or a controller's pad or left stick) move the cursor. The cursor is player 1, who runs up or down to the row you select. The row is selected at once, so there is no need to wait for him. If you press nothing for 5 seconds, he puts his hands on his hips and taps his foot.
- `Left` / `Right` change the value of the row the cursor is on.
- `Enter` (or the controller's A button) does what the row says.
- `F1`, `F2` and `F3` start a one player, two player alternate or two player simultaneous game immediately, without moving the cursor. `F3` does nothing in CLASSIC.
- `F10` opens the developer tools from any screen.
- `Esc` goes back to the page you came from, or to the title page if there is none. It does the same on every page opened from here. When you come back to a page, the cursor is where you left it. On the title page and the rest of the attract sequence `Esc` quits the program, and in a game it pauses.

## Game style

- **CLASSIC** is the arcade game. Wave tables, speeds, timings and behaviour are the original's and are not altered by any option on this page.
- **EXTENDED** adds features the author has written beyond the original. They are kept separate from the arcade logic and are always off in CLASSIC.

CLASSIC is the default.

## Player modes

- **One player.** A single player.
- **Two player alternate.** Two players take turns, as on the arcade cabinet. The game announces which player is up.
- **Two player simultaneous.** EXTENDED only. If it is showing when you switch to CLASSIC, the player mode changes to two player alternate. Both players are on the playfield at once, player 2 in their own colours. Each player scores for their own kills and rescues, and a player's laser cannot hurt the other player. A player who dies comes back after a short wait while the other plays on. A player who runs out of lives drops out, and the game ends when both are out. Both players move on to the next wave together.

## Idle behaviour

If the menu is left alone for 2 minutes it goes back to the title page, and the attract sequence carries on from there.
