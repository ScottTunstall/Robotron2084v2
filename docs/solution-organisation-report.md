# How the solution could be reorganised

**Status:** steps 1 to 5 were done on 2026-12-19 (`ledger.md` D-089). Step 7 was done the same day: `PlayField` is now under the limit, and the classes
it hands its jobs to are listed in its own summary. Step 6 has not been started. The rest of this
report is as it was written before the move, measured on `main` at `47f6b6c0`, so "now" means before it.

## The short answer

- **Retire the `Level` folder.** "Level" is not a thing in this game. The folder holds four different things under one
  wrong name: the waves, the playfield, the collisions and the game in progress.
- **Replace it with `Waves`, `Playfield` and `Session`, and move the collisions to `Entities`.**
- **Empty most of `Hud`.** Most of it is not the HUD. It is the inside of the menus and the high score pages.
- **This has been tried in a scratch copy.** 116 files moved. It builds with no warnings, and every test that passes on
  `main` still passes. No line of behaviour changed.
- **It makes things easier to find. It does not make the code less tangled.** The tangle is mostly in `PlayField`, which is
  1,422 lines against our limit of 500 (STR-1a). That is a separate job, and the more important one.

## The questions

### Does a level have waves? Isn't a wave a level?

A wave **is** a level. The glossary already says so: "wave" is the word, and "level" is retired. Only the folder
was left behind, which is why we have `Level/Waves`, "the waves of a level".

`Level` has 96 files. This is what is in them:

| What it really is | Files | Examples |
|---|---:|---|
| The playfield: the place, and what happens on it | 52 | `PlayField`, `PlayfieldWall`, `WallDoor`, the spawners |
| The collisions | 18 | `IContactTest`, `LaserHitResult` |
| The waves: what each wave contains | 15 | `WaveParams`, `WaveTable`, `DifficultyTuning` |
| The game in progress | 10 | `GameSession`, `PlayerSlot`, `GameStyle`, `RobotTaunts` |
| The kinds of enemy | 1 | `EnemyKind` |

### Does a wave have a playfield?

No. It is the other way round: **a playfield is given a wave.** The code already works like this. `PlayField` is given a
`WaveParams` when it is made, and no wave class uses the playfield. Only the folders say otherwise.

### Does a wave only decide what is on the playfield to start with?

Mostly, but it decides a little more than that. `WaveParams` has 36 values:

| What the value is for | Values | Examples |
|---|---:|---|
| What is there at the start | 11 | `GruntCount`, `HulkCount`, `MommyCount` |
| How the robots behave all through the wave | 15 | `GruntMoveDelay`, `EnforcerFireDelay`, `ShellSpeed` |
| What comes in later through the doors | 7 | `Openings`, `GruntReserveCount` |
| Whether the robots may speak | 2 | `EnableBerzerkSpeak` |
| Its number | 1 | `WaveNumber` |

So: **a wave is a description, and a playfield is the place that acts it out.** `Waves` should hold only
descriptions. It should never know about the playfield, an entity or a sprite. In the trial, it doesn't.

### Can a level have collisions?

No. You are right: they happen between entities. The entities already find their own collisions:
`Grunt` returns a `GruntHitElectrodeResult`, and `PlayerLaser` returns a `LaserHitResult`. So the contact tests and the results belong in
`Entities/Collisions`.

One class should not go with them. `CollisionResponder` decides what the *game* does about a collision: score, sounds and
explosions. All of that is done through the playfield, and only the playfield uses it. It belongs in `Playfield`, as STR-12 says: a check reports,
and the owner responds.

## The proposed layout

```
Waves/          What each wave contains. Tables, difficulty, bozo mode.
Playfield/      The place where a wave is played, and what happens on it.
  Spawning/       Putting things on the playfield
  Walls/          The wall, its doors, and the laser flashes on it
  WaveStart/      The robots and the player appearing
  LastLifeLost/   What happens after the last life in EXTENDED
Session/        The game in progress: players, lives, score, whose turn it is.
  RobotSpeech/    When the robots taunt, and what they say
Entities/       The robots, the family, the players and the shots.
  Collisions/     What touches what
Hud/            Only the HUD: scores and spare lives.
Platform/       The code that talks to Windows about the desktop.
```

`Core`, `Audio`, `Graphics`, `Palette`, `Persistence`, `Tuning`, `Events`, `AttractMode` and `States` stay where they are. The `Models`
folders stay too (STR-15). `Score` (3 files) joins `Session`.

**`Session` cannot be called `Game`.** A `Robotron2084.Game` namespace hides MonoGame's own `Game` class, and
`RobotronGame` no longer compiles. This was tried.

