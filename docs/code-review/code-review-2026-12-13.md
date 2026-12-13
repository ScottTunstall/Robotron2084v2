# Code review — 13 December 2026 (whole of `src/Robotron2084`)

Strict pass over the project code, per request: clean-code violations, magic numbers, LoD, comment
(CMT) and naming (NAM) violations. `tools/` and `tests/` are out of scope by request.

## Scope

Every substantive file under `src/Robotron2084/` (~48k lines), read file by file on top of the mechanical
scan pass:

- `Entities/` — all entity classes (Player, Hulk, Prog, Grunt, Tank, Brain, FamilyMember, Electrode,
  Quark, Spheroid, Gorf, Enforcer, BerzerkRobot, TankShell, CruiseMissile, Spark, StripEffect,
  ScoreBurst, PlayerLaser, LaserSlots, GruntChaseStep, RescueBonusMarker, SkullMarker, GorfPath),
  `Collections/`, `Models/`.
- `Level/` — PlayField, FieldEntities, PlayfieldWall, GameSession, PlayerState, RobotTaunts,
  DifficultyTuning, DoorwayReleaseSchedule, PlayerProgRule, WaveMaterialisation, GruntSpeedProgression,
  WaveStartSequence, `Waves/`, `Collisions/`.
- `States/` — MainMenuState, PlayingState, and the Attract/Menus/DeveloperTools/SpriteTest/ScoreEntry
  states; `RobotronGame.cs` (the shell).
- `Hud/` — SettingsMenu, InitialsEditor, ScoreFormatter.
- `Audio/` — Sound, Speech, SoundBoard, WaveTableSound and the synthesis models/tables.
- `AttractMode/`, `Graphics/`, `Palette/`, `Persistence/`, `Input/`, `Core/`, `Score/`, `Tuning/`,
  `Events/`.

## Validation

- `dotnet build Robotron2084.slnx -c Debug` — **succeeded, 0 warnings, 0 errors**.
- Tests not re-run in this pass (previous pass 2026-12-12 reported all green).
- Mechanical scans: TODO/FIXME, broad `catch`, `async void`, `.Result`/`.Wait()`, `DateTime.Now` in game
  logic, `new Random()`, static mutable collections, LoD chains, classes > 500 lines — all clean apart
  from the findings below.

---

## Findings

### Major

[Major] CMT-8 src/Robotron2084/RobotronGame.cs:442-443 — two `<summary>` blocks are stacked on
`WasPadPressed`, and the first one belongs to `WasPressed` (:451), which is left with no summary at all.
  Why: CMT-8 allows one `<summary>` per member; the compiler silently drops the first block, so
  `WasPadPressed` carries a doc that is false for it (it describes a `Keys` parameter, not a `Buttons`
  one) and `WasPressed` — a member CMT-8 covers — is undocumented.
  Fix: move the line-442 summary down to `WasPressed`; keep the line-443 summary on `WasPadPressed`.

