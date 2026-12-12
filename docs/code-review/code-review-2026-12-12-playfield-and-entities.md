# Code Review: PlayField and Entities

Date: 2026-12-12

## Scope

Reviewed the current `main` worktree:

- `src/Robotron2084/Level/PlayField.cs`
- `src/Robotron2084/Level/FieldEntities.cs`
- `src/Robotron2084/Level/PlayerState.cs`
- `src/Robotron2084/Level/Collisions/CollisionResponder.cs`
- entity classes and collection classes under `src/Robotron2084/Entities/`
- all current `PlayField` call sites

## Validation

- Debug build: passed, 0 warnings, 0 errors.
- Solution tests: passed.
- Robotron2084.Tests: 1351 passed, 0 failed, 2 skipped.
- RobotronSoundPlayer.Tests: 19 passed, 0 failed, 102 skipped.

## Resolved since the first pass

### Constructor call failure

The prior constructor-call failure in `AttractState.cs` is resolved. The current call at
`src/Robotron2084/States/Attract/AttractState.cs:125-126` passes `false` as
`playerInvincibleForTesting` and `PixelContactTest` as `contactTest`, matching the
current signature.

The worktree is clean and the solution builds.

## Must fix

### P1. Production player invincibility is still enabled by default (NOT AN ISSUE, DO NOT FIX)

**Where:**

- `src/Robotron2084/Level/PlayField.cs:137`
- `src/Robotron2084/Entities/Player.cs:151`
- `src/Robotron2084/Tuning/PlayerTuning.cs:157`
- `src/Robotron2084/States/Gameplay/PlayingState.cs:310-326`

`PlayingState` does not pass `playerInvincibleForTesting`, so `PlayField` uses the default
`true`. `AddPlayerStates` sets that value directly on every `Player`. This makes normal
play invulnerable unless another caller explicitly overrides the default.

**Fix:** change the default to `false` and make the developer/test override explicit at
the call site that is intentionally playtesting. Do not leave shipping behavior controlled
by a public mutable property default.

**Done when:** a normal `PlayingState` player can die, attract mode remains invincibility
configured explicitly, and tests prove mortal and invincible construction paths separately.

### P2. `FiredLaserThisUpdate` can retain a previous tick's result

**Where:** `src/Robotron2084/Entities/Player.cs:261-289`,
`src/Robotron2084/Entities/Player.cs:681-697`,
`src/Robotron2084/Level/PlayField.cs:273-279`

The property means that the player fired during the current update. However, `Update`
returns before `UpdateFiring` on the dead, dying, pre-live and hit-stop paths. If the
previous live update set the property true, it remains true until `UpdateFiring` is
run again.

`PlayField` reacts to this property immediately after `Player.Update`, so it can play
the laser sound on a tick when no laser was fired.

**Fix:** set `FiredLaserThisUpdate = false` at the first statement of `Player.Update`.
Then let `UpdateFiring` set true only when `TryFirePlayerLaser` succeeds.

**Done when:** tests prove the property is false after firing on the following tick when
the player is pre-live, dying or dead.

### P3. Shell accounting can become negative

**Where:** `src/Robotron2084/Level/PlayField.cs:830-839`

`CountShellDestroyed()` decrements `_shellsFiredThisWave` without verifying that it is
positive. A duplicate hit or an accounting state mismatch can make the count negative.
With the arcade shell-bug mode enabled, `CanFireShell()` will then use the corrupted value
in permission decisions.

**Fix:** make the count monotonic and guard the decrement:

```csharp
if (_shellsFiredThisWave > 0)
    _shellsFiredThisWave--;
```

Prefer a queue/set ownership model if duplicate destruction is possible. Do not fix this
by making `CanFireShell` silently accept negative state.

**Done when:** tests fire and destroy shells, including duplicate destruction, and prove
the count cannot go below zero.

### P4. `PlayField` is too large and has too many reasons to change

**Where:** `src/Robotron2084/Level/PlayField.cs` (1245 lines)

The class coordinates construction, wave setup, player setup and rejoin state, Gorf
returns, doorway scheduling, laser and wall flares, spawning, update order, collision
order, sound, score, rescue, and test hooks.

The constructor has 16 parameters and mixes required dependencies, arcade compatibility
switches, test hooks and optional player configuration.

**Fix:** extract named setup/configuration types and responsibility classes. At minimum,
separate:

- player roster/rejoin state;
- Gorf return queue;
- shell accounting;
- test hooks;
- collision phase orchestration.

Preserve `PlayField` as the entity-facing coordinator rather than letting more behavior
move into it.

**Done when:** the file is below 500 lines and constructor call shape is self-describing.

