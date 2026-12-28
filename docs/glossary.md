# Glossary

The words this project uses, in plain English. A `<summary>` in the code should read fine without this page.
When a summary has to use one of these words, it links here.

For where the original game's own names differ from ours, see [terminology-ledger.md](terminology-ledger.md).
For the rule that keeps this list to one word per idea, see [coding-standards.md](coding-standards.md) (CMT-6, CMT-11).

## Time

| Word | What it means | Name ending in code |
|---|---|---|
| **port tick** | One go round the game loop: one call of `Update`. The game does 60 of these every second. "Port" means this version of the game, as opposed to the original arcade machine. The playfield calls every entity's `Update` on every tick, except during the freeze, and except for a robot that is still appearing at the start of a wave. | `...Ticks` |
| **arcade frame** | One redraw of the original arcade screen. The arcade did 50 a second, so the original game counted its waiting times in these. One arcade frame is 1/50 of a second. In a comment, write "fiftieths of a second" (or "50 times a second") instead, so a reader who does not know the arcade can follow it. Keep "arcade frame" for names and this page. | `...ArcadeFrames` (never `...ArcadeTicks`) |
| **clock unit** | A small counting unit that lets a port tick and an arcade frame both be whole numbers: a port tick is 5 units and an arcade frame is 6, so one unit is 1/300 of a second. Nothing runs 300 times a second; it is only a way of counting. `ArcadeFrameTimer` uses it inside, and entities never see it. | `...ClockUnits` |
| **beat** | A character's turn to move or act. It comes every few arcade frames. The character's `_beatArcadeFrameTimer` (an `ArcadeFrameTimer`) says when it is due, and then the character calls its `ActOnBeat`; the playfield does not count beats. | `...Beats` |
| **interval** | The gap from one beat to the next, or from one move, grow step, animation frame, flash or other repeat to the next. A slower character has a longer interval. The frames a ROM routine sleeps after a beat are its interval too, because the beat itself takes no extra frame. | `...IntervalArcadeFrames`, `...IntervalBeats` |
| **freeze** | The short stop of the whole game, `HitStopTicks` ticks long, just after the player is killed. The playfield calls nobody's `Update` while it lasts. Not the same as the robots being frozen. | `...HitStop...` |
| **robots frozen** | The robots stand still until the start of a wave is over, and while the player is dying (`PlayField.RobotsFrozen()`). The playfield still calls their `Update`, and each robot checks for itself. | `RobotsFrozen` |

Never call the clock unit "fifths", "sixths" or "6ths".

## Space

| Word | What it means | Name ending in code |
|---|---|---|
| **arcade pixel** | One dot on the original arcade screen, which was 304 dots across and 256 down. This game's own screen is `WidthInArcadePixels` by `HeightInArcadePixels` of them (320 by 256), just enough to hold the arcade's whole screen and the port's own pages. Sizes and distances copied from the arcade are in these. | `...ArcadePixels` |
| **column** | The arcade's way of counting across: one column is one byte of the arcade's video memory across, which holds `ArcadePixelsPerByte` (2) arcade pixels. | `...Columns` |
| **row** | The arcade's way of counting down: one row is 1 arcade pixel tall. | `...Rows` |
| **port pixel** | One dot on the 640 by 512 screen this version of the game draws. Everything in the game is measured in these. `PortPixelsPerArcadePixel` (2) of them across make one arcade pixel, and `ScreenSize.ToPortPixelsFromArcadePixels` does the sum. | `...PortPixels` |
| **canvas pixel** | One dot on the real window, after that screen is stretched to fit it. Only used inside `Presentation`. | (none) |
| **subpixel** | A 256th of a pixel. The arcade kept positions this precisely. | `...Subpixels` |

A table's layout column ("5 per column") must be named something else, such as `ListColumn`.

## Game things

