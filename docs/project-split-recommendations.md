# Robotron2084 — splitting the project: recommendations

**Status:** recommendations only. No code has been moved and no project has been
created. Approving a recommendation here does not approve doing it in one go —
each phase in §5 is meant to be landed, built, and checked separately.

**Scope:** `src/Robotron2084/Robotron2084.csproj` only — the one `WinExe`,
438 `.cs` files, 51,141 lines of C#. Tests, `tools/`, `docs/` and `asm/` are
out of scope for this document. The 338 non-C# files under `Content/`
(290 PNG, 45 OGG, one spritefont, one `.fx`, `Content.mgcb`) are inventoried
but not recommended for splitting; see R9.

**Date / basis:** measured from the tree at the time of writing (file counts,
MonoGame usage, `using Robotron2084.*` counts, and `git log` churn), not from
folder names alone. Where a count is quoted, it is that measurement.

---

## 1. The principle, and the decision rule that follows from it

### 1.1 Common Closure Principle (CCP)

> Gather into components those classes that change for the same reasons and at
> the same times. Separate into different components those classes that change
> at different times and for different reasons.
> — Robert C. Martin, *Clean Architecture*, ch. 13, "Component Cohesion"

CCP is SRP at component level: a component, like a class, should have one
reason to change. Its practical test is not "is this folder tidy?" but
"when one real change arrives, how many components must change together?"

For this codebase, the realistic change-reasons are:

| Change arrives as… | Examples |
|---|---|
| Arcade fidelity | A ROM routine re-read; a tick, count, or table corrected; a CLASSIC vs EXTENDED flag |
| Balance / tuning | A speed, cap, delay, or score value changed (many are pinned by `docs/coding-standards.md` FID-1b departures) |
| New / changed enemy or effect | A new entity kind, its AI, its spawner, its list, its tuning |
| Presentation / rendering | Sprite, palette, font, or effect change; MonoGame API change |
| Sound board | 6502 board emulation, wave-table data, synthesis algorithm |
| Speech / playback | Voice files, playback, stereo placement, `XNB` reading |
| Input / settings | Bindings, capture UI, saved settings format |
| High scores / persistence | File format, atomic-write behaviour, high-score rules |
| Screen flow | A state, menu, or attract screen's navigation or layout |

A split that puts two of these reasons in one project, or one reason across
several projects, is a CCP violation even if the folders look tidy.

### 1.2 The two tie-breakers (do not let them outrank CCP)

- **Common Reuse Principle (CRP):** do not force a consumer to depend on
  things it does not use. A project should expose only what it needs to
  expose. This is what argues *against* one giant `Robotron2084.Core` that
  everything references "just in case".
- **Reuse/Release Equivalence (REP):** the unit of reuse is the unit of
  release. In a single-player game there is one release, so REP argues for
  *fewer* projects than reuse alone would suggest — one solution, one
  deployable. See §3.

Plus the coupling constraint that overrides both when they conflict:
**Acyclic Dependencies Principle (ADP)** — the project graph must have no
cycles. A cycle cannot be expressed as `ProjectReference`s at all, so any
proposed split that creates one is impossible, not merely undesirable.

### 1.3 Decision rule used below

1. Split only along a change-reason boundary (§1.1), never along a
   type-shape boundary (see R2: `Models/`).
2. A project is only extractable when its dependencies point *outward*
   through a contract, never back at the host or at a sibling implementation.
   If extraction would need a cycle, fix the cycle first (R6).
3. Prefer a folder move when the boundary is not yet load-bearing; prefer a
   project when the boundary must be *enforced* (compiler, CRP, or a second
   consumer already exists — see R4).
4. When in doubt, keep it in the host project. Microsoft's guidance is to
   start with one project and split for reuse, separate concerns, or
   dependency control — not "just in case" — and the same source can always
   be extracted later. CCP's whole point is that a wrong split costs more
   than a late one.

---

## 2. What the audit found

### 2.1 Size and shape

