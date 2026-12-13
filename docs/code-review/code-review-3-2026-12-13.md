# Code review 3 — 13 December 2026 (list copies and span opportunities)

Third review of the same pass: where existing lists are copied, and whether those copies could be
replaced by `Span<T>` / `ReadOnlySpan<T>` or avoided outright. Every copy site in `src/Robotron2084/`
was found by pattern scan, then checked against its consumer (read-only or mutating) and its frequency
(per-tick or cold). `tools/` and `tests/` remain out of scope. No code was changed for this review (FID-5).

## Scope and method

- Pattern scan for every copy form: collection expressions (`[.. x]`), `.ToList()`, `.ToArray()`,
  `new List<T>(collection)`, `GetRange`, `CopyTo`, `Concat`/`Except` materialisations.
- Each hit classified: is the consumer read-only or mutating; is the site per-tick (hot) or
  one-shot/cold (load, wave setup, menus, attract mode)?
- Target framework is net10.0 with `LangVersion latest`, so the full span surface is available.
  The project already uses spans where data is contiguous: `StereoPanner.Spread(ReadOnlySpan<float>,
  Span<short>)`, `SoundBoardRenderer.Render(Span<float>)`, `TextureFactory`'s `AsSpan().Fill`,
  `AttractStoryline`'s `AsSpan().IndexOf`. The question this review asks is only about the *copies*
  of existing lists, not about data that is already span-shaped.

## Findings

**[Minor] `Entities/FamilyMember.cs:376` — copy of a copy, on a hot path, allocated even on the
early-exit path.** `PlayerList touchingPlayers = [.. players.GetAlive(player => _contactTest.Touches(player, this))]`.
`GetAlive(pred)` already materialises an `IReadOnlyList<Player>` (`EntityList.cs:123`:
`[.. _items.Where(...)]`); the `[..]` then copies it *again* into a new `PlayerList`. Both allocations
run *before* the `Count == 0` early return, so every graspable family member, every tick, allocates two
collections even when no player is touching (roughly six family members at 60 Hz). Fixes, in order of
preference: a `PlayerList`-returning `GetAliveMatching(pred)` on the list (one materialisation), or lazy
enumeration (nothing allocated on the common path). This is review 1's LINQ-churn Note in its sharpest
form: the allocation happens even when the answer is "nobody".

**[Minor] `Audio/SoundBoardAudioSink.cs:132` — a fresh `byte[]` per port tick on the audio path.**
`MemoryMarshal.AsBytes(_stereoSamples.AsSpan()).ToArray()` — the reinterpret is free, but `.ToArray()`
allocates a full-buffer `byte[]` 60 times a second to satisfy `SubmitBuffer(byte[])`. The copy itself is
API-required; the *allocation* is not. A pre-allocated scratch `byte[]` sized `_stereoSamples.Length * 4`
(the size is fixed) filled by `CopyTo` keeps the path zero-alloc. This is GC pressure on the audio
thread, which is the one thread where allocation pauses are most audible.

**[Note] The filtered-query family cannot be spans — lazy enumeration is the lever.**
`EntityList.GetAlive()`/`GetAlive(pred)` (`EntityList.cs:116,123`), `PlayerList`'s ten
`[.. this.Where(...)]` getters (`PlayerList.cs:18-87`), and `BrainList.GetDeadBrainsHoldingVictim`
(`BrainList.cs:13`) each allocate a Where-iterator *plus* a result list per call. Per-tick callers:
`FamilyMember.cs:376`, `Player.cs:415` (per kind, during the protection window), `PlayingState.cs:406`,
`PlayField.cs:1252`. A `Span<T>` cannot express a filtered view — once filtered, there is no contiguous
backing — so the only span-shaped win is unfiltered access (`CollectionsMarshal.AsSpan(_items)`). For
filtered queries the lever is `yield return` over `IEnumerable<T>`: strictly fewer allocations (no result
array, and nothing allocated on early-exit paths), at the cost of the `IReadOnlyList` → `IEnumerable`
ripple (callers using `.Count` or indexers would need to materialise). Question for the author; it
extends review 1's performance Note with concrete sites.

**[Note] `Audio/Synthesis/OscillatorSound.cs:266` — three allocations per sound trigger.**
`FromWords(params ushort[])`: the params array, the `SelectMany` iterator, and the `[..]` result. A
hand-written loop into `byte[words.Length * 2]` is one allocation. It fires per thunder/explosion
trigger; the declarative form mirrors the ROM's word layout, so the author may prefer it — flagged, not
insisted.

## Verified justified — no action

These copies are correct as written; recorded so the next pass does not re-flag them:

- `Level/PlayField.cs:1183` — `.ToList()` before `RemoveAll`: materialises the due Gorf-returns before
  the original list is mutated mid-enumeration. Correct.
- `Level/DoorwayReleaseSchedule.cs:78` — `.ToList()` because the loop `RemoveAt`s from the copy. Correct.
- `AttractMode/AttractObjectMachine.cs:91` — `new List<MovieExplosion>(_movieExplosions)` drain pattern;
  cold (attract mode). Correct.
- `Level/PlayField.cs:175` — `[.. GetRobotsInAppearOrder()]`: the array is needed for `.Length` (the
  `WaveStartSequence`) plus a single pass; once per wave. Correct.
- `Events/GameEventHub.cs:43,53` — the listener list is rebuilt on subscribe/unsubscribe; all 26 call
  sites are state transitions and game events, not per-tick. Correct.
- `Audio/Models/PcmSound.cs:53` — load-time trim, once per sound. `Audio/Synthesis/WaveTableData.cs:94` —
  static, built once. `Persistence/HighScoreTable.cs:144`, `Level/WaveParamsGenerator.cs:113`,
  `Audio/SpeechFolders.cs:20`, `States/SpriteTest/SpriteTestEntries.cs:290`, the `InterludeScene` /
  `InterludeSpriteFactory` `.ToArray()` calls (scene setup), and `AttractMode/AttractStoryline.cs:106-138`
  (once per attract cycle; already uses `AsSpan().IndexOf` where it fits) — all cold paths. Correct.

## Summary

0 Major, 2 Minor, 2 Note, no functional bug. Both Minors are avoidable allocations on hot paths — one
a double materialisation that runs even on the early-exit path (`FamilyMember.cs:376`), one a per-tick
`byte[]` on the audio thread (`SoundBoardAudioSink.cs:132`) — and both are behaviour-preserving to fix
(FID-5). The Notes are questions for the author about the filtered-query family (lazy enumeration vs
materialised lists) and the sound-trigger allocation count. The project's span usage where data is
contiguous is already correct; filtered entity queries are the one copy class spans cannot help, and
that is stated here so it is not mistaken for an oversight.