# Robotron2084 — Senior Code Review (in progress)

**Reviewer stance:** strict. Focus on encapsulation failures, SOLID violations, clean-code
violations, hard-to-read expressions, and badly named variables/methods. God classes called out
explicitly.

**Scope:** `src/Robotron2084` (C#). Out of scope by request: `tools/`, Python scripts, test code.
Explicitly ignored: invincibility / invulnerability code (mentioned only where it is a naming or
encapsulation problem that reaches beyond that feature).

**Status legend:** 🔴 Serious · 🟠 Notable · 🟡 Minor

## Namespace progress

| Namespace | Status | Findings |
|---|---|---|
| Root (`Robotron2084`: Program, RobotronGame) | ✅ done | 12 (3 🔴) |
| `Core`, `Events`, `Score` | ✅ done | 20 (7 🟠) |
| `Entities` — Brain, Player, BerzerkRobot, Grunt, FamilyMember | ✅ done | 24 (6 🔴) |
| `Entities` — remaining entity classes | ✅ done | 21 (4 🔴) |
| `Entities.Collections` / `.Extensions` / `.Models` | ✅ done | 30 (6 🔴) |
| `Level` (PlayField cluster) | ✅ done | 22 (2 🔴) |
| `Level.Models` / `.Waves` / `.Collisions` / `.Spawning` + loose `Level` files | ✅ done | 26 (7 🔴) |
| `Input` (+ `.Models`, `.Extensions`) | ✅ done | 17 (1 🔴) |
| `Audio` (+ `.Models`, `.Synthesis`) and `AttractMode` (+ `.Models`) | ✅ done | 24 (3 🔴) |
| `States` (+ Attract, Gameplay, Interlude, Menus, ScoreEntry) | ✅ done | 26 (1 🔴) |
| `Graphics` (+ `.Models`) and `Hud` (+ `.Models`), incl. `Tuning/HudLayout.cs` | ✅ done | 26 (7 🔴) |
| `Persistence`, `Palette`, `Tuning` | ✅ done | 24 (5 🔴) |

**All namespaces reviewed. Total 272 findings — 45 🔴 serious, 150 🟠 notable, 77 🟡 minor** (a finding bullet may cover
several call sites; counts were taken from the bullets below).

**Excluded by request:** `tools\**.py`, `tests\`, `asm\`, `ref\`, and the developer-tooling states (`DeveloperTools`,
`SpriteTest`, `SoundTest`, `SpeechTest`). Invincibility / invulnerability code is not assessed; where it appears above it
is only as one instance of a wider pattern (public settable state, static mutable globals).


---

### ✅ Reviewed: `Robotron2084` (root — `Program.cs`, `RobotronGame.cs`)

**God class / SRP:** `RobotronGame` (463 lines) is the application shell *and* the composition root
*and* the global key router *and* the state factory. It constructs 12 concrete state types
(`TitleScreenState`, `StorylineState`, `AttractState`, `HighScoreTableState`, `DeveloperToolsState`,
`SettingsState`, `DefineInputsState`, `SoundTestState`, `SpeechTestState`, `MainMenuState`,
`PlayingState`, `GameOverState`) plus it reaches into `WaveClearState`. Every new screen forces an
edit to the shell — OCP violation as well as SRP.

- 🔴 `L135-176, L169-171` **[DIP]** All services are `new`-ed inside `LoadContent` and stored as
  `null!` fields (`_controlSettings`, `_gameSettings`, `_highScoreStore`, `_playerInputSource`,
  `_textureSet`, `_paletteAnimator`) — construction is deferred into a framework callback, so
  nothing can be substituted in a test and every field is a latent `NullReferenceException` until
  `LoadContent` runs → build the graph in the constructor (or a small `GameServices`/`CompositionRoot`
  class) and hand `GameStateParams` to the shell as an injected dependency.
- 🔴 `L227, L240, L428` **[DIP]** `Sound`, `Speech` are static global services with mutable state —
  30 `Sound.*` + 13 `Speech.*` call sites across 13 files call them directly. The interfaces
  `IAudioSink`, `ISoundBoard`, `ISpeechVoice` already exist but are bypassed at every call site →
  inject `ISoundBoard`/`ISpeechVoice` (or an `IGameAudioFacade`) into states, `PlayField` and
  spawners, and delete the static entry points.
- 🔴 `L209-210` **[ENCAPSULATION]** `Sound.AttractMuted = isAttractSilent;` /
  `Speech.AttractMuted = isAttractSilent;` — global mutable flags written from the shell and read
  deep inside the audio layer, so mute policy is invisible at the call sites that are being muted →
  make muting a property of an injected audio policy object the caller resolves once per frame.
- 🟠 `L207-208` **[OCP/READABILITY]** `_gameStateManager.CurrentGameState is IAttractState || (_gameStateManager.CurrentGameState as WaveClearState)?.IsAttractMode == true` —
  mixes an interface test with a concrete downcast in one boolean. `WaveClearState` is special-cased
  because it can be an attract demo → give `IGameState` an `IsAttractScreen` (or `bool IsAttractDemo`)
  member so the shell asks the state instead of pattern-matching concrete types.
- 🟠 `L417-419` **[ENCAPSULATION / Law of Demeter]** `gameSession.GetCurrent().ScoreBoard.SetScore(...)` —
  the shell drills three levels into a session and overwrites a score it does not own →
  `GameSession.LoadQualifyingScore(int)` (or a dedicated test hook) keeps the invariant inside `GameSession`.
- 🟠 `L137-138, L179-184` **[CC]** `_renderTarget2D`, `_spriteBatch` and the `Effect` loaded at
  `L153` are never disposed; `OnExiting` only shuts `Sound`/`Speech` down → implement `Dispose(bool)`
  and dispose the render target, sprite batch and effect.
- 🟠 `L186-218` **[SRP/CC]** `Update` performs nine distinct jobs (exit key, presentation keys, attract
  dev keys, start keys, dev-tools key, invincibility key, attract-mute policy, palette tick, state
  machine, sound volume, sound/speech ticks) with the mute policy inlined → extract
  `ApplyAttractSoundPolicy()` and a `GlobalKeyRouter` collaborator so the shell only sequences the frame.
- 🟠 `L249-257` **[CC/NAMING]** `ApplyBackBuffer(int width, int height, bool isFullScreen)` — boolean
  flag parameter whose name claims only sizing: it also flips full screen, applies changes and
  re-fits the canvas → `UseWindowedMode(int scale)` / `UseDesktopFullScreen()` with a shared private
  `ConfigureBackBuffer(int, int)`.
- 🟡 `L280-296` **[NAMING]** `HandleAttractDeveloperKeys` also performs the player-facing attract
  navigation (`HandleAttractNavigationKeys` is not a developer feature) →
  `HandleAttractScreenKeys`, with the dev-only part named `HandleAttractDebugKeys`.
- 🟡 `L343-346, L353-360` **[CC]** `GetWindowTitle()` is a `static` reader of the mutable static
  `DeveloperKeys.PlayerInvincible`, and the title is rebuilt by string concatenation in two places —
  (ignoring the invincibility behaviour itself) the pattern "mutable static read by an unrelated
  `static` helper" is what hides the coupling; a debug-state object passed to the shell makes it visible.
- 🟡 `L417-418` **[READABILITY]** positional argument then named arguments in the same call
  (`GameMode.OnePlayer, _playerInputSource, controlSettings: …, gameSettings: …`) — the reader cannot
  tell which parameters were positional → name all arguments, or fix the parameter order so no
  naming is needed.
- 🟡 `L451-456` **[READABILITY]** `WasPadPressed` calls `GamePad.GetState` twice per invocation while
  `Update` already captured the current pad states; the "previous vs current" pair is split across
  the method and the caller → take the current `GamePadState` as a parameter, mirroring
  `WasKeyPressed(KeyboardState, Keys)`.

## Objective metrics collected up front

Measured across `src/Robotron2084` (excluding `bin/`, `obj/`):

| Metric | Count | Reading |
|---|---|---|
| `public ... { get; set; }` properties | 59 | Mutable public state is the dominant encapsulation risk; `private set` is used 90 times, so the codebase knows the fix and does not apply it consistently. |
| `switch` statements total | 25 | Only 3 switch on a `Kind/Phase/State/Mode/Action` value, so type-dispatch is not the main OCP problem — see per-namespace notes for the ones that are. |
| `public static` members total | 837 | Very high; most are tuning/wave-table constants, but the count hides genuine global mutable state — flagged per file below. |
| Files with `TODO`/`HACK`/`FIXME` | 3 | Small amount of unfinished intent left in shipped code. |
| Empty `catch { }` blocks | 0 | Good — no swallowed exceptions. |
| No-op / empty method bodies (`Face`, `RunOff`, …) | 11 in 8 files | `Gorf.cs` 3, `MovieExplosionSource.cs` 2, `Tank.cs`, `Enforcer.cs`, `Grunt.cs`, `Quark.cs`, `Spheroid.cs`, `NullGameEvents.cs` — interface implementations that do nothing (LSP); see the `Entities` section. |
| Files over 400 lines | 23 | `Level/PlayField.cs` 1416, `Entities/Brain.cs` 853, `Entities/Player.cs` 785, `Entities/Hulk.cs` 669, `Entities/Prog.cs` 661, `Entities/Spheroid.cs` 605, `AttractMode/Models/MovieProcess.cs` 589, `Entities/StripEffect.cs` 583, `Audio/Synthesis/WaveTableSound.cs` 573, `Entities/FamilyMember.cs` 551, `Entities/Tank.cs` 550, `States/Gameplay/PlayingState.cs` 540, `Audio/Synthesis/SoundBoard.cs` 531 — god-class candidates, all reviewed. |
| Public settable properties by namespace | `AttractMode.Models` 28, `Persistence` 10, `Audio.Synthesis` 7, `Level` 5, `Input` 3, `Level.Models` 3, `Audio` 3 | The mutable-state hot spots are concentrated, not diffuse: the attract-mode model records and `GameSettings` alone are two thirds of it. |

Top "god class" suspects by member count (lines / public members / declared methods):

| Lines | Public | Methods | File |
|---|---|---|---|
| 1417 | 88 | 91 | `Level/PlayField.cs` |
| 854 | 36 | 36 | `Entities/Player.cs` |
| 854 | 29 | 32 | `Entities/Brain.cs` |
| 552 | 29 | 23 | `Entities/FamilyMember.cs` |
| 454 | 53 | 2 | `Graphics/TextureSet.cs` |
| 390 | 28 | 20 | `Entities/BerzerkRobot.cs` |
| 386 | 54 | 22 | `Persistence/GameSettings.cs` |
| 339 | 38 | 15 | `Level/PlayfieldEntities.cs` |
| 339 | 33 | 4 | `Level/Waves/WaveTable.cs` |
| 662 | 25 | 20 | `Entities/Prog.cs` |
| 670 | 22 | 20 | `Entities/Hulk.cs` |

## Findings by namespace

---

### ✅ Reviewed: `Level` — `PlayField.cs`, `PlayfieldEntities.cs`, `PlayfieldWall.cs`, `WallDoor.cs`, `WallDoors.cs`, `GameSession.cs`, `RobotTransporter.cs`, `IEntityUpdateAndDraw.cs`

**The headline problem of the whole codebase is `Level/PlayField.cs`.** Verified by line scan:
**1416 lines, 48 `public` + 40 `internal` members, 91 method declarations, 4 interfaces**, and the
file itself admits it at `L26`:

```csharp
// TODO: This class is a God class. It needs split up.
```

Twelve distinct responsibilities live in it: tick loop, wave start / player appear, spawn facade,
mid-wave + Gorf-return spawning, collision dispatch, drawing, palette / death fade, score and bonus
lives, audio triggering, player rejoin, end-of-last-life runner sequence, door-event hub — plus
~10 test-only members.

Proposed decomposition (each named collaborator with the interface it should own):

| New class | Owns | Interface |
|---|---|---|
| `PlayfieldRenderer` | the draw order, palette/death fade | `IPlayfieldRenderer` |
| `CollisionPipeline` | arcade-ordered contact dispatch | `ICollisionPipeline` |
| `SpawnCoordinator` | mid-wave + Gorf-return spawning | `ISpawnSink` |
| `ScoreAwarder` | points, rescue bonus, bonus lives | `IScoreAwarder` |
| `AudioDirector` | all `Sound`/`Speech` triggers | `IAudioSink` over an injectable `ISoundPlayer` |
| `PlayerRoster` | the two `PlayerState`s and their invariants | `IPlayerRoster` |
| `EndOfGameSequence` | last-life-lost runner | `IEndOfGameSequence` |
| `DoorwayCoordinator` | door open/close + reserve admission | `IDoorwayEvents`, `IDoorwaySpawnStrategy` wiring |
| `IPlayfieldContext` facets | what entities are actually allowed to reach | `IWorldBounds`, `ISpawnSink`, `IScoring`, `IAudioSink` |

- 🔴 `PlayField.cs L282` + `Entities/IEntity.cs L29` **[DIP]** `IEntity.Update(GameTime, PlayField)`
  hard-binds ~23 entity classes to the concrete god class and hands every one of them all 88
  public/internal members → introduce `IPlayfieldContext` facets and change the contract to
  `Update(GameTime, IPlayfieldContext)`; entities then only see bounds, spawning, scoring and audio.
- 🔴 `PlayField.cs L26-1416` **[GOD-CLASS]** as quantified above → the decomposition table above;
  `PlayField` should retain only composition + tick ordering (target ≤150 lines).
- 🟠 `PlayField.cs L146-L168` **[ENCAPSULATION]** the constructor leaks `this` into five collaborators
  (`PlayfieldEntities` L146, `MidWaveSpawner` L160, `ReserveDoorwaySpawnStrategy(this, …, this)` L161,
  `CollisionResponder` L162, `WallDoors` L168) so each holds back-references into a half-built field →
  construct collaborators after the field is complete and pass narrow interfaces, not `PlayField`.
- 🟠 `PlayField.cs L769, L849, L1147, L1153-1159, L1180` **[ENCAPSULATION]** `PlayerState` is an anemic
  bag with public setters (`PlayerState.cs L46-L60`), so the field mutates it from outside:
  `++GetPlayerState(player).RescuesThisLife`, `WasTakenByBrain = true`, and pokes the nullable
  `RejoinTicksRemaining` → move the invariants in: `RegisterRescue()`, `MarkTakenByBrain()`,
  `TickRejoin(): bool`, all setters `private`.
- 🟠 `PlayfieldEntities.cs L68-L126` **[ENCAPSULATION]** 19 public mutable entity-list properties let any
  caller `Add`/`Clear` behind the playfield's back, silently breaking `_shellsFiredThisWave`,
  `_familyMembersRescued` and `AreEnemiesWhoMustDieGone` → make them `internal` (or read-only views) and
  funnel every addition through the spawners.
- 🟠 `PlayField.cs L284-L285` **[ENCAPSULATION]** the field polls the entity flag
  `playerState.Player.FiredLaserThisUpdate` every tick to decide the laser sound — a mutable field used
  as a covert entity→field message channel → raise an event (or return the fired shot from
  `LaserSlots.Fire`) and let `AudioDirector` consume it.
- 🟠 `PlayField.cs L111, L740, L1012, L1259` **[DIP]** static `Sound.Play` / `Speech.SayGorf` are welded into
  gameplay, while Gorf speech at `L1033` *was* made injectable — two different seams for the same concern →
  inject one `ISoundPlayer` and route everything through `AudioDirector`.
- 🟠 `PlayField.cs L243-L298` (56 lines) and `L139-L191` (53 lines) **[CC]** `Update` and the constructor both
  exceed 40 lines and mix six-plus subsystems → extract `AdvanceWaveStart()`, `AdvanceDoorways()`,
  `AdvancePlayers()`, and move entity construction into a `PlayfieldContentFactory`.
- 🟠 `PlayField.cs L1334-L1354` **[OCP]** `GetCollisionResultsInArcadeOrder` hand-enumerates per-kind checks
  (grunt/Berzerk/hulk/player vs electrode, brains, hulks, rescues), so adding an enemy kind means editing
  the field — contradicting the registry claim at `L171-L175` → give `EnemyKinds` rows a
  `GetCollisions(field)` hook and iterate the registry.
- 🟠 `PlayField.cs L1015-L1084` **[SRP]** ~10 test-only members (`SkipWaveStart`, `SetGorfLineSayer`,
  `GetPendingAppearCount`, …) sit on the production class and can corrupt live-game invariants → move them
  behind an `IPlayfieldTestProbe` seam used only by tests.
- 🟡 `PlayField.cs L200, L359-L369` **[ENCAPSULATION]** `Players` hands out the mutable `_players` list, and the
  public `KillPlayer()` bypasses the hit-stop/death-sound pipeline that only `ResolveCollisions` applies
  (`L1311-L1319`) — a second, silent death path → expose a read-only view and one `ApplyDeath(player)` pipeline.
- 🟡 `PlayField.cs L1132-L1165` **[READABILITY]** `RejoinTicksRemaining == null` doubles as "countdown not
  started", so the first dead tick silently does nothing → an explicit `RejoinCountdown` with a
  `NotStarted` state and a `Tick(): bool`.
- 🟡 `PlayField.cs L576-L600` (esp. `L593-L597`) **[CC]** five near-identical
  `CountRobotsWaiting(EnemyKind.X)` lines → one `CountRobotsWaitingByKind()` dictionary built from the registry.
- 🟠 `PlayfieldEntities.cs L294-L313` **[OCP]** `GetEntities(EnemyKind)` switches on kind and duplicates the
  `EnemyKinds` registry, so a new kind needs edits in four or more places (the order arrays `L46-L64`, this
  switch, `GetWaveParamsForNextLife`) → a `kind → IEntityList` map; also `GetEntities` (plural) returns a
  single list: `GetEntities` -> `GetListFor`.
- 🟠 `IEntityUpdateAndDraw.cs L13-L18` **[SRP/LSP]** one interface bundles update *and* draw, so
  draw-only and update-only consumers both take the whole contract (`PlayField.cs L1402-L1414` implements it,
  `PlayfieldEntities.cs L193-L200` only needs update) → `IEntityUpdater` + `IEntityDrawer`.
- 🟠 `PlayfieldWall.cs L133-L143` **[CC]** `Intersects` is a four-clause condition that calls `GetOuterBounds()`
  five times and re-implements the strip geometry that `GetStrip` (`L188-L197`) already builds — and it
  ignores the door gaps `GetWallPieces` cuts, so **drawing and collision disagree about open doors** →
  test against the cached `GetStrip(side)` geometry.
- 🟡 `PlayfieldWall.cs L196` **[OCP]** `GetStrip`'s `_ =>` silently maps any unexpected `WallDoorSide` to the
  East strip → explicit `East` case plus `ArgumentOutOfRangeException`.
- 🟠 `WallDoor.cs L28, L66, L73` **[READABILITY]** the opening/closing timing constants are cross-wired:
  `WideOpen = OpenTicks * CloseTicks` (a magic product), opening increments by `CloseTicks` (`L73`) and
  closing decrements by `OpenTicks` (`L66`) — correct only by arithmetic coincidence →
  `OpenRatePerTick = WideOpen / OpenTicks`, `CloseRatePerTick = WideOpen / CloseTicks`, one per branch.
- 🟡 `WallDoors.cs L38` **[CC]** `Doors` re-allocates a LINQ + spread snapshot on every access, called each
  frame (`PlayField.cs L355`) and several times a tick (`L554`, `L1241`); "not shut" (open/opening/closing)
  also overloads the meaning used by `IsWaveCleared` → keep a live non-shut list and expose `CountNonShut()`.
- 🟠 `GameSession.cs L65, L80, L89` **[ENCAPSULATION]** `FamilySlotsLeftOver` and `HasSaidIntruderAlert` are
  public settable although their invariants ("lowest place first", "said only once") are unenforced, and
  `PlayerSlots` returns the backing `PlayerSlot[]` (`L31-L34`) typed as `IReadOnlyList` — trivially cast back
  to the mutable array → `private set` + `RecordFamilySlots(ordered)` / `TryMarkIntruderAlert(): bool`, and
  back the list with `ImmutableArray<PlayerSlot>`.
- 🟡 `GameSession.cs L101-L116, L139-L154` **[NAMING/CC]** two near-duplicate `CreateNewGame` overloads, one
  using an `int playerCount` as a mode flag (`L104-L110`); inside the main one, lives come from
  `gameSettings?.TurnsPerPlayer ?? PlayerTuning.StartingLives` while the score board uses
  `chosenGameSettings` (`L152-L154`) — two sources of truth for the same setting → drop the count overload,
  resolve `chosenGameSettings` once at the top and use it everywhere.
- 🟡 `RobotTransporter.cs L194, L82` **[READABILITY]** `_random.Next(8)` hides the sparkle-phase count, and
  `AssignImages(IReadOnlyList<object>)` hides a reference-equality identity contract behind `object` →
  `SparklePhaseCount` constant; parameter typed `IReadOnlyList<Texture2D>`.

**Clean in this cluster** (no reportable defect): `LivesCounter.cs`, `PlayfieldLayout.cs`,
`RobotReserve.cs`, `IWallDoorEvents.cs`.

---

### ✅ Reviewed: `Core`, `Events`, `Score`

These are the healthiest namespaces in the project — small, single-purpose, well-documented, no god
classes. The defects below are real but local.

**`Core`**

- 🟠 `Core/ArcadeFrameTimer.cs L70-L79` **[ENCAPSULATION]** the public constructor takes the class's private
  unit representation (`clockUnits`) and silently biases the phase of the first wait ("a negative value makes
  the first wait longer"), so every caller has to know an internal unit the class otherwise hides → expose a
  named factory (`ArcadeFrameTimer.InPhaseWith(otherTimer)` / `WithPhaseOffset(...)`) and keep the raw-unit
  ctor private.
- 🟡 `Core/ArcadeClock.cs L81-L99` **[NAMING]** `ToPortTicks` vs `ToPortTicksRoundedUp` — the first one also
  rounds, but its name does not say *down*, and the two differ only by that: mixing them is a silent
  off-by-one-tick bug waiting to happen → `ToPortTicksFloor` / `ToPortTicksCeiling`.
- 🟠 `Core/Extensions/Direction8Extensions.cs L16` **[NAMING/CC]** `CreateFromDelta` is a **static** method on
  an extension class without `this`, sitting next to two real extension methods, and its name claims a
  factory of `Direction8` while it is not reachable as one → move it to `Direction8.FromDelta(delta)` (or make
  it a genuine `this IntVector2 delta` extension).
- 🟠 `Core/Extensions/Direction8Extensions.cs L26-L33` **[READABILITY]** the tuple `switch` mixes named
  constants with raw literals in adjacent arms: `(0, DirectionSigns.Up)`, `(1, DirectionSigns.Up)`, `(1, 0)`,
  `(1, 1)`, `(DirectionSigns.Left, DirectionSigns.Down)`, `(-1, 0)` — the reader must reconstruct that `1` is
  `DirectionSigns.Right` and `1` in the Y slot is `DirectionSigns.Down` (the same literal means different
  things in different arms) → spell every arm with `DirectionSigns.*`.
- 🟡 `Core/Extensions/Direction8Extensions.cs L39-L42` **[CC]** `GetOpposite` is `((int)direction + 4) % 8`,
  which silently depends on the *declaration order* of `Direction8` — reordering the enum (a harmless-looking
  edit) breaks opposite-direction logic everywhere → keep it but guard it with a comment plus a unit test that
  asserts the ring order, or use an explicit switch.
- 🟡 `Core/Extensions/Direction8Extensions.cs L61` **[CC]** `_ => IntVector2.Zero` turns an out-of-range enum
  value into "this entity quietly never moves" → `throw new ArgumentOutOfRangeException` so the defect surfaces.
- 🟡 `Core/ScreenSize.cs L99-L102` **[READABILITY/NAMING]** `ToColumnAndRowDistance` divides the X gap by
  `ToPortPixelsFromColumns(1)` and the Y gap by `ToPortPixelsFromArcadePixels(1)` in one expression, and its
  name never says the result is a Manhattan sum in ROM step units →
  `ComputeRomGapInSteps(from, to)` with locals `columnWidthInPortPixels`, `rowHeightInPortPixels`.
- 🟡 `Core/Models/IntVector2.cs L43, L55, L61` **[CC]** inconsistent API shape — `ComputeDistanceSquared` is
  `static`, `GetManhattanDistance` and `IsFartherThan` are instance methods, and `IsFartherThan(IntVector2 b, …)`
  names the parameter `b` where its neighbour calls the same thing `other` → make all three instance methods and
  standardise the parameter name (`b` -> `other`).
- 🟡 `Core/Models/Win32Rect.cs L23-L32` **[NAMING]** `GetWidth()` / `GetHeight()` are getter-*method* names for
  zero-cost value computations; in C# that reads as a property and invites misuse → `public int Width => Right - Left;`.
- 🟡 `Core/DisplayInfo.cs L26-L33` **[NAMING/CC]** `GetWorkArea()` returns a *size* (`Point`) rather than the
  work-area rectangle its name claims, and silently substitutes the desktop resolution when the Win32 call
  fails or returns a zero rect → `TryGetWorkAreaSize(out Point)` and let `RobotronGame` decide the fallback.

**`Events`**

- 🟠 `Events/GameEventHub.cs L36, L49` **[DIP/ISP]** only the *publish* half of the hub is an interface
  (`IGameEvents` has just `Raise`); `Subscribe`/`Unsubscribe` exist only on the concrete class, which is why
  `States/Gameplay/PlayingState.cs L54` stores a concrete `GameEventHub` and passes it into `EntityParams`
  (`L323`) → split `IGameEventSubscriber` (or `IGameEventHub : IGameEvents, IGameEventSubscriber`) and hand
  states the narrow interface they need.
- 🟠 `Events/Models/GameEvent.cs L7-L15` **[ENCAPSULATION]** a tagged union in a record struct with no
  enforcement: `Enemy` is documented as meaningful only for `EnemyKilled`, `Position` as meaningless for e.g.
  `WaveStarted`, yet every combination is constructible (and `AttractState.cs L128` passes
  `NullGameEvents.Instance`, so bad events are silently dropped rather than caught) → validate in the
  constructor, or model each kind as its own record (`EnemyKilled(EnemyKind enemy)`, `WaveStarted`) so invalid
  states cannot be written.
- 🟡 `Events/GameEventHub.cs L36-L54` **[CC]** `Subscribe`/`Unsubscribe` copy the whole listener array on each
  call and there is no subscription token, so the caller must remember the matching `Unsubscribe`:
  `PlayingState.cs L98` subscribes `PlayerKilledSpeech` (`Level/PlayerKilledSpeech.cs L11`) and nothing ever
  unsubscribes it → return an `IDisposable` token and dispose it when the state closes.
- 🟡 `Events/GameEventHub.cs L22` **[CC]** `ListenerCount` is public but exists for tests/telemetry only, so it
  advertises internal bookkeeping as API → move to a test seam (`InternalsVisibleTo`) or an explicit probe type.
  `NullGameEvents.Instance` is a correct null-object and should stay.

**`Score`**

- 🟠 `Score/ScoreBoard.cs L65-L71` **[ENCAPSULATION]** the class header (`L8`) states the invariant "a score is
  only ever added to", but `SetScore` is public and is used by the app shell to invent a score
  (`RobotronGame.cs L419`: `gameSession.GetCurrent().ScoreBoard.SetScore(…)`) — a public backdoor straight
  through the invariant, and it also resets the bonus-life threshold as a side effect the caller cannot see →
  make the setter `internal`/test-only, or expose a debug probe (`IPlayfieldTestProbe`) and a
  `ScoreBoard.WithScore(int)` factory.
- 🟠 `Score/ScoreBoard.cs L28` **[DIP/layering]** the default argument
  `extraLifeEveryPoints = GameSettings.FactoryExtraLifeEveryPoints` makes the `Score` namespace depend on
  `Persistence` for a game-adjustment value; `GameSession.cs L154` already passes the real value, so the
  default only ever supplies a hidden policy → drop the default and require the caller to state the rule.
- 🟡 `Score/ScoreBoard.cs L47-L57` **[SRP/NAMING]** one class owns both score keeping and the bonus-life
  threshold, and `Add(int)` returns a `bool` that means "a bonus life was earned" — invisible at the call sites
  `PlayField.cs L737` and `L750`, which read as `if (scoreBoard.Add(value))` →
  `Add(int points)` returning void plus `TryEarnBonusLife(out _)`, or rename to
  `AddPointsAndCheckBonusLife`.
- 🟡 `Score/ScoreValues.cs L18-L101` **[SRP/CC]** a static bag of per-enemy point constants that also contains
  the rescue-bonus *rule* (`RescueBonus(int)` at `L97-L101`) — data and arithmetic in one global; the per-enemy
  values also duplicate the `EnemyKinds` registry the `Level` layer already keeps → move score-per-kind onto the
  kind rows and put the bonus rule in a table-driven `RescueBonusRule`.
- 🟡 `Score/ScoreValues.cs` vs `Score/ScoreBoard.cs` vs `Score/Models/FinalScore.cs` **[NAMING]** three
  near-synonym public names in sibling namespaces that a reader cannot distinguish from the name alone →
  `ScoreValues` -> `PointsPerKill` (or `KillPoints`), keeping `ScoreBoard` for the running total.
- 🟡 `Score/Models/FinalScore.cs L18-L20` **[ENCAPSULATION/NAMING]** `PlayerNumber` is an unvalidated `int`
  ("1 or 2" only in the doc comment) while `Level/Models/PlayerSlot.cs L40` already models a player slot with a
  `Number` — the same concept defined twice with different guarantees → reference the slot type (or a
  `PlayerNumber` enum) so an illegal player cannot be constructed.

---

### ✅ Reviewed: `Entities` — `Brain.cs`, `Player.cs`, `BerzerkRobot.cs`, `Grunt.cs`, `FamilyMember.cs`

Two more quantified god classes, and the recurring design disease of this namespace: **entities publish
per-tick outcome as public mutable fields** and **reach down into the playfield's collections**.

- 🔴 `Entities/Brain.cs L49` **[GOD-CLASS]** 853 lines / 31 methods over five unrelated responsibilities:
  chase AI (L667), missile firing (L719), the reprogramming state machine including victim placement
  (L539, L781), walk-animation frame selection (L497, L693), and prog creation + sound + event raising
  (L793, L801-805) → extract `BrainReprogrammingSession` (victim, timers, jitter, completion) and
  `BrainTargetSelector` (slot resolution, retarget, catch test); leave `Brain` as beat scheduling + movement.
- 🔴 `Entities/Brain.cs L324` **[ENCAPSULATION]** two sources of truth for the quarry: `_targetSlot` (L244) and
  a resolved `TargetFamilyMember` refreshed only inside a beat (L670), so per-tick queries such as
  `GetCatchableTarget` (L587, called every tick by `BrainList`) can read a member that is no longer the slot's
  occupant → drop the cached property and resolve the slot at each point of use, or refresh it on every `Update`.
- 🟠 `Entities/Brain.cs L759, L845, L848, L851` **[DIP]** the brain drills three levels into a collaborator
  (`playField.PlayfieldEntities.FamilyList…`), so any family-list restructuring breaks every enemy → give the
  playfield intent-level calls: `TryGetFamilyInSlot`, `HasAnyFamilyAvailable`, `NearestFamilySlotTo(position)`.
- 🟠 `Entities/Brain.cs L596, L615, L627` **[ENCAPSULATION]** `ReleaseVictim()` nulls the victim and the caller is
  told it must have queried `GetVictim()` first (a precondition relied on by `Level/Collisions/CollisionResponder.cs:87`)
  — a temporally coupled pair that loses information if the order is wrong → `IBrainVictim? ReleaseVictim()`,
  and delete `GetVictim` as a precondition.
- 🟠 `Entities/Brain.cs L499` (+ `Player.cs:75/319`, `Prog.cs`) **[CC]** the walk-frame arithmetic
  `((int)walkSequence * 3) + WalkCycle[walkCycleIndex]` with the magic `3` frames-per-group and the
  `WalkCycle = {0,1,0,2}` table (L210) is copy-pasted across three entities → one shared `WalkFrameLayout`
  (`AnimationFramesPerWalkGroup = 3`, one `WalkCycle` table).
- 🟡 `Entities/Brain.cs L548, L556, L561-L562` **[CC]** the left-side victim placement expression is duplicated
  verbatim, and `Face`'s effects (L457-L461) are re-implemented by hand → extract
  `int LeftSideVictimX(int victimWidth)` and call `Face(step)`.
- 🟡 `Entities/Brain.cs L291-L295, L726` **[CC]** the constructor mixes `settings.FireIntervalBeats` (stored L292)
  with `entityParams.Random` to seed the first wait, and `FireIfPossible` re-seeds from `_fireIntervalBeats` —
  the wave setting is duplicated → one `ResetFireCountdown()` using `_random` and `_fireIntervalBeats` only.
- 🔴 `Entities/Player.cs L41` **[GOD-CLASS]** 785 lines / 39 methods spanning input+movement (L685), weapon
  firing (L736), walk animation (L633), the death animation *and* the palette fade that drives it (L568, L671,
  L758), life accounting (L190, L719), collision queries for the collision system (L378, L393) and the
  brain-victim protocol (L762-L784) → split out `PlayerDeathAnimation` and `PlayerWeaponController`, and move
  the collision queries into the collision layer.
- 🔴 `Entities/Player.cs L675, L758` **[DIP]** an entity mutates global game state through a concrete
  collaborator — `playField.GamePalette?.SuspendPaletteIndex(…)`, `playField.GamePalette?.SetPaletteIndexValue(…)`
  — and the null-conditional silently skips the fade, so observable behaviour depends on whether an *optional*
  dependency is present → inject a non-nullable `IPaletteFadeController`, or let `PlayField` own the fade
  lifecycle. Related: `IEntity.Update(GameTime, PlayField)` passes a `gameTime` that every entity reviewed
  documents as "not used" (`Player L272`, `Brain L429`, `Grunt L243`, `FamilyMember L280`, `BerzerkRobot L219`)
  — dead parameter on the most-implemented interface in the project.
- 🟠 `Entities/Player.cs L341-L343` **[ENCAPSULATION]** `GetAnimationFrames()` is typed
  `IReadOnlyList<Texture2D>` but returns the shared `Texture2D[]` straight out of `TextureSet`, so an
  assembly-internal caller can cast and overwrite the sprites; the choice also keys off the magic `Number == 2`
  (L343, property L175) → `ImmutableArray<Texture2D>`, and replace the bare `int Number` + `== 2` tests (repeated
  in `DeadPlayer.cs:34`, `Stretcher.cs:49`) with a `PlayerNumber` enum.
- 🟠 `Entities/Player.cs L141, L743, L748, L500` **[ENCAPSULATION]** per-tick outcome published as public mutable
  state that the collaborator must read inside a narrow window (`FiredLaserThisUpdate`, read later by
  `PlayField.cs:284`; same pattern at `Grunt.cs:124` and `BerzerkRobot.cs:142`), and it must be reset manually in
  both `Update` and `Rejoin` → return a `PlayerTickResult` from `Update`, or expose
  `WasLaserFiredOnTick(currentTick)` so the flag cannot go stale.
- 🟡 `Entities/Player.cs L637, L653, L108` **[CC]** the walk cadence is gated by two clocks at once:
  `_walkAnimationArcadeFrameTimer.Tick(ArcadeClock.MoveIntervalArcadeFrames)` (interval 1 — it gates nothing) plus
  `_walkAnimationCountUp % WalkAnimationIntervalArcadeFrames` with the magic seed `1` → delete the no-op timer and
  keep one named constant, e.g. `ArcadeFramesPerWalkFrame`.
- 🟡 `Entities/Player.cs L739` **[READABILITY]** `if (isFireHeld && (!_wasFiring || --_autoFireTicksRemaining <= 0))`
  hides a decrement inside a short-circuit condition, so whether the cooldown counter is spent depends on
  evaluation order → hoist `var isFreshPress = isFireHeld && !_wasFiring;` then
  `if (isFreshPress || TickAutoFireCooldown()) { … }`.
- 🔴 `Entities/Grunt.cs L201` **[LSP]** `Face` is an **empty method**: the grunt accepts the `IRunsOff` facing
  contract but honours none of it, and `RunOff` (L206) silently runs without facing, so no caller can tell
  whether facing worked → split `IFacableRobot` out of `IRunsOff` (which keeps `RunOff`/`UpdateRunningOff`), or
  give the grunt facing state its sprite actually uses.
- 🟠 `Entities/Grunt.cs L222-L239, L117` **[ENCAPSULATION]** two public mutators with contradictory floor rules:
  `SpeedUp` scales by `* 7 / 8` and refuses to clamp (L224-L226) while `SpeedUpAsWaveGoesOn` subtracts and does
  clamp (L239); `MoveIntervalMaxBeats` (L117) is read back by `GruntList.cs:14`, so the wave-speed policy is split
  between the grunt and `GruntSpeedProgression` → one `ApplySpeedFloor(SpeedFloorPolicy)` taking a value object
  with named `Numerator`/`Denominator`/`StepBeats`, with the wait readable only through the grunt.
- 🟡 `Entities/Grunt.cs L84-L86, L273, L283-L291, L325-L327, L128` **[CC]** the animation frame is kept in the
  arcade's 1-based numbering, the wrap increment is duplicated, the 1-based→0-based mapping is a magic switch
  (`2 => 1, 4 => 2, _ => 0`), and `internal int WalkAnimationFrameNumber` (L128) has no consumers anywhere →
  0-based index, one `AdvanceWalkFrame()`, a named frame-order table, delete the dead property.
- 🔴 `Entities/FamilyMember.cs L204` **[ENCAPSULATION]** `internal int FamilySlot { get; set; }` — the member's
  identity inside the list is settable by anything in the assembly (`FamilyList.cs:58` assigns it), and brains
  chase *by slot number*, so a stray assignment silently re-targets brains and re-seats the member → `internal set`
  restricted to the list (`init` at insertion), or let `FamilyList` own the slot→member map and delete the field.
- 🟠 `Entities/FamilyMember.cs L178, L219, L239, L247, L370` **[OCP]** sprites, collision size and geometry come
  from switches on the `FamilyMemberKind` enum (`Kind.GetAnimationFrames(_textureSet)`,
  `Kind.GetArcadeCollisionSize()`), and the same switch is bent again in `Prog.cs:229` and the spawner → a closed
  `FamilyMemberKindDescriptor` (frames + collision size) resolved once and held by the instance.
- 🟠 `Entities/FamilyMember.cs L407, L418, L484` **[CC]** `GetRescue` is a *query that mutates*: it advances the
  shared `Random` inside `PickRescuer`, changing every other entity's random stream depending on collision order,
  and copies the touching set into a fresh `PlayerList` just to reach `GetNearestPlayers` → move the tie-break into
  `PlayerList.PickNearestTo(from, random)` and have `GetAliveTouching` return a reusable buffer, so no copy and no
  RNG draw happens per member per tick.
- 🟡 `Entities/FamilyMember.cs L503-L504` **[READABILITY]** `GetBounds() with { X = possibleNextPosition.X, Y = possibleNextPosition.Y }`
  throws away the X/Y `GetBounds` just computed; the local `nextPosition` is a `Rectangle` while the neighbour is
  `possibleNextPosition`; the unit conversion is buried in `* ScreenSize.ToPortPixelsFromArcadePixels(1)` →
  `var arcadesPerPixel = ScreenSize.ToPortPixelsFromArcadePixels(1);` then build
  `new Rectangle(candidate.X, candidate.Y, width, height)` from a local named `candidatePosition`.
- 🟡 `Entities/FamilyMember.cs L291-L300` **[CC]** the first-step wait is an if/else-if chain that only returns, and
  when the wait ends the beat timer is never armed or ticked, so the first beat lands on a different phase from
  every later beat → one timer (seed `_beatArcadeFrameTimer` when `_firstStepTicksRemaining` hits 0) or extract
  `bool IsBeatDue(playField)`.
- 🟠 `Entities/BerzerkRobot.cs L102-L104, L188, L234, L255, L368-L385` **[READABILITY/ENCAPSULATION]** `_hasMoved`
  is set by `Face` (L234) which never moves, and `_animationStep` (L102) carries two meanings — index into idle
  frames (L188, L369) and index into walk frames (L191, L255, L385) — behind a double negative at L368 →
  `_isUsingIdleAnimation` / `_animationTick`, with separate idle and walk counters.
- 🟠 `Entities/BerzerkRobot.cs L386, L275, L235, L49/L69/L76` **[CC]** the facing decision is computed twice per
  step (`GetWalkSequenceTowards` at L386, again inside `GetNextPosition` at L275), the same helper is bent to a
  different purpose with a fake origin at L235
  (`GetWalkSequenceTowards(IntVector2.Zero, way.ToIntVector())`), and the beat timings duplicate the grunt's with
  "same as the grunt's" comments (L49/L69/L76 vs `Grunt.cs:38/50/59`) → have `GetNextPosition` return a
  `StepOutcome(Position, WalkSequence)` computed once, add `GetWalkSequence(IntVector2 direction)`, and hoist shared
  `WaveRobotTuning.BeatIntervalArcadeFrames` / `FirstBeatNap` / `LivePoll`.
- 🟡 `Entities/BerzerkRobot.cs L282` **[NAMING]** `isInsideWall` says the opposite of what it tests — it is true
  when the next position is inside the playfield and clear of the wall → `isInsidePlayfield`.

**Cross-namespace pattern worth fixing once, not per class:**
1. **Per-tick public mutable flags as an entity→field channel** (`Player.cs:141`, `Grunt.cs:124`,
   `BerzerkRobot.cs:142`, read at `PlayField.cs:284`) — replace with a returned tick result or event.
2. **Entities walking `playField.PlayfieldEntities.<List>…`** (`Brain.cs:759/845/848/851` and friends) —
   replace with intent-level playfield queries.
3. **`IEntity.Update(GameTime, PlayField)`** carries an unused `GameTime` and the concrete god class —
   same fix as the `IPlayfieldContext` facets proposed for `Level`.

---

### ✅ Reviewed: `Entities` — `Enforcer.cs`, `Hulk.cs`, `Gorf.cs`, `StripEffect.cs`, `Electrode.cs`, `CruiseMissile.cs`, `Spark.cs`, `Tank.cs`, `Quark.cs`, `Prog.cs`, `Spheroid.cs`, `TankShell.cs`

- 🔴 `Entities/Enforcer.cs L277` **[ENCAPSULATION]**
  `if (playField.PlayfieldEntities.Sparks.CountAlive() < SparkTuning.MaxActiveSparks)` — the enforcer polices a
  global spawn cap by reaching through the playfield into its collection internals and duplicating the spark policy,
  unlike Tank (`L452` `playField.CanFireShell()`) and Spheroid (`L541` `playField.CanDropEnforcer()`) →
  add `PlayField.CanSpawnSpark()` and call only that.
- 🟠 `Entities/Enforcer.cs L223` **[LSP]** `public void Face(Direction8 way)` with an **empty body**, and the same stub
  at `Tank.cs L353`, `Quark.cs L225`, `Gorf.cs L223` (plus Gorf's empty `RunOff` L229 and `UpdateRunningOff` L235):
  five entities accept contracts they cannot satisfy, so callers silently get nothing → split an opt-in `IFaceable`,
  and require `IRunsOff` implementers to actually run off. (Same defect class as `Grunt.cs L201`.)
- 🟡 `Entities/Enforcer.cs L341-L343` **[READABILITY]** the aim zone converts columns with `ToPortPixelsFromColumns`
  but rows with `ToPortPixelsFromArcadePixels` (`Core/ScreenSize.cs L107, L118` offer only those two), so a
  "Rows"-named constant quietly means arcade pixels — here, at `Prog.cs L383-L384` and `Gorf.cs L53` →
  add `ScreenSize.ToPortPixelsFromRows(int rows)` and route every row-typed value through it.
- 🔴 `Entities/Hulk.cs L542` **[ENCAPSULATION]** `internal void MoveTo(IntVector2 position)` writes `_position`
  directly, bypassing the wall rejection at `L564` and the inside-wall clamp at `L357-L358` that every other mutation
  obeys — any collaborator can park a hulk inside a wall → delete it, or rename `PlaceInsidePlayfield` and route it
  through the same clamp `ApplyKnockback` uses.
- 🟠 `Entities/Hulk.cs L459` **[ENCAPSULATION]** `internal static int[] GetFrames(Direction8 direction)` hands out the
  live shared static tables `LeftAnimationFrames`/`RightAnimationFrames`/`VerticalAnimationFrames` (L226-L229); one
  careless write corrupts every hulk's walk cycle, and all call sites need one element (`L432, L453, L557, L646, L667`)
  → `GetAnimationFrameIndex(Direction8 direction, int walkStep)` or return `ReadOnlySpan<int>`.
- 🟠 `Entities/Hulk.cs L258, L355, L407` **[ENCAPSULATION]** `_playfieldBounds` is a private copy of the wall refreshed
  each tick, duplicating world state so knockback clamping behaves differently before the first `Update` — identical
  pattern in `Prog.cs` (field L209, consumed L381, refreshed L423) → pass `Rectangle playfieldBounds` into
  `ApplyKnockback`/`GetExplosionBounds` and delete the cached field.
- 🟠 `Entities/Hulk.cs L510-L529` **[SRP]** `GetElectrodeHit(ElectrodeList)` and `GetFamilyMembersStomped(FamilyList)`
  make the hulk itself run collision passes over two collections — a job the playfield does for every other entity —
  and the lazy `yield return` at L529 iterates a live list the caller then mutates (kills/stomps) → return hit pairs
  from the collision subsystem and materialise before mutation.
- 🟠 `Entities/Hulk.cs L41` **[GOD-CLASS]** 669 lines, 22 members, **34 private fields** in one sealed class: walking,
  direction AI, ROM phantom-target emulation (L490), knockback dice (L338), collision queries (L510, L525), animation
  tables (L226-L229, L459) and run-off motion (L263) → extract `HulkWalkCycle` and `HulkDirectionPicker`, leaving
  `Hulk` as the position/life-state owner.
- 🔴 `Entities/Gorf.cs L70, L212, L386, L394` **[ENCAPSULATION]** the private `_playField` field is captured *from
  `Update`* and then used by `Remove()` (`_playField.ScheduleGorfReturn(…)`), so a Gorf killed before its first update
  silently loses the grunt-return obligation — and an entity holds a back-reference to its whole world → pass the
  `PlayField` (or the scheduling action) into `Kill`/`Remove`, or let `PlayField` reschedule when it raises the kill
  event at `L196`.
- 🟠 `Entities/Gorf.cs L318-L323, L339-L346` **[CC]** `DropGrunts` and `GetDropColumn` each recompute grunt width,
  height, spacing, centre X and top Y with **two different formulas**, so the column tested for electrode clearance
  (L273) can drift from where grunts actually land (L327) → compute one `GruntDropLayout` once and pass it to both.
- 🟡 `Entities/Gorf.cs L264-L280` **[READABILITY]** `_stepCount` doubles as hop position (L265) and drop-schedule key
  (L267, L282), while `_pendingDropCount` doubles as "reserved for a blocked column" (L269-L273) and "to drop now"
  (L277-L278) inside one loop → named locals `dropStopReached`, `countHeldForBlockedColumn`, reset expressed once.
- 🟡 `Entities/Gorf.cs L299-L300` **[NAMING]** `lowestGroundAbovePlayer` is built with `Math.Min` and
  `highestGroundBelowPlayer` with `Math.Max`, so both names read opposite to their use as band edges (L301-L302, L310)
  → `hopBandTopY`, `hopBandBottomY`.
- 🔴 `Entities/StripEffect.cs L188, L211, L247` **[ENCAPSULATION]** the factories bind the effect to the **live source
  entity** for its whole life (`() => animationFrameSource.GetCurrentAnimationFrameTexture()`, the silent
  `animationFrameSource as IStripDrawer`, and `CreateFollowingAppear` polling the entity's live bounds through
  `_getFollowedBounds`, field L71 / used L282) — state duplicated with the entity, the entity's lifetime silently
  extended, and strip drawing degrades invisibly when the cast fails → pass an immutable frame/drawer snapshot and make
  "drawable with strips?" an explicit parameter instead of a runtime cast.
- 🟠 `Entities/Electrode.cs L34, L119, L123` **[ENCAPSULATION]**
  `internal static readonly int[] ShrivelIntervalArcadeFrames = [6, 3, 2]` is a mutable static array shared by every
  electrode and writable by any type in the assembly, and its `Length` doubles as the "shrivel finished" sentinel →
  `private static readonly int[]` + `private const int ShrivelSteps = 3` (or `ImmutableArray<int>` behind
  `ReadOnlySpan<int>`).
- 🟡 `Entities/Electrode.cs L53` **[DIP/CC]** the constructor takes dependencies one-by-one in a **different order from
  every sibling** (which take `EntityParams` first — Hulk L291, Tank L178), and the optional `wave = 1` silently selects
  a different size, shape and palette (L142, L150, L157) → `Electrode(EntityParams, IntVector2 position, int wave)`
  with no default.
- 🟠 `Entities/CruiseMissile.cs L118, L173, L287-L289` **[ENCAPSULATION]**
  `internal IReadOnlyList<IntVector2> Trail => _trail;` returns the **live** list the same object mutates and clears,
  so a "read-only" view changes under the holder or throws mid-enumeration → `EnumerateTrail()` or a snapshot; and
  replace the `Add`/`RemoveAt(0)` queue-as-list with a fixed-size ring buffer.
- 🟠 `Entities/Spark.cs L240-L253` **[CC]** the subpixel accumulator step is hand-written a **fifth** time — here with
  `_positionRemainderSubpixels`, at `Enforcer.cs L317-L320`, `Quark.cs L446-L449`, `TankShell.cs L431-L447`,
  `Spheroid.cs L380-L390` — each with a different field name (`_remainderSubpixels`,
  `_positionRemainderSubpixels`, `_remainderXSubpixels`) and a different shift/divide spelling → one `SubpixelMover`
  (position + remainder + per-axis clamp) used by all five.
- 🟠 `Entities/Tank.cs L243, L265, L290` **[CC]** the growth test `_growStep < TankTuning.GrowSteps` is re-typed in
  `Draw`, `GetBounds` and `GetCurrentAnimationFrameTexture` although `internal bool IsGrowing()` (L399-L401) already
  says it and is used at L342/L344 → call `IsGrowing()` in all three.
- 🟠 `Entities/Tank.cs L182-L186` **[CC]** the constructor's boolean flag `bool startFullyGrown` hides two different
  creation scenarios in one signature → `Tank.ForWaveStart(…)` and `Tank.DroppedByParent(…)`.
- 🟡 `Entities/Tank.cs L514, L521, L527` **[CC]** `StepOrBounce` builds three identical wall rectangles using the **full
  grown** size although `GetBounds()` (L265) reports a smaller box while growing → one `HitsWallAt(offset)` helper that
  probes with `GetBounds()`.
- 🟡 `Entities/Quark.cs L42` vs `Entities/Spheroid.cs L134` **[NAMING]** `RepeatDropIntervalDivisor` is `2` and divides
  a **beat countdown** here (L375) but is `4` and divides **rotations** there (L588) — one name, two units, two values →
  `Quark.DropCountdownBeatsDivisor` and `Spheroid.DropDelayRotationsDivisor`.

**Systemic `Entities` patterns (fix once, not per class)**
1. **Empty interface implementations** — `Face` no-ops in `Grunt L201`, `Enforcer L223`, `Tank L353`, `Quark L225`,
   `Gorf L223`, plus no-op `RunOff`/`UpdateRunningOff` in `Gorf` → interface segregation (`IFaceable`, `IRunsOff`).
2. **Shared static tables handed out mutable** — `Hulk.GetFrames` L459, `Electrode.ShrivelIntervalArcadeFrames` L34 →
   index-returning methods or `ReadOnlySpan`/`ImmutableArray`.
3. **Live collections published as `IReadOnlyList`** — `CruiseMissile.Trail` L118 (and see
   `PlayfieldEntities.cs L68-L126`, `GameSession.cs L89`) → return enumerators or snapshots.
4. **Five copies of the subpixel mover**, three copies of the walk-frame layout (above) → shared value types.

---

### ✅ Reviewed: `Input` (+ `Input.Models`, `Input.Extensions`)

Small namespace, generally tidy — but it contains a **layering inversion** (`Input` depends on `Level`)
and one 268-line value type that has swallowed the INI parser and the display formatter.

- 🔴 `Input/DemoPlayerInputSource.cs L5, L57-L64` **[DIP/layering]** the `Input` namespace references
  `Robotron2084.Level` and depends on the concrete `PlayField` god class — input, which should be a leaf
  layer, now knows the playfield; and the dependency is a mutable `PlayField?` bound from outside each tick,
  with `Poll()` silently returning "no input" when it is not bound (the class doc has to warn "the field must be
  bound before `Poll` is called") → inject a narrow `IDemoWorld` (`PlayerPosition`, `NearestRobotPosition(from)`,
  `PlayfieldBounds`) supplied by the attract state, so `Input` never sees `PlayField`.
- 🟠 `Input/Models/InputBinding.cs L18` **[ENCAPSULATION]** the public primary constructor accepts any
  `(Kind, Code, GamePadIndex)` triple, so an unrepresentable binding (`Kind.Key` with `GamePadIndex 1`, a stick
  `Code` that is not a 3×3 code) can be built directly, bypassing `CreateKey`/`CreateButton`/`CreateStick` →
  make the primary constructor `private`, keeping the three factories and `TryParse` as the only creation paths.
- 🟠 `Input/Models/InputBinding.cs L18-L267` **[SRP]** one 268-line record is simultaneously the binding value,
  the device poller (`IsHeld` L95-L111), the on-screen formatter (`GetDisplayName` L120-L130), the INI parser
  (`TryParse`, `TryParseGamePad`, `TryStick`, `TryDirection`, `ExpandDirection` L139-L267) and a direction-code
  codec (`Directions` L29-L39, `GetDirectionCode` L220, `GetDirectionName` L225) → move persistence to
  `ControlFileBindingCodec` and display to `InputBindingNames`, leaving the value type with `IsHeld` only.
- 🟠 `Input/Models/InputBinding.cs L76-L92, L220-L222` **[READABILITY]** the codec is unnamed base-3 arithmetic —
  encode `((dx + 1) * 3) + dy + 1`, decode `(Code / 3) - 1` and `(Code % 3) - 1` — with an invisible invariant
  (`dy` must be −1..1, so code 4 "centre" is unreachable), and `GetDirectionX/Y` quietly return `0` for any
  non-stick binding → pack nothing: store `Dx`/`Dy` in the record, or wrap the arithmetic in a named
  `DirectionCode.Encode/Decode` with assertions.
- 🟠 `Input/ControlSettings.cs L88-L107` **[SRP/CC]** `ReadPlayer` mixes per-player binding resolution with
  port-wide hardwired aliases (fire = pad A **or** right trigger past `FireTriggerThreshold`, skip-wave = `N`
  **or** `Enter`, START 1/2 keys), and the same three-parameter device trio
  (`keyboardState, playerOneGamePadState, playerTwoGamePadState`) is threaded through `IsPauseHeld`, `ReadPlayer`,
  `PlayerControls.GetMoveDirection/GetShootDirection/IsFiring`, `ActionBinding.IsHeld` and `InputBinding.IsHeld`
  → pass the `InputSnapshot` that already exists (`Input/Models/InputSnapshot.cs`) instead of the loose trio, and
  move the alias rules into a `HardwiredPortControls` class.
- 🟠 `Input/ControlSettings.cs L106-L107` **[READABILITY + probable defect]** START 1 and START 2 are two three-clause
  booleans inlined in the `PlayerInputState` constructor, and START 2 reads `playerOneGamePadState.IsButtonDown(StartTwoButton)`
  — even though `L93-L95` resolves the player's own pad as `ownPad` for fire. As written, pad 2's BACK button can never
  start a two-player game → extract `IsStartOnePressed(snapshot)` / `IsStartTwoPressed(snapshot)` and use the
  player's own pad (or both pads explicitly).
- 🟠 `Input/ControlSettings.cs L62` **[ENCAPSULATION]** `public InputBinding Pause { get; set; }` — public setter on a
  validation-bearing setting that the DEFINE INPUTS page and the INI store both write → `private set` behind
  `SetPauseBinding(InputBinding)` with `ResetToDefaults()` the only other writer.
- 🟠 `Input/DeveloperKeys.cs L53` **[ENCAPSULATION]** `public static bool AttractFastForward { get; set; }` — ambient
  mutable global written by the app shell every tick and read deep inside attract/movie code (7 `DeveloperKeys.*`
  call sites), so the movie clock's speed is invisible in the call chain that uses it → pass an injected
  `IDevelopmentSwitches` (or a field of `GameStateParams`) into the clock. *(`PlayerInvincible` at L59 is the
  invincibility exemption and is not reviewed.)*
- 🟡 `Input/Extensions/InputActionExtensions.cs L20` **[OCP/READABILITY]** `GetLabel` finishes with `_ => "SHOOT RIGHT"`,
  so any new `InputAction` silently labels itself "SHOOT RIGHT" → explicit `InputAction.ShootRight => …` plus
  `_ => throw new ArgumentOutOfRangeException(nameof(action))`. (Same shape as the `PlayfieldWall.cs L196` default arm.)
- 🟡 `Input/PlayerControls.cs L28-L31` **[ENCAPSULATION]** the `this[InputAction]` indexer is publicly settable with no
  validation, so the same key can be bound to two actions (or to both sticks) and nothing complains until input
  behaves oddly → `Bind(action, binding)` that rejects/reports collisions.
- 🟡 `Input/PlayerControls.cs L40-L84` **[READABILITY]** `CreateDefaults` aligns three arrays by position — the
  `directions` array (L48-L58), `InputActions.All`, and `moveKeys`/`shootKeys` — then re-derives
  `index = i % 4` and `shooting = !action.IsMove()`; the trailing `// MoveUp` … `// ShootRight` comments are
  load-bearing because nothing else ties row 5 of `directions` to `ShootUp` → build the eight defaults as explicit
  rows: `(InputAction.ShootUp, Keys.I, dx: 0, dy: DirectionSigns.Up)`.
- 🟡 `Input/PlayerControls.cs L124` **[NAMING]** `Math.Clamp(value, DirectionSigns.Left, DirectionSigns.Right)` clamps a
  **Y** axis using X-direction names — the call reads as a mistake even though the values happen to be −1/1 →
  `DirectionSigns.Negative`/`Positive`, or clamp to `(-1, 1)` with a named constant `AxisMin`/`AxisMax`.
- 🟡 `Input/Models/InputSnapshot.cs L15-L21, L25-L31` **[NAMING/CC]** `GetPad(int padIndex)` returns pad 1 for *any*
  index other than 1 (an out-of-range index is accepted), and the same value type also polls live hardware in the
  `static Read()` — so the "snapshot" is simultaneously the test seam and the production poller → `this[int padIndex]`
  with a range check, and move `Read()` to a `LiveInputSnapshotSource`.
- 🟡 `Input/InputActions.cs` vs `Input/Models/InputAction.cs` **[NAMING]** `InputAction` (the enum) and `InputActions`
  (a static holder of its display order) differ by one letter and live in different namespaces — the most error-prone
  naming pair in the project → `InputActionOrder.All`.
- 🟡 `Input/ControlSettings.cs L32-L48` **[NAMING]** `<inheritdoc cref="StartOneKey" />` is applied to
  `StartOneButton` and `StartTwoButton`, so the generated docs claim pad buttons are "the keyboard keys that start
  player 1's game" → write the one-line doc each constant actually needs.
- 🟡 `Input/DemoPlayerInputSource.cs L180-L202` **[READABILITY]** `HoldDirection` juggles three counters
  (`_directionVotes`, `_holdTicks`, `_heldMove`) with `++_directionVotes >= AttractTuning.DemoDirectionSwitchTicks`
  as a side effect inside an `else if`, then a post-hoc `if (move == IntVector2.Zero) _holdTicks = 0;` → a small
  `DirectionHysteresis` type with one `Advance(rawDirection)` method; the mutation-ins-a-condition defect is the same
  one found at `Entities/Player.cs L739`.
- 🟡 `Input/Models/InputBinding.cs L149, L227` **[READABILITY/CC]** pad-token recognition is hand-rolled
  (`parts[0].Length == 2 && parts[0][0] is 'P' or 'p' && parts[0][1] is '1' or '2'`) and `GetDirectionName` does a
  linear `Directions.First(d => d.Code == code)` that **throws** on an unknown code — reachable because the record's
  constructor is public → `TryReadPadToken(parts[0], out padIndex)`, a code→name dictionary, and constructor validation.

**Clean in this namespace:** `BoundPlayerInputSource`, `ButtonEdgeDetector`, `ControlCapture`,
`GamePadSticks`, `SkipWaveDetector`, `ActionBinding`, `ButtonPresses`, `InputBindingKind`,
`PlayerInputState` (the optional-boolean constructor overloads are the one soft spot).

---

### ✅ Reviewed: `Level.Models`, `Level.Waves`, `Level.Collisions`, `Level.Spawning` + loose `Level` files

This is where the **public-settable-state** epidemic and the **silent `default:` arm** pattern are worst.

**Wave data — the biggest structural problem in `Level`**

- 🔴 `Level/Models/WaveParams.cs L91-L93` **[ENCAPSULATION]** `MaxDropsX2`, `MaxEnforcersPerSpheroid` and
  `MaxTanksPerQuark` are three independently settable parameters although the last two must always be
  `(MaxDropsX2 + 1) / 2` (re-derived at `L139-L140` and again at `Level/DifficultyTuning.cs L210-L211`), so a caller
  can construct a wave with contradictory drop limits → delete the two parameters and expose
  `MaxEnforcersPerSpheroid => (MaxDropsX2 + 1) / 2`, `MaxTanksPerQuark => (MaxDropsX2 + 1) / 2`.
- 🔴 `Level/Models/WaveParams.cs L80-L118` **[CC]** the record takes ~36 positional parameters and all but
  `WaveNumber` carry a tuned magic default (`MaxDropsX2 = 10` L91, `MaxEnforcersPerSpheroid = 5` L92,
  `GruntMoveDelay = 15` L94) that silently substitutes for a missing game-adjustment value → remove the defaults
  (or take a `WaveTableRow`) so an omitted wave value is a compile error, not a tuning change.
- 🟠 `Level/Models/WaveParams.cs L127-L152` **[CC]** `CreateFromWave` passes 23 arguments positionally then a bare
  `0` at `L152` before switching to named arguments, so a reordering of either parameter list silently re-targets
  values → name every argument (`TankCount: 0,`) or generate one row→params mapper.
- 🔴 `Level/Waves/WaveTable.cs L24, L246, L305-L337` **[ENCAPSULATION]** the table's whole state is 27 parallel
  `public required IReadOnlyList<int|bool>` columns whose correspondence exists only in their names; `GetColumns()`
  re-lists all 27 a second time and `GetParameters` hand-builds a 30-positional-argument `new WaveTableRow(…)` at
  `L246` → one collection of column objects (`record WaveColumn(string Name, Array Values)`) with validation and row
  construction derived from it, so the two lists cannot drift apart.
- 🟠 `Level/Waves/WaveTable.cs L241, L280-L283` **[CC]** every `GetParameters` call re-runs `IsComplete()`, which
  allocates a fresh 27-element array via `GetColumns()` to re-check lengths on an already-immutable table → validate
  once at construction and let lookups assume validity.
- 🔴 `Level/Waves/ClassicWaveTable.cs L1-L185` (+ `ExtendedWaveTable.cs`, `TwoPlayerSimultaneousClassicWaveTable.cs`,
  `TwoPlayerSimultaneousExtendedWaveTable.cs`) **[OCP/CC]** four ~160-line near-copies differing only in the speak
  switches (≈640 duplicated lines; `ExtendedWaveTable.cs L87-L93` is the only genuinely new column) → one table
  instance plus a `WaveTables.For(style, gameMode)` factory supplying only the two speak columns.
- 🔴 `Level/WaveParamsGenerator.cs L33, L65, L137, L150-L154` **[ENCAPSULATION]** the generator silently substitutes
  its own table when `ReferenceEquals(table, ClassicWaveTable.Table)` — so a custom CSV overrides CLASSIC waves for
  *every* consumer of that global table — the parameterless constructor performs file I/O, and a malformed row makes
  `AreValidCounts` fail at `L137` so the whole custom table is dropped without a report → return the resolved
  `WaveTable` to the caller explicitly and surface rejected rows.

**God class / state ownership**

- 🔴 `Level/WaveMaterialisation.cs L136-L148` **[GOD-CLASS]** 453 lines, 13 constants and four collections tracking
  the same robots — `_appearNumbers` (L136) and `_robotsByAppearNumber` (L139) are inverse maps of each other, plus
  `_transported` (L142) and `_transportQueue` (L148) — kept consistent only by `Queue` (L280-L282) → split appear-pass
  scheduling from doorway beaming, with one `AppearSchedule` holding each robot exactly once.
- 🟠 `Level/WaveMaterialisation.cs L187-L190` **[CC/DIP]** the constructor's `bool beamsIn` flag selects the whole
  transport mode and `new`s `RobotTransporter(random)` inside itself → inject `IRobotTransporter?`, or expose
  `ForBeaming(…)` / `ForWalkOn(…)` factories from the composition root.
- 🔴 `Level/Models/PlayerSlot.cs L49, L86, L101` **[ENCAPSULATION]** `Wave { get; set; }`,
  `FamilyMembersLostThisWave { get; set; }` and `SavedWaveParams { get; set; }` are public settable although the game
  session drives the same wave/params/counter state, so callers can leave them mutually inconsistent → private setters
  behind `StartWave(WaveParams)`, `NoteFamilyMemberLostThisWave()`, `SuspendWaveParams()` / `ResumeSavedWaveParams()`.
- 🟠 `Level/PlayerState.cs L46, L53, L60` **[ENCAPSULATION]** `RejoinTicksRemaining`, `WasTakenByBrain` and
  `RescuesThisLife` are public settable, allowing an impossible life (brain-held but never rejoining, rescues
  uncounted) → `BeginRejoin(int ticks)`, `TakenByBrain()` / `ReturnedFromBrain()`, `RecordRescue()`.
- 🟠 `Level/TransportImage.cs L63, L68, L76` **[ENCAPSULATION]** `public Color[] Template { get; }` hands out the live
  pixel array, taken by reference from the caller's array, so any consumer can repaint the template that
  `_drawnInTemplate` is derived from → copy on entry (`Template = [.. template]`) and expose `ReadOnlySpan<Color>`.
- 🟠 `Level/EnemyKinds.cs L36` **[ENCAPSULATION]** `public static readonly IReadOnlyList<EnemyKindRow> All` publishes
  the entire global enemy table, and since it is backed by a mutable collection any caller can cast it back and rewrite
  game behaviour at runtime → keep the table `private static readonly`; expose only `GetInfo` and
  `KindsOnRobotListInAppearOrder` (L189).
- 🟠 `Level/EnemyKinds.cs L194-L196` **[OCP/CC]** `GetInfo(kind) => All[(int)kind]` couples row order to the
  `EnemyKind` numeric values with no bounds or `Enum.IsDefined` check, so inserting a kind or passing an undefined
  value returns the wrong row or throws `IndexOutOfRangeException` → a `Dictionary<EnemyKind, EnemyKindRow>` plus
  `ArgumentOutOfRangeException`; `GetInfo` -> `GetRowFor` (the name reads as a benign helper on what is a global table).
- 🟠 `Level/Models/EnemyKindRow.cs L28, L33, L51` **[ENCAPSULATION]** nullable behaviour parameters
  (`Func<WaveParams,int>? WaveCount`, `IWaveSpawner? Spawn`, `Action<PlayField, IEntity, Direction8> LaserHit`) let a
  row legally exist with no spawn path and no laser reaction, forcing null tests in every consumer → make them required
  with explicit `NoSpawn` / `NoLaserReaction` sentinels for kinds produced by another robot.

**Duplication and dispatch**

- 🟠 `Level/Spawning/HulkWaveSpawner.cs L55-L70` (+ `BrainWaveSpawner.cs L31-L37`, and the Grunt/Spheroid/Quark/Tank/
  BerzerkRobot/Electrode/Family spawners) **[CC]** nine near-copies of the same loop
  (`for (i < playField.WaveParams.XCount) { position = placement.Find…; list.Add(new X(playField.EntityParams, …)); }`)
  → drive spawning from one table over the `EnemyKinds.All` rows (count + factory delegate) and delete the per-kind classes.
- 🟠 `Level/Spawning/HulkWaveSpawner.cs L65-L70` **[READABILITY]** the `getTargetPosition` closure is created before
  `hulk` exists and captures `hulk!` (null-forgiving, L68), so the delegate's validity depends purely on call order →
  create it after `hulk = new Hulk(…)` (L70) or pass the hulk as a parameter.
- 🟠 `Level/Spawning/ReserveDoorwaySpawnStrategy.cs L41-L59, L121, L126-L128, L140, L155` **[CC]** the static `Entries`
  table re-implements construction that each `XxxWaveSpawner` already owns — a second spawn path that must be kept in
  step — and `GetEntry` runs `Entries.Single(…)` once per robot (L140) and again per lane inside `GetPlace` (L155) →
  reuse the `EnemyKinds.All` row for construction and cache a `Dictionary<EnemyKind, DoorwayEntry>` built once.
- 🟠 `Level/DifficultyTuning.cs L193-L222` **[CC]** `Apply` repeats the identical
  `Adjust(field, <Name>Header, delta, magnitude)` call 13 times against 12 near-identical `DifficultyTableHeader`
  statics, and re-derives `(maxDropsX2 + 1) / 2` for the third time in the codebase (L210-L211) → one collection of
  `DifficultyField(Header, FieldSelector)` entries iterated once, with `WaveParams` the single owner of that derivation.
- 🟠 `Level/Collisions/CollisionResponder.cs L27-L42, L56-L57` **[OCP]** the constructor builds a
  `Dictionary<Type, Action<CollisionResult>>` of 12 downcast lambdas to re-implement the type dispatch the result
  records already express, and any unregistered result type throws at L56-L57 → let each result record carry
  `RespondWith(ICollisionReaction)` (visitor) or use one `switch` expression so the compiler enforces completeness.
- 🟠 `Level/Collisions/CollisionResponder.cs L19, L30-L31` **[CC/DIP]**
  `RespondToGruntHittingElectrode` and `RespondToBerzerkRobotHittingElectrode` are near-copies differing only in entity
  type, both reaching through the concrete `_playField` → one `KillRobotOnElectrode<TEntity>` handler and narrow
  interfaces instead of `PlayField`.
- 🟠 `Level/Spawning/MidWaveSpawner.cs L50, L62, L72, L99, L115, L148` **[DIP]** holds the concrete `PlayField` and
  pulls `WaveParams` from it six times plus `EntityParams`, `GetPlayfieldBounds()`, `GetNearestPlayerPosition()` and the
  `Grunt`/`Enforcer`/`Spark`/`TankShell`/`CruiseMissile`/`Gorf` constructions → take `WaveParams`, `EntityParams`, the
  bounds and an entity factory / position provider as constructor dependencies.

**The `default:` arm that means a specific value (systemic — 6 sites)**

- 🟠 `Level/PlayerProgRule.cs L43, L55, L70` **[OCP/READABILITY]** one `BrainTakePlayerChance` enum is decoded by three
  separate mechanisms (chance→percent switch, act-or-not switch, and a `Never` guard) → one table
  `chance -> (percent, acts)`, one lookup.
- 🟠 The same silent-fallback shape recurs at `Level/SpawnPlacement.cs L147` (`default:` meaning **Right**),
  `Level/LastLifeLostSequence.cs L71`, `Level/DoorwayReleaseSchedule.cs L100`,
  `Level/Spawning/ReserveDoorwaySpawnStrategy.cs L166` (`default:` meaning **East**) and
  `Level/Waves/WaveTables.cs L20` — plus `Level/PlayfieldWall.cs L196` and
  `Input/Extensions/InputActionExtensions.cs L20` found in the other reviews → enumerate edges/sides from an array or
  make the switch exhaustive (`_ => throw new ArgumentOutOfRangeException`), so a new enum value cannot silently
  inherit a behaviour.

**Probable defect**

- 🟠 `Level/RobotTaunts.cs L184-L192` **[CC]** `GetRandomSentence` can filter every candidate out at L189 and then index
  `sentences[_random.Next(sentences.Count)]` at L192 — `Next(0)` returns 0, so `sentences[0]` throws on the empty list →
  return a known-default sentence when nothing survives the filter (and derive the chicken state once, not at both L186 and L296).
- 🟠 `Level/RobotTaunts.cs L161-L164` (+ `Level/Spawning/BrainWaveSpawner.cs L43`) **[DIP]**
  `CreateWithGameSpeech()` wires the class to the static `Speech`/`Sound` facades and `new`s its own `Random`, and the
  brain spawner calls `Sound.PlayTransporter()` directly, so neither collaborator can be substituted or tested → inject
  `ISpeechQueue` / `ISoundPlayer` and do static wiring only in the composition root.

---

### ✅ Reviewed: `Persistence`, `Palette`, `Tuning`

**Persistence — validation lives in the wrong layer, and corrupted files are silently destroyed**

- 🔴 `Persistence/GameSettings.cs L229-L269` **[ENCAPSULATION]** 11 `public { get; set; }` auto-properties with no
  validation at all: `Difficulty = 11`, `TurnsPerPlayer = 0`, `EffectsVolume = 999` are all legal writes from any call
  site; the `Bump*` methods clamp (L300-L342) but every other writer bypasses them, so the ROM-range invariant holds only
  if someone happens to call `Bump` → make the setters private and route all mutation through validated
  `Set*`/`Bump*` members inside `GameSettings`.
- 🔴 `Persistence/GameSettings.cs L166` **[ENCAPSULATION]** `public static readonly int[] ExtraLifeEveryValues` is a
  **mutable array as global state** — one write silently corrupts `IsExtraLifeEveryValue` (L168-L171) and
  `BumpExtraLifeEvery` (L176-L193) process-wide → `private static readonly int[]` behind `IReadOnlyList<int>` /
  `ImmutableArray<int>`.
- 🔴 `Persistence/HighScoreTable.cs L183-L208` **[ENCAPSULATION]** `Submit` inserts the caller's `initials` **raw**
  (L189, L201) while the load path normalises them through `MakeUsable` (L245-L248): the documented three-character
  invariant (L30, L179-L181) is unenforced on the live path, so a 5-character or null initial from the CONG screen
  pollutes the lists and later throws in `CountInitials` (L221) → one `HighScoreEntry.Create(…)` that pads/trims/clamps,
  used by every insertion path.
- 🟠 `Persistence/GameSettings.cs L76, L336-L339` **[CC]** dual unit representation — thousands in `ExtraLifeEvery`,
  points via `GetExtraLifeEveryPoints`/`FactoryExtraLifeEveryPoints` with the magic `* 1000` at L76 and L338 — forces
  every consumer to pick the right getter; it also leaks the layering, because `Score/ScoreBoard.cs L28` uses
  `GameSettings.FactoryExtraLifeEveryPoints` as a **compile-time default parameter** and `Level/GameSession.cs L154`
  wires it by hand → store one unit (points) and inject the value from the composition root; no cross-namespace default
  parameters.
- 🟠 `Persistence/GameSettingsStore.cs L144-L215` **[SRP/DIP]** every settings *invariant* lives in the file store —
  range guards (L152-L158), the five-stop list (L148), bool-as-0/1 (L161-L179), `Enum.IsDefined` checks (L173, L191) —
  while `GameSettings` itself is an anemic bag: persistence decides domain legality, inverting the dependency → move
  validation into `GameSettings`; the store maps `name=value` pairs only.
- 🟠 `Persistence/GameSettingsStore.cs L40-L60, L69-L90, L98` (+ `ControlSettingsStore.cs L38-L58, L67-L89, L97`,
  `HighScoreStore.cs L35-L53`) **[CC]** the triple-catch load block, the INI scanner and the
  `AtomicFile`+`new UTF8Encoding(false)` save are three-way copy-pastes; all three stores also resolve a
  `static readonly FilePath` at type load (L35 / L33 / L21) behind public static `Load/Save/Parse/Write` plus
  pass-through instance wrappers → one shared `IniDocument` reader/writer and one instance store with an injected path.
- 🟠 `Persistence/GameSettingsStore.cs L82, L86-L87, L148-L193` **[CC/correctness]** every unknown, non-integer,
  out-of-range or wrong-section line is silently dropped, so a hand-corrupted file (`[setting]` instead of `[game]`)
  loads as **factory defaults** and the next `Save` overwrites the user's settings — the exact data loss the class header
  (L27-L29) claims ERR-1 prevents, and the behaviour `HighScoreStore.cs L39-L43` correctly avoids by throwing → throw
  `PersistenceException` (or surface a warning list) when an existing file yields zero recognised keys. Also the
  generated file header at L105 reads "game gameSettings".
- 🟠 `Persistence/ControlSettingsStore.cs L84-L86` **[CC]** a binding line whose value fails `TryParse` is silently
  ignored, so a partially corrupted `controls.ini` reverts those keys to factory and the next `Save` writes them away —
  same ERR-1 violation (L27-L29) → collect unrecognised keys and report them like `HighScoreStore` does.
- 🟠 `Persistence/Models/SavedTable.cs L8-L11` (+ `HighScoreStore.cs`, `Models/HighScoreEntry.cs`,
  `Models/TopScoreEntry.cs`) **[NAMING/SRP]** five names for one concept: `SavedTable` re-declares the
  `(TopScoreEntry?, List<HighScoreEntry>)` pair `HighScoreTable` already holds (L54-L55, L129), and `TopScoreEntry` vs
  `HighScoreEntry` duplicate name+score, while the domain rules (L154-L336) sit in the `Persistence` namespace beside the
  IO → one domain `HighScoreTable`/`HighScoreEntry(Name, Score)`, `SavedTable` demoted to a private serialisation DTO,
  store reduced to a thin adapter.
- 🟡 `Persistence/GameSettings.cs L347-L365, L368-L372` **[NAMING]** `ResetToFactory` does not reset `GameStyle`, and
  `ToggleGameStyle` hard-codes a binary flip that misbehaves the moment a third style exists → rename to
  `ResetAdjustments`; express style switching as `NextGameStyle` over the enum.
- 🟡 `Persistence/HighScoreTable.cs L344-L346, L352` **[NAMING]** `TakeTopEntry` stuffs three-letter initials into
  `TopScoreEntry.Name`, a field documented as the operator's ≤23-character name (`Models/TopScoreEntry.cs L5, L11`), then
  re-derives initials from it — `Name` carries two meanings depending on history → an explicit derived-initials member;
  keep `Name` as the name.
- 🟡 `Persistence/AtomicFile.cs L21-L35` **[CC]** an orphan `.tmp` survives every failed write or move and is never
  cleaned up → delete `temporaryPath` in a `finally` with its own guard.

**Palette — duplicated processes, duplicated tables, and a write API every screen re-implements**

- 🔴 `Palette/GamePalette.cs L49-L53, L111-L116` **[ENCAPSULATION]** a shared mutable palette plus
  `public static DefaultPaletteValues` let every screen poke entries one at a time — at least **10 call sites** each
  re-implement the same "restore defaults" loop (`HighScorePalette.cs L221`, `PresentationPagePalette.cs L197`,
  `WaveClearState.cs L99`, `SettingsState.cs L320`, `DefineInputsState.cs L326`, `MainMenuState.cs L166`, …) →
  `GamePalette.ResetToDefault()` / `ResetRange(first, last)` as the only bulk-write API.
- 🔴 `Palette/HighScoreColourProcess.cs L4-L19` **[SRP]** a field-for-field, comment-for-comment clone of
  `PaletteColourProcess.cs L4-L19` (identical five fields) → one process type; the real difference is how it is applied
  (`HighScorePalette.cs L285-L297`), not what it stores.
- 🟠 `Palette/PaletteAnimator.cs L71-L78, L115-L116, L130-L133, L146-L147` **[CC]** byte-identical colour tables
  duplicated in `TunnelPalette.cs`: `LaserTab` ≡ `CLLTAB`, the DECAY table ≡ `DCATAB`, the BPR process ≡ `BPRTAB`; and
  L164-L179 is a hand-rolled second timer state machine (`_laserFlashClockUnits`, `_laserFlashWaitArcadeFrames`)
  mirroring `PaletteColourProcess` for entry 10 → one shared `ArcadeColourTables`, and model the laser flash as a process
  with its own next-table callback.
- 🟠 `Palette/HighScorePalette.cs L123, L285-L296` **[READABILITY]** `LoopPaletteIndex = 0` is a **type-code sentinel
  hidden inside a legal palette index** and switched on in `Apply` (L287) — index 0 is a real entry, so the sentinel
  collides with the domain → two process kinds (wall-shifter vs direct-write) or an explicit `ShiftsWall` flag.
- 🟡 `Palette/GamePalette.cs L147-L155` **[SRP/READABILITY]** the magic cycling range `10..15` has no named constant,
  shader parameters are stringly typed (`$"Live{paletteIndex}"`) and `255f` is magic, tying the palette model to one
  shader parser's quirk → named `CyclingFirst`/`CyclingLast`; move the `Effect` write to a Graphics-side adapter.
- 🟡 `Palette/HighScorePalette.cs L136-L142` **[CC]** the clock-unit countdown is inline here and duplicated at
  `PaletteAnimator.cs L195-L199` and `PresentationPagePalette.cs L229-L236` → one `ClockTimer.TryCycle(…)` value type.
- 🟡 `Palette/PresentationPagePalette.cs L95, L115, L136-L139, L222` **[NAMING]**
  `LargeTitleLettersArcadeFramesPerCycle`, `_largeTitleLettersCyclePosition`, `GetLargeTitleLettersPaletteIndex` name the
  border-logo ring the class's own docs describe (L24-L27); the page shows no title letters →
  `GetLargeTitleLettersPaletteIndex` -> `GetBorderLogoPaletteIndex`,
  `_largeTitleLettersCyclePosition` -> `_borderLogoCyclePosition`.

**Tuning — 26 classes, 237 public constants, 7 methods: data with the behaviour elsewhere**

- 🟠 `Tuning` (folder) **[GOD-CLASS/SRP]** 26 static tuning classes hold **237 public constants and only 7 methods**
  (`HudLayout.cs L187-L202`, `WavePaletteTables.cs L109-L144`); 24 of 26 are pure constant bags whose behaviour lives far
  away in entity classes, and the same concepts are re-declared per class: `BeatIntervalArcadeFrames` in `TankTuning.cs
  L25`, `TankShellTuning.cs L38`, `SpheroidTuning.cs L25`, `QuarkTuning.cs L29`, `SparkTuning.cs L35`, `GorfTuning.cs L15`,
  `EnforcerTuning.cs L18`; the `GrowIntervalArcadeFrames`+`GrowSteps` pair (`TankTuning.cs L58`+`L65`) ≡
  `EnforcerTuning.cs L34`+`L46`; `AnimationIntervalArcadeFrames` (`GorfTuning.cs L12`) ≡ `StretcherTuning.cs L10` →
  shared per-family tuning **records with behaviour** (e.g. a `BeatCycle` value type) instead of per-entity constant soup.
- 🟠 `Tuning/WavePaletteTables.cs L109-L144` **[SRP/CC]** four copy-paste wave lookups — the identical guard +
  `(wave - 1) % table.Count` + `& 0x0F` nibble decode at L113, L123, L133, L143 — put the wave→palette rule and the ROM's
  nibble-decoding knowledge inside a data bag, and the four `ByWaveMod10` tables are public while their indexing contract
  is not → private `GetWaveIndexed(table, wave)`, and move the rule into a domain `WavePalette` type with private tables.
- 🟠 `Tuning/HudLayout.cs L187-L202` **[SRP]** projection behaviour (`ToPortColumnX`/`ToPortX`/`ToPortY`) sits in a
  constants bag consumed by every HUD drawer; the centre column **62** is restated three times (`GameOverMessageColumn`
  L51, `HudWaveTextColumn` L146, `PausedMessageColumn` L161); message hold-times are split across classes in **different
  units** (`HudGameOverAlternateSeconds` L62 in seconds vs `ScreenTuning.GameOverMessageArcadeFrames` L33 = 120 frames,
  `PlayerGameOverMessageArcadeFrames` L85 = 0x60 frames) → a `ScreenMapping` class, one `HudCentreColumn`, one time unit
  across `Tuning`.
- 🟠 `Tuning/PlayerTuning.cs L130` **[ENCAPSULATION]** `StartingLives = 3` duplicates
  `GameSettings.FactoryTurnsPerPlayer` (`GameSettings.cs L107`) as a second source of truth for lives, and call sites
  arbitrate between them: `Level/GameSession.cs L152`
  `gameSettings?.TurnsPerPlayer ?? PlayerTuning.StartingLives`, and `Level/BozoMode.cs L64/L80` default parameters
  `= PlayerTuning.StartingLives` → delete `PlayerTuning.StartingLives`; the factory value lives only in `GameSettings` and
  flows from the composition root.
- 🟡 `Tuning/CollisionSizes.cs L40/L48/L61/L85/L88/L97/L109/L119/L122/L125/L133` **[CC/NAMING]** five identical size
  pairs restated per entity — `(14,16)` three times, `(10,13)`, `(16,15)`, `(8,7)`, `(8,12)` — and `SparkSpriteSize`
  (L119) is a **sprite** size inside a class named `CollisionSizes`; `ElectrodeCollisionSizeByVariant` (L71-L75) is
  positionally indexed against an undocumented variant-enum order → one table keyed by the enum, and
  `SparkSpriteSize` -> `SparkCollisionSize` (or move it out of the class).


---

### ✅ Reviewed: `Entities.Collections`, `Entities.Models`, `Entities.Extensions`

*Scope correction (verified by directory listing): `EntityListUpdateOrder.cs`, `EntityRecord.cs`, `ActiveEntityList.cs`,
`CurrentTargetList.cs`, `MidWaveSpawnList.cs`, `EnemyType`, `RobotType`, `EntityKind`, `EntityUpdateOrder`,
`EntityDrawOrder`, `BoundsExtensions.cs` and `EntityListExtensions.cs` do not exist. Update/draw order actually lives in
`Level/PlayfieldEntities.cs L46-L64`, and `EntityParams` does not hold a `PlayField`. The review below covers the 22 real
`Collections` files, 21 `Models` files and 3 `Extensions` files.*

**Derived-view getters return a concrete mutable list — and build it in the hot path**

- 🔴 `Entities.Collections/PlayerList.cs L16-L91` **[SRP/ENCAPSULATION]** nine filter helpers (L16, L23, L30, L36, L48,
  L54, L67, L73) each materialise a **new sealed `PlayerList`** via `[.. GetAlive(…)]`, so `PlayField.cs L1306` (inside
  `ResolveCollisions`, every tick), L480, L1176 and L1376 allocate a whole entity-list type — with public `Add`, `Clear`,
  `PruneDead` and an indexer — per tick, and hand that mutable type to callers → return `IReadOnlyList<Player>` built by a
  plain indexed loop.
- 🟠 `Entities.Collections/PlayerList.cs L54` **[CC]** `GetDyingPlayers()` runs on a freshly materialised list every tick
  (`PlayField.cs L1306`) and its result is chained with `.Where(…)` at `PlayField.cs L1312` — one list plus two LINQ
  iterators per tick → one loop collecting dying, non-reprogrammed players.
- 🟠 `Entities.Collections/PlayerList.cs L81` **[CC]** `GetNearestPlayers` builds a `Min()` iterator over `GetAlive(…)`,
  then a `Where` iterator whose lambda captures `from` *and* `nearestDistance` (a fresh closure per call), materialises a
  third `PlayerList`, and boxes the interface enumerator (`EntityList.cs L228`) → a single pass tracking the two nearest
  players.
- 🟡 `Entities.Collections/PlayerList.cs L48` **[CC]** `GetPlayersBeingReprogrammed()` has zero callers in `src` and zero
  in `tests` → delete.
- 🔴 `Entities.Collections/BrainList.cs L11-L14, L37-L41` **[SRP/GOD-CLASS]** this is a rules engine, not a collection: it
  decides which brain caught which family member, which brains lost a victim and re-targets every brain by reaching into
  `FamilyList` internals (L68), returning domain result records; sibling coupling again at L18 and L53 (`IRobotFreeze`) →
  move the rules into a `BrainRules`/collision coordinator that receives both lists.
- 🟠 `Entities.Collections/BrainList.cs L11-L13, L39` **[ENCAPSULATION]** `GetDeadBrainsHoldingVictim()` returns the
  mutable concrete `BrainList` (`Where` + collection spread at L13) and is enumerated again by `GetVictimsLost()` — one
  materialised list plus an iterator per collision pass → `IReadOnlyList<Brain>` from a loop.
- 🟠 `Entities.Collections/BrainList.cs L18` **[CC]** `FindHolding` uses `FirstOrDefault` with a lambda capturing `victim`
  (a closure per call; reached from `PlayField.cs L860` in the per-tick collision pipeline) → plain `for` loop.
- 🔴 `Entities.Collections/HulkList.cs L12`, `GruntList.cs L44`, `BerzerkRobotList.cs L11` **[SRP/DIP]** three
  near-identical "ask the electrodes about my members" methods that take a sibling list type and emit their own result
  records (`HulkHitElectrodeResult`, `GruntHitElectrodeResult`, `BerzerkRobotHitElectrodeResult`), invoked every tick at
  `PlayField.cs L1341-L1344` → one `ElectrodeList.GetHits(IEntityList<T>)` / `ElectrodeCollisionService`; delete the
  per-kind twins.
- 🔴 `Entities.Collections/EntityList.cs L36` **[LSP]** of the 20 subclasses, ten are **empty** — 5-6 lines whose only
  content is a doc comment (`CruiseMissileList`, `EnforcerList`, `GorfList`, `ProgList`, `QuarkList`,
  `RescueBonusMarkerList`, `ScoreBurstList`, `SkullMarkerList`, `SparkList`, `TankList`): roughly 60 lines and ten distinct
  types that encode nothing, existing only to name a field and satisfy `where T : class, IEntity`, which is exactly what
  forces the hand-maintained kind→list switch at `Level/PlayfieldEntities.cs L294-L312` → delete the empty types, keep
  `sealed EntityList<T>`, register the lists once in a dictionary keyed by kind.
- 🟡 `Entities.Collections/EntityList.cs L51, L59` **[OCP]** `Add` is `public virtual` (the only override is `FamilyList`,
  see below) and neither `Add` nor `Clear` appears on `IEntityList<out T>`, so mutation is reachable *precisely* on the
  concrete types that the derived-view getters hand out (`PlayerList.cs L16`, `BrainList.cs L11`) → seal `Add`; keep
  mutation on the field-owning instance only.
- 🟡 `Entities.Collections/EntityList.cs L182-L190` **[CC]** the no-predicate `GetAlive()` has no caller in `src`
  (`PlayerList.cs L27` uses the predicate overload at L198) — dead public API on the base list → delete the overload.
- 🟡 `Entities.Collections/EntityList.cs L213-L216` **[CC]** `GetEntitiesLastFirst` returns `Enumerable.Reverse(_items)`,
  a lazy live view that allocates per call and is invalidated when the collision responder removes an entity mid-scan
  (`PlayField.cs L1232` feeds it into `SelectMany`) → walk by descending index at the call site, or hand back a
  materialised array.

**`FamilyList` — the subclass that changes the base contract**

- 🟠 `Entities.Collections/FamilyList.cs L52-L60` **[LSP]** `override Add` adds failure modes and a side effect absent from
  the base contract (throws `InvalidOperationException` after 40 uses at L54-L55; writes `entity.FamilySlot` at L58),
  while the inherited `Clear()` (`EntityList.cs L59`) silently leaves `_nextSlot` (L45) advanced → seal the base `Add` and
  expose `AddWithSlot` / `ResetSlotAllocation` explicitly.
- 🟠 `Entities.Collections/FamilyList.cs L82` **[CC]** `GetMemberInSlot` is a `FirstOrDefault` whose lambda captures `slot`,
  so every brain beat (`Brain.cs L759`, `Brain.cs L845`) allocates an iterator, a closure and a boxed enumerator — for an
  O(n) scan on a key the list itself assigned → keep a slot→member lookup and use an indexed loop.
- 🟡 `Entities.Collections/FamilyList.cs L74` **[CC]** `CountGraspable` captures `kind` in a LINQ `Count` predicate and is
  called three times per HUD readout (`PlayField.cs L585-L587`) → loop with a cached predicate.
- 🟡 `Entities.Collections/FamilyList.cs L137-L139` **[CC]** `GetOccupiedSlots` chains `Where` + `Select` + `Order()` and
  materialises a collection per call (`States/Gameplay/PlayingState.cs L526`) → fill a pre-sized `List<int>`.
- 🟡 `Entities.Collections/FamilyList.cs L53, L66` plus base L92 **[NAMING]** three competing "how many" flavours (`Count`,
  `CountOnPlayfield`, `CountAlive`, `CountGraspable`) on a collection that also owns the 40-slot capacity rule
  (`SlotCount`/`FirstSlot`/`LastSlot`, L32-L40) → one name per question, and move slot capacity behind a
  `FamilySlotAllocator`.
- 🟡 `Entities.Collections/FamilyList.cs L99-L120` **[NAMING]** `GetNearestSlot` returns `FirstSlot` when the list is
  empty, overloading "no family" with valid slot 0 — harmless today only because `Spawning/BrainWaveSpawner.cs L38`
  depends on it to reproduce the arcade behaviour → `GetNearestSlot` -> `TryGetNearestSlot(out int slot)`, caller decides.
- 🟠 `Entities/FamilyMember.cs L204` **[ENCAPSULATION]** (confirms the earlier finding from the collection side)
  `internal int FamilySlot { get; set; }` is assembly-visible settable state on a live entity: nothing prevents any other
  code re-writing it behind `FamilyList.Add` (`FamilyList.cs L58`), yet it drives brain and hulk targeting
  (`Brain.cs L759`, `Spawning/HulkWaveSpawner.cs L67`) → private setter plus one assign method the list owns.

**The kind vocabulary is not total, and its row lookup is positional**

- 🔴 `Level/Models/EnemyKind.cs L7-L58` **[NAMING/OCP]** this is the single surviving kind vocabulary (`EnemyType`,
  `RobotType`, `EntityKind` do not exist anywhere in `src`), but the enum now means "any non-family playfield object a
  laser or the player can hit" — it contains `Electrode`, `Spark`, `TankShell`, `CruiseMissile`, `Prog` — while **`Gorf` is
  missing**, so `GorfList` is invisible to every kind-driven path: `Level/PlayfieldEntities.cs L294-L312` throws at L311
  for Gorf, skulls, markers, explosions and bursts, and Gorf's laser death has to be special-cased outside the registry →
  rename `EnemyKind` -> `PlayfieldKind`, add the missing members so the kind→list mapping is total, then collapse the two
  kind→lookup links.
- 🔴 `Level/EnemyKinds.cs L196` **[OCP]** (sharpens the earlier finding) `GetInfo` is `All[(int)kind]`, so the enum
  declaration order in `EnemyKind.cs` and the row order in `All` (L39-L174) are hand-synced: inserting or removing one enum
  value silently re-points every kind at another row's score, sound, kill handler and spawner → build a
  `Dictionary<EnemyKind, EnemyKindRow>` once from each row's own `Kind`.

**Allocation in the per-tick entity pipeline**

- 🟠 `Entities/PlayerLaser.cs L149` **[CC]** `players.FirstOrDefault(…)` runs per laser per tick
  (`PlayField.cs L1340` → `Models/LaserSlots.cs L107-L111`) with a lambda capturing `this`/`_contactTest` — iterator plus
  closure on live entity state, plus the boxed enumerator (`EntityList.cs L228`) → indexed `for` over the list's indexer.
- 🟠 `Entities.Collections/TankShellList.cs L10` **[CC]** `this.Where(shell => shell.BouncedThisUpdate)` allocates a lazy
  iterator over the live list every tick (`PlayField.cs L1278`) → loop at the call site or pass a callback.
- 🟠 `Entities.Collections/ElectrodeList.cs L11` **[CC]** `IsClearOf` uses `_items.All(…)` with a lambda capturing
  `bounds`, so an iterator and a closure are allocated per call — once per tick from `Gorf.cs L273` and once per rejected
  spawn candidate (`Spawning/ElectrodeWaveSpawner.cs L27`, `Spawning/GruntWaveSpawner.cs L23`) → indexed loop, which the
  base class's own remarks demand (`EntityList.cs L28-L33`).
- 🟠 `Entities.Collections/StripEffectList.cs L21-L24` **[CC/SRP]** `HasRoomFor` allocates a closure (captures `engine`)
  plus a `Count` iterator on every explosion request (`PlayField.cs L914`, `Level/WaveMaterialisation.cs L429`,
  `Level/PlayerAppear.cs L132/L164`), and the method also makes the collection the keeper of the arcade's per-engine
  free-list limit (`StripEffectTuning.GetPoolSize`) → count with a loop, and move pool accounting into a `StripEffectPool`
  holding per-`StripEngine` counts.

**Models and small classes**

- 🟠 `Entities.Models/ScoreBurstDisplayParams.cs L17, L33` **[ENCAPSULATION]** the record stores the caller's mutable
  `Texture2D[]`, so its record equality compares that array **by reference** (two value-identical params are never equal)
  and caller mutation changes the "immutable" params behind `ScoreBurst`'s back → take `ImmutableArray<Texture2D>` (or
  `IReadOnlyList<Texture2D>`) and validate non-empty.
