# Settings

[Back to the README](../README.md) · [Main menu](main-menu.md)

The settings page is the arcade cabinet's **GAME ADJUSTMENT** page in this game's own presentation. Open it from the [main menu](main-menu.md) or from [Developer tools](developer-tools.md).

The arcade's rows that change how a game plays are included on the **GAME SETTINGS** sub page, in the arcade's order, with the arcade's own ranges and factory values. The coin and pricing rows are omitted because the game has no coin handling.

The rows specific to this port are three switches for behaviours that the arcade always has (worth reading about if you are interested in how the original works), a row for the two-player simultaneous game, four volume controls and the attract sound switch. The three switches and the two-player row are on **GAME SETTINGS** too, and the volumes and the attract sound switch are on a second sub page, **SOUND SETTINGS**.

## GAME ADJUSTMENT

| Row | Values | Factory value | Origin |
|---|---|---|---|
| GAME SETTINGS | opens the sub page | | Port only |
| SOUND SETTINGS | opens the sub page | | Port only |
| [RESTORE FACTORY SETTINGS](settings/restore-factory-settings.md) | NO / YES | NO | Arcade |
| [HIGH SCORE TABLE RESET](settings/high-score-table-reset.md) | NO / YES | NO | Arcade |

## GAME SETTINGS

| Setting | Values | Factory value | Origin |
|---|---|---|---|
| [EXTRA MAN EVERY](settings/extra-man-every.md) | none, 20000, 25000, 30000, 50000 | 25000 | Arcade |
| [TURNS PER PLAYER](settings/turns-per-player.md) | 1 to 20 | 3 | Arcade |
| [DIFFICULTY OF PLAY](settings/difficulty-of-play.md) | 0 to 10 | 3 | Arcade |
| [BOZO MODE](settings/bozo-mode.md) | ON / OFF | ON | Arcade behaviour, switchable |
| [BRAINS CHASE MIKEY BUG](settings/brains-chase-mikey-bug.md) | ON / OFF | ON | Arcade behaviour, switchable |
| [TANK SHELL BUG](settings/tank-shell-bug.md) | ON / OFF | ON | Arcade behaviour, switchable |
| [PLAYER PROG CHANCE](settings/player-prog-chance.md) | NEVER, UNLIKELY, FIFTY-FIFTY, LIKELY, ALWAYS | NEVER | Port only |

## SOUND SETTINGS

| Setting | Values | Factory value | Origin |
|---|---|---|---|
| [MASTER VOLUME](settings/volumes.md) | 0 to 10 | 10 | Port only |
| [GAME EFFECTS VOLUME](settings/volumes.md) | 0 to 10 | 3 | Port only |
| [BERZERK SPEECH VOLUME](settings/volumes.md) | 0 to 10 | 10 | Port only |
| [GORF SPEECH VOLUME](settings/volumes.md) | 0 to 10 | 10 | Port only |
| [GENERAL SPEECH VOLUME](settings/volumes.md) | 0 to 10 | 10 | Port only |
| [ATTRACT MODE SOUND](settings/attract-mode-sound.md) | ON / OFF | ON | Port only |

## Controls

- `Up` / `Down` select a row.
- `Enter` edits the row: it switches an ON/OFF row over, moves a number on to its next value (going round to the first after the last), opens a sub page, or performs an action row once it reads `YES`. On a volume it plays a sample.
- `Left` / `Right` step a value down or up. They are the way to change a volume.
- `Esc` goes back to the page you came from. Every change has already been saved.
- `F10` saves and returns: from a sub page to GAME ADJUSTMENT, and from GAME ADJUSTMENT to the developer tools.

## Where settings are stored

Settings are saved to `%LocalAppData%\Robotron2084\gameSettings.ini`. The file can be edited by hand and is read when the game starts. Control definitions are kept separately in `controls.ini`.

The NOT AI SLOP page is shown only the first time the game starts. Once you leave it, `nevershownotaisloppageagain=1` is saved in the file. Change it to 0 to see the page at the next start.

## A note on accuracy

The factory values reproduce the arcade as it shipped. They are used when there is no settings file. Changing a setting moves the game away from the original, with one qualification: a value chosen within the arcade's own range (for example DIFFICULTY OF PLAY) behaves as the original ROM would behave at that value.
