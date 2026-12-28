# Technical details

[Back to the README](../../README.md)

**WARNING: THIS PAGE CONTAINS SPOILERS THAT MAY RUIN YOUR ENJOYMENT OF THE GAME MODES.**

This page is for readers who want to know how the port is built and how it was verified against the original.

## Two game styles

The game has two styles, chosen on the [main menu](../main-menu.md) and saved as soon as the choice changes (`GameStyle`, `src/Robotron2084/Session/Models/GameStyle.cs`).

| | CLASSIC (the default) | EXTENDED |
|---|---|---|
| **What it is** | The arcade game, with the one addition that two players can also play at the same time (not fully built yet) | The same game with the author's own changes worked out on top |
| **Arcade accuracy** | Everything in [the rules below](#what-port-means-here) applies. Wave tables, speeds, timings and behaviour are the original's | The classic wave is generated first and left as it is, then the author's settings are applied to a copy of it |
| **Berzerk robot's speech** | Never | On a wave with grunts and no brains or quarks. Also says "INTRUDER ALERT INTRUDER ALERT" once per game, and a line when a player is killed |
| **Gorf's speech** | Never | Off on every wave, for now |
| **Game start** | Plays the arcade's start sound | Starts without it, so nothing plays over the Berzerk robot's speech |
| **High score table** | Its own table, kept in `%LocalAppData%\Robotron2084\highscores.json`, on a page titled "CLASSIC MODE", starting with the arcade's top entry, WILLY ELKTRIX | Its own table, kept in `highscores-extended.json` beside it, on a page titled "EXTENDED MODE", starting with SCOTTY T as the top entry, with fireworks behind the table when it comes up after a game that put a score into it |

The EXTENDED changes are kept separate from the arcade logic: a CLASSIC game never reaches them (`WaveTableReader.ReadWave` returns the arcade's wave untouched for CLASSIC), so nothing in EXTENDED can disturb the arcade behaviour that the ROM tests pin down.

Each style keeps its own high score table, and a game's scores go only into the table of the style it was played in. After a game, that table's page is shown; the attract cycle shows the CLASSIC table and then the EXTENDED one. In both styles, a score that beats the top score opens the initials page to the sound board's crowd roar, which the arcade only ever plays as a coin sound. The tables' code knows nothing of game styles: `HighScorePages` (`src/Robotron2084/States/Attract/HighScorePages.cs`) is the one place that pairs a style with its file and page title.

Some entities and screens are port-only whatever the style, such as the Berzerk robot and Gorf, the speech voice and the test pages. See [Port-only features](#port-only-features).

## What "port" means here

The rules the project follows, developed over more than 150 documented decode rounds:

- **The arcade is the standard.** *"Don't cut corners unless it's ABSOLUTELY something impossible."* No stand-in art and no "good enough" behaviour while the real one can still be recovered. If a playtest disagrees with the ROM, the decode is wrong, so the search continues. That rule found the shader bug behind a black robot trail, the font that was mirrored inside every byte, four separate explosion errors and the spheroid's missing animation frame.
- **Source hierarchy.** The original 1982 6809 listings are the authority for *semantics*. The author's annotated 6809 disassembly (`asm/robomame.asm`, the blue-label R5 build, committed in this repository) is a guide for locating code in the released build and for byte-level data. Its comments are leads, and at least one of them is wrong. Sprite and table bytes come from the verified ROM image, at the offsets the author's sprite editor supplies.
- **Model the game, not the hardware.** There is no blitter, DMA behaviour, beam tracking, watchdog, 4bpp screen RAM, coin door or self-test mode. The visible consequences of the hardware (colour cycling, the palettes, the partial-blit effects) are re-created with ordinary effects.
- **Two deviations, both documented:** the human family walks at 16 ROM frames a step instead of the original's 8, and humans are never placed on top of an electrode. Everything else is intended to be the arcade's behaviour.

## What is in the box (CLASSIC)

These are the arcade features the port reproduces.

| | |
|---|---|
| **Playfield** | The arcade's 304×256 screen drawn at exactly two port pixels per arcade pixel, centred on a 640×512 canvas (a 320×256 layout), so the playfield is always the arcade's own 272×210 whatever the resolution; shown in a window at the largest whole multiple that fits the desktop (not resizable), or scaled to fit the monitor in full screen, less the empty rows at the top and bottom, which is how a Release build starts, 16-colour palette, ROM wave tables, 50 fps ROM pacing on an exact-6ths tick clock |
| **Robots** | Grunts (with the kill-driven speed ramp), hulks, spheroids that pulse, give birth to enforcers and then flee sideways, quarks that drop tanks, tanks and their shells, brains that reprogram humans into progs, cruise missiles, electrodes/posts, sparks |
| **Humans** | Mommy, Daddy and Mikey, walking their ROM cadence, rescued or lost for score, and converted into progs when a brain catches them |
| **Effects** | The three-engine strip explosion (rows, columns, diagonal chevron), the wave-start materialisation, the wave-complete colour-cycling tunnel, the score bursts, the player's own `PDTHV` flash-and-fade |
| **Presentation** | The arcade HUD (score layout, blanked leading zeros, the mini-man spare lives, "<n> WAVE"), arcade font glyphs, 1- and 2-player alternating games with the ROM's turn-passing and "PLAYER n" announcement |
| **Attract** | The arcade's whole attract sequence, driven by its own script: the title screen, then the story movie (the 2084 text crawl, the hero, the family and their name popups, the grunts, the hulk, the spheroid/tank/enforcer scene with a human reprogrammed into a prog, and the score posts, about 96 s), then the machine's demo game. Both script interpreters run the ROM's own bytes. Each page waits until the page before it is done, however long that takes (in the arcade's own timing the waits change nothing, and a test checks it frame for frame) |
| **Sound** | The ROM's priority sound sequencer (`$D3C7`/`$D3E0`) and its tables drive a native C# sound board, ported routine by routine from the sound ROM's own source (`VSNDRM3.SRC`: the wave table synth, square wave, noise, radio, hyper and scream routines) and timed in the board's clock cycles. It matches the real ROM change for change, needs no ROM, and plays through MonoGame on Windows and Linux. Sounds are placed in stereo by their maker's position |
| **Game adjustment** | The cabinet's service-mode GAME ADJUSTMENT page (minus its coin/pricing rows), reached from the main menu's SETTINGS row and from the [developer tools](../developer-tools.md): extra-man score, turns per player, difficulty of play (the ROM's own `$2C20` wave-table scaling) and the factory/high-score resets, plus a port-only attract-sound switch, switches for three arcade behaviours (Bozo mode and two bugs), the port-only player prog chance for the two-player simultaneous game, and the volume controls. See [Settings](../settings.md) |

**Deliberately absent:** the self-test and bookkeeping screens, coin counting and the pricing rows of the adjustment page (its gameplay rows are built), and the marquee art claim (author asset pending).

## Port-only features

Not in the arcade game. The first group is in neither style's arcade logic; the second is EXTENDED only (see [Two game styles](#two-game-styles)).

- **Speech.** The arcade has no speech chip, so a voice separate from the sound board plays the lines in `Content/Speech/` (Berzerk and Gorf, built by the content pipeline). A line is never cut off by a sound effect or by the next line; sound effects still cut each other off, as on the arcade's one-voice board. Speech and effects have their own volume settings.
- **Two new robots.** The author's own Berzerk robot and Gorf (`Entities/BerzerkRobot.cs`, `Entities/Gorf.cs`; notes §138). Gorf hops across the screen dropping grunts and does not shoot.
- **Player modes.** One player, two player alternate (as on the cabinet) and two player simultaneous (port only, and EXTENDED only: both players on one field, each with their own lasers and score, through `PlayerState` in `Playfield/PlayerState.cs`; the robots that chase or shoot at a player pick the nearer living one; from wave 2, each robot kind but the hulk, the brain and the electrode is doubled, and the extra robots are held back and come in through doors in the walls whenever the enemies left drop to between 5 and 10, never through a wall a living player is near, notes §157; with PLAYER PROG CHANCE above NEVER, a brain that touches a player may turn them into a prog that hunts the other player, notes §158). Each player has their own input source, chosen on the [Define inputs](../define-inputs.md) page.
- **Menus and test pages.** The [main menu](../main-menu.md), the settings pages, and the [developer tools](../developer-tools.md): sprite test, sound test and the Gorf and Berzerk speech tests.
- **EXTENDED only:** the Berzerk robot's wave taunts, intruder alert and player-killed lines, and the main menu's idle line.

## The decode log

The main record of the project is the decode log. Every finding, false start and retraction is in [arcade-fidelity-notes.md](../arcade-fidelity-notes.md): more than 150 numbered sections of ROM analysis (the latest is §154), many of them ending with a correction to an earlier section.

Some of the findings that took the longest, and what they showed:

- **The font was mirrored inside every byte** (a nibble-order slip in the glyph extractor) while every test stayed green. `tools/verify-fonts.py` now re-decodes the ROM and compares all 82 font master PNGs pixel for pixel.
- **The prog's trail rendered as a black card.** This was not a decode error. A pixel shader pass was bound on the device by an earlier draw and outlived it, so the card fill ran in the previous silhouette's colour. The same class of leak had earlier hidden every sprite while the wall alone kept drawing, hence `tools/verify-playfield.py`.
- **Explosions had to be derived four times:** the shape (one fan, not two halves, after a stale 1982 comment misled the first attempt), then which axis a shot cuts, then the mirroring (a laser hits the sprite's edge, not its centre), then the unit (the vertical-shot engine counts pixels, not byte columns).
- **"A column is two arcade pixels."** Coordinates are `column*256 + row` addresses, so anything added to or compared with one is in columns. That single fact corrected the prog's walk speed, the tank's birth, the missile's steps, several velocities and the spheroid's escape columns.
- **The spheroid's escape strobed at 3.6×** because that one phase animated per tick instead of per body. The same routine showed that the idle spin and the escape cycle five pictures, not four.
- **The prog's death card was noise.** A hand-transcribed sprite table had nine rows four bytes too long, which the PNG writer consumed as a misaligned stream. It is now pixel-verified against the listing, and the extractor refuses inline art that is not exactly `w × h`.

The method that works: read the routine, distrust the port, find a second witness (the disassembly, the art itself, or a measurement), pin it with a test, and write it up, including what was wrong before.

## Repository layout

| Path | What it is |
|---|---|
| `src/Robotron2084/` | The game: `AttractMode/`, `Audio/`, `Core/`, `Entities/` (with `Collisions/`: what touches what), `Events/`, `Graphics/`, `Hud/`, `Input/`, `Palette/`, `Persistence/`, `Platform/` (asks the desktop about itself, through SDL), `Playfield/` (where a wave is played), `Session/` (the game in progress: players, lives, score), `States/` (in feature folders: `Attract/`, `Gameplay/`, `Menus/`, `ScoreEntry/`, `DeveloperTools/`, `SpriteTest/`), `Tuning/` and `Waves/` (what each wave contains) |
| `tests/Robotron2084.Tests/` | Around 900 tests: ROM contracts (timings, counts, layouts), not smoke checks |
| `docs/arcade-fidelity-notes.md` | The master decode log (ROM versus port, with retractions) |
| `docs/archive/`, `status.md`, `rebuild-ledger.md` | The archived session handoffs, an early statement of the project's state (`status.md` dates from September 2026) and the per-checkpoint ledger |
| `docs/coding-standards.md`, `docs/code-review/refactoring-ledger.md` | The coding rules, and the record of code changed to meet them: every renamed member, old name to new |
| `asm/robomame.asm` | The author's annotated 6809 disassembly of the blue-label ROM, the locator and second witness behind most of the notes |
| `tools/Robotron2084.SpriteExtractor/` | Sprite/table extraction (148 PNGs) and the inline passthrough art |
| `tools/Robotron2084.SoundPlayer/` | The Robotron sound player: plays any game sound or sound number on an emulated sound board running the real sound ROM, to the speakers or a WAV file. The only home of the 6800 emulator; the game itself reads no ROM |
| `tests/Robotron2084.SoundPlayer.Tests/` | The emulator's tests, and the fidelity tests that hold the game's native sound board to the real ROM (they skip without the ROM) |
| `src/Robotron2084.WaveFiles/` | A DLL that loads, saves and checks the wave tables. The game and the level editor share it |
| `tools/Robotron2084.LevelEditor/` | The level editor (Windows only): see [The level editor](../level-editor.md) |
| `tests/Robotron2084.LevelEditor.Tests/` | The level editor's tests |
| `tools/*.py` | Render gates and helpers (`verify-playfield`, `verify-fonts`, `extract-fonts`, `generate-mgcb`, `screenshot-map`, and `replace-png-colour`: see [Recolouring a sprite](#recolouring-a-sprite)) |
| `installer/Robotron2084.Installer.Windows/` | Builds the setup program that installs the game on Windows: see [The Windows installer](../installer.md) |
| `installer/Robotron2084.LevelEditor.Installer.Windows/` | Builds the setup program for the level editor: see [the level editor's installer](../installer.md#the-level-editors-installer) |
| `installer/Shared/` | The part of the setup programs that offers to download and install .NET |
| `ref/` | Committed research notes (palette, MAME, wave tables, the sprite list). `ref/rom/` and `ref/original-source/` are git-ignored: supply your own ROM image and listings to regenerate assets |

## Recolouring a sprite

Use `tools/replace-png-colour.py` to change one colour to another in one or more PNGs, rather than writing a new script each time. It needs Python with Pillow. Run it from the repository root:

```bash
python tools/replace-png-colour.py --dry-run 255,0,0 128,128,128 "src/Robotron2084/Content/Sprites/BerzerkRobot_*.png"
```

- The old colour comes first, then the new one, then the files. A colour is `R,G,B` or `RRGGBB`.
- `--dry-run` says what would change and changes nothing. Leave it out to change the files, which are changed where they are.
- Only pixels that are exactly the old colour change, and each keeps its transparency.
- Build the game afterwards to see the new colour.

Some colours in the PNGs are not the colours on the screen, because a pixel shader replaces them (`Content/Effects/ColourCycle.fx`):

- **The marker grey, (128, 128, 128), is kept for the Berzerk robot and the EvilOtto.** Do not use it in any other sprite. Their colour in the game is set in the code (`BerzerkRobot.DefaultColour`, `EvilOtto.DefaultColour`), not in the PNG. `tools/extract-berzerk-robot.py` writes the Berzerk robot's PNGs, so its `MARKER_GREY` has to change with them.
- **Six more marker colours stand for the colours that cycle** (palette indices 10 to 15). They are listed in the shader. A pixel recoloured to one of them will cycle in the game, and one recoloured from it will stop.

## Attract dev keys

Port-only keys for inspecting the attract sequence (notes §97/§98):

- `End` jumps into the storyline movie, `Home` into the demo game (CLASSIC with one player, then EXTENDED with two together, in turn), `Ins` to the high score tables, and `Del` to the end of a game (the GAME OVER page and the initials ceremony).
- `PgUp` (held) fast-forwards the movie 8×, so the hulk's walk arrives in about 7 s instead of about 51 s.
- `Right` and `Left` step through the whole sequence by hand: the title page on its two text panes, the seven pages of the story, the demo game, the high score tables (CLASSIC, then EXTENDED), and round again.

These work on the attract screens only. In a game, `Ins` skips a wave.

## Compilation flags

A compilation flag switches a piece of code on when the game is built. None is defined at the moment.

| Flag | When it is defined | When it is not |
|---|---|---|
| `OTTO` | In EXTENDED games, the EvilOttos come in through a door to hurry the players up (notes §167) | No EvilOtto comes in, no door opens for one, and the robots do not say INTRUDER ALERT for one. **This is how the game is built now** |

To define `OTTO`, add this line to the `<PropertyGroup>` in `Directory.Build.props` and build again. That file covers every project, so the game, the installer and the tests all follow it:

```xml
<DefineConstants>$(DefineConstants);OTTO</DefineConstants>
```

- The flag only leaves out the call that lets the EvilOttos in (`WallDoorways.ReleaseEvilOttosWhenDue`). The rest of their code is always built, and the sprite test page still shows one.
- The tests that need an EvilOtto to come in are skipped while the flag is not defined.

## Checks run before every checkpoint

```bash
dotnet build Robotron2084.slnx                                     # 0 warnings
./tests/Robotron2084.Tests/bin/Debug/net10.0/Robotron2084.Tests.exe # around 900 tests
./src/Robotron2084/bin/Debug/net10.0/Robotron2084.exe              # launch smoke
python tools/verify-playfield.py                                   # a started wave really draws
python tools/verify-fonts.py                                       # all 82 glyph masters, pixel for pixel
python tools/verify-attract.py                                     # title -> storyline -> title, end to end
```

The test project is run through its executable, not `dotnet test`, because the runner is a non-standard in-process MTP host.

## Sound and speech

The native sound board plays through MonoGame on Windows and Linux. The speech voice is separate from it (notes §149).