- 🟠 `Entities.Models/RunOffMotion.cs L35-L43` **[NAMING]** `IsNextFrameDue()` is a predicate that increments
  `_ticksSinceFrameChange` (L13) — asking the question advances the runner's animation — and with get-only `Step`/`Way`
  the type reads as a value object while it is per-entity mutable state →
  `IsNextFrameDue()` -> `AdvanceTickAndGetIsFrameDue()`, or a pure method returning a new state record.
- 🟠 `Entities/IEntity.cs L29` **[DIP]** (confirmed from the collection side) `void Update(GameTime gameTime, PlayField
  playField)` makes every entity depend on the concrete god object and lets it reach through it (`Brain.cs L759`,
  `Brain.cs L845-L851`, `Gorf.cs L273`, `Player.cs L415`); entity and field construction are mutually circular, so no
  entity AI can be exercised without a full `PlayField` → pass a narrow `IPlayfieldServices` (family lookup, spawn,
  bounds, audio) into `Update`.
- 🟡 `Entities/GorfPath.cs L18-L20` **[READABILITY]** the doc at L15 requires `hopSteps >= 2` but nothing enforces it, so
  the only production path (`Gorf.cs L248`) divides by zero at L20 if a tuning value reaches 0 or 1 →
  `ArgumentOutOfRangeException.ThrowIfLessThan(hopSteps, 2)`.
