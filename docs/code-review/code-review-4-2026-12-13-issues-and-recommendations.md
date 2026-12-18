# Code review 4 — issues and recommendations (structure, encapsulation, naming, readability)

Started: 13 December 2026. **Status: part 1 of about 8 sessions — the areas in the
[ledger](code-review-4-2026-12-13-ledger.md) §5 marked `not started` have not been read yet.**
Everything below is what a whole-tree mechanical pre-screen plus targeted reading already proves.
No code was changed (FID-5).

Scope: `src/Robotron2084/` (429 files, 49,614 lines). Out of scope by request: `tools/`, Python, and
**invincibility code** (the exclusion anchors are in the ledger §1.2). `tests/` is **out of scope** for this
pass (the author's answer, 13 December: "don't cover tests just now").
Findings are numbered `S4-nn` and indexed in the ledger §7. Each carries `read` (verified in the code) or
`scan` (mechanical lead; the body has not been read yet) so the author knows what is settled.

**The author's ruling on the two structures that look like violations but follow the ROM's shape**
(the opcode interpreter over the attract movie objects, and one shared `TextureSet` handed everywhere):
**accepted, recorded as `Note`, no rework proposed.** That settles S4-05, S4-07 and S4-21, and it trims
S4-11 down to the method-length part. It does **not** excuse naming or readability defects inside those
files, because those are separate rules (NAM-4, FMT-2, CQS-1) — those stay, and each says plainly that it
proposes no structural change. If the author wants those withdrawn too, cut S4-10 and S4-16's attract half.

Rule IDs are the repository's own (`docs/coding-standards.md`). Severities are the repository's own
(Blocker / Major / Minor / Note). Same-day reviews 1–3 own magic numbers, comment wording, method-name
semantics, collection-query ownership and allocation/copy sites; those are not repeated here.

---

## 1. God classes (the author's sixth question)

```
[Major] STR-1a, STR-1 src/Robotron2084/Level/PlayField.cs:26,63 — PlayField is 1,416 lines, 92 methods,
  26 fields, and implements four role interfaces; the author's own note at line 26 says "This class is a
  God class. It needs split up."
  Why: it is simultaneously the tick pipeline, the wave lifecycle, the player roster, the score/lives
  view, the Gorf return-queue owner, the tank-shell counter, the doorway coordinator and the death-sequence
  presenter. Any change to one of those touches the same file, so it is the collision point for every
  future feature — and it is the reason the Law-of-Demeter count in the ledger §3 is concentrated here (50
  chained calls of the `x.A.B(` shape in this one file, a rule review 1 owns).
  Fix: split by the groups the class already names in its own remarks (tick order: freeze, wave start,
  grunt speed-up, appear, wall, player and lasers, entity lists, collision checks, removal). Proposed
  seams, in the order that removes the most coupling first:
    1. `WaveLifecycle` — `_waveStartSequence`, `_waveEndTicks`, `_waveMaterialisation`, `_tanksRemainingToExterminate`,
       `TryStartNextWave`, `GetTicksUntilWaveEnd`, `IsWaveEnding`.
    2. `PlayerRoster` — `_players`, `_playerStates`, `RescuesThisWave`, `TryGetPlayersNotOutOfPlay`,
       `GetPlayersToTaunt`, and the `Player`/`PlayerLaserSlots` accessors (S4-03 falls out of this one).
    3. `GorfReturnQueue` — `_gorfsToBeReplaced`, `_gorfLineSayer`, the three `AddToGorfReplaceQueue` overloads,
       `GetGorfLine`.
    4. `TankShellWatcher` — `_tankShellsAlive`, `_ticksTillTankShellBugMessage`, `OnTankShellDestroyed`,
       `OnTankShellCreated`, `GetTicksTillTankShellBugMessage`.
    5. `TickPipeline` — the `Update` body only, once 1–4 exist; it should read as the arcade's tick order,
       one line per stage.
       Leave `PlayField` as the thin owner of the playfield bounds, the entity lists and the draw order, and
       keep `IEntity.Update` order and every CLASSIC timing exactly where they are (FID-1, FID-1a: nothing
       about CLASSIC's behaviour moves, only where the code lives).
  Status: read. Session 2 will write the seam boundaries against the tick order.
```

```
[Major] SOLID-D, SOLID-I src/Robotron2084/Level/PlayField.cs:145-175 — six collaborators are handed the
  whole `PlayField` (`PlayfieldEntities(this)`, `MidWaveSpawner(this, ...)`,
  `ReserveDoorwaySpawnStrategy(this, waveParams, random, this)` — the field twice in one call —
  `CollisionResponder(this)`, `WallDoors(innerBounds, this)`), and `PlayingState` keeps a `PlayField` too.
  Why: a class that receives the playfield can call any of its 92 methods, so no seam added later hides
  anything, and `PlayfieldEntities(this)` is a cycle — the field owns the lists, the lists hold the field.
  `ReserveDoorwaySpawnStrategy` receiving `this` twice says it needs two different roles, and the code
  cannot say which.
  Fix: for each collaborator, list the members it actually calls (they are few) and hand it a role
  interface owned by the caller: `IRobotSpawner`/`IRobotReserveAccess` for the spawners, `IDoorwayEvents`
  plus a narrow `IReserveSource` for the doorway strategy, `IEntityListView` for what reads the lists.
  Do this before the `PlayField` split (S4-01) or alongside it: the seams and the back-references are the
  same cut.
  Status: read.
```

```
[Minor] STR-2a src/Robotron2084/Graphics/TextureSet.cs:124 — the constructor is 68 lines, over the 50-line
  cap, loading about sixty texture groups in one straight list. It is one of only two such methods in the
  whole tree (1,851 bodies measured).
  Why: a 68-line block of near-identical loads is where a wrong sprite path hides, and it is the one place
  in the class where a reader can check that every frame list the game draws is actually loaded.
  Fix: length only — group the loads into named private methods called from the constructor
  (`LoadPlayerFrames`, `LoadRobotFrames`, `LoadFamilyFrames`, `LoadHudAndTitleFrames`,
  `LoadAttractFrames`), and drive any group that is a run of names from a table of `(path, frameCount)`
  pairs. Nothing about who receives the set changes: the shared bag is accepted (S4-07), and the property
  surface stays as it is.
  Status: read.
```

```
[Minor] STR-2a src/Robotron2084/States/SpriteTest/SpriteTestEntries.cs:48 — `Create` runs 56 lines: of the
  1,851 method bodies measured in `src/`, only this one and `TextureSet.cs:124` are over the 50-line cap.
  Why: it is a factory that builds the sprite-test entry list, so it is mostly data — but at that length
  adding or retargeting an entry means finding one line in a wall of near-identical calls, and a slip shows
  up only when someone opens the test screen.
  Fix: drive it from a table of `(name, path, frameCount)` rows with a short loop, or split the body into
  `AddRobotEntries`, `AddFamilyEntries`, `AddHudEntries` called from `Create`. Keep the order the entries are
  built in today; do not change what is loaded.
  Status: scan (length measured; the body is read with `States/SpriteTest/` in the P3 pass).
```

Also for the record, from the same measurement (1,851 method bodies, only two over the 50-line cap — the
file-level numbers, not the method-level ones, are where the size problem lives):
- `Entities/Player.cs` — 785 lines, **37 methods**, and the methods group into four things: movement and
  aim, firing and laser slots, death/stretcher/appear, and lives/score/taunt subject. Candidate for the
  same treatment as `PlayField`; to be settled in session 3.
- `Entities/Brain.cs` — 853 lines, 32 methods, 26 fields: the brain owns target choice, prog conversion and
  its own walk cycle. Session 3.
- `States/Menus/MainMenuState.cs` — 507 lines, 25 methods: one class holds the row model, the row drawing
  and the mode switching. Session 5.
- `AttractMode/Models/MovieProcess.cs` — 589 lines; see S4-21.

## 2. Encapsulation failures

```
[Note] STR-9, SOLID-A src/Robotron2084/AttractMode/Models/MovieObject.cs (15 public setters, incl.
  `IsLaser { get; set; }`, `IsOnList { get; set; } = true`, `IsDead { get; set; }`,
  `IsMonoActive { get; set; }`) and src/Robotron2084/AttractMode/Models/MovieProcess.cs (13 more,
  `IsShakingUp { get; set; }`, `IsAlive { get; set; } = true`) — the attract movie objects hold no rules of
  their own: an opcode interpreter reads and writes their state through public setters.
  Why: on its own this is the STR-9 shape — an object's state with the rules kept somewhere else — and the
  object's invariants (an `IsDead` object is not `IsOnList`) exist nowhere in the type.
  Decision (13 December, the author): **accepted as the ROM's shape.** The arcade's attract screen really is
  an interpreter running a script, so the interpreter owns the behaviour and the objects are its record
  cells. **No rework proposed; S4-05 and S4-21 are closed as accepted.**
  Follow-up worth the author's five minutes, and nothing more: the class summary of `MovieObject` should
  name who writes its state (the process) and what a legal combination is, so the next reader does not
  report this again. The naming part of the same code is tracked separately as S4-10 and proposes no
  structural change.
  Status: read (declaration lines); closed by ruling.
```

```
[Major] STR-9, STR-10 src/Robotron2084/Persistence/GameSettings.cs:285-378 — the ROM's ranges are enforced
  in the `Bump…` methods and in the store's `Apply`, not by the type: twelve public setters
  (`TurnsPerPlayer`, `Difficulty`, `EffectsVolume`, `ExtraLifeEvery`, …) accept any value.
  Why: `TurnsPerPlayer` is documented as the ROM's 1-20 and `ExtraLifeEvery` as one of the five stops the
  ROM's list allows ($71DB), yet `settings.TurnsPerPlayer = 0` compiles, and the arithmetic in
  `BumpPlayerProgChance` (`GameSettings.cs:301`) casts through `int` and clamps only because that one
  method remembers to. The invariant belongs to the setting, not to the menu row that nudges it.
  Fix: private setters; change through validated mutators (or small readonly value types
  `TurnsPerPlayer`, `VolumeLevel`, `ExtraLifeEvery` that clamp in their constructor and carry the ROM
  address in their summary). `GameSettingsStore.Apply` then parses into those types instead of validating
  after the fact, and `Bump…` methods delegate to them.
  Status: read.
```

```
[Major] STR-19b, STR-10 src/Robotron2084/Level/PlayField.cs:194-200,227 — the field hands out its live
  mutable state: `PlayerList Players => _players;`, `internal PlayfieldEntities PlayfieldEntities { get; }`,
  `PlayerLaserSlots PlayerLaserSlots => _playerStates[0].LaserSlots;`.
  Why: whoever reads the field can change it — `Players` is a list type with the mutators on it, not a view,
  so "the field is in charge of what is on the field" is true only as long as nobody calls `Add` or `Remove`
  through a getter. STR-19b asks for read-only views (`PlayerListView GetPlayersNotOutOfPlay()`), and this
  is the widest hole of its kind in the tree.
  Fix: expose `PlayerListView`/`IReadOnlyList<…>` from the getters, keep the mutators on `PlayField`
  (or on the `PlayerRoster` collaborator in S4-01), and let `PlayfieldEntities` be seen as
  `IEntityListView` by the classes that only draw or update. Session 2 lists the mutation sites so the
  change is provably safe.
  Status: read (declarations); mutation sites to be listed in session 2.
```

```
[Minor] STR-19, NAM-13a src/Robotron2084/Level/WallDoors.cs:38 — `IReadOnlyList<WallDoor> Doors =>
  [.. _doors.Values.Where(door => !door.IsShut())];` — a property that builds a new list every time it is
  read; src/Robotron2084/AttractMode/AttractStoryline.cs:113 builds a new array per call the same way.
  Why: a getter that allocates looks like a field read at the call site, so the cost is invisible and grows
  with whoever discovers they want it in a loop; and `Doors` does not say that it means "the doors that are
  open" (NAM-14a: the question the caller asks belongs in the name).
  Fix: `GetOpenDoors()` as a method (the call-site shape then admits work is being done), or a cached list
  updated when a door opens or shuts if the call is hot. Same for `AttractStoryline`.
  Status: scan.
```

```
[Major] SOLID-L src/Robotron2084/Level/Collisions/CollisionResponder.cs:29-40 — twelve hard casts of the
  result the checks report (`((PlayerTouchedElectrode)collisionResult)`, and eleven more) in a table keyed
  by `result.GetType()`.
  Why: the table's key promises the cast is safe, but the compiler does not know that, and adding a new
  `CollisionResult` type with no entry fails at run time in the middle of a wave rather than at build time.
  The class summary is honest about it ("a base type, so the responder casts to the type"), which is the
  leak SOLID-A warns about.
  Fix: make the registration generic — `AddHandler<TResult>(Action<TResult> handler) where TResult :
  CollisionResult` and dispatch through `Action<CollisionResult>` wrappers created at registration; or, if
  the author prefers the table as it reads, keep it and pattern-match with
  `is not PlayerTouchedElectrode typed => throw new InvalidOperationException($"…registered for {typeof(TResult)}")`
  so a mistake names the type (the SOLID-L fallback).
  Status: read (the twelve sites); session 2 will check the dispatcher.
```

## 3. SOLID, beyond the playfield

```
[Note] SOLID-I, SOLID-D src/Robotron2084/Graphics/TextureSet.cs, used by 25 classes across
  src/Robotron2084/Entities and src/Robotron2084/States — every entity and every screen is handed the whole
  `TextureSet` (about sixty texture groups) and uses one to four of them: eighteen of the twenty-five users
  touch **exactly one** member (`Grunt`, `Brain`, `Hulk`, `Prog`, `Quark`, `Gorf`, `Electrode`,
  `BerzerkRobot`, `Spark`, `Spheroid`, `TankShell`, `SkullMarker`, `RescueBonusMarker`, `PlayField`,
  `SettingsState`, `DefineInputsState`, `DeveloperToolsState`, `SpriteTestState`), and 23 of the 25 use four
  or fewer.
  Why: on its own this is SOLID-I's complaint — the classes ask for one frame list and are given sixty —
  and it is why the drawing services are reached through the sprite bag rather than taken directly.
  Decision (13 December, the author): **accepted as a deliberate load-once-and-share decision.**
  **No rework proposed; S4-07 is closed as accepted, and this pass will not raise the shape again.**
  Recorded here so the next reviewer does not spend an afternoon rediscovering it. The chained calls that
  hang off it (`_textureSet.ArcadeText.DrawLargeFontText(…)` — 318 of them across 67 files) are Law of
  Demeter findings and belong to review 1, which already owns that rule; this pass leaves them there.
  Status: scan (counts verified); closed by ruling.
```

```
[Note] SOLID-D src/Robotron2084/RobotronGame.cs and 15 other files — 46 call sites go to static services:
  `Sound.X` 26 sites in 10 files, `Speech.X` 13 in 7, `DeveloperKeys.X` 7 in 3;
  `src/Robotron2084/Level/RobotTaunts.cs:163` hands its own default factory a fresh `new Random()` plus
  `Speech.IsBusy` and `Sound.IsWaveEndMusicPlaying` as method groups.
  Why: the standards name `Sound` and `DeveloperKeys.AttractFastForward` as "the existing ones to shrink,
  not grow", and a factory that supplies its own randomness and its own static questions makes the taunts
  untestable and the source of a tick's random numbers invisible at the call site (TIME-3).
  Fix: the composition root passes the `Random` and the two questions in; the taunt default factory either
  disappears or takes them as parameters. The static services themselves are a known debt — record where
  the 46 sites are so the shrink can be measured (session 8 produces the list).
  Status: read (RobotTaunts) + scan (counts).
```

```
[Note] STR-8 src/Robotron2084/States/GameStateManager.cs:12 — `...Manager` is on the list of names the
  standards forbid because it says container, not job.
  Why: the name is the one the industry uses, but this class's job is specific — it owns which state is
  current and moves between them on the arcade's terms. A reader looking for "what changes the screen"
  will not find it by that name.
  Fix: `GameStateMachine` or `CurrentGameScreen`; if the author keeps `GameStateManager`, record it as an
  accepted exception so the scan can ignore it.
  Status: scan.
```

```
[Note] SOLID-O src/Robotron2084/AttractMode/Models/MovieProcess.cs:113-360 — one 589-line interpreter:
  `ReadOp` dispatches to six `switch (opcode)` blocks by family (`ReadObjectOp`, `ReadPlacementOp`,
  `ReadLifetimeOp`, `ReadFlowOp`, `ReadLoopOp`, `ReadStateOp`), each `case` labelled with the ROM's opcode
  name (`case 26: // RPROG — the 64-step vertical shake`).
  Why: every new attract feature lands in this file, and the behaviour of an opcode sits far from the object
  it changes — which is also why the movie objects hold no rules of their own (S4-05).
  Decision (13 December, the author): **accepted as the ROM's shape; no rework proposed.** Recorded so it is
  not re-opened. Two things the file already does well and should keep: the ROM name on every `case`, and
  `HaltOnUnknownOpcode` (`:363`) rather than a silent default.
  Status: read; closed by ruling.
```

## 4. Badly named variables and methods

```
[Minor] NAM-24 src/Robotron2084/Level/RobotReserve.cs:84-93 — `var roll = random.Next(counts.Values.Sum());`,
  `roll -= count;`, and `throw new InvalidOperationException("The roll was past the last kind.");`
  Why: "roll" is retired for a random number (NAM-24) and it is the author's own rule; the exception
  message carries the retired word into the UI/log path too.
  Fix: `var remainingPicks = random.Next(...)` … `remainingPicks -= count;`, and
  "The pick was past the last kind." (or "No kind covered the random pick.").
  Status: read.
```

```
[Minor] NAM-4 src/Robotron2084/AttractMode/Models/MovieObject.cs:35,78,81,99 —
  `IsLaser`, `IsOnList`, `IsDead`, `IsMonoActive` all `{ get; set; }`;
  src/Robotron2084/AttractMode/Models/MovieProcess.cs:67,73 — `IsShakingUp`, `IsAlive`;
  src/Robotron2084/Audio/Synthesis/BoardMemory.cs:39,45,48 — `IsBackground1On`,
  `IsLaserBallBonusRepeating`, `IsOrganTuneNext`.
  Why: an `Is…` property that can be set is a state change named as a question; the caller writes
  `IsDead = true` where the intent is "die" (NAM-4, and NAM-23's command/query split).
  Fix: **naming only** — with the interpreter's shape accepted (S4-05) nothing here moves. Rename the
  writable ones to the state word the interpreter sets (`Dead`, `OnList`, `MonoActive`, `ShakingUp`,
  `OrganTunePending`) and keep the `Is…` form for read-only questions. If the author would rather keep the
  names as they read against the ROM's flags, say so and this item is closed as accepted too — that is the
  only part of the attract code this pass still raises.
  For `BoardMemory`, which is a register file for the sound board, a settable flag is defensible: rename and
  say in the summary that it mirrors the chip's latch rather than a game question.
  Status: scan.
```

```
[Minor] NAM-23 src/Robotron2084/States/SpriteTest/SpriteTestState.cs:231,288 —
  `private static void AddHeld(bool isLeft, bool isRight, bool isUp, bool isDown, ref int x, ref int y)`
  and its call site — a `void` method that hands its answer back through two `ref` parameters;
  src/Robotron2084/Audio/Synthesis/OscillatorSound.cs:293,405 — `private bool ChangeNoise(out int? noise)`.
  Why: the reader has to open the method to learn that `x` and `y` come out of it, and `ChangeNoise` both
  changes and answers (NAM-23: split, or use the `Try…` idiom with one meaning).
  Fix: `IntVector2 AddHeld(...)` returning the moved stick; for the sound, `HasNoiseChange(out …)` is not
  the fix — ask first (`GetPendingNoiseChange()`), then apply (`ApplyNoiseChange(…)`).
  Note: the other `ref`/`out` hits (32 in 15 files) are mostly the allowed idiom — `TryGetPixelIndex`,
  `TryParseRow`, `TryGetValue`, and `DisplayInfo`'s P/Invoke `out Win32Rect`. `Input/Models/InputBinding.cs`
  (8 of the 32, plus 4 casts) needs a full read in session 8 before anything is said about it.
  Status: scan.
```

```
[Minor] NAM-14a src/Robotron2084/Level/WallDoors.cs:38 — the getter `Doors` actually answers "which doors
  are open".
  Why: the name says the collection, not the question, so `foreach (var door in wall.Doors)` reads as
  "every door" while shut doors are missing (NAM-14a and NAM-13a together).
  Fix: `GetOpenDoors()`.
  Status: scan.
```

For the sweep: the naming checks that the mechanical scan cannot settle — NAM-1 (a name that describes the
process instead of the job), NAM-9/NAM-14b (glossary words), NAM-16 (a parameter name that hides the
argument's meaning), NAM-25/26 (a parameter that is another thing's name), NAM-19 (`Texture2D` not ending in
`Texture`), NAM-2 (unit suffixes) — are read per area in §5 of the ledger. Reviews 1–2 already swept the
signature names once, so session 3 onward only re-checks names the size findings move.

## 5. Hard-to-read expressions

```
[Minor] FMT-2, FMT-1 src/Robotron2084/Graphics/BlitterDraw.cs:104 —
  `var tint = ColourCycleEffect is null ? GamePalette?.GetColour(paletteIndex) ?? Color.White : Color.White;`
  Why: three null tests, a ternary and a coalesce in one line, and the two arms both end in white — the
  reader has to work out that the only interesting case is "cycling off, palette present".
  Fix: name the condition (`bool isStaticColour = ColourCycleEffect is null;`), then an `if` and a
  `return`, with the white default in a named constant (`ColourCycleEffect`'s own no-tint colour, named once).
  Status: read.
```

```
[Minor] FMT-2 13 sites in 10 files — a ternary outside a plain `return`:
  src/Robotron2084/Level/RobotTaunts.cs:184,261,262 (a ternary used as an argument, twice in one call),
  src/Robotron2084/States/Menus/SettingsState.cs:222,225,
  src/Robotron2084/States/Gameplay/PlayingState.cs:250 (`internal int? ShowingPlayerOutNumber =>
  _playerOutMessageTicks > 0 ? _playerOutNumber : null;`),
  src/Robotron2084/Persistence/GameSettings.cs:371,
  src/Robotron2084/Persistence/HighScoreTable.cs:143,
  src/Robotron2084/Audio/BoardVolumeDuringSpeech.cs:25,
  src/Robotron2084/Entities/Stretcher.cs:76,
  src/Robotron2084/States/SpriteTest/SpriteTestEntries.cs:162,
  src/Robotron2084/States/Interlude/EnhancedInterludeState.cs:29.
  Why: FMT-2's rule exists because a ternary in an argument list or an assignment hides which question is
  being asked; `RobotTaunts.cs:261-262` puts two of them inside one call.
  Fix: one named `bool` or `var` per decision before the call, each named after the question
  (`bool isPlayerChicken = …;`).
  Status: scan (the three `RobotTaunts` sites and `PlayingState.cs:250` were read in the scan excerpt).
```

Readability items the sweep has **not** opened yet, and where they will be checked:

- `Level/DifficultyTuning.cs:243` — `var step = (product >> 8) + ((product >> 7) & 1);`: a hand-rolled
  rounding. If it is the ROM's rounding (NUM-3), the line must name the ROM site it copies; session 2.
- `Level/WaveStartSequence.cs:160`, `Level/RobotReserve.cs:26`, `Level/DoorwayReleaseSchedule.cs:29`,
  `Level/RobotTaunts.cs:110` — `||` conditions that ask the same question twice
  (`x is null || x.IsSomething()`); NAM-18/FMT: one question, named. Session 2.
- `Audio/SoundBoard.cs` (72 numeric-literal lines) and `AttractMode/Models/AttractMovieData.cs`
  (189 literal lines) — most of these are ROM tables, which the standards forgive when the summary gives the
  ROM address; session 7 checks that each block carries it rather than assuming it.

## 6. Clean code

```
[Minor] CQS-1, DRY-1 src/Robotron2084/Entities/Player.cs:319, Entities/Brain.cs:499, Entities/Prog.cs:480,
  AttractMode/Models/MovieProcess.cs:552 — the walk-frame formula
  `((int)walkSequence * 3) + WalkCycle[walkCycleIndex]` appears identically in four classes
  (the fourth with the ROM's table reached through `movieData.AnimationFrameCycleTable`).
  Why: the `* 3` is the arcade's three frames per walk step; when that mapping is checked against the ROM
  and changes, four places have to be found by grep, and nothing points from one to the others.
  Fix: one owner — a `WalkCycleFrames.GetFrameIndex(walkSequence, cycleIndex)` (or a method on the existing
  walk-cycle model) — and one XML summary that cites the ROM label for the triple. Check the ROM before
  unifying: if the attract movie's table genuinely differs, the shared owner takes the table as a
  parameter and the difference is named.
  Status: scan (the four lines are identical text).
```

```
[Minor] CMT-10 src/Robotron2084/Entities/Grunt.cs:147, Enforcer.cs:139, Quark.cs:168, Hulk.cs:380,
  Spheroid.cs:285, Spark.cs:143 and six more — entity `Draw` calls pass `Color.White` with no reason at the
  call site.
  Why: CMT-10 wants the caller to say why it is passing a plain colour instead of a palette index; twelve
  unexplained `Color.White` arguments read as "tint does nothing here" without saying which white the arcade
  means (CMT-9's single rule).
  Fix: if `BlitterDraw`'s summary already states the rule once, point the call sites at it by naming the
  argument (`tint: TintNone`) or by a named constant on the drawer
  (`BlitterDraw.ArcadeWhiteTint`), so the sentence is written once and the call sites are short. Session 8
  decides which after reading `BlitterDraw`.
  Status: scan.
```

```
[Note] CMT-3, CMT-5 src/Robotron2084/Entities/Prog.cs (11 sites), Level/PlayField.cs (2),
  Entities/DeadPlayer.cs (2), and eight more files — comments that describe another class's behaviour
  ("no longer", "previously", the other class's timing).
  Why: when the other class changes, the comment becomes false and nobody knows (the standards rate a false
  comment Major, so these are worth reading properly rather than once).
  Fix: session 4 reads all 26 sites against the class that owns each fact.
  Status: scan.
```

Clean-code items to look for per area (not yet searched): duplicated "draw a menu row" code across
`MainMenuState`, `SettingsState`, `DefineInputsState`, `DeveloperToolsState` (all four call the same
`DrawLargeFontText`/`DrawGlyphStatic` pairs — session 5); `InputBinding`'s eight `ref`/`out` members and
whether the binding rules belong to the type (session 8); `ArcadeFrameTimer`/`ArcadeClock`/`ScreenSize`
as the unit vocabulary owners, checked against NAM-2 and NUM-6/7 (session 8).

## 7. What this pass found nothing against (so the author knows the sweep was looking)

- **No warning suppressions anywhere**: no `#pragma warning disable`, no `SuppressMessage`, no `NoWarn`.
- **Build is clean**: `dotnet build Robotron2084.slnx -c Debug` → 0 warnings, 0 errors, so the
  analyzer-enforced rules (complexity over 10 among them) already hold.
- **No broad `catch`** (ERR-1): zero hits for `catch (Exception)` / bare `catch`.
- **No trigonometry outside geometry** (NUM-8): zero `Math.Sin`/`Cos`/`Tan` hits anywhere.
- **No nested types** (STR-3): zero. **No statement on the same line as an `if`/`for`** (FMT-1a): zero.
- Only **2 of 1,851 method bodies** exceed the 50-line cap: the size problem in this codebase is class size
  and coupling, not method length.
- Only two real `TODO`s remain: `PlayField.cs:26` (S4-01) and `FamilyMember.cs:403` (a DENIED feature for
  two-player simultaneous — a plan item, not a defect).

## 8. Summary of what is settled so far

**0 Blocker, 5 Major, 11 Minor, 6 Note** (two of the Notes, S4-05 and S4-07, are accepted ROM-shaped
structures the author has closed; a third, S4-21, is the same decision on the interpreter file).
The most important finding is S4-01/S4-02 together: `PlayField`
is the one class the whole game points at, it already carries the author's own "God class" note, and the six
back-references to it have to be cut at the same time as it is split — otherwise the split just moves the
hub. The questions still open for the author are in ledger §10: how much of a `PlayField` seam plan they
want written down (Q3), and whether `GameSettings` should enforce its ROM ranges itself (Q5).

Not yet reviewed at all: everything in ledger §5 marked `not started` — that is the bulk of `Level/`,
`Entities/`, `States/`, `AttractMode/`, `Audio/`, `Graphics/`, `Hud/`, `Input/`, `Persistence/`,
`Palette/`, `Tuning/`, `Core/`, `Events/`, `Score/` and the composition root. Expect the Minor/NAM/FMT
count to grow substantially as those files are read; expect at most a few more Majors, and those will be
about shape, not behaviour.
