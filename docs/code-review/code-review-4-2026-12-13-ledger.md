# Code review 4 — ledger: what will be checked, where, and how far it has got

Started: 13 December 2026. Status: **IN PROGRESS — session 1 of about 8.**
Reviewer brief (the author's words): encapsulation failures, SOLID violations, clean-code violations,
hard-to-read expressions, badly named variables and methods, god classes.
**Invincibility code is out of scope by request** (§1.2). `tools/` and Python are out of scope by request.

This file is the work order and the progress record. The findings themselves live in
[`code-review-4-2026-12-13-issues-and-recommendations.md`](code-review-4-2026-12-13-issues-and-recommendations.md).

## 0. How to resume this review (protocol for the next session)

1. Read §0 and §5 here. Take the first area whose status is `not started` in §5, in priority order (P1 first).
2. Run the scans in §9 so the leads are fresh (the code moves between sessions).
3. Read the named files in that area's detail block (§5.x) **in full**, plus any file the scans flag.
4. Write each finding into the findings file in the format of §2.3, with the finding number from §7's sequence.
5. Set the area's status to `reviewed (date)`, fill in the finding numbers, and update the counter in §0.
6. Anything that needs the author's decision goes to §10, not into a fix.

**Counter:** areas reviewed **0 / 17**. Findings so far: **0 Blocker, 5 Major, 11 Minor, 6 Note** (all from the
mechanical pre-screen plus targeted reading; every one is listed in §7 and in the findings file).
Two of the Notes are **accepted structures closed by the author on 13 December** — the attract-mode opcode
interpreter over `MovieObject`/`MovieProcess`, and the single shared `TextureSet` (§10.1). Do not raise
those shapes again in later sessions; naming and readability defects inside those files are still fair game.

Rules of engagement carried over from the same-day reviews 1–3 (do not repeat them):

- `code-review-2026-12-13.md` — clean code, magic numbers, Law of Demeter, CMT and NAM violations.
- `code-review-2-2026-12-13.md` — method names, collection-query ownership, "class looking at another class's data".
- `code-review-3-2026-12-13.md` — list copies and `Span<T>` opportunities.
- This pass (4) is the **structure** pass: god classes, seams, encapsulation, dependency shape, readability of
  expressions. Where 1–3 already own a finding, cite it and do not re-argue it.
- **No code is changed by this review** (FID-5). Findings and recommendations only.

## 1. Scope

### 1.1 In scope

`src/Robotron2084/**/*.cs` — **429 files, 49,614 lines** (every line counted, `bin/`, `obj/`, `.pi/` excluded).

| Area | Files | Lines | Area | Files | Lines |
|---|---:|---:|---|---:|---:|
| `Entities` | 82 | 11,237 | `AttractMode` | 19 | 2,383 |
| `Level` | 96 | 9,583 | `Tuning` | 26 | 2,243 |
| `Audio` | 59 | 7,312 | `Hud` | 18 | 2,057 |
| `States` | 44 | 6,242 | `Persistence` | 13 | 1,403 |
| `Graphics` | 22 | 3,081 | `Input` | 19 | 1,259 |
| `Palette` | 8 | 1,274 | `Core` | 11 | 669 |
| root (`RobotronGame.cs`, `Program.cs`, `AssemblyInfo.cs`) | 3 | 506 | `Events` | 6 | 159 |
| `Score` | 3 | 206 | | | |

Reference material is read for context, never reviewed: `ref/original-source`, `asm/robomame.asm`,
`docs/arcade-fidelity-notes.md`.

### 1.2 Excluded: invincibility code (author's instruction)

When one of these lines is the only reason a scan hit appears, record the hit as
`excluded (invincibility)` in §5 and do **not** raise a finding on it. Anchor list (word: `invincib*`,
`invulnerab*`, `indestructib*`):

| Anchor | Hits | What sits there |
|---|---:|---|
| `src/Robotron2084/Entities/Player.cs` | 25 | the invincibility window on the player |
| `src/Robotron2084/Level/EnemyKinds.cs` | 11 | per-kind invincibility rows |
| `src/Robotron2084/Tuning/PlayerTuning.cs` | 9 | `PlayerInvincibleForTesting` and friends |
| `src/Robotron2084/Level/PlayField.cs` | 8 | field response to an invincible player |
| `src/Robotron2084/Level/Collisions/CollisionResponder.cs` | 7 | `EnemyTouchedInvinciblePlayer` handling |
| `src/Robotron2084/Entities/Collections/PlayerList.cs` | 7 | queries over protected players |
| `src/Robotron2084/RobotronGame.cs` | 5 | dev-key plumbing |
| `src/Robotron2084/Level/Models/PlayfieldPlayersParams.cs` | 4 | `invincibleForTesting = true` default |
| `src/Robotron2084/Input/DeveloperKeys.cs` | 2 | `PlayerInvincible` static (also SOLID-D) |
| `src/Robotron2084/Level/Models/EnemyKindRow.cs`, `Level/PlayerProgRule.cs`, `States/Attract/AttractState.cs`, `States/Gameplay/PlayingState.cs`, `Level/Collisions/Models/EnemyTouchedInvinciblePlayerResult.cs` | 1–2 each | plumbing |

Noted here so it is not lost, **not** raised as a finding: `PlayfieldPlayersParams.cs:18`
(`bool invincibleForTesting = true`) and `DeveloperKeys.cs:59` are exactly the pattern TEST-2 forbids
(a production default that carries test behaviour) and SOLID-D's static mutable state. Excluded by scope.

### 1.3 Out of scope

- `tools/**` (any language) and every Python file — author's instruction, this pass.
- `tests/**` — **out of scope for this pass** (the author, 13 December: "don't cover tests just now").
  227 `.cs` files; a tests pass can be scheduled separately if the author asks for it later.
- Generated or binary content: `Content/`, `bin/`, `obj/`, `.cache`, `.xnb`.

## 2. The standard being applied

### 2.1 The author's six questions, mapped to the repo's rule IDs

| # | Author's question | Rule IDs in `docs/coding-standards.md` | How it is tested in this pass |
|---|---|---|---|
| 1 | Encapsulation failures | STR-9, STR-10, STR-19, STR-19b, STR-11, NAM-4, TEST-1, SOLID-A | count public/internal setters per class; find getters that hand out a mutable collection the class owns; find state (`Is…`, `LifeState`, phase enums) written or compared outside its owner |
| 2 | SOLID violations | SOLID-S/O/L/A/I/D | who is handed `this`; who implements roles it ignores; downcasts; interface shapes with "except when" in the doc; static service locators |
| 3 | Clean-code violations | CQS-1, DRY-1, DRY-2, STR-5, STR-6, STR-7, STR-15, STR-16, TIME-1, TIME-3, ERR-1..4, CMT-3/4/5/6 | identical code found in several classes; dead/never-used paths; parameter objects that are not passed as objects; duplicated formulas |
| 4 | Hard-to-read expressions | FMT-1, FMT-1a, FMT-2, FMT-3, NUM-1..5, NAM-16, NAM-18 | ternaries outside a plain `return`; mixed ternary/`?.`/`??` in one expression; bit-twiddling without the ROM rounding named; a question asked twice in one condition |
| 5 | Badly named variables and methods | NAM-1..8, NAM-9..15, NAM-16..29, VOC-1 | scan §9 + reading every public signature per area; retired words (`Roll`, `Spec`, `pick`, `pick`, `pick`) |
| 6 | God classes | STR-1, STR-1a, STR-2, STR-2a, STR-3, STR-4, STR-8, SOLID-I | class length, method count, field count, roles implemented, how many of its collaborators receive the whole object |

### 2.2 Severity (the repo's table, §"Severity levels")

`Blocker` = it is wrong / will crash · `Major` = a rule broken in a way that will cost real time ·
`Minor` = rule broken, small cost · `Note` = a question for the author, or a pre-existing issue.
A stale or false comment is Major, never Minor.

### 2.3 Finding format (the repo's format, unchanged)

```
[Severity] RULE-ID src/Robotron2084/<path>:<line> — one-sentence defect
  Why: the concrete consequence, one or two sentences
  Fix: the specific change
```

Each finding also carries this pass's number (`S4-12`) so the ledger's §7 index points at it, and one of
`read` (verified by reading the code) / `scan` (mechanical lead, body not yet read) so the author knows how
much to trust it.

## 3. Whole-tree pre-screen results (13 Dec 2026, session 1)

These are the numbers the sweep will be built on. A scan is a lead generator, not a verdict.

**Size (STR-1a, over 500 lines) — 15 files:**

```
1416  Level/PlayField.cs        605  Entities/Spheroid.cs        550  Entities/Tank.cs
 853  Entities/Brain.cs         589  AttractMode/Models/MovieProcess.cs   551  Entities/FamilyMember.cs
 785  Entities/Player.cs        583  Entities/StripEffect.cs     540  States/Gameplay/PlayingState.cs
 669  Entities/Hulk.cs          573  Audio/Synthesis/WaveTableSound.cs    531  Audio/Synthesis/SoundBoard.cs
 661  Entities/Prog.cs          507  States/Menus/MainMenuState.cs        507  Entities/Quark.cs
```

**Shape of the biggest classes** (method bodies parsed by a brace-depth walk: 1,851 bodies):

| Class | Lines | Methods | Fields | Roles implemented |
|---|---:|---:|---:|---|
| `Level/PlayField.cs` | 1,416 | **92** | 26 | `IRobotFreeze`, `IEntityUpdateAndDraw`, `IWallDoorEvents`, `IDoorwayEvents` |
| `Entities/Player.cs` | 785 | 37 | 23 | entity + laser + death/stretcher + taunt subject |
| `Entities/Brain.cs` | 853 | 32 | 26 | entity + target choice + prog spawn |
| `States/Menus/MainMenuState.cs` | 507 | 25 | — | state + row model + draw |

**Methods over the 50-line cap (STR-2a) — 2 of 1,851:** `Graphics/TextureSet.cs:124` (68) and
`States/SpriteTest/SpriteTestEntries.cs:48` (56). Next longest: `Audio/Synthesis/SingSound.cs:309` (48),
`Audio/Synthesis/CrowdRoarSound.cs:341` (42), `AttractMode/Models/MovieProcess.cs:301` (41),
`Level/PlayField.cs:139` (38, the constructor).

**Scan counts across `src/`:**

| Check | Hits | Files | Worst offenders |
|---|---:|---:|---|
| Law-of-Demeter chain `x.A.B(` (STR-11) | 318 | 67 | PlayField 50, CollisionResponder 22, MainMenuState 16, HighScoreTableState 14, SpriteTestState 14, StorylineState 11, DefineInputsState 10, SpriteTestEntries 10, MidWaveSpawner 10, SettingsState 9 |
| Public/internal auto-setters (encapsulation) | 65 | 15 | MovieObject 15, MovieProcess 13, GameSettings 12, BoardMemory 7, PlayerState 3, PlayerSlot 3, DeveloperKeys 2, GameSession 2, BlitterDraw 2, Sound 2 |
| `ref`/`out` parameters (NAM-23) | 32 | 15 | InputBinding 8, TransportImage 4, WaveParamsGenerator 3, SpriteTestState 2, WallDoors 2, WaveMaterialisation 2 |
| Hard cast `((Type)x)` (SOLID-L) | 35 | 18 | **CollisionResponder 12**, InputBinding 4, SirenSound 2, MovieProcess 2, MusicPacer 2 |
| Expression-bodied properties (NAM-10 triage) | 81 | 48 | PlayField 5, EnhancedInterludeState 5, Spark/Spheroid/TankShell/Hulk/PlayfieldEntities 3 |
| Ternary outside a plain `return` (FMT-2) | 13 | 10 | RobotTaunts 3, SettingsState 2, one each in PlayingState, SpriteTestEntries, EnhancedInterludeState, HighScoreTable, GameSettings, BoardVolumeDuringSpeech, Stretcher, DifficultyTuning |
| Settable bool named `Is…` (NAM-4) | 9 | 3 | MovieObject 4, BoardMemory 3, MovieProcess 2 |
| Static service locators (SOLID-D) | 46 | — | `Sound.X` 26 sites / 10 files, `Speech.X` 13 / 7, `DeveloperKeys.X` 7 / 3 |
| `TextureSet` members used per class (SOLID-I) | 25 users | — | **18 of 25 use exactly one**; 23 of 25 use four or fewer |
| Comment wording that reaches outside its class (CMT-3/CMT-5) | 26 | 14 | Prog.cs 11, PlayField 2, DeadPlayer 2 |
| History/plan wording (CMT-3) | inside the 26 above | | |
| Nested types (STR-3) | 0 | — | clean |
| Statement on the same line as `if`/`for` (FMT-1a) | 0 | — | clean |
| Broad `catch` (ERR-1) | 0 | — | clean |
| Trigonometry outside geometry (NUM-8) | 0 | — | clean |
| `#pragma warning disable` / `SuppressMessage` / `NoWarn` | 0 | — | clean: nothing is hidden from the analyzers |
| `new Random(` outside construction (TIME-3) | 1 | 1 | `Level/RobotTaunts.cs:163` |
| `TODO` left in code | 2 real | 2 | `Level/PlayField.cs:26` ("This class is a God class"), `Entities/FamilyMember.cs:403` |

**Build:** `dotnet build Robotron2084.slnx -c Debug` → succeeded, **0 warnings, 0 errors**. So the analyzer
enforced rules (including complexity over 10) already pass; nothing in this pass is an analyzer problem.

## 4. What the pre-screen already says about the shape of the code

Three structural themes, each of which the per-area sweep must confirm or reject file by file:

1. **`PlayField` is the hub every collaborator points back to.** Six of its collaborators are handed
   `PlayField` itself (`PlayfieldEntities`, `MidWaveSpawner`, `ReserveDoorwaySpawnStrategy` — twice in one
   call — `CollisionResponder`, `WallDoors`, `PlayingState`). The seams to cut it up are the same seams that
   would remove the back-references, so finding 1 and finding 2 must be settled together.
2. **Every screen reaches through `TextureSet` to the drawing services**
   (`_textureSet.BlitterDraw.X(...)`, `_textureSet.ArcadeText.X(...)`), and every entity is handed the whole
   ~60-texture set for the one frame list it draws. **Closed by the author on 13 December as a deliberate
   load-once decision (S4-07): no rework, do not re-raise.** The chained calls themselves stay with review 1.
3. **The attract-mode movie model is an anemic data bag driven by an opcode interpreter**
   (`MovieObject` 15 public setters, `MovieProcess` 589 lines writing them). **Closed by the author on
   13 December: the ROM *is* an interpreter, so the shape is accepted (S4-05, S4-21).** What session 6 still
   checks in that area is naming (S4-10), the walk-formula duplication (S4-16), comments, and anything else
   the file-by-file read turns up.

## 5. The sweep ledger

Priority: **P1** = biggest structural risk and the author's own TODO; **P2** = real code, lower blast radius;
**P3** = small, mostly data and constants. Status is one of `not started` / `in progress` / `reviewed (date)`.

| Area | Files | Lines | Pri | Status | Findings (S4-) | Scan leads to chase |
|---|---:|---:|:--:|---|---|---|
| `Level/` (root files) | 44 | ~5,100 | P1 | **not started** | S4-01..04 seed | PlayField 1,416/92 methods; 50 LoD chains; 8 invincibility hits excluded |
| `Level/Collisions/` | 9 | ~900 | P1 | not started | S4-06 seed | 12 hard casts; 22 LoD chains; result-type registry |
| `Level/Spawning/` + `Level/Waves/` + `Level/Models/` | 43 | ~3,600 | P1 | not started | — | `playfieldEntities` params; MidWaveSpawner 10 LoD; wave tables are ROM data (not flagged) |
| `Entities/` (root entity classes) | 24 | ~7,600 | P1 | not started | S4-18 seed | Brain 853/32; Player 785/37; the shared `TextureSet` (1–4 members used) is accepted, S4-07 closed |
| `Entities/Collections/` + `Entities/Models/` + `Entities/Extensions/` | 58 | ~3,600 | P2 | not started | — | review 2 already owns query ownership here; check names and mutable hand-out only |
| `States/` (Gameplay, Attract, Menus, Interlude, ScoreEntry) | 30 | ~4,400 | P1 | not started | S4-14, S4-20 seeds | MainMenuState 507/25 methods; PlayingState 540 lines; `GameStateManager` name; the `x.A.B(` chains are review 1's, not re-raised here |
| `States/SpriteTest/` + `States/DeveloperTools/` | 12 | ~1,500 | P3 | not started | S4-09 seed | `SpriteTestEntries.cs:48` 56-line method; `AddHeld(... ref x, ref y)` |
| `AttractMode/` + `AttractMode/Models/` | 19 | 2,383 | P1 | not started | S4-10, S4-15 seeds | MovieProcess 589 lines and MovieObject's 15 setters: **shape accepted by the author**, naming and duplication only; `AttractStoryline` rebuilds per read |
| `Graphics/` | 22 | 3,081 | P2 | not started | S4-11, S4-13 seeds | TextureSet 68-line constructor; BlitterDraw:104 expression; `BlitterDraw`/`ArcadeText` injected 2 setters |
| `Audio/` + `Audio/Synthesis/` | 59 | 7,312 | P2 | not started | — | BoardMemory 7 setters; longest methods 48/42/38 lines; 72 literal lines in SoundBoard (ROM register data — check CMT justification per row) |
| `Persistence/` | 13 | 1,403 | P2 | not started | S4-08 seed | GameSettings 12 public setters vs ranges in `Bump…`; `GameSettingsStore.Apply` validation; HighScoreTable 49 literal lines |
| `Input/` | 19 | 1,259 | P2 | not started | — | `InputBinding` 8 ref/out + 4 casts (read carefully: P/Invoke vs results); DeveloperKeys statics (invincibility part excluded) |
| `Hud/` | 18 | 2,057 | P2 | not started | — | SettingsMenu 399 lines; InitialsEditor 387; layout classes with section banners (STR-1) |
| `Palette/` | 8 | 1,274 | P3 | not started | — | HighScorePalette/TunnelPalette: ROM byte tables (justified if the summary gives the ROM address) |
| `Tuning/` | 26 | 2,243 | P3 | not started | — | TransporterTuning 61 literal lines — check every number names its ROM source |
| `Core/` + `Events/` + `Score/` | 20 | 1,034 | P3 | not started | — | `ArcadeRandom`, `ArcadeClock`, `ScreenSize` unit vocabulary (NAM-2, NUM-6/7) |
| root: `RobotronGame.cs`, `Program.cs` | 3 | 506 | P1 | not started | S4-19 seed | 463 lines, 21 fields, composition root: which services are wired, which are static locators |

### 5.1 `Level/` root — the god class (P1, first session)

Read in full: `PlayField.cs` (1,416), `PlayfieldEntities.cs` (326), `WaveMaterialisation.cs` (453),
`WaveStartSequence.cs` (316), `GruntSpeedProgression.cs` (367), `RobotTaunts.cs` (335),
`DifficultyTuning.cs` (248), `RobotReserve.cs` (95), `WallDoors.cs`, `TransportImage.cs`, `DoorwayReleaseSchedule.cs`.
Checks: every role `PlayField` plays; who is handed `this`; which of the 26 fields could live in a smaller
collaborator; whether the 92 methods fall into the five groups named in the findings doc; the `Doors`-style
getter that rebuilds a list; `var roll` in `RobotReserve.cs:84`; the two `this` arguments in
`ReserveDoorwaySpawnStrategy`.

### 5.2 `Level/Collisions/` — the result registry (P1)

Read in full: `CollisionResponder.cs`, `CollisionCheckBatch`/`ModelChecks`, `Models/CollisionResult.cs`
and the result records. Checks: the 12 hard casts against SOLID-L; whether the responder table can be
generic; whether each check really reports rather than acts (the class comment promises it does).

### 5.3 `Entities/` — the robot classes (P1)

Read in full: `Brain.cs` (853), `Player.cs` (785), `Hulk.cs` (669), `Prog.cs` (661), `Spheroid.cs` (605),
`StripEffect.cs` (583), `FamilyMember.cs` (551), `Tank.cs` (550), `Quark.cs` (507), `TankShell.cs` (449),
`Gorf.cs` (413), `BerzerkRobot.cs`, `Enforcer.cs`, `Grunt.cs`, `CruiseMissile.cs`, `Spark.cs`.
Checks: does a robot class own its whole state machine, or does the field poke it; the walk-frame formula
duplicated in `Player`/`Brain`/`Prog`/`MovieProcess` (the shared `TextureSet` these classes take is accepted,
S4-07 closed — do not re-raise it here);
`Prog.cs` 11 comments that reach outside their class (CMT-3/5); expression-bodied getters that hand out state;
whether `Player` (37 methods) should split into player / laser control / death-and-stretcher / score-and-lives.

### 5.4 `States/` — screens (P1)

Read in full: `PlayingState.cs` (540), `MainMenuState.cs` (507), `TitleScreenState.cs`,
`HighScoreTableState.cs`, `DefineInputsState.cs`, `SettingsState.cs`, `AttractState.cs`, `StorylineState.cs`,
`EnhancedInterludeState.cs`, `InterludeScene.cs`, `InitialsEntryState.cs`.
Checks: a state that both owns the game flow and draws rows (SRP); repeated
"draw a row" code across the four menu-like states (CQS-1/DRY-1); `ref`/`out`; ternaries as arguments;
`GameStateManager`'s name and role (STR-8 list).

### 5.5 `AttractMode/` — the movie interpreter (P1)

Read in full: `Models/MovieProcess.cs` (589), `Models/MovieObject.cs` (125), `Models/MovieAction.cs`,
`AttractObjectMachine.cs`, `AttractPageMachine.cs`, `AttractMovieData.cs`, `AttractStoryline.cs`.
Checks (the interpreter's shape is accepted — §4): the retired-word scan and every other name in the area;
`Is…` setters as naming items (S4-10); the walk-formula duplication at `MovieProcess.cs:552` against
`Player`/`Brain`/`Prog` (S4-16); `AttractStoryline.cs:113` rebuilding an array per read;
`AttractMovieData.cs` byte tables (ROM data — justified with the ROM address, not a magic number);
comments that describe another class.

### 5.6 `root` — composition (P1)

Read `RobotronGame.cs` (463, 21 fields). Checks: what is injected versus what is reached for
(`Sound`, `Speech`, `DeveloperKeys`); whether the 21 fields hide responsibilities the shell should not own
(taunt wiring, palette, audio sink, settings persistence).

### 5.7 P2/P3 areas — the fast pass

For each file under ~200 lines: read the class summary, every public signature and every numeric constant
line. Chase only the scan leads named in the area row. Expect mostly Minor/NAM/FMT findings.

## 6. Explicitly **not** to flag (the repo's own carve-outs, restated so this pass does not waste time)

- ROM labels, addresses, `notes §NN` references (CMT-1). Byte tables copied from the ROM
  (`ClassicWaveTable`, `AttractMovieData`, the palette tables) as long as the summary gives the ROM address.
- Deliberate deviations marked "do not revert without asking".
- Anything the analyzers already enforce (the build is clean, so they are doing their job).
- Invincibility code, per §1.2.
- Performance and allocation, owned by review 3; method-name semantics, owned by review 2.

## 7. Findings register (this pass)

| ID | Severity | Rule | Where | One line | Verified by |
|---|---|---|---|---|---|
| S4-01 | Major | STR-1a, STR-1 | `Level/PlayField.cs:26,63` | 1,416 lines, 92 methods, 4 roles; the author's own `// TODO: God class` | read |
| S4-02 | Major | SOLID-D, SOLID-I | `Level/PlayField.cs:145-175` | six collaborators are handed `this`, one twice; `PlayfieldEntities(this)` is a cycle | read |
| S4-03 | Major | STR-19b, STR-10 | `Level/PlayField.cs:194-200,227` | field hands out its mutable `PlayerList`, `PlayfieldEntities`, `LaserSlots` | read (headers) |
| S4-04 | Minor | NAM-24 | `Level/RobotReserve.cs:84-93` | `var roll` and "The roll was past the last kind." — retired word | read |
| S4-05 | **Note (closed, accepted)** | STR-9, SOLID-A | `AttractMode/Models/MovieObject.cs`, `Models/MovieProcess.cs` | the interpreter owns the behaviour, the objects hold state; the author accepts it as the ROM's shape | read (headers) |
| S4-06 | Major | SOLID-L | `Level/Collisions/CollisionResponder.cs:29-40` | 12 hard casts from the result base type | read |
| S4-07 | **Note (closed, accepted)** | SOLID-I, SOLID-D | 25 classes (`Entities/*`, `States/*`) | whole ~60-texture `TextureSet` injected for 1–4 textures; accepted as a load-once decision | scan + partial read |
| S4-08 | Major | STR-9, STR-10 | `Persistence/GameSettings.cs:285-378` | ranges live in `Bump…` methods, not the type: 12 public setters accept any value | read |
| S4-09 | Minor | NAM-23 | `States/SpriteTest/SpriteTestState.cs:231,288` | `AddHeld(…, ref int x, ref int y)` returns results through `ref` | scan |
| S4-10 | Minor | NAM-4 | `MovieObject.cs:35,78,81,99`, `MovieProcess.cs:67,73`, `BoardMemory.cs:39,45,48` | settable bools named `Is…` | scan |
| S4-11 | Minor | STR-2a, SOLID-I | `Graphics/TextureSet.cs:124` | 68-line constructor loading ~60 texture groups | read |
| S4-12 | Minor | STR-2a | `States/SpriteTest/SpriteTestEntries.cs:48` | 56-line `Create` factory | scan (length) |
| S4-13 | Minor | FMT-2, FMT-1 | `Graphics/BlitterDraw.cs:104` | ternary + `?.` + `??` in one expression | read |
| S4-14 | Minor | FMT-2 | 10 files, 13 sites | ternary outside a plain `return` | scan |
| S4-15 | Minor | STR-19, NAM-13a | `Level/WallDoors.cs:38`, `AttractMode/AttractStoryline.cs:113` | getters rebuild a collection/array on every read | scan |
| S4-16 | Minor | CQS-1, DRY-1 | `Entities/Player.cs:319`, `Brain.cs:499`, `Prog.cs:480`, `MovieProcess.cs:552` | the walk-frame formula `((int)walkSequence * 3) + WalkCycle[i]` in four classes | scan (identical text) |
| S4-17 | Minor | SOLID-D, TIME-3 | `Level/RobotTaunts.cs:163` | default factory supplies `new Random()` and reaches `Speech`/`Sound` statics | read |
| S4-18 | Minor | CMT-10 | 12 entity `Draw` sites pass `Color.White` | a plain colour at the call site with no reason given | scan |
| S4-19 | Note | SOLID-D | `RobotronGame.cs`, 46 sites | `Sound` 26, `Speech` 13, `DeveloperKeys` 7 static call sites (the standards' "shrink, do not grow") | scan |
| S4-20 | Note | STR-8 | `States/GameStateManager.cs:12` | `…Manager` is on the banned suffix list; the name says container, not job | scan |
| S4-21 | **Note (closed, accepted)** | SOLID-O | `AttractMode/Models/MovieProcess.cs:113-360` | six `switch (opcode)` blocks in one 589-line interpreter; accepted as the ROM's shape | read |
| S4-22 | Note | CMT-3, CMT-5 | `Entities/Prog.cs` (11), `PlayField.cs` (2), `DeadPlayer.cs` (2) | comments that describe another class's behaviour | scan |

## 8. Session plan (what is left)

| Session | Area | Expected output |
|---|---|---|
| 2 | `Level/` root + `Level/Collisions/` | the `PlayField` split proposal (seams, not a rewrite), responder generics |
| 3 | `Entities/` big classes A (`Brain`, `Player`, `Hulk`) | role splits, texture-supply shape, walk-cycle duplication |
| 4 | `Entities/` big classes B (`Prog`, `Spheroid`, `StripEffect`, `Tank`, `Quark`, `FamilyMember`) | same checks; CMT-3/5 in `Prog.cs` |
| 5 | `States/` + `Level/Spawning|Waves|Models` | menu/state duplication, LoD, drawing-service injection |
| 6 | `AttractMode/` + `root` (`RobotronGame.cs`) | movie model encapsulation, composition root |
| 7 | `Audio/` + `Audio/Synthesis/` + `Palette/` | register/board encapsulation, ROM data justification |
| 8 | `Graphics/`, `Hud/`, `Input/`, `Persistence/`, `Core/`, `Events/`, `Score/`, `Tuning/`, `States/{SpriteTest,DeveloperTools}` + `Entities/{Collections,Models,Extensions}` | the fast pass, and the closing summary |

Tests are out of scope for this pass (the author, 13 December). If a tests pass is wanted later it will be a
separate document, not session 9 of this one.

## 9. Re-running the scans

Two scripts, kept outside the repository (session scratch):

- `C:\Users\Scott\Documents\Strata\Workspace\scan-review-2026-12-13.ps1` — the rule scans of §3
  (writes `scan-report-2026-12-13.txt` in the same folder).
- `C:\Users\Scott\Documents\Strata\Workspace\scan-methods-2026-12-13.ps1` — method bodies, lengths, per-class
  method counts.

Both are PowerShell over `src/Robotron2084`, excluding `bin`, `obj`, `.pi`. They mirror the awk/grep list in
`docs/coding-standards.md` §"Part 2"; where the standards' grep needs PCRE, PowerShell's .NET regex is used.
Known false positives to filter: `controller` matching `roll`; `Color.Black`/`Color.White` matching the
American-spelling scan; `TryGet…`/`TryParse…` in the `ref`/`out` scan (those are the allowed idiom);
ROM opcode names (`RPROG`) in comments for the abbreviation scan.

## 10. Decisions taken, and questions still open

### 10.1 Answered by the author on 13 December — do not ask again

1. **`tests/` is out of scope** for this pass ("don't cover tests just now"). §1.3.
2. **The attract-mode interpreter shape is accepted**: `MovieProcess`'s six `switch (opcode)` blocks driving
   `MovieObject`'s public setters follow the ROM, so **S4-05 and S4-21 are closed as accepted and no rework
   is proposed.** Naming and duplication inside those files are still raised (S4-10, S4-16).
3. **The single shared `TextureSet` is accepted**: ~25 classes take the whole set for one to four textures,
   **S4-07 closed as accepted, no rework.** S4-11 shrinks to the 68-line constructor's length only. The
   `_textureSet.BlitterDraw.X(...)` chains belong to review 1's Law-of-Demeter findings, not this pass.

### 10.2 Still open — ask when the relevant session starts

4. **`PlayField` split (asked in session 2):** does the author want seams described only (this pass's habit),
   or a follow-up refactor plan with the moves listed one by one? The `// TODO` at `PlayField.cs:26` says the
   split is wanted; FID-1a means only *where the code lives* may change, not CLASSIC behaviour.
5. **`GameSettings` setters (S4-08, asked in session 8):** should the type enforce the ROM ranges itself
   (validated value types), or is a public setter acceptable because only the settings page and the store
   write it? This is the only Major left that the author may downgrade on purpose.
6. **Attract `Is…` setter names (S4-10):** naming only, no structural change — accept the rename
   (`Dead`, `OnList`, `MonoActive`) or keep the ROM flag names and close it as accepted?
7. **`PlayField` mutable hand-outs (S4-03, asked in session 2):** read-only views everywhere may touch many
   call sites; how wide may the change go before it is too much churn for one pass?