- 🟡 `Entities/Hulk.cs L325` **[ENCAPSULATION]** `internal Direction8 Direction { get; private set; }` has no reader in
  `src` (tests only) — an assembly-wide accessor whose sole consumer is a test, widening the visible mutable state of a
  live entity → make it private and surface only what the draw/behaviour path needs.

**Systemic in this namespace:** every derived-view getter (`PlayerList`, `BrainList`, `FamilyList`, `TankShellList`,
`StripEffectList`, `ElectrodeList`) allocates a LINQ iterator, a closure, and often a whole `EntityList<T>` **inside the
update/collision pipeline**, contradicting `EntityList.cs L28-L33`, which documents that these lists exist to avoid
exactly that. Rewriting those getters as indexed loops over the live list, and returning `IReadOnlyList<T>` instead of the
concrete list type, closes both the allocation and the encapsulation problem in one pass.

---

### ✅ Reviewed: `Audio`, `Audio.Models`, `Audio.Synthesis`, `AttractMode`, `AttractMode.Models`

*Scope correction (verified by solution-wide glob): `ChannelPool`, `SoundPlayer`, `SoundFactory`, `SoundInstance`,
`SynthesizedSound`, `SoundType`/`SoundGenerationType`, `AudioCatalogue`, `AudioPaths`, `AudioResourcePool`,
`ChannelCountExhaustedException`, `SoundLoadException`, `IGameAudioPlayer`/`IGameAudioSource`/`ISpeechSink`,
`SpeechRecognitionSoundSelector`, `VoiceChannelSound`, `VoiceState`, `EnvelopeBuilder`, `FrequencyModifiers`,
`NoiseTypes`, `ToneParameters`, `WaveTable` (only `WaveTableData`/`WaveTableSound`/`WaveTableSoundRow` exist), and the
`AttractMode` names `AttractModeDirector`, `AttractSequenceContext`, `AttractPlaylistGenerator`,
`AttractProcessFactory`, `IMovieProcess`, the `…Process` set and all five `…Row`/`…Table` pairs do not exist in the repo.
Findings below are against the real files.*

