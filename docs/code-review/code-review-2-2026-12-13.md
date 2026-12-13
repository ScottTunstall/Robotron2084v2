# Code review 2 — 13 December 2026 (method names; collection queries and encapsulation)

Second review of the same pass, in two parts per request: (1) do method names accurately reflect what
they do, and are they consistent throughout the project; (2) are collection operations owned by the
`EntityList<T>`-derived classes, and does any class spend its time looking at another class's data?
`tools/` and `tests/` remain out of scope.

## Scope and method

- Extracted every method signature in `src/Robotron2084/` (~1,800 methods) and checked the names against
  NAM-1, NAM-4, NAM-9, NAM-13, NAM-14, NAM-16, NAM-18, NAM-20, NAM-22, NAM-23, NAM-24 and VOC-1, the
  glossary's retired-words table, the refactoring ledger, and the prior reviews (`code review 1-NOV-2026`,
  `code-review-2026-11-14`, `code-review-2026-12-12`) so that settled items are not re-flagged.
- Every finding below was verified against the actual method bodies, not just the signature.
- Part 2 mapped the `EntityList<T>` hierarchy (the base class plus 19 derived list classes), scanned
every LINQ and `foreach` over list types at call sites, and checked rule classes for feature envy
(methods that spend their time on another object's data) and Law-of-Demeter chains.

## Validation

- No code changed; the build verified in review 1 (0 warnings, 0 errors) still stands.
- Mechanical scans for retired and banned words came back clean: no `Find…`/`Pick…`/`Compute…`/`Build…`/
  `Search…` value-returners (NAM-13), no `Roll…` (NAM-24), no `Post…` (NAM-14), no `…Human…` (NAM-20),
  no class-name repetition (NAM-18), no `Delay`/`Period`/`Rate`/`Sleep` in method names (NAM-16).

---

## What is clean (worth recording)

- `FamilyList.GetNearestSlot` is the standard's own sanctioned example (NAM-18, `coding-standards.md:469`),
  and `LaserSlots.GetActiveLasers` is sanctioned by NAM-20's collection-class exemption
  (`coding-standards.md:515-516`) even though it filters `IsAlive()` — both checked, neither a finding.
- `EntityList.AnyAlive`/`AreAllDead` are genuinely complementary, not a disguised duplicate: a dying
  entity is neither alive nor dead, so `!AnyAlive != AreAllDead` (NAM-7 holds).
- `Tick` and `Step` are glossary words ("port tick", "grow step"), so the progression-word spread across
  states is mostly sanctioned vocabulary, not synonym drift.
- `GetFastestMoveInterval` uses the glossary's word *interval* (NAM-16).

## Findings

### Minor

[Minor] NAM-9/VOC-1 src/Robotron2084/Level/FieldEntities.cs:18, `Entities/Collections/IEntityList.cs:15`,
`Entities/Collections/EntityList.cs:40,78`, `Entities/Collections/PlayerList.cs:89,99`,
`Entities/LaserSlots.cs:117`, `Entities/Player.cs:393,412`, `Entities/PlayerLaser.cs:159`,
`Level/RobotTaunts.cs:331` — "Field" is used as a synonym for "playfield" across a whole family: the
`FieldEntities` class, the `IEntityList.FieldEntities` property, `FieldEntities` as a parameter type in
six methods, `CountOnField()`, `IsTwoPlayersOnField(...)`, and "on the field" in comments.
  Why: VOC-1 is explicit — *"the class is `PlayField`, so its parameter objects are
  `PlayfieldPlayersParams` … not `Field...` … a playfield is not a 'field' or a 'stage' in one place and
  a 'playfield' in another"* — and the glossary's retired-words table never sanctions "field". The
  archive ledger (`cref-ledger-2026-10-31.md:54`) shows the author deliberately kept the class name when
  retiring the `Robotron2084.FieldEntities` namespace, so this may be a decided keeper; as written, the
  rule's letter forbids the family.
  Fix: an author decision recorded in the glossary — retire the word and rename the family
  (`PlayfieldEntities`, `CountOnPlayfield`, …), or sanction "field entities" as a glossary term. Either
  way the decision should be written down, because VOC-1 currently reads as a violation.

[Minor] NAM-9/CON-1 src/Robotron2084/States/Menus/MainMenuState.cs:493,
`States/SpriteTest/SpriteTestState.cs:435` vs `States/DeveloperTools/DeveloperToolsState.cs:305`,
`States/Menus/SettingsState.cs:323`, `States/Menus/DefineInputsState.cs:342` — two names for the same
keyboard-press helper: `WasKeyPressed` in the two former files, `WasKeyboardPressed` in the three latter.
  Why: NAM-9 requires a name to mean the same thing in every file it appears in; the refactoring ledger
  (`refactoring-ledger.md:1039`) records the rename to `WasKeyboardPressed` as deliberate, and these two
  files did not follow it.
  Fix: rename `WasKeyPressed` to `WasKeyboardPressed` in `MainMenuState` and `SpriteTestState`.

[Minor] NAM-9 src/Robotron2084/RobotronGame.cs:451 vs `States/Menus/MainMenuState.cs:499`,
`States/SpriteTest/SpriteTestState.cs:441`, `States/DeveloperTools/DeveloperToolsState.cs:317`,
`States/Menus/SettingsState.cs:335` — `WasPressed` means two different things: keyboard key only in
`RobotronGame`, keyboard key **or** either pad button in the four states (their summaries say so).
  Why: NAM-9's least-surprise test — a reader who learned one meaning will mispredict the other, and the
  two bodies differ by the whole pad comparison. (Same pair as review 1's stacked-`<summary>` finding at
  `RobotronGame.cs:442-443`; the orphaned doc belonged to the keyboard-only variant.)
  Fix: give the two meanings distinct names (e.g. `WasKeyPressed` for the keyboard-only variant), or make
  both take the same inputs so the name covers one behaviour.

[Minor] NAM-9 src/Robotron2084/Entities/Collections/PlayerList.cs:16 (delegated from
`Level/PlayField.cs:416`) — `GetLivingPlayers` filters `player.IsAlive()`; "living" is an unsanctioned
synonym for the codebase's word *alive* (`Entity.IsAlive`, `EntityList.AnyAlive/CountAlive`), and the
method's own summary says "alive".
  Why: NAM-9 — use the word the codebase already has; no glossary entry exists for "living". (The laser
  side, `GetActiveLasers`, is sanctioned by NAM-20's example, so "Active" stays; "Living" is the odd one
  out.)
  Fix: `GetAlivePlayers` (and the `PlayField` delegate), matching the predicate and the summaries.

[Minor] NAM-9 src/Robotron2084/Entities/Collections/PlayerList.cs:28 — `GetProtectedPlayers` filters
`IsAlive() && IsInvincible()`; "protected" is a fresh word, and the family continues in
`GetRobotsTouchingProtectedPlayers` (`PlayerList.cs:89`), `GetRobotsTouchingWhileProtected`
(`Player.cs:412`) and `RobotTouchedProtectedPlayerResult`.
  Why: the codebase's predicate is *invincible*; no glossary entry for "protected"; NAM-9 forbids a fresh
  synonym where the code already has a word.
  Fix: rename to the `IsInvincible` vocabulary (e.g. `GetInvinciblePlayers`,
  `GetRobotsTouchingInvinciblePlayers`), or add "protected" to the glossary as the author's chosen word
  for the post-death state — a decision, not a drift.

[Minor] NAM-9 src/Robotron2084/Entities/Collections/PlayerList.cs:53,59 — two phrases for the same
predicate `Lives <= 0`: `GetPlayersWithoutLives` ("WithoutLives") and
`GetDeadPlayersWithNoLivesRemaining` ("WithNoLivesRemaining").
  Why: NAM-9, one word per concept. (The `Dead` difference between the two *is* visible in the names —
  correct per NAM-7 — but the lives phrase should not also differ.)
  Fix: pick one phrase for `Lives <= 0` (e.g. `GetPlayersWithNoLivesRemaining` /
  `GetDeadPlayersWithNoLivesRemaining`) and use it in both.

### Note

[Note] NAM-9/CON-1 src/Robotron2084/Entities/Collections/PlayerList.cs — two getter shapes for the same
"select players by predicate" concept: adjective+noun (`GetLivingPlayers`, `GetDyingPlayers`,
`GetDeadPlayers…`, `GetNearestPlayers`, `GetProtectedPlayers`) mixed with noun+relative-clause
(`GetPlayersThatCanBeHurt`, `GetPlayersWithoutLives`, `GetPlayersBeingReprogrammed`).
  Why: least surprise; a reader should not have to learn two shapes to predict a third getter's name.
  Fix (question for the author): settle on one shape for `PlayerList` getters and apply it to the rest.

[Note] NAM-9 src/Robotron2084/Input/SkipWaveDetector.cs:18 — `Advance` names progression, but the method
answers "was a skip-wave key just pressed without Alt" (and mutates the prior-held state).
  Why: NAM-9's author test — the guess the name leads to is wrong; `Step`/`Tick` are glossary words and
  "Advance" is not. The mutate-and-answer shape itself belongs to the CQS backlog below.
  Fix: a name that says what it detects (e.g. `WasSkipWavePressed`), split per NAM-23 if the author
  wants the query/command separation the backlog proposes.

### Not re-flagged (already in the backlog)

The ~30 bool methods that do not read as questions (`CanPlay`, `CanFireShell`, `TryFirePlayerLaser`,
`DoesBrainTakePlayer`, `ShouldPlayInterlude`, …) and the command-with-bool-result pattern are recorded in
`code review 1-NOV-2026.md`, `code-review-2026-11-14.md` and `code-review-2026-12-12.md` as awaiting the
author's decision. This pass confirmed they are all still present and left them in that backlog rather
than duplicating them.

---

## Summary — method names

**0 Major, 6 Minor, 2 Note; no Blocker, no functional bug.** Method names are largely accurate and the
project's naming discipline shows: the banned-word scans (Roll, Post, Human, Find/Pick/Compute/Build,
class-name repetition, period/delay/rate/sleep) all came back clean, and the two names that look like
violations (`GetNearestSlot`, `GetActiveLasers`) are the standard's own sanctioned examples. The real
issue is synonym drift in six small places — field/playfield, living/alive, protected/invincible,
without-lives/no-lives-remaining, plus the `WasPressed`/`WasKeyPressed` inconsistencies — none of which
affect behaviour. The `FieldEntities` family is the one worth an explicit author decision, because VOC-1's
letter currently forbids it while the archive ledger suggests the author kept it deliberately; every
finding here can be closed by either a rename or a glossary entry, so none should stay open long.