### The other misplaced files

| Files | Now in | Should be in | Why |
|---|---|---|---|
| `SettingsMenu`, `DefineInputsMenu` | `Hud` | `States/Menus` | Only the menu screens use them |
| `HighScoreTableLayout` and 3 more | `Hud` | `States/Attract` | Only the high score pages use them |
| `InitialsEditor`, `InitialsEntryLayout` | `Hud` | `States/ScoreEntry` | Only the initials screen uses them |
| `PauseToggle` | `Hud` | `States/Gameplay` | Only the playing screen uses it |
| `DemoPlayerInputSource` | `Input` | `States/Attract` | It plays the demo, and makes `Input` depend on the playfield |
| `DisplayInfo`, `Win32Rect` | `Core` | `Platform` | They are about Windows, not the game |

## What this will not fix

Two folders that need each other cannot be understood apart. Today 9 pairs of folders do. After the move there are 10,
because splitting `Level` shows links that were hidden inside it. Moving files does not remove a link. It only makes it easier to see.

| The link | What to do |
|---|---|
| `Entities` and `Playfield` | Leave it. Entities ask the playfield questions, which is the design (STR-13). |
| `Entities` and `Graphics` | Leave it for now. The pixel test needs an entity, and the title letters use the strip effect. |
| `Session` and `Playfield` | Small fix: tell `RobotTaunts` what it needs to know, instead of giving it the whole playfield. |
| `Persistence` and `Session` | Small fix: `GameStyle` and `PlayerProgChance` are settings, so keep them beside `GameSettings`. |
| `Graphics` and `Hud` | Small fix: move `ScoreFormatter` to `Graphics`. |
| `Graphics` and `Palette` | Small fix: move `RobotronColour` to `Palette`. |
| The other four | Harmless: `Waves` and `Session`, `Entities` and `Events`, and `Tuning` with `Audio` and with `Entities`. |

**The real risk of things getting out of control is class size, not folders.** 16 files are over 500 lines (a few may be
data, which STR-1a allows). `PlayField` is the worst. It looks after the players coming back, the collisions, the
start of the wave, the Gorfs returning, what may be fired, and the score. Each of those could be a class of its own that the playfield
tells what to do.

## The order to do it in

Each step is finished, tested and committed before the next. You can stop after any of them and still be better off.

| Step | What moves | Source files | Why here |
|---|---|---:|---|
| 1 | `Waves` | 15 | The clearest win. Ends `Level/Waves`. |
| 2 | `Entities/Collisions`, and `EnemyKind` | 18 | Independent of the rest |
| 3 | `Session`, and `Score` with it | 13 | Must come before `Playfield`, so that `Level` then holds one thing |
| 4 | `Playfield` | 53 | What is left. `Level` is gone. |
| 5 | `Hud`, `Input` and `Core` leftovers | 17 | Unrelated to `Level`, so it can be done at any time |
| 6 | The small fixes in the table above | - | Easier once the links can be seen |
| 7 | Break up `PlayField` | - | The most valuable, and the only one that changes code |

Steps 1 to 5 also have to:

- **move the tests** to match. The trial only updated their `using` lines. `tests/.../Level` has 50 files.
- **update the living documents:** the glossary's "wave" entry, the examples in STR-15, and `docs/technical`.
- **update the two diagram scripts** in `tools/diagrams`, which name the folders in full.
- **leave alone** the old code reviews and the older notes in `status.md`, which are a record of their time.

**The cost:** about 300 files change, though 176 of the 292 in the trial changed only in their `using` lines and references. Any unfinished
work in a moved file becomes harder to merge, so start from a clean `main`. The branch `backup-2026-12-19-before-reset` would no
longer merge easily, so bring back anything you want from it first.

## What not to do

- **Do not split the solution into more projects yet.** `docs/project-split-recommendations.md` proposes it, but its
  order of steps does not work, because the folders still need each other. This report replaces its folder advice (R2, R3, R5, R7 and R8).
- **Do not remove the `Models` folders.** STR-15 asks for them.
- **Do not move the tuning files** in with the entities. One place to look for a number is useful.
- **Do not sort `Entities` into subfolders by kind yet.** 35 files in alphabetical order are easy to search.

## Decisions for you

Answered: yes to `Session`, yes to the robots' speech being in it, and steps 1 to 5 to be done together.

1. **Is `Session` the right word** for the game in progress? `GameSession` is already the main class in it. `Game` is not possible.
2. **Should the robots' speech sit in `Session`?** It decides when to speak from the state of the game. Putting it in `Audio` would
   make the sound code depend on the game.