| Folder | `.cs` files | Lines | Files using `Microsoft.Xna.Framework` |
|---|---:|---:|---:|
| `Level` | 96 | 9,636 | 18 |
| `Entities` | 82 | 11,330 | 39 |
| `Audio` | 59 | 7,319 | 6 |
| `States` | 46 | 6,679 | 29 |
| `Graphics` | 29 | 3,752 | 18 |
| `AttractMode` | 19 | 2,383 | 2 |
| `Tuning` | 26 | 2,249 | 1 |
| `Hud` | 18 | 2,144 | 2 |
| `Persistence` | 13 | 1,530 | 0 |
| `Palette` | 8 | 1,298 | 2 |
| `Input` | 19 | 1,281 | 9 |
| `Core` | 11 | 669 | 1* |
| `Score` | 3 | 206 | 0 |
| `Events` | 6 | 159 | 0 |
| Root (`Program`, `RobotronGame`, `AssemblyInfo`) | 3 | 506 | 1 |
| **Total** | **438** | **51,141** | **130** |

\* `Core/ArcadeClock.cs` and `Core/ArcadeFrameTimer.cs` match a `using
Microsoft.Xna.Framework` grep only in XML doc comments; the only genuinely
MonoGame-coupled file in `Core` is `DisplayInfo.cs` (Win32 / `Rectangle`).
That makes `Core` much closer to pure than the raw count suggests.

308 of 438 files (70%) reference no MonoGame type at all. They are not
independently buildable today only because they sit in the same `WinExe` as
the 130 files that are. That gap — not folder count — is the real problem.

### 2.2 `Models/` is a shape, not a reason to change

122 files (28% of the project) live in 13 `Models/` subfolders
(`Entities/Models`, `Level/Models`, `Level/Collisions/Models`,
`AttractMode/Models`, `Audio/Models`, …). 19 of the 122 still use MonoGame
types (`Rectangle`, `Color`, `Texture2D` — e.g. `Entities/Models/StripClip.cs`,
`Graphics/Models/SpriteShape.cs`).

A `Models/` folder groups by *what a type is* (a record, a params bag), not
by *why it changes*. `Level/Collisions/Models/*` changes when
`CollisionResponder` changes; `Entities/Models/Strip*` changes when
`StripEffect` changes; `AttractMode/Models/*` changes when the attract movie
changes. Keeping them in a side-folder means every such change touches two
places, and — worse — a "data-only" project extracted from the `Models/`
folders would still need MonoGame, `Entities`, and `Level` types. It would
be a cycle waiting to be discovered.

### 2.3 The one real cycle: `Level` ↔ `Entities`

Counted by file, `Level` references `Entities` from 40 files and `Entities`
references `Level` from 33. The dependency is concrete, not abstract:

- `Entities/IEntity.cs` — `void Update(GameTime gameTime, PlayField playField)`
- `Entities/Player.cs` and 30+ other entities take a `PlayField` and read
  `PlayField` / `PlayfieldEntities` directly (81 mentions of `PlayField` in
  `Entities`).
- In the other direction, `Level/PlayField.cs` (1,422 lines — by far the
  largest file in the project) constructs and drives every entity list,
  spawner, and `CollisionResponder`, and `Level/Spawning/*` creates concrete
  entities by kind.

`Level/IEntityUpdateAndDraw.cs` already shows the right shape in miniature
(it depends on `IEntity`, not on concrete entities); it just is not used to
break the main loop. Until this cycle is inverted, `Entities` and `Level`
cannot be separate projects, and any folder tidy that pretends they are
independent will lie.

### 2.4 Churn confirms the folders are mostly right — with exceptions

Over the full history, file-touch counts are dominated by `Content`
(1,489), `Entities` (1,448) and `Level` (1,351), then `States` (684) and
`Audio` (571). In the last 200 commits, `Tuning` was touched alone in only
7 commits but together with the rest of the code in 10 — tuning changes do
not arrive in isolation, they arrive *with* the entity or wave they tune.
That is evidence against a standalone `Tuning` project (R3). Conversely
`Audio/Synthesis` was touched alone in 4 of the 10 commits that touched it
at all, and `Persistence` / `Score` / `Events` are small and quiet — good
extraction candidates.

### 2.5 Two hubs everything hangs off

- **`Graphics/TextureSet`** is referenced from 56 files in 10 folders. It is
  the de-facto shared kernel, but it is a MonoGame `Texture2D` bag. Any
  project that needs sprites needs MonoGame — which is fine, provided that
  dependency is explicit in its `.csproj` rather than inherited by being in
  the same assembly.