**Static facades defeat the seams that already exist**

- 🔴 `Audio/Sound.cs L25-L29` **[ENCAPSULATION/DIP]** a static façade over five mutable globals (`_audioSink`,
  `_soundEngine`, `_familyChaseMusic`, `_familyChaseMusicDuration`, `_transporterSound`) plus two globally settable static
  properties (`AttractMuted` L36, `Enabled` L42); roughly 30 `Sound.*` call sites in 14 files (7 in `RobotronGame.cs`, 3
  in `PlayField.cs`, 2 in `RobotTaunts.cs`, plus `GameSettings`, `BrainWaveSpawner`, `PlayingState`, `WaveClearState`,
  `MainMenuState`, `WaveStartSpeech`) bind to the type rather than any seam, so the whole graph is untestable and not
  parallel-safe → `Sound` -> `SoundService` behind an `ISoundPlayer`, constructor-injected into every state, `PlayField`
  and `RobotTaunts`.
- 🟠 `Audio/Sound.cs L57-L63` **[DIP]** `Initialise(IAudioSink)` news up `new SoundEngine(audioSink)` inside the façade, so
  the `IAudioSink`/`ISoundBoard`/`ISpeechVoice` seams exist only at that line and can never be substituted — the proof is
  that the composition root injects the **static method group** `Speech.IsBusy` as the sink's `Func<bool>`
  (`RobotronGame.cs L227`), i.e. the injected seam points straight at global state → take `SoundEngine` (or the sink) as a
  ctor parameter and pass an `ISpeechSink` instance into the sink instead of a delegate over statics.