3. **How far to go?** My recommendation is steps 1 to 5 together, then step 7 one class at a time.

## Appendix: every file that moves

| To | From | Files |
|---|---|---|
| `Entities/Collisions` | `Level/Collisions` | BoxContactTest, IContactTest, IRobotFreeze, PixelContactTest |
| `Entities/Collisions/Models` | `Level/Collisions/Models` | BerzerkRobotHitElectrodeResult, BrainCaughtFamilyMemberResult, BrainLostVictimResult, CollisionResult, EnemyTouchedInvinciblePlayerResult, GruntHitElectrodeResult, HulkHitElectrodeResult, HulkKilledFamilyMemberResult, LaserHitHeldPlayerResult, LaserHitResult, PlayerHitElectrodeResult, PlayerRescuedFamilyMemberResult, PlayerTouchedDeadThingResult |
| `Entities/Models` | `Level/Models` | EnemyKind |
| `Platform` | `Core` | DisplayInfo |
| `Platform/Models` | `Core/Models` | Win32Rect |
| `Playfield` | `Level` | EnemyKinds, GorfReturn, GruntSpeedProgression, IEntityUpdateAndDraw, PlayField, PlayerProgRule, PlayerState, PlayfieldEntities, PlayfieldLayout |
| `Playfield` | `Level/Collisions` | CollisionResponder |
| `Playfield/LastLifeLost` | `Level` | LastLifeLostSequence, LookWay, RunOffWay |
| `Playfield/LastLifeLost/Models` | `Level/Models` | LastLifeLostPhase |
| `Playfield/Models` | `Level/Models` | ArcadeBugParams, EnemyKindRow, PlayerStateParams, PlayfieldDisplayParams, PlayfieldPlayersParams, WaveStartParams |
| `Playfield/Spawning` | `Level` | RobotReserve, SpawnPlacement |
| `Playfield/Spawning` | `Level/Spawning` | BerzerkRobotWaveSpawner, BrainWaveSpawner, DoorwayBatch, ElectrodeWaveSpawner, FamilyWaveSpawner, GruntWaveSpawner, HulkWaveSpawner, IDoorwayEvents, IDoorwaySpawnStrategy, IWaveSpawner, MidWaveSpawner, QuarkWaveSpawner, ReserveDoorwaySpawnStrategy, SpheroidWaveSpawner, TankWaveSpawner |
| `Playfield/Spawning/Models` | `Level/Spawning/Models` | DoorwayEntry, WaveSpawnParams |
| `Playfield/Walls` | `Level` | DoorwayReleaseSchedule, IWallDoorEvents, LaserWallFlares, PlayfieldWall, WallDoor, WallDoors |
| `Playfield/Walls/Models` | `Level/Models` | LaserWallFlare, PlayfieldEdge, WallDoorSide |
| `Playfield/WaveStart` | `Level` | PlayerAppear, RobotTransporter, TransportImage, WaveMaterialisation, WaveStartSequence |
| `Session` | `Level` | GameSession, LivesCounter |
| `Session` | `Score` | ScoreBoard, ScoreValues |
| `Session/Models` | `Level/Models` | GameMode, GameStyle, PlayerProgChance, PlayerSlot |
| `Session/Models` | `Score/Models` | FinalScore |
| `Session/RobotSpeech` | `Level` | PlayerKilledSpeech, RobotTauntSentences, RobotTaunts, WaveStartSpeech |
| `States/Attract` | `Hud` | HighScoreFrameAnimation, HighScorePageHold, HighScorePrintSequence, HighScoreTableLayout |
| `States/Attract` | `Input` | DemoPlayerInputSource |
| `States/Attract/Models` | `Hud/Models` | HighScorePrintPhase |
| `States/Gameplay` | `Hud` | PauseToggle |
| `States/Menus` | `Hud` | DefineInputsMenu, SettingsMenu |
| `States/Menus/Models` | `Hud/Models` | SettingsAction, SettingsPage, SettingsRow |
| `States/ScoreEntry` | `Hud` | InitialsEditor, InitialsEntryLayout |
| `States/ScoreEntry/Models` | `Hud/Models` | InitialsEntryPhase |
| `Waves` | `Level` | BozoMode, DifficultyTuning, DoorwayDifficulty, WaveParamsGenerator |
| `Waves` | `Level/Waves` | ClassicWaveTable, ExtendedWaveTable, TwoPlayerSimultaneousClassicWaveTable, TwoPlayerSimultaneousExtendedWaveTable, WaveTable, WaveTables |
| `Waves/Models` | `Level/Models` | BozoModeRow, CustomWaveTableRow, DifficultyTableHeader, WaveParams, WaveTableRow |