- **`RobotronGame`** (463 lines) is the composition root: it owns the window,
  the fixed-timestep loop, and constructs `TextureSet`, input, high-score
  store, palette animator, and `GameStateParams` once in `LoadContent`. It
  is the only place that should know about all of the above at once. Keep
  that property when splitting (R10).

---

## 3. Overall shape: a modular monolith in one solution

**Recommendation R1 — keep one solution, one deployable, multiple
projects. Do not create separate repositories, and do not create a project
per folder.**

Justification:

- There is exactly one consumer of the game code: the game itself
  (`tools/Robotron2084.SoundPlayer` is the one partial exception — see R4). REP
  says the unit of reuse should equal the unit of release; here both are
  the game. Separate repos would buy independent release cycles that do not
  exist, at the cost of cross-repo `ProjectReference`s and version skew.
- A *project* reference is a compiler-enforced boundary; a *folder* is a
  suggestion. Microsoft's own framing: a project is a build unit producing
  one assembly, and "a project can only use types from projects it
  explicitly references" — that enforcement is the entire payoff of
  splitting, and it is only available at project level.
- One project per top-level folder (16 projects) would be the opposite
  error: `Score` (3 files), `Events` (6) and `Palette` (8) are not
  change-reasons that need their own release unit, and several folders
  (`Level`, `Entities`) are not yet separable at all (§2.3). The target in
  §6 is 8–9 projects, not 16.

`Directory.Build.props` already applies analyzers and `TreatWarningsAsErrors`
to every project in the tree, so new class-library projects inherit the
standard for free; `global.json` / the MTP runner is unaffected.

---

## 4. Phase 0 — folder-only moves (no `.csproj` changes)