- 🟠 `Audio/Sound.cs L219-L227` **[ENCAPSULATION]** `Shutdown()` disposes the sink and nulls `_audioSink`/`_soundEngine`
  but leaves the live `_transporterSound` (field initializer L29, reassigned L62) mid-warp-in; `Tick()` (L236-L243) then
  short-circuits on the null engine and never drains it while `IsRunning()` stays true — a state waiting on the transporter
  hangs after shutdown → call `_transporterSound.Stop()` in `Shutdown()`, and hold the three play-objects in one aggregate
  with a single null-checked lifecycle.
- 🟠 `Audio/Sound.cs L152-L155` **[CC]** `PlayCoin(Random)` (and `PlayVolumePreview` L162-L166) re-implement the play path
  without the `Enabled`/`AttractMuted` guard every other `Play*` overload applies, so coins and volume previews make noise
  in attract mode and with audio off → route all nine entry points through one private `TryPlay(sequence, pan)` that owns
  the guard.
- 🟠 `Audio/Speech.cs L24-L25` **[ENCAPSULATION]** the same static-facade shape (13 `Speech.` call sites), with an
  `internal static ResetForTesting()` (L155-L160) that nulls `_speechChannel`/`_speechVoice` **without** disposing the
  voice that `Shutdown` disposes, no `Enabled` counterpart to `Sound.Enabled`, `AttractMuted` settable from anywhere, and
  guards that differ per overload (the 3-arg `SayBerzerk` L91-L107 computes pitch/volume *before* the mute check;
  `SayGorf` L118-L126 validates pitch before the mute check) → one instance `SpeechService` behind `ISpeechSink`, one mute
  gate entered before any pitch/volume work, and one shared reset/dispose for both facades.
