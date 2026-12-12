# PLAYER PROG CHANCE

[Settings](../settings.md)

Chooses how likely it is that a brain turns a player into a prog in the two-player simultaneous game.

| | |
|---|---|
| **Values** | NEVER, UNLIKELY, FIFTY-FIFTY, LIKELY, ALWAYS |
| **Factory value** | NEVER |
| **Origin** | Port only |

## The behaviour

In the arcade a brain that touches the player kills them, and at **NEVER** that is still so. At any other value, in a two-player simultaneous game, a brain that touches a player while the other player is on the field may take them instead:

| PLAYER PROG CHANCE | A brain's touch takes the player |
|---|---|
| NEVER | never: it always kills them |
| UNLIKELY | one time in ten |
| FIFTY-FIFTY | one time in two |
| LIKELY | three times in four |
| ALWAYS | every time |

The page shows FIFTY-FIFTY as FIFTY FIFTY, as its font has no hyphen.

- The brain holds the player beside it and reprograms them, as it does a family member. The player loses a life as soon as they are taken.
- If the reprogramming finishes, the player becomes a prog that looks like them and hunts the other player. The player stays out until their prog is shot, then comes back at once.
- If the other player shoots the held player first, the held player is lost where they stand, leaving a skull, and the shooter scores 1000. The held player comes back at once.
- If the brain is shot first, the held player is lost the same way, leaving a skull, and comes back at once.
- A prog that was a player leaves a skull when it is shot.

A player whose prog is still loose also comes back if the other player is no longer on the field to shoot it.

The setting has no effect in the one-player game, in the two-player alternate game, or while a player cannot be killed.

It is also in `gameSettings.ini` as `playerprogchance`: 0 NEVER, 1 UNLIKELY, 2 FIFTY-FIFTY, 3 LIKELY, 4 ALWAYS.