---

# Part 2 — collection queries and encapsulation

## What is clean (the established pattern, verified)

- `EntityList<T>` owns the query building blocks: `FindFirstAlive(pred)` (`EntityList.cs:93`),
  `FindNearestAlive`, `HasAliveTouching(bounds)` (`:108`), `GetAlive`, `CountAlive`, `AnyAlive`,
  `AreAllDead`; `FieldEntities` adds kind-scoped `FindFirstAlive(kind, pred)` / `GetAlive(kind, pred)`
  (`FieldEntities.cs:162,170`).
- The trickiest scanners use them correctly: `PlayerLaser.GetHit` (`PlayerLaser.cs:161`) and
  `Player.GetDeadlyTouch` (`Player.cs:396`) delegate traversal to
  `fieldEntities.FindFirstAlive(kind, predicate)` — the collection iterates, the entity supplies the
  contact predicate. That is the right tell/don't-ask split, and `GetRobotsTouchingWhileProtected`
  (`Player.cs:412`) follows it.
- Rule classes inject data and never reach in: `DoorwayReleaseSchedule.GetSidesToOpen`
  (`DoorwayReleaseSchedule.cs:74-77`) uses `players.HasAliveTouching(strip)`; Gorf's `ChooseGroundY`
  (`Gorf.cs:275`) takes a `Rectangle? playerBoxToAvoid`; `WaveMaterialisation.Advance`
  (`WaveMaterialisation.cs:208`) takes the field entities and bounds it needs.