- 🟠 `Audio/SpeechChannel.cs L121-L132` **[CC/READABILITY]** `MakeWayFor` clears the queue and stops the voice in the
  pre-empt branch (L123-L128) but never adopts the new `speechPriority`, and the follow-up `if (!IsBusy())` at L130 is
  false whenever the voice's `Stop()` lands asynchronously — so the channel keeps the older, lower `_speechPriority`
  (contradicting its own field doc at L31) and a later higher-priority line queues behind instead of cutting in → assign
  `_speechPriority = speechPriority` inside the pre-empt branch instead of inferring it from `IsBusy()`.

**The synthesis folder duplicates one machine skeleton across five god classes**

- 🔴 `Audio/Synthesis/WaveTableSound.cs L411-L431` **[CC]** the synthesis skeleton (reload cycle timer → step the
  frequency/pitch modifier → read the wave table → write the level) is re-implemented everywhere: `MovePitch` L411-L431,
  `Decay` L293-L309, `PlayAtPitch` L470-L476 here; `GlideWhistle` L264-L281, `RunNoiseTimer` L398-L412,
  `ChangeNoiseLoudness` L249-L261, `WriteWhistle` L467-L479 in `CrowdRoarSound.cs`; `MovePitch` L371-L385,
  `StepDecay` L415-L428, `WriteLevel` L445-L451 in `OscillatorSound.cs`; `Sweep` L190-L205 in `SquareWaveSound.cs` —
  166 `_boardOutput.Wait(…)` call sites across the folder (49/38/31/22/17/16) and about 194 `private const` cycle costs
  re-declared per class → extract one `EnvelopeStepper` holding (cycle cost, reload value, modifier step, decay step,
  level write) with per-generator `IFrequencyModifier`/`IDecay` strategies, following the `RandomStep.Run` helper that
  already exists in this folder.
- 🔴 `Audio/Synthesis/WaveTableSound.cs L1-L573` **[GOD-CLASS]** 573 lines, about 41 private consts and 49 board-wait
  sites covering five distinct ROM routines (pitch glide, decay/echo, pattern search, background-2, wave copy) plus their
  cycle accounting → one class per ROM routine (`PitchGlide`, `WaveDecay`, `PatternSearch`, `Background2Player`) sharing
  `EnvelopeStepper`, with cycle costs moved into one `InstructionCycleCosts` file.
- 🟠 `Audio/Synthesis/WaveTableSound.cs L282-L285` **[ENCAPSULATION]** generators index
  `WaveTableData.Waves[_waveStart + 1 + i]` with no check against `LongestWave` (`CopyWave` L282-L285, `Decay`
  L293-L309) and write the shared board's `BoardMemory.ScratchA`/`ScratchB` directly (L302-L303, L345, L354), so one
  generator can read another's scratch bytes and a bad `_waveStart` silently reads a neighbouring pattern → have
  `WaveTableData` hand out a bounds-checked read-only `ReadOnlySpan<byte> PatternOf(int start)` (which also removes the
  per-call O(n²) `ReferenceEquals` + LINQ scan in `StartOf` L170-L172 over the freshly built `GetPatternsInOrder()` array
  L158-L165), and inject a scoped `ScratchRegisters` per routine.