[Major] CMT-10 src/Robotron2084/Entities/FamilyMember.cs:367 — the `GetRescue` remarks carry a
"Not built yet" TODO ("a player who is close to a family member that the other player rescued should be
marked DENIED") that names no tracking item, and the gap is a real behavioural difference in
two-player simultaneous play: both touching players are credited the rescue.
  Why: CMT-10 requires "not built yet" text to name a handoff row or notes section; an untracked TODO
  that hides an unimplemented rule in a shipped mode is how gaps get lost.
  Fix: name the tracking item in the TODO (or file it), and decide whether DENIED-rescue is wanted for
  simultaneous play; if it is built, delete the text per CMT-10.

### Minor

[Minor] NUM-1 src/Robotron2084/AttractMode/Models/MovieProcess.cs:318,325,369,469,512-513 — five
unnamed literals in a file whose every other number is a named constant with a ROM reference: the walk
table stride `13` (:369), the table terminator `0xFF` and wrap `12` (:512-513), the MONO wait `3`
(:318, :469) and the RPROG shake count `0x40` (:325).
  Why: NUM-1 allows no literal other than `0`/`1` (and `2` when halving); the walk-table stride and
  terminator are ROM structure (`RRF.ASM` `HUMANA`/`HLKANA`, tables at `$03CF`/`$01CC`) and deserve the
  same provenance the rest of the file gives.
  Fix: name them (e.g. `WalkTableStride = 13`, `WalkTableTerminator = 0xFF`, `WalkTableStepBytes = 3`,
  `MonoWaitArcadeFrames = 3`, `ReprogramShakeCount = 0x40`) with the ROM references, matching the
  file's existing style.

[Minor] NUM-1 src/Robotron2084/Audio/Synthesis/SoundBoard.cs:233-262,330-336 — the routine tables use
bare hex sound numbers (`routines[0x2C]` … `routines[0x3E]`, `0x1D`, `0x1E`, `0x1F`, `0x3F`) documented
only by trailing `// SND2`-style comments, while neighbours in the same methods use named constants
(`SpinnerSoundNumber`, `LaserBallBonusSoundNumber`, `MosquitoVector`).
  Why: NUM-1/CON-1 — one idiom per concept; the file already has the names (`BoardSounds`, cited in
  `BuildRoutines`' own summary), so the half-named tables are inconsistent with both the rule and the
  file.
  Fix: either lift the `BoardSounds` names into constants for the table keys, or state in the class
  summary that the trailing comments are the documentation for these tables — not both half-and-half.

[Minor] CMT-1 src/Robotron2084/Audio/Synthesis/WaveTableSound.cs:504-515 — `PlayEchoes`' `echoesLeft`
is a `byte`, so with `_echoes == 0` it wraps 0→255→…→0 and the loop runs 256 passes; that matches the
ROM's `DEC GECNT / BNE`, but nothing says so, and widening the counter to `int` would turn it into an
infinite loop.
  Why: the wraparound is load-bearing and undocumented; the next person to "clean up" the counter hangs
  the sound board.
  Fix: add the ROM reference as a comment on the loop (the file's own style), or restructure with an
  explicit pass counter and a documented 256-pass bound.

[Minor] CMT-8 — private members without a `<summary>`, against "Every member has a `<summary>`: public,
internal and private members, constructors included":
`WaveTableSound.cs:487` (`PlayBackgroundLoop`); `MovieProcess.cs:354,376,551,558,563` (`BeginWalk`,
`RunAction`, `AdvanceImage`, `SetImage`, `KillObject`); `InitialsEditor.cs:167,257,269` (`IsHeld`,
`GetPreviousLetter`, `NextLetter`); `SettingsMenu.cs:55,57,387` (`_armedRows`, `_rows`, `SetArmed`);
`GameSettings.cs:376,381` (`GetSteppedVolume`, `GetVolumeShare`); `RobotronGame.cs:39,60,66,69-70`
(`CanvasScaleMode`, `_font`, `_isFullScreen`, `_previous*State`).
  Why: CMT-8 exempts nothing; these are the only gaps found in an otherwise fully documented codebase.
  Fix: one-line summaries in the file's existing plain-English style.

[Minor] CMT-8 src/Robotron2084/States/Gameplay/PlayingState.cs:136,182 — `Draw` and `Update` have
neither a `<summary>` nor an `<inheritdoc />`, and CMT-8 says "Update and Draw are never exempt, on any
class"; `MainMenuState` documents the same interface members with `<inheritdoc />`.
  Why: CON-1 — one idiom per concept across `src/`; the two menu/gameplay states already disagree.
  Fix: add `<inheritdoc />` (or a summary) to both, matching `MainMenuState`.

[Minor] CON-1 src/Robotron2084/RobotronGame.cs:383 — `Sound.PlayCoin(Random.Shared)` bypasses the
shared `_random` whose summary (:52-53) declares it "the one source of random numbers the whole game
shares".
  Why: either the summary is false for the coin path or the coin path breaks the stated invariant; a
  reader cannot tell which without guessing.
  Fix: use `_random` for the coin, or comment the call site (and soften the summary) if deliberate
  isolation of sound RNG is the intent.

[Minor] CON-1 src/Robotron2084/Hud/SettingsMenu.cs:181-182 — the `Change` default branch calls both
`ChangeSwitch` and `ChangeVolume` for every fall-through row; each silently no-ops on the wrong row
type.
  Why: it works (and is documented), but "call two methods, each of which ignores most of its input"
  hides which rows are value rows; a reader has to open both callees to be sure.
  Fix: one switch over the value rows, or keep the two helpers but guard the call sites so only the
  matching row reaches each.

[Minor] CON-1 src/Robotron2084/Persistence/GameSettings.cs:368-373 — `ToggleGameStyle` assigns
`Classic` unconditionally and then `Extended` conditionally.
  Why: two statements where one ternary says the same thing; the intermediate assignment implies a
  reset that is not happening.
  Fix: `GameStyle = isClassic ? Level.Models.GameStyle.Extended : Level.Models.GameStyle.Classic;`.

### Note

[Note] perf src/Robotron2084/Entities/FamilyMember.cs:376 and `Entities/Collections/*` — the per-tick
query paths allocate: `GetRescue` builds `[.. players.GetLivingPlayers().Where(...)]` plus
`GetNearestPlayers(...)` per rescue check, and `EntityList`/`PlayerList`/`GruntList`/`TankShellList`
allocate lists on nearly every query (`GetLivingPlayers`, `Where().Select()`, `MinBy`, `Any`).
  Why: steady GC pressure at 60 Hz with dozens of entities; not a correctness bug, and MonoGame ports
  commonly live with it, but a strict pass should record it.
  Fix (question for the author): accept it, or convert the hottest lists (grunts, family, shells) to
  pooled/struct enumerators — FID-5 first: whatever is chosen must not change behaviour.

[Note] NAM-19 src/Robotron2084/RobotronGame.cs:72 — `_renderTarget2D` is a `RenderTarget2D`, which is
a `Texture2D`; the NAM-19 decision table says "anything of type `Texture2D` is named
`{something}Texture`".
  Why: the name does tell the reader the type (least surprise is preserved), so this is a scope
  question, not a defect: does the `…Texture` rule cover `RenderTarget2D` fields?
  Fix (question for the author): extend the rule or exempt render targets explicitly.

[Note] perf src/Robotron2084/RobotronGame.cs:171-173,445-446 — `GamePad.GetState` is polled twice per
tick for each pad (once in `Update` to store the previous state, once per `WasPadPressed` call).
  Why: harmless redundancy, but the previous-state fields exist precisely to avoid the second poll.
  Fix: compare against the stored states, or cache this tick's pad states in `Update`.

---

## Summary

**2 Major, 9 Minor, 3 Note; no Blocker, no functional bug found.** The most important finding is the
stacked/orphaned `<summary>` pair at `RobotronGame.cs:442-443` — it is the one place where the
documentation is actively wrong (a keyboard-key summary sitting on a game-pad method, leaving the
keyboard method undocumented), in a codebase whose comments are otherwise its ROM-mapping record. The
`FamilyMember.cs:367` TODO is the other Major: an untracked "not built yet" that hides a real
two-player behavioural gap. Everything else is consistency nits — magic numbers in two files that name
everything else, scattered missing private summaries, and three questions for the author (LINQ
allocation churn, `Random.Shared` for coins, whether NAM-19's `…Texture` rule covers `RenderTarget2D`).

What is genuinely good and worth keeping: the ROM provenance discipline (named cycle-cost constants in
`SoundBoard`/`WaveTableSound`, disassembly addresses throughout `WaveMaterialisation`/`InitialsEditor`),
the clamped bump functions that make `SettingsMenu.StepToLowest` terminate safely, the clean disposal
chain (`Sound.Shutdown` → sink → `DynamicSoundEffectInstance`), and the absence of `async void`,
broad catches, `DateTime` in game logic and LoD violations across 48k lines.