- Sampled call sites elsewhere all go through list-owned queries: `Enforcer.cs:252`
  (`Sparks.CountAlive()`), `FamilyMember.cs:438` (`Electrodes.HasAliveTouching`), `Gorf.cs:255`
  (`Electrodes.IsClearOf`), `PlayField.cs:183,498-508` (`RetargetAll`, `GetFastestMoveInterval`,
  `CountAlive`), `PlayingState.cs:399,406` (`AreAllDead`, `GetDeadPlayersWithNoLivesRemaining`).

## Findings

### Minor

[Minor] collection-queries src/Robotron2084/Entities/FamilyMember.cs:376 — `GetRescue` composes raw
LINQ inline: `[.. players.GetLivingPlayers().Where(player => _contactTest.Touches(player, this))]`, where
every other "who touches me" query in the codebase is list-owned (`HasAliveTouching`, `FindFirstAlive`).
  Why: inconsistent query ownership; the all-match variant has no list-owned equivalent yet, and this is
  also review 1's per-tick allocation Note (`code-review-2026-12-13.md`, Note on `FamilyMember.cs:376`)
  in structural clothing.
  Fix: add a base-class sibling to `FindFirstAlive` (e.g. `GetAliveMatching(pred)` on `EntityList<T>`)
  and use it here; behaviour unchanged (FID-5).

