# Robotron2084 code review: GC pressure and readability

## Scope

Source-only review of the game code. Existing review documents, coding standards, and tooling were excluded. No source files were changed. The findings below are from static source inspection; no profiling run was performed.

## High priority: steady-state GC pressure

### 1. Collision resolution allocates a query graph on every live tick

`src/Robotron2084/Playfield/PlayfieldCollisions.cs:27-34,49-71` creates filtered player lists, 13 collision iterators, a `SelectMany` iterator, and a final filtered array—even when there are no collisions. The child queries in `PlayerList.cs:18-52,99-129`, `BrainList.cs:12-14,45-47`, and `LaserSlots.cs` add more lists and iterators.

**Recommendation:** Replace these with explicit loops/callbacks and reusable result storage where practical. Preserve the documented behavior: each collision must be responded to before the next is queried. Materializing all hits up front would change gameplay ordering.

### 2. Player helpers allocate during normal updates and AI

`src/Robotron2084/Playfield/PlayfieldPlayers.cs:165-174` uses `_playerStates.First(...)`; `Player.Update` reaches this through `GetInputSource` at `src/Robotron2084/Entities/Players/Player.cs:223` on every live tick.

In two-player mode, `GetNearestPlayerPosition` (`PlayfieldPlayers.cs:116-125`) also creates filtered lists and runs `Min`/`Where` through `PlayerList.cs:85-92`. That helper is used by grunts, brains, progs, tanks, and missiles.

**Recommendation:** Use a direct indexed loop for the one-or-two-player lookup. Compute the nearest player in one pass without allocating `PlayerList` instances. `UpdateAppear` also uses LINQ during wave-start ticks (`PlayfieldPlayers.cs:70-73`).

### 3. Several “loop, not LINQ” collections still use LINQ

`src/Robotron2084/Entities/Collections/EntityList.cs:72-94` implements `AnyAlive`, `AreAllDead`, `CountAlive`, and `CountOnPlayfield` with `Any`/`All`/`Count` over `IEnumerable<T>`, which can box the list enumerator. These are reached by wave-clear and spawning checks on every tick (`PlayfieldEntities.cs:248-277`).

Additional active paths include:

- `GruntList.HasAnyStepped` (`GruntList.cs:21-23`)
- `TankShellList.GetBouncedThisUpdate` (`TankShellList.cs:10-12`)
- Both are called from `PlayField.cs:219-220,430-440`.

The remark at `EntityList.cs:29-33` is also technically incorrect: a non-capturing lambda may be cached, but LINQ operators still create enumerators/iterators. The implementation itself demonstrates the problem.

**Recommendation:** Use direct loops/indexing in these hot queries and correct the misleading comment.

### 4. Doorway and Gorf bookkeeping allocates repeatedly

- `WallDoors.Doors` rebuilds a filtered list on every access (`WallDoors.cs:39`).
- `WallDoorways.AreAllDone` and the release methods call that property and LINQ counts (`WallDoorways.cs:70-72,96-127`).
- `ReserveDoorwaySpawnStrategy.CountRobotsWaiting` uses `Sum`, and `Update` creates a `finished` array through `Where` every update (`ReserveDoorwaySpawnStrategy.cs:97-118`).
- `GorfReturns.Update` creates a `due` list on every tick, even when nothing is due (`GorfReturns.cs:23-31`).

**Recommendation:** Use direct loops and a single reverse-pass removal. These are all on active gameplay update paths.

## Rendering and drawing allocations

### 5. Wall drawing rebuilds and sorts geometry every frame

`src/Robotron2084/Playfield/Walls/PlayfieldWall.cs:60-73,84-130` allocates lists for wall pieces and door panels. `GetWallPieces` additionally runs `Where` and `OrderBy` for every wall side on every draw; `PlayField.DrawWall` reaches it at `PlayField.cs:269-272`.

**Recommendation:** Draw rectangles directly or cache geometry until door openness changes. The normal `WallDoors` path has one door per side, so per-draw sorting is unnecessary.

### 6. Colour-cycle updates allocate parameter-name strings during drawing

`src/Robotron2084/Palette/GamePalette.cs:173-180` evaluates six `$"Live{paletteIndex}"` interpolations per call. `BlitterDraw` calls this from sprite/pass-through drawing (`BlitterDraw.cs:90-109,261-266`) when the effect is active.

**Recommendation:** Cache the six `EffectParameter` references, or update the effect only when palette colours actually change.

### 7. Strip and title effects allocate strip lists on every visible draw

`src/Robotron2084/Entities/StripEffects/StripEffect.cs:188-201,460-482` calls `GetStrips`, which creates a new `List<Strip>` each time. `LargeTitleLetterAppear.cs:160` uses the same path.

**Recommendation:** Reuse a per-effect buffer or calculate and draw each strip inline. Interface-typed `foreach` over `IReadOnlyList<T>` can add enumerator boxing as well.

### 8. HUD, score, and high-score text creation allocates in draw paths

- `ArcadeHud.cs:190` calls `ScoreFormatter.LayOutGlyphs`, which allocates a digit array and a glyph list for each score (`ScoreFormatter.cs:46-65,77-96`).
- `PlayingState.GetPlayerNumbersShowingGameOver` runs `Where().ToHashSet()` on every draw (`PlayingState.cs:455-459`).
- `ArcadeText.DrawTableNumber` allocates `GetDigits(value)` for every number (`ArcadeText.cs:182-197`).
- High-score drawing creates rank/score strings at `HighScoreTableState.cs:332,356,361,475`.

**Recommendation:** Cache layouts when values change, use numeric glyph rendering directly, and avoid temporary strings/sets in drawing.

## Secondary per-tick allocation sites

- `src/Robotron2084/States/Interlude/InterludeScene.cs:65-76,91-93,118-125` uses `Concat`, `ToArray`, and LINQ bounds while drawing/updating. Iterate the two arrays sequentially instead.
- `src/Robotron2084/AttractMode/AttractObjectMachine.cs:89-93` copies the explosion list on every call; `StorylineState.Update` calls it every tick, even when empty. Use a list swap or allocation-free drain API.
- `AttractSequenceDoneRules.cs:46-58` uses nested LINQ while the movie is waiting.
- `PlayfieldEntities.GetAliveRunners` allocates a new list on every call (`PlayfieldEntities.cs:197-207`), including `Runners.Update` and `AreOffScreen` (`Runners.cs:19-29`).

## Readability, naming, and comments

- **`PlayField` vs. `Playfield`:** `PlayField.cs:64` and `playField` parameters conflict with `PlayfieldEntities`, `PlayfieldPlayers`, and `GetPlayfieldBounds`. Choose one spelling throughout the API.
- **`RobotReserve.GetRandomBatch(int most, ...)`:** `most` is vague; `maximumBatchSize` or `maxCount` is clearer (`RobotReserve.cs:51`).
- **Incomplete XML comments:** `LargeTitleLetterAppear.cs:31-37` starts summaries with “fiftieths of a second…” without saying how many. `InterludeScene.cs:24-28` has an empty `<summary>`.
- **Duplicate lane-centre math:** `ReserveDoorwaySpawnStrategy.cs:168` and `EvilOttoSpawner.cs:59` describe even lane spacing using different integer-division expressions. Extract one helper and add equivalence tests for rounding. This is a maintainability/possible rounding risk, not a confirmed failure with the current tuning.

## Scope notes

One-off setup/loading LINQ was excluded from the frame-time findings. The normal audio sample path reuses its buffers, and `GameEvent` is a struct, so those were not mislabeled as hot-path GC sources.