### P5. Required constructor dependencies are validated inconsistently

**Where:** `src/Robotron2084/Level/PlayField.cs:147-173`

Only `EntityParams` and `ScoreBoard` receive downstream validation. `textureSet`,
`waveParams`, `playerInputSource`, `innerBounds`, `wallColourCycle`, `random`,
`LivesCounter`, and `gameEvents` can fail at different points with less useful errors.

**Fix:** validate all required arguments at the constructor boundary or require immutable
configuration records whose constructors perform validation. Reject null with
`ArgumentNullException` and invalid bounds/counts with domain-specific exceptions.

**Done when:** every invalid required input fails at construction with a clear
parameter name and no downstream object is allowed to hold null dependencies.

### P6. Attract mode uses positional optional arguments

**Where:** `src/Robotron2084/States/Attract/AttractState.cs:125-126`

The call is currently correct, but positional arguments are used for
`gamePalette`, `playerInvincibleForTesting`, and `contactTest`. Moving or inserting a
parameter can silently change behavior again, as demonstrated by the prior build failure.

**Fix:** use named arguments for all optional constructor parameters:

```csharp
gamePalette: _textureSet.BlitterDraw.GamePalette,
playerInvincibleForTesting: false,
contactTest: new PixelContactTest(new SpriteCollision())
```

**Done when:** no `PlayField` call relies on optional arguments positionally.

## High priority

### H1. Collision dispatch relies on a mutable `Type` dictionary and casts

**Where:** `src/Robotron2084/Level/Collisions/CollisionResponder.cs:15-55`

Adding a collision result requires adding a dictionary entry and a cast. The compiler
cannot ensure that every subtype has a response.

**Fix:** use visitor-style polymorphism or a single interface implemented by
`CollisionResult`. A missing subtype should fail at compile time.

**Done when:** a new collision result cannot compile until it implements the required
response contract.

### H2. `LaserSlots.Slots` exposes the backing array

**Where:** `src/Robotron2084/Entities/LaserSlots.cs:46-51`

The property is declared `IReadOnlyList<PlayerLaser?>`, but it returns the mutable
`_slots` array. The runtime array can be cast back to `PlayerLaser?[]` and mutated.

**Fix:** return a snapshot or an immutable collection and keep direct slot mutation inside
`LaserSlots`.

**Done when:** callers cannot replace or add slot entries outside `LaserSlots.Fire`.

### H3. Grunt construction does not validate its move interval

**Where:** `src/Robotron2084/Entities/Grunt.cs:79-90`

`Random.Next(1, moveIntervalMaxBeats + 1)` throws for zero or negative limits. The
constructor's public contract does not define or enforce the required minimum.

**Fix:** reject values below 1 with `ArgumentOutOfRangeException`, or accept a validated
grunt wave parameter record instead of a raw integer.

**Done when:** zero and negative limits are covered by constructor tests.

### H4. Player state still exposes mutable test behavior

**Where:** `src/Robotron2084/Entities/Player.cs:143-151`

`InvincibleForTesting` is public and mutable after construction. It is not separated
from normal entity behavior and can accidentally survive in shipping code.

**Fix:** make invincibility explicit constructor/configuration state, or expose an internal
test-only hook. The normal player constructor must be mortal.

**Done when:** a normal player is mortal and only an explicit test/developer configuration
can enable invulnerability.

### H5. Player movement reaches through `PlayField` to `PlayfieldWall`

**Where:** `src/Robotron2084/Entities/Player.cs:625-638`

`GetPositionAfterStep` takes `PlayfieldWall`, while callers obtain it through
`playField.PlayfieldWall`. This adds a Law of Demeter violation and knows the
wall implementation from inside `Player`.

**Fix:** have `PlayField.HitsWall` own the wall question, and pass `PlayField` to
`GetPositionAfterStep`:

```csharp
return playField.HitsWall(steppedBounds) ? from : stepped;
```

**Done when:** `Player` does not access `playField.PlayfieldWall` directly.

## Parameter-object opportunities

Coding standard **STR-15a** applies parameter objects when a constructor or method has more
than four parameters. The grouping must describe one responsibility or concept; it must not
be a miscellaneous `Options` bag. Existing parameter objects must be reused rather than
broken apart and rebuilt.

### Recommended

#### PO1. Split `StripEffect` construction by responsibility

**Where:** `src/Robotron2084/Entities/StripEffect.cs:116`

The private constructor has 11 parameters across four concepts:

- drawing (`getAnimationFrame`, `stripDrawer`);
- geometry and placement (`bounds`, `clip`);
- movement and shape (`kind`, `axis`, `slope`);
- timing and lifecycle (`startClockUnits`, `isClosedUpAtTheEnd`);
- tracking (`getCentreStripIndex`, `getFollowedBounds`).