Do these first. They cost no build risk and they make the later project
extractions obvious. Every move should keep the namespace equal to the
folder path (Microsoft's convention; the tree already follows it).

### R2 — Dissolve `Models/` as an organising principle

Move each `Models/` file into the folder of the behaviour that owns it
(`Level/Collisions/Models/*` → `Level/Collisions/`,
`Entities/Models/Strip*` → alongside `Entities/StripEffect.cs`,
`AttractMode/Models/*` → `AttractMode/`), and drop the `.Models` namespace
suffix. Keep a `Models/` subfolder *only* where the types are genuinely
shared contracts consumed by two or more behaviours — e.g. `Core/Models`
(`Direction8`, `IntVector2`, `ScaleMode`) and `Events/Models`.

Justification: CCP (§1.1, §2.2). A change to a collision result, a strip
effect, or an attract movie should touch one folder. The 19 MonoGame-using
"models" stop looking like pure data, which they are not. This is a pure
rename/move; `dotnet build` is the only check.

### R3 — Distribute per-entity `Tuning`, do not extract a `Tuning` project

Move `PlayerTuning`, `TankTuning`, `GorfTuning`, `QuarkTuning`,
`StripEffectTuning`, `EnforcerTuning`, etc. into the folder of the entity
they tune. Keep a small central `Tuning/` (or, after Phase 1, `Core/`)
only for genuinely cross-cutting tables: `CollisionSizes`,
`ScreenTuning`, `SoundTuning`, `WavePaletteTables`.

Justification: CCP, backed by churn (§2.4) — tuning changes arrive with
the entity they tune, not alone. A `Tuning` project would force every
entity change to be a two-project change, and `StripEffectTuning` already
depends on `Entities` types, so a `Tuning → Entities` edge would point the
wrong way for a "constants" library. (Note `Tuning/WavePaletteTables.cs`
is the one MonoGame file in the folder; it belongs with `Palette` /
`Graphics`, not with constants.)

### R5 — Split `Level` by sub-feature inside the folder

The folder is already partly there (`Collisions/`, `Spawning/`, `Waves/`).
Complete it: `Level/Playfield/` for `PlayField`, `PlayfieldEntities`,
`PlayfieldLayout`, `PlayfieldWall`, `WallDoor(s)`, `PlayerAppear`,
`PlayerState`; `Level/Session/` for `GameSession`, `LivesCounter`,
`GameSession`-adjacent flow; leave `Collisions/`, `Spawning/`, `Waves/`
as they are. `Level/Models` disappears under R2.

Justification: `PlayField` (1,422 lines) is currently a dumping ground for
wall, door, player-appear, and wave-start concerns that change for
different reasons. This is the folder-level preparation for R6 — the
`PlayField` contract that `Entities` needs is a *subset* of this folder,
and it should be visible before it is extracted.

### R7 — Group `Entities` by kind, keep `Collections/` together

`Entities/Player/` (Player, PlayerLaser, DeadPlayer, Stretcher,
RescueBonusMarker, SkullMarker, ScoreBurst), `Entities/Enemies/`
(Grunt, Hulk, Electrode, Tank/TankShell, Quark, Prog, BerzerkRobot,
CruiseMissile, Enforcer, Brain, FamilyMember, Gorf, Spark, StripEffect),
keeping `Collections/` (the 22 `*List` wrappers) and the `I*` interfaces
at `Entities/` root.

Justification: "add a new enemy kind" is one change-reason (§1.1) and
currently touches `Entities/`, `Entities/Collections/`, `Entities/Models/`,
`Level/Spawning/`, `Level/Waves/`, and `Tuning/`. Grouping by kind does
not fix the `Level` half of that, but it makes the `Entities` half a single
folder, which is what R6's contract extraction then works from. Do not
split `Collections/` away from its entity kinds — the lists *are* the
entities' collection behaviour and change with them.

### R8 — `Hud` and `Palette`: folders only for now

Leave both in the host project. `Hud` (18 files, 2 MonoGame) is high-score
and settings *presentation* and is consumed almost only by `States`;
`Palette` (8 files, 2 MonoGame) is colour processes driven by
`WavePaletteTables`. Both are small, quiet, and coupled to drawing.

Justification: CCP does not require a project for every cohesive folder —
only for boundaries that must be enforced or reused. Splitting either now
would add a `ProjectReference` edge for no change-reason gain. Revisit
`Palette` only if it is ever needed without MonoGame drawing; revisit
`Hud` only if the high-score *rules* (not the drawing) need to change
independently of screens.

---

## 5. Phase 1 — project extractions, in order

Order matters: each extraction's precondition is the previous one's output.
Do not start with `Entities` or `Level` — they are the hardest and the
most coupled (§2.3).

### R4 — First: `Robotron2084.Audio.Synthesis`

New class library containing `Audio/Synthesis/` (25 files) and
`Audio/Synthesis/Models/` (4 files) — 29 files, 0 MonoGame references, and
its only `Robotron2084.*` dependencies are its own `Synthesis.Models`.

Justification: this is the cleanest CCP boundary in the project. Sound-board
emulation (6502 cycles, wave tables, synthesis algorithms) changes for
arcade-fidelity reasons and for *no other* reason; playback, speech, and
stereo placement change for completely different ones. It is also the only
candidate with a second consumer already in the tree:
`tools/Robotron2084.SoundPlayer` exists to play board sounds "exactly as the
game does" and currently references the whole `WinExe` for them — after
this extraction it can reference the synthesis library (and `Audio`'s
tables) instead of dragging in `Content`, `States`, and the window. That
is REP + CRP in one move. Keep `SoundBoardRenderer` in the host/`Audio`
project: it is the one file bridging `Audio` → `Synthesis`.

Precondition: none. Verification: `dotnet build` of the solution;
`SoundBoard` behaviour unchanged (it is pure computation — the existing
test suite exercises it without a window, though tests are out of scope
for this document).

### R6 (prerequisite) — Invert `Level` ↔ `Entities` through an `IPlayField` contract

Before either side becomes a project: extract a narrow read/notify
contract — call it `IPlayField` — from `PlayField`, containing exactly
what entities read today (`PlayField` / `PlayfieldEntities` accesses:
bounds, walls/doors, positions of the things they must avoid or collect,
and the event-raising the entities already use via `IGameEvents`).
`IEntity.Update(GameTime, IPlayField)` replaces the concrete parameter;
`PlayField` implements it; `Entities` never names `Level` again.

Justification: ADP. This is the *only* change that makes the two largest
folders separable, and it is also a CCP win on its own: an entity's
behaviour should be closed against "the playfield implementation changed"
— it should only depend on the slice of playfield it actually uses. Keep
the contract in `Core` (Phase 1, second) or in a small
`Robotron2084.Entities.Contracts` if the author prefers one project per
module with a separate contracts assembly (see §6, note on Contracts/Core
split). Do not put the contract in `Level`: that leaves the cycle intact.

Risk / caution: this touches the `Update` signature of every entity and
every test double that implements `IEntity`. It is the single riskiest
step in this document; land it as its own change, with the full build and
test run green, before any project is created around it.

### R6a — Second: `Robotron2084.Core`

New class library: `Core/` minus `DisplayInfo.cs` (11 files, effectively
0 MonoGame — see §2.1), plus `Events/` (6 files, 0 MonoGame) and the
`IPlayField` contract from R6. `DisplayInfo` stays in the host: it is
Win32/`Rectangle` platform code, and platform code is a different
change-reason from clock/random/geometry.

Justification: `Core` + `Events` are referenced from every folder in the
project (36 files in `Entities` alone use `Core`). A stable, abstract
kernel is exactly what CCP/CRP want at the bottom of the graph: it changes
rarely (churn: 128 `Core` touches over the whole history), and everything
above it depends on it, never the reverse. `Events` belongs here rather
than as its own project: it is 6 files, its only dependencies are
`Core.Models` and one `Level.Models` type (`GameEventKind`'s payload) —
that one edge must be broken by moving the payload type into `Core` as
part of this extraction, otherwise `Core` would depend on `Level`.

Precondition: R6 (the contract lives here). Verification: `dotnet build`;
no project may reference `Core` *and* be referenced by it.

### R6b — Third: `Robotron2084.Persistence`

New class library: `Persistence/` (13 files, 0 MonoGame).

Justification: persistence (atomic file writes, high-score stores, settings
stores, `CrashLog`) changes for file-format / robustness reasons only, and
nothing in the game should need to change when a store's on-disk format
does. Precondition: break its two `Input` dependencies —
`ControlSettingsStore` references `Input` / `Input.Models`. The clean fix
is to persist a plain stored-shape DTO in `Persistence` and map it to
`ControlSettings` in the host/`Input` project, so the arrow points
`Input → Persistence`, never back. Without that, `Persistence` would
depend on the MonoGame-coupled `Input` models and the extraction would
drag the whole input stack in with it.

### R11 — Fourth: `Robotron2084.Level` and `Robotron2084.Entities`

Only after R6/R6a: extract `Level/` (96 files) and `Entities/` (82 files)
as class libraries, both referencing `Core`, `Graphics` (R12), `Events`
(via `Core`), and `Tuning` only via the distributed per-entity constants
from R3 — i.e. entities take their constants with them. `Level`
references `Entities` (concrete kinds, spawners, `CollisionResponder`);
`Entities` references `Core` only (plus `Graphics` abstractions and
`Input.Models` for player input — see R12 note). `Level.Waves` (6 files,
0 MonoGame) stays inside `Level` for now: wave tables change with
`WaveParams` and the wave-start sequence, not alone.

Justification: these are the two folders with the most churn and the
most distinct change-reasons (§2.4). Once the cycle is inverted they are
the two largest, most valuable boundaries in the project: a fidelity fix
to an enemy's AI touches `Entities` alone; a wave-table or doorway change
touches `Level` alone. Do not split further inside either project yet —
`Level/Collisions` (18 files, 0 MonoGame) is tempting as its own project,
but `CollisionResponder` and its result types name concrete entities, so
a collisions-only project would depend on `Entities` while `Entities`
depends on `Core`'s `IContactTest` — workable, but premature until the
contact-test contract is pulled into `Core` alongside `IPlayField`.
Record that as a possible Phase 2, not a Phase 1 commitment.

### R12 — `Robotron2084.Graphics` and `Robotron2084.Audio` (presentation libraries)

Extract `Graphics/` (29 files) as a class library referencing MonoGame
explicitly, and `Audio/` minus `Synthesis/` (30 files) referencing
MonoGame + `Audio.Synthesis`. `TextureSet`/`TextureFactory` stay in
`Graphics` — they are its public surface, and every consumer already
treats them as the sprite hub (§2.5). The 11 XNA-free files in `Graphics`
(`FireworkDirections`, `WilliamsLogoPath`, `TexturePaths`, …) stay in
`Graphics` too: they are drawing geometry, not a separate reason to
change; a pure-math library split there would be CRP over-engineering.

Justification: presentation changes (sprites, palette effects, speech
playback) are a different reason from game rules, and MonoGame is a
separate *external* change-reason (framework upgrade) that should be
confined to the two projects that actually reference it, instead of
being inherited by the whole solution because one `WinExe` does. `Input`
is deliberately **not** in this phase: 9 of its 19 files use MonoGame
(`Keys`, `GamePadButtons`), so an `Input` library would still be
MonoGame-coupled; splitting it into pure `Input.Abstractions` +
MonoGame polling adapters is a real design decision (it forces a decision
about what an `InputSnapshot` is without `Keys`), and it should be taken
deliberately, not as part of a bulk move. Recommendation: leave `Input`
in the host until that decision is made; it is only 19 files.

### R13 — `States` stays in the host project

`States/` (46 files) plus `RobotronGame`, `Program`, `app.manifest`, and
`Content/` remain the `WinExe`. `States` is the composition of every
other project: `GameStateParams` alone references `Graphics`, `Input`,
`Level`, `Persistence`, and `States.Attract`. `AttractMode` (19 files)
stays with it — its only external consumer is
`States/Attract/StorylineState`, and the attract movie data changes with
the screens that play it.

Justification: CCP does not reward extracting the layer that *composes*
everything; it rewards extracting the layers that change *independently*.
`States` changes whenever any feature it displays changes, so it will
change as often as the rest of the game regardless. Making it a library
would buy a `ProjectReference` and nothing else. `Content/` must stay
with the host regardless: the MonoGame content pipeline
(`MonoGame.Content.Builder.Task`, `Content.mgcb` `/outputDir`) is
per-project, and splitting content into a library project would break the
`.mgcb` build rather than improve it.

---

## 6. Target shape (after Phase 1)

```
Robotron2084.slnx
├── src/
│   ├── Robotron2084/                    WinExe — host, Content/, Program, RobotronGame, States/, AttractMode/, Input/, Hud/, Palette/, DisplayInfo
│   ├── Robotron2084.Core/               classlib — clock, random, geometry, Direction8/IntVector2, Events, IPlayField, IContactTest
│   ├── Robotron2084.Audio.Synthesis/    classlib — 6502 sound-board emulation (pure .NET)
│   ├── Robotron2084.Audio/              classlib — SoundEngine, voices, speech, playback (MonoGame)
│   ├── Robotron2084.Graphics/           classlib — TextureSet/TextureFactory, sprite + effect drawing (MonoGame)
│   ├── Robotron2084.Entities/           classlib — entities, Collections, per-entity tuning
│   └── Robotron2084.Level/              classlib — PlayField, GameSession, Spawning, Waves, Collisions
└── tests/ … (out of scope here)
```

Dependency direction (acyclic, ADP):

```
Host ──► States (inside host) ──► Level ──► Entities ──► Core
   │                │                │          └─► Graphics
   │                ├──► Graphics    └─► Graphics, Core
   │                ├──► Audio ──► Audio.Synthesis, Core
   │                └──► Core, Persistence (via Level/Host)
   └─► Persistence ──► Core
Audio.Synthesis ──► (nothing in this solution)
Core ──► (nothing in this solution)
```

Every arrow points downward; no project references a sibling implementation
except through `Core` contracts, and `Audio.Synthesis` and `Core` reference
nothing at all. If a proposed move would need an upward arrow, that move
is not ready — it means a contract is missing, as with `IPlayField`.

**Note on Contracts/Core splitting:** some modular-monolith guidance splits
each module into a `.Contracts` (interfaces + DTOs) and a `.Core`
(implementation) project. This document recommends *one* project per module
for now, with contracts living in `Core` or in the module that owns them,
because the game has one consumer and the contract surface is small
(`IPlayField`, `IContactTest`, `IEntity`, `IPlayerInputSource`,
`IGameEvents`). Revisit only if a module gains a second, independent
consumer — the way `Audio.Synthesis` already has one in `tools/`.

---

## 7. Explicitly do not split

- **One project per top-level folder** (16 projects). `Score` (3 files)
  folds into `Level` or `Core` as part of R6a/R11; `Events` folds into
  `Core` (R6a); `Tuning` distributes (R3). None of these earns a project.
- **`Models/` as a project** (§2.2). It would be cyclic and MonoGame-coupled.
- **Separate repositories** (§3). No independent release cycles exist.
- **`Content/` into a library.** The `.mgcb` pipeline is per-project (§R13).
- **`Level` before `Entities`, or either before R6.** The cycle makes the
  first extraction impossible and the second one lie.
- **A generic `Robotron2084.Shared` / `Common` dumping ground.** CRP
  (§1.2): if a type does not change with `Core`'s clock/geometry reason,
  it does not belong there. `Core` is a kernel, not a utility drawer.

---

## 8. Sequencing and verification

| Step | Action | Gate before proceeding |
|---|---|---|
| 0 | Folder moves only: R2, R3, R5, R7, R8 | `dotnet build` green; no namespace/folder mismatch |
| 1 | R4: `Audio.Synthesis` library | `dotnet build` green; `Robotron2084.SoundPlayer` still builds (retarget its reference when convenient) |
| 2 | R6: `IPlayField` contract inversion | `dotnet build` + full test run green; **stop and review before any project moves** |
| 3 | R6a: `Core` library (+ `Events`, contract, payload move) | No upward `ProjectReference`s; `dotnet build` green |
| 4 | R6b: `Persistence` library (+ stored-shape DTO) | `Input → Persistence` arrow only; `dotnet build` green |
| 5 | R11: `Entities`, then `Level` libraries | `dotnet build` green; no `Entities → Level` reference remains |
| 6 | R12: `Graphics`, `Audio` libraries | MonoGame references only in those two + host; `dotnet build` green |

Land each step as its own commit series, in this order, and re-run the
build (and the existing tests, which are out of scope for this document
but not for the work) at every gate. If a gate fails because a hidden
dependency was missed, that dependency is the next contract to extract —
do not "fix" it by adding a reference back upward.

---

## 9. Open decisions for the author

1. **Input:** split into pure abstractions + MonoGame polling adapters, or
   leave `Input` in the host indefinitely? (R12.) The deciding question is
   whether `InputSnapshot`/`ActionBinding` should ever be expressible
   without `Microsoft.Xna.Framework.Input`.
2. **Collisions as its own project** in Phase 2, once `IContactTest` is in
   `Core`? (R11.) The deciding question is whether collision rules ever
   change without entity changes.
3. **AttractMode** as its own library once `States` is the only consumer
   and `TextureSet` is in `Graphics`? (R13.) The deciding question is
   whether attract-movie data (page scripts, opcodes) changes on its own
   schedule from the screens.
4. **Palette** with `Graphics`, or with `Tuning`'s `WavePaletteTables`
   once that moves? (R3, R8.)

---

## Appendix — sources

- Martin, R. C. *Clean Architecture: A Craftsman's Guide to Software
  Structure and Design*, ch. 13, "Component Cohesion" — CCP, CRP, REP,
  ADP; CCP as "SRP restated for components". (Pearson excerpt of the
  chapter, `CleanArchitecture` ch. 13.)
- Microsoft Learn, "Program organization — C#" — solution / project /
  assembly / namespace hierarchy; when to create a separate project
  (reuse, separate concerns, control dependencies); match namespaces to
  folder structure; don't split prematurely.
- Modular-monolith guidance used for the Contracts/Core discussion in §6
  and §3: CodeOpinion, "Solution & Project Structure of a Loosely Coupled
  Monolith"; Milan Jovanović, "How to Build a Modular Monolith in .NET
  Step by Step"; Mert Özen, "Modular Monolith Solution Structure in .NET:
  Module Projects, internal and Module Registration" — cross-module
  references through contracts only, host references implementations.
- MonoGame project structure (host + libraries + content pipeline kept in
  the executable project): Paul's Particles, "Setting Up A (MonoGame)
  .NET Project".
- Local evidence: `git ls-files`, `using` counts, MonoGame-reference
  counts and `git log` churn quoted in §2, measured on
  `src/Robotron2084` at the time of writing. The existing standards in
  `docs/coding-standards.md` (FID-1, FID-1b) define the change-reasons
  in §1.1 that the boundaries in §4–§6 are drawn around.