[Minor] collection-queries src/Robotron2084/Entities/PlayerLaser.cs:149 — `GetHeldPlayerHit` does
`players.FirstOrDefault(player => player.IsBeingReprogrammed && _contactTest.Touches(this, player))`.
  Why: the existing `players.FindFirstAlive(...)` (`EntityList.cs:93`) does exactly this — its doc
  example is literally "the test, such as touching a player" — and a reprogrammed player is alive, so
  the composition is safe. No new method needed; the inline LINQ is the outlier.
  Fix: `players.FindFirstAlive(player => player.IsBeingReprogrammed && _contactTest.Touches(this, player))`.

[Minor] collection-queries src/Robotron2084/Level/PlayField.cs:408,1316 — "players except X" is spelled
inline twice, two ways: `[.. GetLivingPlayers().Where(player => player != playerLeftOut)]` and
`[.. _players.Where(player => player != playerState.Player)]`.
  Why: CON-1 — one spelling per concept; both are list queries pretending to be local code.
  Fix: move to `PlayerList` as `GetLivingPlayersExcept(player)` and `GetPlayersExcept(player)`.

[Minor] collection-queries src/Robotron2084/Level/PlayField.cs:1124-1125 —
`FieldEntities.Progs.Any(prog => prog.IsAlive() && prog.FormerPlayer == player)` and
`_players.Any(other => other != player && other.IsAlive())` bypass the query APIs that exist right next
to them.
  Why: `FieldEntities.FindFirstAlive(RobotKind.Prog, ...)` (`FieldEntities.cs:162`) and a `PlayerList`
  query already cover both; this is the only raw-LINQ-over-exposed-list site found in the whole scan.
  Fix: reuse `FieldEntities.FindFirstAlive`, or add named queries (`HasLooseProgFrom(player)`,
  `HasOtherAlivePlayer(player)`) where the predicate deserves a name.

[Minor] encapsulation src/Robotron2084/States/Gameplay/PlayingState.cs:196-197 — the state loops
`_playField.Players` and writes `player.InvincibleForTesting = DeveloperKeys.PlayerInvincible` on each.
  Why: feature envy — the state knows a `Player` internal and the list shape; applying a developer
  switch to the field is playfield business, not state-page business.
  Fix: `PlayField.ApplyDeveloperInvincibility(bool)` and call it from the state; behaviour unchanged.

### Note

[Note] encapsulation src/Robotron2084/Level/PlayField.cs:731 — LoD chain:
`_playerStates.First(playerState => playerState.LaserSlots.Slots.Contains(laser)).Player`.
  Why: the query's home is right (PlayField owns `_playerStates`), but
  `playerState.LaserSlots.Slots` is three hops into another object's data.
  Fix: `PlayerState.OwnsLaser(laser)` so the slot internals stay encapsulated.

[Note] encapsulation src/Robotron2084/Level/FieldEntities.cs:44-111 — ~20 public typed-list properties
(`Progs`, `Grunts`, `TankShells`, …).
  Why: deliberate — PlayField coordinates per-list `Add`/`Remove`/`UpdateAll`/`DrawAll` — and the query
  API is the sanctioned path everywhere except the `:1124` Minor above; but the exposure invites raw
  LINQ from anywhere.
  Fix (question for the author): keep `FieldEntities`' query methods as the only blessed way in from
  outside `Level/`, or accept the exposure and say so in the class summary.

## Summary — collection queries and encapsulation

**0 Major, 5 Minor, 2 Note; no Blocker, no functional bug.** Combined with part 1: **0 Major,
11 Minor, 4 Note** across both passes. No encapsulation collapses — no class digs into privates, no
god-methods, and the rule-object pattern (DoorwayReleaseSchedule, PlayerProgRule, RobotTaunts) injects
rather than reaches. The theme is **inconsistent query ownership**: five sites compose list queries
inline where the list classes — or the base class's existing methods — already own the right query. All
fixes are small; two are literally "call the method that already exists", and none change behaviour
(FID-5 respected).