**Fix:** introduce highly cohesive parameter objects such as
`StripEffectGeometryParams`, `StripEffectMotionParams`, and
`StripEffectDrawingParams`, rather than one generic `StripEffectParams`.
Keep optional behavior only where it belongs to that concept.

**Done when:** each constructor call reads as geometry, motion and drawing decisions,
and no parameter object mixes unrelated leftovers.

#### PO2. Group `ScoreBurst` display dependencies

**Where:** `src/Robotron2084/Entities/ScoreBurst.cs:50`

This constructor has seven parameters. Texture set, animation textures, points texture,
burst palette index and points palette index are one display concern. Timing and bounds
are separate concerns.

**Fix:** add a cohesive `ScoreBurstDisplayParams` containing the shared display resources
and palette indices. Keep `count` and `bounds` as the separate burst-life parameters.

**Done when:** display construction is independent of burst duration and placement,
and no texture or palette value can be accidentally omitted.

#### PO3. Rebuild `GameOverState` from existing shared state

**Where:** `src/Robotron2084/States/ScoreEntry/GameOverState.cs:41`

This constructor has seven parameters, but six of them already describe the state shared
by gameplay screens and are represented by `GameStateParams`.

**Fix:** use:

```csharp
public GameOverState(GameStateParams gameStateParams,
    IReadOnlyList<FinalScore> scores)
```

Pass `GameStateParams` as the existing cohesive object.

**Done when:** score-entry data is separate from the shared state dependencies and
`GameOverState` does not repeat constructor parameters already held by `GameStateParams`.

#### PO4. Reuse `GameStateParams` in gameplay and interlude states

**Where:**

- `src/Robotron2084/States/Gameplay/PlayingState.cs:90`
- `src/Robotron2084/States/Gameplay/WaveClearState.cs:71`
- `src/Robotron2084/States/Interlude/EnhancedInterludeState.cs:22`

Each constructor combines shared state dependencies (`TextureSet`, `HighScoreStore`,
`Random`, and settings or control state) with one state-specific concept.

**Fix:** pass `GameStateParams` plus only the state-specific values:

```csharp
PlayingState(GameStateParams gameStateParams,
    GameSession gameSession,
    bool isStartOfTurn = false)

WaveClearState(GameStateParams gameStateParams,
    GameSession gameSession,
    bool isAttractMode = false)

EnhancedInterludeState(GameStateParams gameStateParams,
    GameSession gameSession,
    TimeSpan? musicDuration = null)
```

**Done when:** these states share dependencies through `GameStateParams` and do not
repeat the same five constructor values independently.

#### PO5. Group `LargeTitleLetterAppear` layout and masks

**Where:** `src/Robotron2084/Graphics/LargeTitleLetterAppear.cs:56`

This constructor has five parameters spanning the title mask resources, letter layout,
sprite size and origin. They are used together to form one title-letter appearance.

**Fix:** add `LargeTitleLetterAppearParams` or `TitleLetterLayoutParams` containing
the two textures, sprite size, letter spans and origin. A name such as
`LargeTitleLetterAppearParams` is preferable to `DisplayParams` or `Options`.

**Done when:** resource setup and geometry are passed as one named title-layout concept,
and no title-specific parameter remains unrelated to it.

#### PO6. Reuse `EntityParams` in `PlayerLaser`

**Where:** `src/Robotron2084/Entities/PlayerLaser.cs:48`

`TextureSet`, `IGameEvents`, and `IContactTest` are already the cohesive shared entity
dependencies represented by `EntityParams`.

**Fix:** change the constructor to:

```csharp
PlayerLaser(EntityParams entityParams,
    IntVector2 position,
    Direction8 direction)
```

**Done when:** `PlayerLaser` has four or fewer parameters and uses the repository's
existing shared entity dependency object.

#### PO7. Reuse `PlayerStateParams` in `PlayerState`

**Where:** `src/Robotron2084/Level/PlayerState.cs:14`

The player, input source, lives counter and score board are already split incorrectly:
`PlayerState` receives `IPlayerInputSource`, `LivesCounter`, and `ScoreBoard` only
through separate arguments despite `PlayerStateParams` already grouping that concept.

**Fix:** keep `PlayerStateParams` in the constructor and add only player-owned runtime
objects and position:

```csharp
PlayerState(Player player,
    PlayerStateParams playerStateParams,
    LaserSlots laserSlots,
    IntVector2 startPosition)
```

**Done when:** input/lives/score are never passed as disconnected constructor arguments
and all four existing player state concepts have one owner.