| Say | Don't say | What it means |
|---|---|---|
| **animation frame** | picture, art, image, frame (alone) | One drawing of a character, out of the set that makes it look like it is moving. A standing-still thing, like a shell, has just one. "Frame" on its own means an arcade frame. "Sprite" is fine too, as a name for the whole set of drawings a character has, or for one of them. |
| **palette index** | slot, colour index, colour | One of the 16 colours the game can show at once, numbered 0 to 15. Indices 0-9 stay the same; 10-15 keep changing, which makes things flash. Names end in `...PaletteIndex` (`LaserPaletteIndex`, `GetPaletteIndexColour`) and several are `...PaletteIndices`. "Slot" is not used for this any more; it still names a place in a list: `PlayerSlot` (a player's record), a family member's place in `FamilyList`, and `LaserSlots` (the three places for lasers). |
| **strip explosion** | explosion (on its own) | A robot's animation frame cut into thin strips that fly apart. |
| **strip effect** | (nothing: it is the word for both) | Either of the two things done with an animation frame cut into thin strips: a **strip explosion** (the strips fly apart) or an **appear** (the strips close up). `StripEffect` is the class for both, `StripEffectKind` says which, and `StripEffectTuning` holds the numbers for both. Say "strip explosion" only for the strips flying apart, and "strip effect" only when both are meant. |
| **appear** or **materialise** | spawn-in, warp-in | The strips of a new robot's animation frame rushing together at the start of a wave. |
| **transporter**, **transport** | warp-in, teleport | The arcade's own name for the way the robots arrive at the start of a brain wave: they are beamed in, sparkling, instead of forming out of strips. Any name in the code with `Transport` or `Transporter` in it is about this and nothing else. The word comes from the original source, `RRT2.ASM`, which is titled `TRANSPORTER`. |
| **score burst** | death burst | The flash and the floating score number left when a spheroid or quark dies (`ScoreBurst`, `ScoreBurstTuning`, `KillWithScoreBurst`). Decided by the author: the class keeps the name `ScoreBurst`. |
| **electrode** | post | The spiky obstacle you must not touch. The original game calls it a "post"; this project calls it an electrode. |
| **large title letters** | wordmark, logo (for these letters) | The big ROBOTRON letters on the title page, drawn in two masks, a core and a rim. Names use `LargeTitleLetters` (`LargeTitleLetterAppear`, `LargeTitleLettersCoreTexture`). The "2084" beneath them is a separate mark and is not part of this. |
| **Indestructible electrode** (`IndestructibleElectrode`) | wall, block | An electrode of the port's own that nothing can destroy. It does not kill a player, it only stands in the way. The bonus rooms have them (notes §177). |
| **Bonus room** | bonus wave | An EXTENDED wave after each tank wave, with a time limit, no robots and a big family to rescue (notes §177). A **bonus wave** is a different thing: the reward for rescuing three whole families in a row (notes §165). |
| **Special wave** (`IsSpecialWave`) | | An EXTENDED wave there to reward the players or to frighten them, such as a bonus room. Nobody is a chicken after one (notes §177). |
| **Christmas tree electrode** (`XmasTreeElectrode`) | tree, post | The port's own electrode that looks like a Christmas tree. Wave 1 has them in December, and EXTENDED waves 1 to 7 (notes §168). |
| **Christmas present electrode** (`XmasPresentElectrode`) | present, box | The port's own electrode that looks like a Christmas present. EXTENDED waves 1 to 7 have them in December, mixed with the trees, and they kill a player who touches one (notes §168). |
| **snowstorm**, **snowflake** (`Snowstorm`, `Snowflake`) | snow effect, particles | The port's own snow, which falls behind and in front of the title page's logos in December, and never over its text (notes §169). |
| **reprogramming** | conversion, mutation | A brain turning a family member into a prog. |
| **family member** | human, civilian, humanoid | Mikey, Mommy and Daddy. The word for the group is **family member**, in names, comments and docs alike. Always call each one by the name the attract screen uses (never Mom, Dad, Mum or Mummy). The class `Human` and its `HumanKind` still carry the old word until the author decides on the rename (refactoring ledger). |
| **rescue bonus** | rescue score, rescue points, points | The amount the player earns for saving a family member, 1000 up to 5000 (`ScoreValues.RescueBonus`, `AwardRescueBonus`). The number that pops up where it was earned is the **rescue bonus marker** (`RescueBonusMarker`, shown by `ShowRescueBonus`). Say "bonus" for the amount, never "points": "point" also means a place on the screen. |
| **enemy** | robot (for an electrode or a shot) | Anything on the playfield, apart from the family, that a laser can hit or the player can run into: the robots, the electrodes and the enemy shots. `EnemyKind` names each kind, and `EnemyKinds` holds a row for each (`EnemyKindRow`). A **robot** is one of the ones that walk about, such as a grunt, a hulk or a brain, so an electrode is an enemy but not a robot. "Robots frozen" and "robot list" keep the arcade's word. |
| **enemies who must die** | enemies (alone, for this set), killable enemies | The enemies that must all be killed to clear a wave: the grunts, Berzerk robots, Gorfs, spheroids, enforcers, quarks, tanks and brains. Not the hulks, which cannot be killed, nor the electrodes, the progs or the enemy shots. Names say it in full (`AreEnemiesWhoMustDieGone`, `CountAliveEnemiesWhoMustDie`). |
| **EvilOtto** | Otto | The port's own robot that comes in through a door to hurry the players up when few robots are left in an EXTENDED game. Each one chases one player, and nothing destroys it (notes §167). It only comes in when the game is built with the `OTTO` flag. |
| **laser** (the player's shot); **spark**, **shell**, **cruise missile** (enemy shots) | bullet, projectile, missile (alone) | |
| **wave** | level, stage, round | One round of the game: "WAVE 12" on the screen. The type that holds everything about one is `WaveParams`; the row of a wave table it starts from is a `ClassicWaveTableRow`, which is the arcade's own, or an `ExtendedWaveTableRow`; a wave number is a `WaveNumber`. The folder `Waves` holds what each wave contains. Where a wave is played is in `Playfield`, and the game in progress is in `Session`; no folder is called `Level`. |
| **lives**, **spare lives**, **extra life** | men, man, ships, mini man | `Lives` counts every life a player has, including the one in play. **Spare lives** are the others (`GetSpareLives`, `HasLives`): the little icons next to the score. An **extra life** is the award for passing the score the EXTRA MAN EVERY setting names (`ExtraLifeEvery`). The arcade's own on-screen words stay as they are on the screen (`EXTRA MAN EVERY`, `TURNS PER PLAYER`), and so do the keys the game saves (`extramanevery=`). |
| **Max**, **Min** | cap, limit, maximum, minimum (in our own names) | The biggest and the smallest a number may be: `MaxEnforcers`, `MaxShellCount`, `QuarkMaxSpeed`, `MinGruntCount`, `MaxTurnsPerPlayer`. A name starts with `Max` or `Min`, or has it before the thing it limits, as the neighbouring names do. A ROM page or label that says "maximum" (`ENTRIES MAXIMUM`) keeps its own word. |
| **sound table names** | our own names for the characters | Every field of `SoundTables` is named after the ROM label's own comment, so the original's words stay there: `BrainKill` is "BRAIN KILL", `CircleKill` is "CIRCLE KILL" (a spheroid), `SquareKill` is "SQUARE KILL" (a quark), `PostKill` is "POST KILL" (an electrode), `KillAHuman` and `SaveAHuman` are "KILL A HUMAN" and "SAVE A HUMAN". Everywhere else the port's own names are used (see [terminology-ledger.md](terminology-ledger.md)). |
| **Shoot** | Aim, Fire (as a direction) | Using the second stick to pick which way to shoot. "Fire" means making a laser. |
| **Kill** | Deactivate, Destroy, Remove | Taking something off the field. |
| **INTRO2** | title screen, presentation page (alone) | The first page: the Williams logo, credits and the F-key menu. |
| **FAMPAG**, **HISTO**, **TABLE** | title page, story page, high score page | The arcade's own names for the family page, the story page and the high score table. |

## Retired words

Words that used to be used here and must not come back. Do not use them in a name, a comment or a doc. The dated records
(`status.md`, the ledgers, `arcade-fidelity-notes.md`) are left as they were written.

| Retired | Use instead | Why |
|---|---|---|
| spec pixel, `...SpecPixels`, "spec-px" | arcade pixel, `...ArcadePixels` | Nothing is driven by a spec. `spec.txt` is not in the repo. |
| `SpecScale` | `PortPixelsPerArcadePixel` | It is how many port pixels one arcade pixel is drawn as. |
| wordmark, `...Wordmark...` | large title letters, `...LargeTitleLetters...` | "Wordmark" is design jargon, not a word the arcade source uses, and it was never agreed. |
| `SpecWidth`, `SpecHeight` | `WidthInArcadePixels`, `HeightInArcadePixels` | The size of the game's screen, in arcade pixels. |
| `ArcadePixelsPerColumn` | `ArcadePixelsPerByte` | A pixel takes 4 bits, so a byte holds two; a column is one byte across. |
| reaim, re-aim, `Reaim…`, and "aim" for a robot heading for a point (`AimZone…`, `AimOffsetFromTarget`) | new direction (`NewDirection…`) or new destination (`NewDestination…`); "heads for" | A robot does not aim, it heads for a spot. Only a shot is aimed (a spark, a tank shell, the player's lasers), so "aim" stays for those. |
| roll, re-roll, `Reroll…`, `…RollSides`, `…RollAtMost`, `RollUpTo` | random number, pick at random, pick again, `…MaxExclusive`, `…Threshold`, `GetRandomBelow` | Dice talk, and the author does not like the word for random numbers anywhere (NAM-24). The code draws a random number; a method that does is `GetRandom…` or `SetRandom…`; the cut-off it is compared with is a `…Threshold`. |
| "nearly every tick" | "on every tick, except ..." and say the exceptions | The playfield skips `Update` only in the freeze, and for robots still appearing. |
| arcade frame (in a comment) | "fiftieths of a second", "50 times a second" | A reader should not need the arcade's word to follow a comment. |
| picture | animation frame | The glossary's word for one drawing. |
| human (in prose) | family member | The class `Human` keeps its name until the author decides. |
| robot kind, `RobotKind`, `RobotKinds`, `RobotKindRow`, `RobotKilled` | enemy kind, `EnemyKind`, `EnemyKinds`, `EnemyKindRow`, `EnemyKilled` | The kinds include the electrodes and the enemy shots, which are not robots. |
| level (as a round of the game), `Level…`, `…PerLevel`, `LevelNumber`, `LevelParameters` | wave, `WaveNumber`, `WaveParams` | The arcade says WAVE, and so does the screen. "Level" stays only for "level with" (equal height) and for a sound's level. |
| men, man, ships, mini man, `SpareMen`, `HasMen`, `ExtraMan…`, `shipsPerGame` | lives, spare lives, extra life, `SpareLives`, `HasLives`, `ExtraLife…`, `startingLives` | One word for what a player may lose. The arcade's on-screen text and the keys the game saves keep theirs. |
| cap, limit, maximum, minimum (in our own names): `EnforcerCap`, `ShellCountLimit`, `MaximumDifficulty` | `Max…` and `Min…`: `MaxEnforcers`, `MaxShellCount`, `MaxDifficulty` | One word for the biggest and one for the smallest. A position that is a limit on a line (`rightLimit`) is not a count and is left. |
| slot, `...Slot`, `GetSlotColour`, `FontSlots`, `DefaultSlotValues` (for a colour) | palette index, `...PaletteIndex`, `GetPaletteIndexColour`, `FontPaletteIndices`, `DefaultPaletteValues` | "Slot" meant five things, and the laser's colour (`LaserSlot`) sat beside the store of lasers (`LaserSlots`). Palette index is plain and says what the number is. |
| field, `FieldEntities`, `CountOnField`, `IsTwoPlayersOnField` (for the playfield) | playfield, `PlayfieldEntities`, `CountOnPlayfield`, `IsTwoPlayersOnPlayfield` | The class is `PlayField`; a playfield is not a "field" in one place and a "playfield" in another (VOC-1). Decided by the author, 2026-12-13. |
| beat wait, `...BeatWait...` | beat interval, `...BeatIntervalArcadeFrames` | One word for the time from one beat to the next. |
| `HulkBeatIntervalArcadeFrames`, `BrainBeatIntervalArcadeFrames`, `GruntSpeedFloor`, "speed floor" (for grunts) | move delay: `HulkMoveDelay`, `BrainMoveDelay`, `ShortestGruntMoveDelay` | The level editor calls them move delays, as it calls the grunts', so the code does too. |
| X and Y, axis (in a comment) | left or right, up or down, sideways | Plain words, not maths words. |

A comment is for a reader of about ten who has never seen the arcade game. If a word needs explaining, explain it in
place or leave it out.