- 🟡 `Audio/Synthesis/WaveTableSound.cs L250-L256` **[READABILITY]** undocumented ROM arithmetic in this folder's
  magic-number style: `PlayBackground2` computes `_pitchOffset = (byte)~(level << 2)` with no source operand, cycle or bit
  explanation — compare `OscillatorSound.cs L39` `CheckCyclesCycles` (the file's only undocumented cycle const),
  `CrowdRoarSound.cs L108` `SeedHigh = 0xA5` / L110 `SeedLow`, `SoundBoard.cs L45` `FirstHighWaveTable = 0x20` / L51
  `FirstLowWaveTable = 0x01`, and `SquareWaveSound.cs L67-L75` whose `Vectors` rows are eight unnamed positional hex
  values (`new(0x40, 0x01, 0x00, 0x10, 0xE1, 0x0080, 0xFF, 0xFF) // SAW`) → cite the ROM label and operand for each
  constant, and build the `SquareWaveSoundRow` rows with named arguments.
- 🟠 `Audio/Synthesis/SoundBoard.cs L1-L531` **[GOD-CLASS]** 531 lines owning the 6502 clock budget, the routine table,
  board RAM and the output port in one class: 25 cycle consts (L27-L200) and `BuildRoutines` L320-L333 registering about
  40 routines under bare hex keys with arithmetic the reader cannot check (`routines[0x1D] = CreateSquareWaveRoutine(0x1D
  - SquareWaveOffset, …)` L331-L333) → extract `SoundBoardRoutineTable` (key → factory, with named `SoundNumber`
  constants) and `InstructionCycleCosts`, leaving `SoundBoard` as the clock and dispatch owner.
- 🟠 `Audio/Synthesis/SoundBoard.cs L124` **[NAMING]** `SoundLines = 0x3F` is a **mask, not a count**, and
  `SendSoundNumber` ANDs with it at L198 — an out-of-range number from the port's own callers silently aliases onto
  another routine instead of failing → `SoundLines` -> `SoundNumberMask`, and throw on an out-of-range sound number.
- 🟠 `Audio/Synthesis/CrowdRoarSound.cs L1-L481` **[GOD-CLASS]** 481 lines and 38 consts holding two generators (whistle
  glide, LFG/HFG noise), three raw ROM hex tables (`Whistles`/`Swell`/`Fade`) and RNG seeding
  (`_boardMemory.SetRandom(SeedHigh, SeedLow)` L319) → move the ROM tables to a `CrowdRoarVectors` data class and split
  `WhistleGlide` from `NoiseGenerator` on top of the shared stepper; while splitting, fix `LoadNoise` L285-L291, which
  reads `noiseParams[0..2]` and `[4]` and silently drops `noiseParams[3]` (NFFLG, named in its own doc at L284) without
  implementing or documenting the filter flag.
- 🟠 `Audio/Synthesis/CrowdRoarSound.cs L356-L359` **[CC]** the class seeds and steps the board RNG through
  `BoardMemory.RotateRandomHigh/Low` while `OscillatorSound.cs L306-L307` and `SingSound.cs L288-L292` hand-inline a
  different LCG (`low = (low << 1) + low + 0x0B`) with the `0x0B` addend declared twice (`OscillatorSound.cs L127`
  `RandomAdd`, `SingSound.cs L73`), and the triangle fold `level = (byte)~level` is copied at `CrowdRoarSound L475`,
  `SquareWaveSound L197`, `SingSound L322/L329/L372/L386` and `WaveTableSound L254` — three incompatible randomness
  sources and five copies of one bit trick → one `SoundBoardRandom` (extending `RandomStep.Run`) and one named
  `FoldToTriangle(level)` helper.
- 🟠 `Audio/Synthesis/OscillatorSound.cs L1-L452` **[GOD-CLASS]** 452 lines and 42 consts, with six group-offset consts
  (`AmplitudeGroup = Voices`, `CounterGroup = 2 * Voices`, `CyclesGroup`, `FrequencyStepGroup`,
  `EndFrequencyGroup = 5 * Voices`, `CycleCounterGroup = 6 * Voices`) doing pointer arithmetic into one flat
  `byte[] _ram = (byte[])vector.Clone()` with no length validation (the vectors must be 28 bytes), five mutable static ROM
  blobs (`Vec01`/`Vec016`/`Vec017`/`Vec02`/`Vec05` L176-L194) whose words carry no per-byte meaning, and a boolean control
  flag `Start(boardMemory, boardOutput, vector, bool isReachedByBranch)` L276-L285 that selects the cycle cost → replace
  the offset arithmetic with an `OscillatorVoiceRegisters` record built once from a validated vector, make the ROM blobs
  read-only, and split `isReachedByBranch` into `StartBranchReached`/`StartFallThrough`.
- 🟠 `Audio.Models/SoundSequence.cs L12` **[ENCAPSULATION/NAMING]** the record carries a mutable `SoundTableRow[]
  Entries`, and `SoundTables` L30 publishes every ROM sound as a `public static readonly SoundSequence` field (L33-L70
  onward) — any caller can mutate a shared ROM table in place, record equality silently compares the array by reference,
  and the row/table vocabulary diverges from the rest of the port (`SoundTableRow`/`SoundSequence`/`WaveTableSoundRow`/
  `SquareWaveSoundRow`/`WaveTableData.Vectors` L99-L125), while `CircleKill` L47 keeps the arcade word the terminology
  ledger renamed circle -> spheroid → `ImmutableArray<SoundTableRow> Entries`, expose the catalogue as an injected
  `SoundCatalogue` instance instead of a static holder, and name rows with the port's terms
  (`SoundSequence` -> `SoundRequest`, `SoundTableRow` -> `SoundRequestRow`, `CircleKill` -> `SpheroidKill`,
  `SquareKill` -> `QuarkKill`).

**AttractMode: an interpreter with no input validation**

- 🟠 `AttractMode.Models/MovieProcess.cs L15-L73` **[GOD-CLASS]** `MovieProcess` is declared a `record` yet is the
  interpreter's mutable working state: 13 public get/set lifecycle properties (L37-L73), a range-switched opcode
  dispatcher (L113-L126) and six family switch methods (L129-L354) for opcodes 0-27, all mutating `this` plus the sibling
  `MovieObject`, with bidirectional coupling back into `AttractObjectMachine` (`Read`, `ReadWord`, `SpawnLaser`,
  `AddExplosion`, `BeginMono`, `GetRandomBelow`, `StartScript`, `AddProcess`) → keep the record genuinely immutable and
  move opcode handling into per-family `IMovieStep` strategies that receive a read/writable `MovieRuntime` context.
- 🟠 `AttractMode.Models/MovieProcess.cs L565-L566` **[READABILITY]** one subpixel scale written four ways in one class —
  `XSubpixels += dx * 128` L565 beside `YSubpixels += dy << 8` L566 (a different scale), `dx << 8`/`dy << 8` L309-L310 and
  L171-L172, and the velocity mask `XVelocitySubpixels & ~0xFF` L476-L477 — and the walk-table stride is re-inlined as
  `((int)walkSequence * 3)` L552 although `WalkTableStepBytes = 3` L24 exists → one `SubpixelsPerPixel` const with a
  `MovieVelocity` helper, and use the named stride/table constants in `TableStep` L520-L531 (which also reads
  `table[WalkIndex]`/`WalkIndex + 1/2` with no bound or terminator validation).
- 🟠 `AttractMode/AttractObjectMachine.cs L78` **[ENCAPSULATION]** the machine stores the shared ROM array by reference
  (`_scriptBytes = movieData.Scripts`) and `Read`/`ReadWord` (L202, L205) index it with no lower or upper bound check, so a
  script overrun — or a `ScriptIndex` driven negative by `WaitUntilDone`'s rewind (`AttractPageMachine.cs L379`) — throws
  `IndexOutOfRangeException` inside the game update loop; `DrainExplosions()` L89 also hands out the internal mutable
  `List<MovieExplosion>` that callers enumerate while L143-L144 `RemoveAll` mutates the machine's own collections →
  validate the `ScriptBase`/`Scripts.Length` window in the ctor, throw a named `MovieScriptOverrunException` naming the
  process and index, and return `ReadOnlySpan`/`IReadOnlyList` from `DrainExplosions`.
- 🟠 `AttractMode/AttractPageMachine.cs L374-L381` **[READABILITY]** `WaitUntilDone` rewinds with
  `_scriptIndex -= WaitUntilDoneLength` (L379) and casts a raw script byte to `(AttractSequence)NextByte()` (L376) with no
  validation, while `AttractSequenceDoneRules` answers "done" for anything it does not map — so any unknown or
  out-of-range operand byte (5 or above) instantly reports done and silently skips the rest of the page script; the
  character-range bound is also written twice as `>= 0x5F` L169 and `> 0x5E` L261 → add
  `AttractSequence.TryFromByte(byte, out phase)` and fail fast on an unmapped operand, express the range with one
  `FirstCharCode`/`LastCharCode` pair, and un-inline `_cursorY += 11` L332, `range - 0x10` L326 and
  `_gruntsLeft = 14`/`_gruntTimer = 16` L295-L296.
- 🟠 `AttractMode/AttractStoryline.cs L117-L139` **[READABILITY]** `Insert`/`Replace` return an **unmodified copy** when
  the marker bytes are not found, so all five injected page waits (L100-L104) can silently vanish the moment the ROM
  script shifts and the attract movie reverts to timed waits with no signal or log → throw (or return a `bool` that
  `StorylineState.cs L62` asserts on) when the marker pattern is absent.
- 🟠 `AttractMode.Models/AttractMovieData.cs L21-L30` **[ENCAPSULATION]** the record exposes five mutable ROM tables
  (`Histo`, `Scripts`, `WalkFamilyMember`, `WalkHulk`, `AnimationFrameCycleTable`, `FontWidths`) by reference and hands
  them out from a global mutable singleton `AttractMovieData.Rom` (L254-L263, `ScriptBase 0x83B7`) that
  `AttractObjectMachine L78`, `AttractPageMachine L273` and `StorylineState L62-L65` read concurrently — record equality
  also compares those arrays by reference, so two "identical" datasets are never equal — and neither machine offers a
  reset/re-arm API, so the only safe re-entry is constructing a whole new `AttractMovie` (`StorylineState.cs L63/L65`) →
  back every table with `ImmutableArray<byte>`, keep `Rom` as the unpatched copy with one instance owning the patched
  script, and add an explicit `Reset()` (or document "construct per run") on both machines.
- 🟠 `AttractMode/AttractSequenceDoneRules.cs L48-L49` **[LSP]** the `Family` branch decides completion with
  `GetFirstObjectShowing(…) is not null` (in-view objects only) while every other phase uses `HasLiveObjectWith` (alive,
  hidden included) at L51, contradicting the class's own doc at L22 — so a family member that has left the screen but is
  still alive ends the page early, and each phase silently means something different despite the shared entry point → use
  one liveness query for all phases (or pass an explicit `MovieVisibility` per phase) and correct the doc.
- 🟡 `AttractMode.Models/AttractSequence.cs L9` **[NAMING]** `AttractSequence` names a *page phase* enum that is
  simultaneously a wire format (written as a byte by `AttractStoryline.CreateWait` L111-L113 and re-read at
  `AttractPageMachine.cs L376`), a completion policy (`AttractSequenceDoneRules`) and a counter
  (`AttractPageMachine.PagesStarted`) — adding one phase means editing four files with no compiler help → fold the
  `IsDone` switch into the phase type as `AttractPagePhase.IsComplete(AttractObjectMachine)`
  (`AttractSequence` -> `AttractPagePhase`, `AttractSequenceDoneRules` -> merged or deleted, `PagesStarted` ->
  `PhaseIndex`).

**Lifecycle gap worth calling out:** `Audio/Synthesis/SoundBoardAudioSink.cs L119-L125` disposes and re-creates its
`DynamicSoundEffectInstance` on every `StopAllSounds()` — reachable on every wave clear through
`Sound.StopRobotronSounds()` — instead of stopping one instance and disposing only in `Dispose()` (L97-L100). Together with
the `Sound`/`Speech` statics, audio is the subsystem where the port already has the right seams (`IAudioSink`,
`ISoundBoard`, `ISpeechVoice`) and then routes around every one of them.

---

### ✅ Reviewed: `States`, `States.Attract`, `States.Gameplay`, `States.Interlude`, `States.Menus`, `States.ScoreEntry`

**A functional defect first**

- 🔴 `States.Gameplay/WaveClearState.cs L144-L145` **[CC]** the attract branch builds
  `GameStateParams.CreateFrom(_gameSession, …)`, but `AttractState`'s only constructor takes params and calls
  `GameSession.CreateNewGame(_demoPlayerInputSource, 1)` (`States.Attract/AttractState.cs L60`) — so the demo session that
  was just advanced (wave, score, lives at `AttractState.cs L93-L95`) is silently discarded on every tunnel exit and the
  demo restarts at wave 1 with score 0 → give `AttractState` an `(GameStateParams, GameSession)` overload and pass
  `_gameSession` through instead of rebuilding it.
- 🟠 `States.Gameplay/WaveClearState.cs L26` **[OCP/CC]** `internal static readonly bool InterludeEnabled = false` gates
  `ShouldPlayInterlude()` (L151-L157), which makes L136-L141 unreachable and turns the whole `States.Interlude` folder
  (9 types, including `EnhancedInterludeState`) into dead code no path can reach → delete the flag and the folder, or
  inject an `InterludePolicy` collaborator so the branch is reachable and testable.
- 🟠 `States.Gameplay/WaveClearState.cs L156` **[READABILITY]** magic `Wave == 4` for "after wave 3" (doc at L17,
  `EnhancedInterludeState.cs L12`) with no named constant → `private const int InterludeAfterWave = 4;` (or read it from
  `GameSettings`/`ScreenTuning`).
- 🟠 `States.Gameplay/WaveClearState.cs L138-L139` **[LSP]** `new EnhancedInterludeState(…)` followed by
  `interlude.StartBeforeFirstDraw()` — the predecessor must know the successor's private entry protocol or the interlude
  starts silent/mid-scene, and `EnhancedInterludeState.cs L53-L57` re-implements that same entry as a `_hasEntered`
  self-heal → move entry into the constructor or an `Enter()` hook that `GameStateManager` calls on transition.
- 🟡 `States.Gameplay/WaveClearState.cs L190-L226, L319-L350, L235-L252, L254-L270` **[SRP]** `HighScoreTableState.Draw`
  duplicates itself (`DrawTodayList` vs `DrawAllTimeList` differ only in font, rank count and columns;
  `DrawHatchedColumn` vs `DrawHatchedRow` only in axis), and `States.Menus/HighScoreTableState.cs L92` runs
  `_highScoreStore.Save(…)` — **disk I/O inside a constructor** — even on the pure-view attract path
  (`AttractState.cs L111`) → one `DrawList(entries, font, columns, rowsPerColumn)`, one
  `DrawHatchedLine(isHorizontal, …)`, and save only in `States.ScoreEntry/ScoreEntryCeremony.cs L57-L62`.

**`PlayingState` is a second god class below `PlayField`**

- 🟠 `States.Gameplay/PlayingState.cs L106-L135, L137-L182, L184-L236, L239-L262, L282-L288, L290-L355, L357-L443,
  L449-L481, L483-L539` **[GOD-CLASS]** 540 lines holding game creation (L106-L135 news input sources, plays sound, builds
  the session), HUD and overlay drawing (L137-L182, L467-L472), pause/dev-key/skip-wave input (L184-L217), test hooks
  (L239-L262), message timing (L282-L288, L449-L465), wave-parameter policy (L290-L355), `PlayField` construction
  (L306-L336), the turn/life/death state machine (L357-L443, L483-L517) and session bookkeeping (L428, L524-L539) →
  extract `PlayFieldFactory`, `TurnAndLifeStateMachine`, `InGameHudRenderer`, `TurnMessageClock`, and move `CreateNewGame`
  into a `GameLauncher`.
- 🟠 `States.Gameplay/PlayingState.cs L378, L407, L221` **[SRP/ENCAPSULATION]** the state owns a `PlayField` that mutates
  the shared palette (L330 hands `_textureSet.BlitterDraw.GamePalette` to the field; the death fade suspends index 12 via
  `Entities/Player.cs L675` and only `Level/PlayField.cs L785` resumes it), yet `PlayingState` is **not**
  `IClosableGameState`, so exiting into game-over or the stretcher leaks the suspended palette index into
  `GameOverState` and the `States.ScoreEntry` screens — only the wave-clear exit is patched defensively at
  `WaveClearState.cs L96-L102` → implement `IClosableGameState` and release palette and suspend state in `Close()`.
- 🟠 `States.Gameplay/PlayingState.cs L506` **[CC]** `gameStateManager.TransitionTo(this)` re-enters the *live* instance
  and then `HandlePlayerDeath` mutates it from inside the callback that `LastLifeLostState` holds (L221) — the manager's
  close-then-swap contract is violated by a self-transition, and correctness rests on `_restartHandled` and the
  `_playerOut*` fields surviving the round-trip → replace the `Action<GameStateManager>` callback with a completion the
  manager routes to a freshly constructed `PlayingState`.
- 🟠 `States.Gameplay/PlayingState.cs L65-L72, L385-L389, L412-L413, L449-L472` **[NAMING]** two parallel mechanisms model
  one concept ("player *n* is out"): the `_playerOutTicks` dictionary plus `IsShowingGameOverInScore` (HUD strobe) versus
  `_playerOutMessageTicks`/`_playerOutNumber` (full-screen banner) — near-duplicate names, made harder to find by the
  near-duplicate `GameOverState`/`LastLifeLostState`/`WaveClearState` vocabulary → one `PlayerOutStatus` value type with
  `OutSinceTick` and `BannerUntilTick`.
- 🟠 `States.Gameplay/PlayingState.cs L244, L250, L253-L256, L259` **[ENCAPSULATION]** `internal` test hooks expose the
  live mutable collaborator and private timing — `GetPlayField()` hands out the `PlayField` itself, plus
  `IsShowingGameOverInScore`, `ShowingPlayerOutNumber`, `IsAnnouncingTurn`; the same leakage at
  `States.Gameplay/LastLifeLostState.cs L37` and `States.Interlude/EnhancedInterludeState.cs L35-L39` → move probes into a
  test-only accessor type behind `InternalsVisibleTo`.
- 🟠 `States.Gameplay/PlayingState.cs L526, L537, L332, L490, L366-L367, L436-L437` **[ENCAPSULATION]**
  law-of-Demeter traversal and write-through to the session from a state:
  `_playField.PlayfieldEntities.FamilyList.GetOccupiedSlots()`, `…FamilyList.AnyAlive()`,
  `playField.Players.GetPlayersWithNoLivesRemaining()`, and direct slot mutation (`playerSlot.Wave = …`,
  `playerSlot.SavedWaveParams = null`) → add `PlayField.GetFamilySlotsOccupied()`, `PlayField.HasLiveFamilyMembers()` and
  `GameSession.AdvanceCurrentWave()`.
- 🟠 `States.Gameplay/PlayingState.cs L163-L167, L217-L218, L160-L166` **[DIP]** states reach through global facades
  instead of receiving collaborators: `Sound.Play`, `Sound.PlayVolumePreview` (`SettingsState.cs L158, L239`),
  `Sound.SendDirect` (`MainMenuState.cs L354`), `Sound.StopRobotronSounds`/`PlayFamilyChaseMusic`/
  `StopFamilyChaseMusic`, `Speech.Stop`, `Speech.SayBerzerk`, `WaveStartSpeech.Say`, plus static mutable `DeveloperKeys.*`
  flags — no screen is testable without a sound card, and the flag state is shared across every screen → inject
  `ISoundBoard`/`ISpeech` (extend `States.Models/GameStateParams.cs`) and pass developer flags in as a settings object.
- 🟠 `States.Gameplay/PlayingState.cs L189, L190, L208` **[DIP]** navigation, pause and cheat keys poll the static
  `InputSnapshot.Read()` and hard-coded `Keys.LeftAlt`/`Keys.RightAlt`, bypassing the injected `IPlayerInputSource` and the
  `ControlSettings` remapping used at L206 — and `InputSnapshot.Read()` is re-polled independently at
  `MainMenuState.cs L161, L220`, `SettingsState.cs L98, L127`, `DefineInputsState.cs L111, L144` → one injected
  `IInputReader` polled once per tick, with pause and skip-wave expressed as bound `InputAction`s.
- 🟠 `States.Gameplay/PlayingState.cs L128-L129, L321-L323` **[DIP]** states `new` their own collaborators: input sources,
  `PixelContactTest(new SpriteCollision())`, `WallColourCycle`, `GameEventHub` (`AttractState.cs L54`),
  `WaveParamsGenerator` (`PlayingState.cs L64`), `DemoPlayerInputSource` (`AttractState.cs L126-L131`) — and worst,
  `GameSettingsStore`/`ControlSettingsStore` constructed *inside* `MainMenuState` (L160 optional-parameter default, L336)
  or passed as `null` into `DeveloperToolsState` (L340, `SettingsState.cs L189`) → take the stores and the field factory as
  constructor dependencies from one composition root.
- 🟡 `States.Gameplay/PlayingState.cs L26`, `GameOverState.cs L26`, `EntriesMaximumState.cs L44-L45/L167/L52`,
  `MainMenuState.cs L244-L246/L269-L270`, `SettingsState.cs L38-L39`, `DefineInputsState.cs L46` **[READABILITY]** magic
  and stringly-typed values: hold durations kept in mutable `readonly` fields (so `_holdTicks`, initialised from another
  field, cannot vary per call site) and the same literals re-typed per screen — `"F10 - DEVELOPER TOOLS"` three times,
  `"GAME OVER"` in both `PlayingState` and `GameOverState`, `"5 ENTRIES MAXIMUM PER PLAYER"`, and the `(F1)/(F2)/(F3)`
  hint strings duplicating the key table at `MainMenuState.cs L101-L106` → one `ScreenStrings`/`MenuStrings` source of
  truth, with key hints generated from `GameModeKeys`.

**Menus and attract screens: the same page code copied five times**

- 🟠 `States.Menus/MainMenuState.cs L174-L205, L215-L237, L239-L288, L296-L307, L316-L343, L345-L355, L358-L408,
  L417-L456, L459-L489` **[GOD-CLASS/SRP]** 507 lines covering five jobs: page rendering, shading and box layout
  (L174-L205, L358-L408), palette acquisition (L163-L167) and highlight cycling (L217-L218), cursor and value editing
  (L296-L307, L345-L349), navigation and game launching (L316-L343), the idle timer plus EXTENDED "NO COINS" speech
  (L459-L483), settings persistence (L485-L489), input edge detection (L493-L506), and the label/enum→string table
  (L239-L288) → extract `MenuPageRenderer`, `MenuNavigator` (returns an intent, constructs nothing) and `IdleAnnouncer`,
  and move the label table into `States.Menus.Models/MainMenuLine.cs`.
- 🟠 `States.Menus/MainMenuState.cs L319, L171` **[ENCAPSULATION]** `Choose` writes the cursor as a side effect
  (`Line = Array.IndexOf(Lines, line)`) and `Line` is an `internal` get / `private set` property used as the live cursor,
  so the entry point at L432 and the shortcut path at L452 mutate selection implicitly and tests drive it from outside →
  make the cursor a private field, have `Choose` take the cursor it already resolved, and expose a read-only probe.
- 🟠 `States.Menus/SettingsState.cs L116, L184` **[NAMING]** two members named `Close` with opposite meanings: the
  `IClosableGameState` palette teardown, and a private `Close(GameStateManager)` that *transitions to another screen*
  (L186-L190) → `Close(GameStateManager)` -> `LeaveToParentPage`.
- 🟠 `States.Menus/SettingsState.cs L314-L321, L323-L338, L246-L308, L36-L65` **[SRP/CC]** wholesale copy-paste between
  the page classes: the palette-default loop (L319-L320, repeated at `MainMenuState.cs L163-L166`,
  `DefineInputsState.cs L324-L326`, `WaveClearState.cs L98-L99`, `InitialsEntryState.cs L141-L143` — **5 copies**), the
  input-edge helpers (L323-L338 vs `DefineInputsState.cs L342-L351` vs `MainMenuState.cs L493-L506` — 3 copies), the draw
  helpers `DrawCursor`/`DrawHeading`/`DrawInstruction`/`DrawText`/`GetCentredX` (L246-L308 vs
  `DefineInputsState.cs L186-L289`, with `GetCentredX` again at `States.Attract/TitleScreenState.cs L367-L375` and
  `MainMenuState.cs L389-L393` — 4 copies) and duplicated layout constants (`CursorColumn` 57, `ExitRow` 342,
  `LabelColumn` 75, `TitleRow` 12, `InstructionsRow` 294 in L36-L65 vs `DefineInputsState.cs L44-L83`) → one
  `ServicePageStateBase` plus a shared `ServicePageLayout`.
- 🟠 `States.Menus/DefineInputsState.cs L112, L133-L137` **[SRP/ENCAPSULATION]** teardown is asymmetric with setup: the
  constructor writes the shared palette and starts a colour process, but `Close` only stops the highlight — the three
  `OwnedPaletteIndices` (L94) are never restored, which is why every other page defensively re-writes defaults (the
  5-copy loop above) → pair `_defineInputsHighlight.Start` with a matching `RestorePalette()` in `Close` and delete the
  defensive copies elsewhere.
- 🟠 `States.Attract/AttractState.cs L91-L98, L119-L132, L67-L68` **[SRP]** the demo re-implements `PlayingState` instead
  of reusing it: wave advance with the magic literal `255` (L94) duplicating `PlayingState.WaveCounterWrap` (L52), a
  second `BuildField` (L119-L132 vs `PlayingState.cs L306-L336`), a second death branch (L100-L116 vs L362-L394) and a
  third copy of the HUD draw block (L67-L68 vs `PlayingState.cs L146-L148`, `LastLifeLostState.cs L43-L44`,
  `StorylineState.cs L71-L72`) → share `PlayFieldFactory`, one `AdvanceWave(PlayerSlot)` and one `InGameHud` helper.
- 🟡 `States.Attract/AttractState.cs L45, L58` **[CC]** `_highScoreStore` is assigned and never read (the score-table
  handoff at L111 goes through `GameStateParams`) → delete; the same unused-field risk applies to
  `States.Attract/StorylineState.cs L48`, where `_stripEffects` is populated but never drawn.
- 🟡 `States.Attract/AttractNavigation.cs L31-L49, L55-L71, L83-L94` **[OCP]** the attract running order lives in a
  static type-switch over concrete states plus arithmetic step constants (`FirstStoryPageStep = 2`, `StoryPageCount = 7`)
  that drift silently when a screen is added — and the same switch `new`s every screen → one ordered
  `IReadOnlyList<Func<GameStateParams, IGameState>>` (or per-state `AttractStep` metadata) driving both directions.
- 🟡 `States.Attract/StorylineState.cs L61-L65` **[CC]** `_attractMovie` is constructed and then unconditionally
  overwritten by `AttractMovie.CreateAtPage(…)` when `startPage` is given — wasted construction, and a shared `Random`
  advanced by the discarded instance — and a `GameSession.CreateNewGame(…)` is built only to feed the HUD → assign once in
  a branch, and pass a lightweight score/lives view instead of a session.
- 🟡 `States.ScoreEntry/InitialsEntryState.cs L24, L44` **[SRP/ENCAPSULATION]** mutates the shared palette in its
  constructor but is **not** `IClosableGameState` (no `Close` at all), unlike every other palette-touching screen;
  `States.ScoreEntry/EntriesMaximumState.cs` draws on indices another page owns → implement `IClosableGameState` and
  restore on exit, then drop the defensive default-palette writes elsewhere.
- 🟡 `States.ScoreEntry/ScoreEntryCeremony.cs`, `States.Attract/AttractNavigation.cs` **[NAMING]** classes sitting in the
  `States` namespace that are not states (a ceremony service, a static navigation service) get constructed *inside*
  states, hiding who owns the transition sequence; `LastLifeLostState`/`LastLifeLostSequence`/`WaveClearState`/
  `GameOverState` are four nouns for two concepts → keep `ScoreEntryCeremony` but move it to `States.ScoreEntry.Flow`, and
  name the sequence types consistently with the screens they drive.

**Systemic in `States`:** palette ownership is the recurring leak. Nine screens write into the shared `GamePalette` in
their constructors, at least three of them are not `IClosableGameState`, and the fix each author reached for was a
defensive "restore defaults" copy (5 copies above) instead of one contract: *every* screen that touches the palette
implements `IClosableGameState` and restores **its own** indices in `Close()`.

---

### ✅ Reviewed: `Graphics`, `Graphics.Models`, `Hud`, `Hud.Models` (+ `Tuning/HudLayout.cs`)

*Scope correction (verified by glob): `TextureSetBuilder.cs`, `TextureSetNames.cs`, `WalkCycle.cs`,
`WalkCycleTables.cs`, `SpriteAnimation.cs`, `ImageAnimation.cs`, `BounceAnimation.cs`, the `Explosion*.cs` sprite set,
`ImageBlitter.cs`, `PixelBlitter.cs`, `BlitPixelReader/Writer.cs`, `IBlitSource`/`IBlitTarget.cs`, `PaletteEffect*.cs`,
`TunnelImage.cs`, `TunnelPath.cs`, `TunnelMorphSequence.cs`, `TunnelTuningReader.cs`, `TunnelSpriteSet*.cs`,
`TunneledSprites.cs`, `Hud/HudLayout.cs` (it is `Tuning/HudLayout.cs`), `Hud/SettingsMenuItems.cs`,
`Models/InitialsEntryResult.cs`, `SettingItem`/`SettingOption`/`SettingOptionValue`/`SettingValue`/`OptionKind.cs` and
`MenuCommand`/`MenuEntry`/`MenuKeyMap`/`MenuResult`/`MenuStyle.cs` do not exist. The real Tunnel vocabulary is
`TunnelEffect`, `TunnelPalette`, `TunnelRing` (+ `WavePaletteTables`), and the settings vocabulary is `SettingsMenu` +
`Hud.Models/SettingsRow`, `SettingsAction`, `SettingsPage`.*

**The texture bag is a global mutable canvas**

- 🔴 `Graphics/TextureSet.cs L126` **[ENCAPSULATION]** 48 texture properties hand out the live `Texture2D[]` frames by
  reference (player L126, brain L170, spark L157, tank L150, font L193), so any of the 59 files that can see the bag can
  overwrite, dispose or alias a frame slot → `ReadOnlySpan<Texture2D>` / `GetAnimationFrame(int index)` accessors, with
  the arrays kept private.
- 🔴 `Graphics/TextureSet.cs L15` **[GOD-CLASS]** 453 lines and 51 public members (48 sprite properties +
  `SparkAnimationFrameCount` L24 + `ArcadeText` + `BlitterDraw`) in one object that every subsystem reaches → split into
  per-entity providers (`PlayerSprites`, `RobotSprites`, `FontSprites`, `HudSprites`) exposing `IAnimationFrameSource`
  (already implemented by about 10 entities) so a caller receives only the frames it uses, and move loading to
  `TextureFactory`.
- 🟠 `Graphics/TextureSet.cs L106` **[SRP]** the object that serves sprites also enumerates asset names and performs
  loading (`GetGlyphNames` L433, `GetFrameNames` L445, ctor L106-L144), and `TankGrowAnimationFrameTextures` L155 even
  couples the sprite count to `TankTuning.GrowSteps` → move the ctor body into `Graphics/TextureFactory.cs` as a builder,
  leaving a read-only catalogue.
- 🟡 `Graphics/TexturePaths.cs L10` **[CC]** 303 generated lines whose `public static readonly string[] All` has zero
  consumers in `src` or `tests` → delete the emitted type, or make the name list a build-time `.mgcb` consistency check
  instead of shipped API.

**Tunnel effect: mutable walk state and per-frame re-rendering**

- 🔴 `Graphics/TunnelEffect.cs L113` **[ENCAPSULATION]** the walk is nine mutable fields (`_leftColumn`, `_topRow`,
  `_rightColumn`, `_bottomRow`, `_packedColourPair = 0xEF` L124 …) with pass-through accessors (`Corners` L137,
  `PackedColourPair` L140, `RingsDrawn` L143) for callers and tests, so nothing guards the ring invariants → expose
  `IReadOnlyList<TunnelRing> Rings` plus `IsFinished` and drop the corner/colour getters.
- 🔴 `Graphics/TunnelEffect.cs L149` **[CC]** `Draw` re-renders **every accumulated ring each frame** (L151-L155), and one
  ring costs 4 horizontal + 2 vertical edge calls (L353-L366), so a completed pass issues roughly 106 rings × 6+
  rectangles per frame of unchanged pixels → blit each ring once into a persistent `RenderTarget2D` when `AdvanceRing`
  records it (L270).
- 🟠 `Graphics/TunnelEffect.cs L205` **[OCP]** the colour walk is raw hex nibble cases (`0x12 => 0xEF`, `0xF1 => 0xDE`,
  `0x23 => 0xF1`, `(packed - 0x22) & 0xFF`) with the seed `0xEF` duplicated at L124, so any palette change means editing
  bit-fiddling in three places → one `static readonly int[] ColourPairSequence` walked by index and seeded from the table.
- 🟠 `Graphics/TunnelEffect.cs L310` **[READABILITY/DIP]** `row < 0 || row > 255` (and the equivalent raw column bound in
  `DrawVerticalEdge` L374-L388, with `ToPixelX(column * 2)`) hard-codes the ROM screen extent that
  `Tuning/HudLayout.cs L44/L47` already names, while `ArcadePixelToScreenX/Y` L98-L100, `GetRowY` L196 and `ToPixelX` L223
  re-derive the arcade→port mapping with `MathF.Round` instead of the truncating `HudLayout.ToPortX/ToPortY` (L193-L202)
  — **two different mappings for one screen** → one shared `ArcadeToPortTransform`.

**Draw helper carries mutable device state**

- 🔴 `Graphics/BlitterDraw.cs L58` **[ENCAPSULATION]** `ColourCycleEffect { get; set; }` and `GamePalette { get; set; }`
  (L61) are public settable device services on a draw helper, and the palette leaks back *out* of the draw object into
  renderers (`TunnelEffect L338-L339` reads `textureSet.BlitterDraw.GetPaletteIndexColour` L258), so any code can swap
  palette state mid-frame → inject both in the constructor (or pass per-draw) and make the palette accessor internal to
  the graphics layer.
- 🟠 `Graphics/BlitterDraw.cs L194` **[CC]** the identical remap-parameter + `Passes[0].Apply()` block is copy-pasted in
  `DrawSpriteSolid` (L194-L199) and `DrawSpriteSolidPiece` (L222-L227) → one private `ApplySolidRemap(Color colour)`.
- 🟠 `Graphics/ArcadeText.cs L33` **[ENCAPSULATION]** the constructor takes two raw `Texture2D[]` glyph arrays straight
  from the bag, with nothing linking array length to the character table in `GetGlyphIndex` (L49-L64), so a short array
  becomes a silent index hole at draw time → pass a `FontSprites` provider that guarantees the glyph table matches the
  array.
- 🟠 `Graphics/ArcadeText.cs L240` **[CC]** private `MeasureText` (L240-L257) re-implements the advance arithmetic of
  `DrawLargeFontText` (L73 onward) with the same `HudLayout.HudSmallFontBlankAdvancePixels`/
  `HudSmallFontGlyphGapPixels` magic, and `MeasureLargeText` L198 / `MeasureSmallText` L209 return **arcade units** while
  the draw path advances in **port pixels** → measure once, return one unit, draw from that measurement.
- 🟠 `Hud/ArcadeHud.cs L29` **[CC]** `DrawCentredLargeText` re-implements text measuring and measures **LARGE** glyphs with
  **SMALL**-font constants (`HudSmallFontBlankAdvancePixels` L34, `HudSmallFontGlyphGapPixels` L43), duplicating
  `ArcadeText.MeasureText` with wrong inputs → call the font's own measurement; if the gap applies to both faces, rename
  `HudSmallFontGlyphGapPixels` -> `HudFontGlyphGapPixels`.

**Layout constants that are really an unmapped coordinate system**

- 🟠 `Tuning/HudLayout.cs L41` **[DIP]** a 203-line static bag of 35 consts and helpers is reached from Hud
  (`ArcadeHud L56`), the initials and settings screens, and `Graphics` (`TunnelEffect L98-L99`), and its own
  `ToPortColumnX` L187 is bypassed by callers writing `arcadeColumn * 2` inline (`ArcadeHud L56, L105, L112, L123`) →
  extract the arcade→port mapping into an injected `ArcadeToPortTransform` and keep layout values in per-screen option
  records.
- 🟡 `Tuning/HudLayout.cs L134` **[CC]** `HudSpareLifeHeightPixels` L134, `HudSpareLifeWidthPixels` L138 and
  `TitleOptionRowStepPixels` L181 have zero references in `src` or `tests` → delete.
- 🟠 `Hud/HighScoreTableLayout.cs L96` **[CC]** `GetAllTimePosition` (L96-L102) and `TodayPosition` (L147-L153) are the
  same origin + column-step/row-step grid formula with different constants and inconsistent naming → one private
  `GetGridPosition(index, originColumn, originRow, perColumn, columnStep, rowStep)`;
  `TodayPosition` -> `GetTodayPosition`.
- 🟡 `Hud/HighScoreTableLayout.cs L44` **[NAMING]** six near-identical counters (`FrameEraseLastStroke` L44,
  `FrameEraseStrokeCount` L46, `FrameFirstStroke` L48, `FrameLastStroke` L52, `FrameStrokeCount` L68,
  `FrameStrokesPerArcadeFrame` L70) are animation timing, not layout, parked in a class named `…Layout` → move to
  `HighScoreFrameAnimation.Timing` as `EraseLastStrokeIndex`/`EraseStrokeCount`/`VisibleLastStrokeIndex`/
  `StrokesPerFrame`.
- 🟠 `Hud/InitialsEntryLayout.cs L29` **[SRP]** ten unqualified arcade-unit consts (`PromptColumn`/`PromptRow` …
  `SelectColumn`/`SelectRow`, L29-L56) are public with no accessors, so every caller repeats the conversion
  (`States/ScoreEntry/InitialsEntryState.cs L98-L99, L107-L109, L115-L122, L127-L128`) even though the class already
  returns port pixels for the marker (`GetMarkerHeightPixels` L82-L85) → make the consts private and expose
  `GetPromptPosition()`, `GetHeroPosition()`, `GetFirePosition()`, `GetSelectPosition()` in port pixels.

**Settings menu: one enum, seven switches**

- 🔴 `Hud/SettingsMenu.cs L81` **[OCP]** seven switches/switch-expressions over the same `SettingsRow` enum — `GetLabel`
  L81, `GetNote` L109, `IsActionRow` L146, `Change` L155, `ChangeValueRow` L188, `Edit` L228, `GetValue` L267 — so every
  added row means seven edits in a 399-line class → build one `SettingItem` table per page (label, note, value, change
  delegate, action) and make the menu iterate it.
- 🟠 `Hud/SettingsMenu.cs L372` **[CC]** wrap-around is detected by comparing the **formatted** value before and after
  (L372-L375), and `StepToLowest` (L390-L397) then steps one at a time until the string repeats — an unbounded loop over
  the value range with a string format per step → store min/max on the row definition and reset numerically.
- 🟡 `Hud/SettingsMenu.cs L113` **[READABILITY]** the arcade's value bands are magic thresholds nested inside the label
  switch (`< 20 => "NO EXTRA MEN"`, `< 25`, `< 30`, `< 50` at L115-L118), repeated for `Turns` L121 and `Difficulty` L129
  → keep each band list with its setting's tuning definition and let the menu print it.
- 🟠 `Hud.Models/SettingsRow.cs L4` **[SRP]** the 15-member enum mixes page links (`GameSettingsPage` L19,
  `SoundSettingsPage` L22), destructive commands (`RestoreFactory` L25, `HighScoreReset` L28 — which already exist as
  `SettingsAction.RestoreFactorySettings`/`ResetHighScores`) and value rows (`ExtraLife` L7 … `PlayerProgChance` L49);
  that heterogeneity is what forces the seven switches → split into `SettingsLink`, `SettingsCommand` and
  `SettingsValueRow`, and delete the duplicate command names in `SettingsAction`.
- 🟠 `Hud/DefineInputsMenu.cs L200` **[CC]** `SetLine` writes a binding then immediately overwrites it
  (`controlSettings.Pause = binding;` L200 then `= InputBinding.None;` L202; `controls[action].With(binding)` L209 then
  `= ActionBinding.None` L211) — the clearing case mutates the same setter twice → one conditional assignment per action.
- 🟠 `Hud/DefineInputsMenu.cs L157` **[ENCAPSULATION]** the menu mutates persisted `ControlSettings` in place
  (`ResetAll` -> `ResetToDefaults()` L157-L160, plus the direct writes at L200-L211), and
  `public const int VisibleLines = LinesPerPlayer;` L46 aliases screen capacity to a semantic count → edit a draft binding
  set and commit on exit; keep `LinesPerPlayer` and name the window separately.
- 🟠 `Hud/InitialsEditor.cs L199` **[CC]** the phase-transition triple (`_phase`, `_periodClockUnits`, `_clockUnits = 0`)
  is copy-pasted in four places (L199-L201, L234-L236, L253-L255, L349-L351), and `Step`'s `default:` branch stands in for
  the `Typematic` case (L382-L384), so a new phase silently inherits it → one
  `EnterPhase(InitialsEntryPhase phase, int periodClockUnits)` helper and an explicit `case InitialsEntryPhase.Typematic:`.
- 🔴 `AttractMode/MovieAnimationFrames.cs L44` **[OCP]** two enum switches over `MovieAnimation` — `Resolve` L44, the
  remap-table switch L51 and `GetAnimationFrames` L74 — hard-map the enum onto 14 `TextureSet` properties, so every new
  attract animation edits this class *and* the texture bag; the two paths also disagree on out-of-range handling (clamp to
  `remap[0]` at L62-L64 versus `frames[index % frames.Length]` at L69) → a
  `Dictionary<MovieAnimation, IAnimationFrameSource>` over the per-entity providers, with one documented index policy.

**Systemic in `Graphics`/`Hud`:** the texture bag (`TextureSet`, 51 public members) is passed around as the universal
service — `BlitterDraw` carries the mutable palette, `TunnelEffect` reads colours back out of it, and
`MovieAnimationFrames` switches onto 48 of its properties. Splitting the bag into per-entity sprite providers plus an
injected palette/transform is what makes the two red encapsulation findings and the tunnel `Draw` cost disappear together.

---

## Cross-cutting patterns (final — all namespace groups reviewed)

These recur across every namespace reviewed and should be fixed **once**, not per class:

1. **Public settable state on domain objects.** 59 `public { get; set; }` properties, concentrated in
   `AttractMode/Models` (28), `Persistence/GameSettings.cs L229-L269` (11), `Level/Models/PlayerSlot.cs L49/L86/L101`,
   `Level/PlayerState.cs L46/L53/L60`, `Score/ScoreBoard.cs L46/L47/L52`. Setters exist because the owner cannot be
   trusted to expose intent methods yet. Fix: `init`/`private set` plus one named mutator per invariant.
2. **Collections and arrays handed out live.** `PlayfieldEntities.cs L68-L126` (twelve lists), `GameSession.cs L89`,
   `CruiseMissile.cs L118`, `Hulk.cs L459`, `Electrode.cs L34`, `GameSettings.cs L166`, `TransportImage.cs L63/L76`,
   `Player.cs L341-L343`, `EnemyKinds.cs L36`. `IReadOnlyList<T>` over a live `List<T>` is the same reference with a
   thinner interface. Fix: snapshots, enumerators, or `ImmutableArray<T>`.
3. **Static facades defeat the interfaces that already exist.** 30 `Sound.*` + 13 `Speech.*` call sites across 14 files,
   7 `DeveloperKeys.*` (mutable static state), 300 `*Tuning.*` static calls — while `IAudioSink`/`ISoundBoard`/
   `ISpeechVoice` sit unused by those call sites (`Level/RobotTaunts.cs L161-L164`,
   `Level/Spawning/BrainWaveSpawner.cs L43`, `Entities/Brain.cs`). Fix: inject the existing interfaces at the
   composition root and delete the static entry points.
4. **Everything depends on the `PlayField` god class.** `Entities/IEntity.cs L29` puts `PlayField` in the signature of
   the most-implemented interface in the project (about 23 entity classes), `AttractMode.Models/MovieProcess.cs L15-L73` couples the
   same interpreter shape for the attract movie, while `AttractMode/AttractObjectMachine.cs L78` binds the movie machine to a shared ROM array. `Level/Spawning/MidWaveSpawner.cs` pulls six different concerns out of the field, and
   `Input/DemoPlayerInputSource.cs` takes it as a dependency. The facet split proposed in the `Level` section
   (`IWorldBounds`, `ISpawnSink`, `IScoring`, `IAudioSink`, `IRobotFactory`, `IPlayerLocator`) is the single
   highest-leverage refactor available.
5. **Type/kind switches with a silent fallback arm.** `Level/PlayfieldWall.cs L196`,
   `Input/Extensions/InputActionExtensions.cs L20`, `Level/SpawnPlacement.cs L147`,
   `Level/Spawning/ReserveDoorwaySpawnStrategy.cs L166`, `Level/Waves/WaveTables.cs L20`,
   `Level/LastLifeLostSequence.cs L71`, `Level/DoorwayReleaseSchedule.cs L100`, `Level/PlayerProgRule.cs L43/L55/L70`,
   `Entities/Grunt.cs L283-L291`, `Level/Collisions/CollisionResponder.cs L27-L42`. Each `_ =>` / `default:` silently
   assigns a behaviour (Right, East, index 0) to any future enum value. Fix: exhaustive switches that throw on
   undefined values.
6. **Empty interface implementations (LSP).** 11 no-op bodies: `Face` in `Grunt.cs L201`, `Enforcer.cs L223`,
   `Tank.cs L353`, `Quark.cs L225`, `Gorf.cs L223`, plus `RunOff`/`UpdateRunningOff` in `Gorf.cs L229/L235` and two in
   `MovieExplosionSource.cs`. Callers cannot distinguish "no-op" from "done". Fix: split `IRunsOff` / `IFaceable` so the
   compiler rejects implementers that do nothing.
7. **Near-synonym vocabularies.** `EnemyKind` is one enum with two meanings (kind-registry key and laser-hit target set, with `Gorf` missing - `Level/Models/EnemyKind.cs L7-L58`); `ScoreBoard` vs `ScoreValues` vs `FinalScore` vs
   `ScoreTally`; `HighScoreTable` vs `HighScoreStore` vs `SavedTable` vs `HighScoreEntry` vs `TopScoreEntry`;
   `InputAction` vs `InputActions`; `ControlSettings` vs `GameSettings`; `PaletteColourProcess` vs
   `HighScoreColourProcess`; `SoundSequence` / `SoundTableRow` / `WaveTableSoundRow` / `SquareWaveSoundRow` /
   `WaveTableData.Vectors`; `AttractSequence` / `AttractSequenceDoneRules` / `AttractPageMachine` / `AttractObjectMachine`;
    `HudLayout` / `HighScoreTableLayout` / `InitialsEntryLayout` / `ExplosionLayout`. Each
   cluster is 3-5 types with no stated difference, so consumers pick one at random and conversion code appears.
8. **Duplicated per-entity mechanics.** The subpixel accumulator five times (`Spark.cs L240-L253`,
   `Enforcer.cs L317-L320`, `Quark.cs L446-L449`, `TankShell.cs L431-L447`, `Spheroid.cs L380-L390`); the walk-frame
   layout three times (`Brain.cs L499`, `Player.cs L75/L319`, `Prog.cs L478`); the wave-spawn loop nine times
   (`Level/Spawning/*WaveSpawner.cs`); the default-palette restore loop at least ten times; the INI store three times
   (`GameSettingsStore` / `ControlSettingsStore` / `HighScoreStore`); the wave table four times (about 640 duplicated
   lines).
9. **Probable defects, not just structure** (fix before any refactor): `Input/ControlSettings.cs L106-L107` (START 2
   read from `playerOneGamePadState` twice), `Level/WallDoor.cs L28/L66/L73` (open/close rates cross-wired),
   `Level/PlayfieldWall.cs L133-L143` (collision ignores the door gaps that drawing cuts),
   `Level/RobotTaunts.cs L184-L192` (index into a possibly empty list),
   `Level/WaveParamsGenerator.cs L65` (a custom CSV silently replaces the global CLASSIC table),
   `Entities/Hulk.cs L542` (teleport bypasses the wall rules), `Persistence/GameSettingsStore.cs L148-L193`
   (a corrupted settings file silently loads as factory defaults and the next save destroys the user's settings).

10. **Allocation inside the per-tick entity pipeline.** The derived-view getters build LINQ iterators, captured closures
    and sometimes a whole `EntityList<T>` on the hot path: `Entities.Collections/PlayerList.cs L54/L81`,
    `BrainList.cs L11-L13/L18`, `FamilyList.cs L74/L82/L137-L139`, `TankShellList.cs L10`, `ElectrodeList.cs L11`,
    `StripEffectList.cs L21-L24`, `Entities/PlayerLaser.cs L149`, reached every tick from `Level/PlayField.cs L1232,
    L1278, L1306, L1340, L1341-L1344`. This contradicts the base class's own remarks (`EntityList.cs L28-L33`), which say
    these lists exist to avoid enumeration allocation. Fix: indexed loops over the live list, returning
    `IReadOnlyList<T>` (which also closes the "derived view is a mutable list" problem in one move).
11. **Palette and device state is acquired but never closed out.** Nine screens write into the shared `GamePalette` from
    their constructors, at least three of them are not `IClosableGameState` (`States/Gameplay/PlayingState.cs L378/L407/L221`,
    `States/ScoreEntry/InitialsEntryState.cs L24/L44`, `States/Menus/DefineInputsState.cs L112/L133-L137`), and every
    author's workaround was another defensive "restore defaults" loop — 5 copies
    (`SettingsState.cs L319-L320`, `MainMenuState.cs L163-L166`, `DefineInputsState.cs L324-L326`,
    `WaveClearState.cs L98-L99`, `InitialsEntryState.cs L141-L143`). `Graphics/BlitterDraw.cs L58/L61` publishes the
    palette and colour-cycle effect as public settable state, so nobody owns it. Fix: one contract — any screen that
    touches the palette implements `IClosableGameState` and restores **its own** indices; delete the defensive copies.
12. **Two bags act as universal services.** `Graphics/TextureSet.cs L15/L126` (453 lines, 51 public members, 48 live
    `Texture2D[]` properties, visible to 59 source files) is passed into `BlitterDraw`, read back out by
    `TunnelEffect.cs L338-L339`, and hard-mapped through 14 of its properties by `AttractMode/MovieAnimationFrames.cs
    L44-L74`; `Tuning/HudLayout.cs L41` is a 203-line static coordinate bag whose mapping `TunnelEffect.cs L98-L100`
    re-derives **with different rounding**, while its own `ToPortColumnX` L187 is bypassed by inline `* 2` at
    `Hud/ArcadeHud.cs L56/L105/L112/L123`. Fix: per-entity `IAnimationFrameSource` providers, and one injected
    `ArcadeToPortTransform` used by every renderer.
13. **Dispatch that should be data.** `Hud/SettingsMenu.cs L81/L109/L146/L155/L188/L228/L267` (seven switches over the one
    `SettingsRow` enum), `AttractMode/MovieAnimationFrames.cs L44/L51/L74`, `Level/EnemyKinds.cs L196` (positional
    `All[(int)kind]` registry), `Level/PlayfieldEntities.cs L294-L312` (kind to list),
    `States/Attract/AttractNavigation.cs L31-L49` (attract running order), plus the 10 empty `EntityList<T>` subclasses
    that exist only to name a field and satisfy a generic constraint. Fix: one table keyed by the enum, built once, with
    each row carrying its own kind.
14. **The ROM audio machine is re-implemented by copy-paste rather than shared.** In `Audio/Synthesis` alone there are 166
    `_boardOutput.Wait(…)` sites (49/38/31/22/17/16 across `WaveTableSound`, `CrowdRoarSound`, `OscillatorSound`,
    `SoundBoard`, `SquareWaveSound`, `SingSound`) and about 194 `private const` cycle costs re-declared per class; the
    same step-advance skeleton appears five times (`WaveTableSound.cs L411-L431`, `CrowdRoarSound.cs L264-L281/L398-L412`,
    `OscillatorSound.cs L371-L385/L415-L428`, `SquareWaveSound.cs L190-L205`); three incompatible randomness sources exist
    (board RNG vs two inlined LCGs with `0x0B` declared twice — `OscillatorSound.cs L127`, `SingSound.cs L73`), and the
    triangle fold `(byte)~level` is copied five times. Fix: one `EnvelopeStepper`, one `SoundBoardRandom`, one named
    `FoldToTriangle(level)`.
15. **Shipped dead code and unreachable features.** `States/Gameplay/WaveClearState.cs L26` (`InterludeEnabled = false`)
    makes the entire `States.Interlude` folder — 9 types including `EnhancedInterludeState` — unreachable from any game
    path; `Graphics/TexturePaths.cs L10` is 303 generated lines with no consumers; dead members at
    `Tuning/HudLayout.cs L134/L138/L181`, `Entities.Collections/PlayerList.cs L48`, `EntityList.cs L182-L190`,
    `States/Attract/AttractState.cs L45/L58`, plus the 10 empty list types. Fix: delete them, or gate the intended feature
    behind configuration and cover it with a test.

---

## Ranked punch list — the ten changes worth doing first

Ordered by how many findings each one closes; every step is independently shippable.

1. **Fix the behaviour bugs before any restructuring** — `Input/ControlSettings.cs L106-L107`, `Level/WallDoor.cs L28/L66/L73`,
   `Level/PlayfieldWall.cs L133-L143`, `Level/RobotTaunts.cs L184-L192`, `Level/WaveParamsGenerator.cs L65`,
   `Entities/Hulk.cs L542`, `Persistence/GameSettingsStore.cs L148-L193`,
   `States/Gameplay/WaveClearState.cs L144-L145` (the demo session is silently discarded, so the attract movie restarts at
   wave 1 after every tunnel), `AttractMode/AttractStoryline.cs L117-L139` (a missing marker silently drops the injected
   waits), `Audio/SpeechChannel.cs L121-L132` (pre-emption does not adopt the new priority).
2. **Split `PlayField` (1416 lines, self-declared god class at `Level/PlayField.cs L26`) behind facets** —
   `IWorldBounds`, `ISpawnSink`, `IScoring`, `IAudioSink`, `IRobotFactory`, `IPlayerLocator` — then change
   `Entities/IEntity.cs L29` to accept `IPlayfieldServices`. Highest leverage in the project: it unblocks entity
   testability and removes the entity↔field construction cycle.
3. **Break up `States/Gameplay/PlayingState.cs` (540 lines)** into `PlayFieldFactory`, `TurnAndLifeStateMachine`,
   `InGameHudRenderer`, `TurnMessageClock`, `GameLauncher` — and make the state `IClosableGameState` so it releases the
   palette and suspend state it acquires (L378/L407/L221).
4. **Delete the `Sound`/`Speech` static facades** (`Audio/Sound.cs L25-L29`, `Audio/Speech.cs L24-L25`) and inject the
   `IAudioSink`/`ISoundBoard`/`ISpeechVoice` seams that already exist; one enable/mute gate entered before any pitch or
   volume work, one shared reset/dispose path, and stop re-creating the output instance in
   `Audio/Synthesis/SoundBoardAudioSink.cs L119-L125`.
5. **Split the texture bag** — `Graphics/TextureSet.cs L15/L126` into `PlayerSprites`/`RobotSprites`/`FontSprites`/
   `HudSprites` over the existing `IAnimationFrameSource`, loading moved to `Graphics/TextureFactory.cs`; make
   `Graphics/BlitterDraw.cs L58/L61` constructor-injected so the palette stops being public settable state.
6. **Make the kind registry total and stop indexing it positionally** — rename `Level/Models/EnemyKind.cs L7-L58` to
   `PlayfieldKind`, add the missing `Gorf` (and the skull/marker/explosion kinds), build a
   `Dictionary<PlayfieldKind, …>` from each row's own kind at `Level/EnemyKinds.cs L196` and
   `Level/PlayfieldEntities.cs L294-L312`, then delete the 10 empty `EntityList<T>` subclasses.
7. **Rewrite the derived-view getters as indexed loops returning `IReadOnlyList<T>`** across `Entities.Collections`
   (`PlayerList`, `BrainList`, `FamilyList`, `TankShellList`, `ElectrodeList`, `StripEffectList`) — about 30 allocation
   sites in the update/collision path, and the same change removes the mutable-list leakage.
8. **Turn `Hud/SettingsMenu.cs` into a table-driven menu** — one `SettingItem` row per setting (label, note, value, change
   delegate, action), `Hud.Models/SettingsRow.cs L4` split into `SettingsLink`/`SettingsCommand`/`SettingsValueRow`, and
   numeric min/max instead of the string-comparison wrap-around at L372-L397.
9. **Introduce `EnvelopeStepper` + `SoundBoardRandom` in `Audio/Synthesis`** and shrink the four largest synthesis god classes
   (`SoundBoard.cs 531`, `WaveTableSound.cs 573`, `CrowdRoarSound.cs 481`, `OscillatorSound.cs 452`) onto it; bounds-check
   `WaveTableData` pattern reads instead of letting generators index `Waves[_waveStart + 1 + i]` and share scratch bytes.
10. **Land the palette contract and delete the duplication it was masking** — 5 defensive restore loops, 4 copies of the
    service-page draw helpers (`SettingsState.cs L246-L308` vs `DefineInputsState.cs L186-L289` vs
    `TitleScreenState.cs L367-L375` vs `MainMenuState.cs L389-L393`), 3 copies of the input-edge helpers, 3 copies of the
    HUD draw block and the second demo implementation in `States/Attract/AttractState.cs L91-L132`.

**How the 45 serious findings cluster:** they are not 45 independent problems. They reduce to six root causes — the
`PlayField` god object and its interface signature (item 4/2), live collections and settable state handed out by their
owners (items 1-2), static facades over services that already have interfaces (items 3/4/12), a kind vocabulary that is
neither total nor keyed (items 6/13), a palette/graphics bag with no owner (items 11/12), and dispatch written as switches
instead of tables (items 13/14). Fixing the six causes retires most of the 150 notable findings as a side effect.
