# STATUS — continuation point (2026-09-17)

Read this first if resuming. Current state: the "Where we are" and "Next steps"
sections below. Detailed resume docs: `rebuild-ledger.md` (checkpoint log — every
commit, gates, next step), **`docs/handoff-2026-09-17.md` (CURRENT session handoff —
written for a fresh AI: read order, hard rules, the FIVE gates, every remaining
work item with exact files/steps, and the traps that have already bitten)**,
`docs/arcade-fidelity-notes.md` (master ROM-vs-port research log — §58 HUD, §59 two
players, §60 the font bug).
`docs/handoff-2026-09-16.md` and `docs/handoff-2026-09-13.md` are previous handoffs.
Historical: `plan.md` = the original rebuild plan, `ledger.md` = its decision log
(D-001…D-018), `ref/mame-notes.md` = MAME driver notes, `ref/robowaves.md` = wave tables.
`spec.txt` is **BANNED** (D-007) — never read or use it.

## PROTOCOL (every session)

- **SOURCE HIERARCHY — the author's directive (2026-09-16): `ref/original-source/*.ASM`
  (the 1982 original listings) is the GOSPEL and the authority for SEMANTICS.
  `asm/robomame.asm` (the disassembly) is a GUIDE ONLY** — use it to locate code in
  the R5 build and for R5-specific addresses/data, but never as the authority for
  what something MEANS and never trust its comments (at least one is flatly wrong:
  the `$5C23` comment contradicts its own `BNE`). The source names its fields and
  documents its structs (`RRDX2.ASM`'s `XSIZE`/`YSIZE`/`SLOPE`, for example) where
  the disasm only has anonymous `$BA`/`$BB` — that naming is what resolves
  ambiguity. When the two disagree on meaning, the source wins. Byte-level DATA
  (sprite/tables) still comes from the verified ROM image.

- **THE ARCADE IS ALWAYS THE STANDARD (author directive, 2026-09-16): *"It ALWAYS has
  to be like the arcade. Don't cut corners unless it's ABSOLUTELY something
  impossible."*** Never ship a stand-in, approximation or "good enough" while the real
  arcade art or behaviour can still be recovered — dig until it is recovered, or prove
  it is genuinely unreachable and say which. Never *offer* a deliberate deviation from
  the Gospel as a convenience option. If the author's playtest disagrees with the ROM,
  that is evidence the ROM decode is WRONG — keep looking rather than defending it.
  Two examples from one afternoon: the tank's birth art was declared "impossible to
  extract" and was not (notes §52), and the tank shell had been extracted at the wrong
  size for months (notes §54).

- **EXCEPT WHERE THE AUTHOR HAS DECIDED OTHERWISE.** The author's own departures from the arcade in CLASSIC are listed in
  `docs/coding-standards.md` FID-1b (sparks, tank shells, the enforcers' rate of fire, the December Christmas trees; `ledger.md` D-076, D-077 and D-115).
  They are final. Never put the arcade's value back; only the author may change one.

- **BEEP only when the author is actually needed** (narrowed 2026-09-16 — author:
  *"Please stop beeping unless you need my attention."*) — specifically:
  (a) a question/decision/confirmation is blocked on them, (b) they need to CHECK
  THE GAMEPLAY (playtest a build), or (c) something genuinely needs them. **Do NOT
  beep because a turn or phase finished, and not for routine progress** (that
  clause was removed). Run it at the END of the message that needs them:
  `powershell -NoProfile -Command "[console]::beep(1000,300); [console]::beep(1400,300)"`
  (verified working on the author's machine, 2026-09-13).

- **THE COMMENT BAR (author directive, 2026-09-20): *"THE CODE SHOULD EXPLAIN HOW THE SYSTEM WORKS NOT
  THE COMMENTS. Only COMPLEX code should be commented, unless you need to xref the original arcade
  source."*** A comment earns its place only as (a) arithmetic the operands do not show or (b) a
  `// ROM: <routine>` xref. No invented vocabulary — an entity's periodic action is a **beat** (the
  name already in the code), never a "wake-up"; the ROM's own routine names stay (the attract
  interpreter IS `SPWAKE`). Never restate the line below the comment, and never state a number the
  code could change. Details and the remaining audit: notes §111, handoff B48h.

- **CONSTANTS, NOT LITERALS (author directive, 2026-09-20): *"use constants with xmldocs rather than
  hard coded values."*** Every literal is a named constant whose xmldoc says what it IS and where the
  value comes from (a ROM routine and the frames it counts, a measurement, or the author's own tuning),
  and anything tunable lives in `Tuning/GameplayConstants.cs`. A raw `5`, `6` or `16` in an entity is a
  bug in waiting — and §111 no longer allows a comment to be the explanation. Details: notes §112.

- **CLEAN CODE IS THE STANDARD (author directive, 2026-09-20): *"we adhere to clean code here - at least
  the Single Responsibility Principle, method naming, well named variables, consistency throughout the
  codebase, no magic numbers, and above all, READABILITY FOR HUMANS."*** This is the umbrella the other
  directives hang off: rename before you comment (§111), write the constant instead of the literal
  (§112), name the unit instead of explaining it (§113). Splitting beats suppressing (the CA1502
  precedent, §99/D-020 — there are no suppressions in the repo). Not a licence to churn: no reformatting
  for its own sake, but any file opened for another reason gets the standard while it is open.
  Details: notes §114.

- Project resume docs: **`docs/handoff-2026-09-17.md` (current handoff — read this
  one)** and `docs/arcade-fidelity-notes.md` (master ROM-vs-port research log).
  `docs/handoff-2026-09-16.md` and `docs/handoff-2026-09-13.md` are historical.
- Gates before any commit: `dotnet build Robotron2084.slnx` (0 warnings), `./tests/Robotron2084.Tests/bin/Debug/net10.0/Robotron2084.Tests.exe` (NOT `dotnet test`),
  `timeout 12 ./src/Robotron2084/bin/Debug/net10.0/Robotron2084.exe` (smoke).
- **The build also enforces CA1502: cyclomatic complexity > 25 is an ERROR** (notes §99, D-020).
  The rule is off by default in .NET 10, so `.editorconfig` sets its severity to `error` and
  `CodeMetricsConfig.txt` (an `AdditionalFile`) carries the 25. Split the method — the two that
  broke it were refactored, and there are NO suppressions anywhere.
- **Playfield render gate (notes §40)**: `python tools/verify-playfield.py` —
  launches the game, presses SPACE, asserts the ring interior is not black.
  Run it whenever the draw path or any `.fx` changes; the plain smoke test
  only covers the title screen and missed the M4 "only the wall renders" bug.
- **Font glyph gate (notes §60, §92, §96.2)**: `python tools/verify-fonts.py` — re-decodes
  the ROM and compares every pixel of all **82** font master PNGs (the 468 cycling-slot
  variants were deleted — §92 draws them through the shader's GlyphCycle pass; §96.2
  added the large font's '!' ',' '.' '-' and corrected the ':').
  Run it after ANY font regeneration; the glyphs were mirrored
  inside each byte for a day while every other check stayed green.
- **Attract gate (notes §94, §96)**: `python tools/verify-attract.py` — launches the
  game and checks the attract sequence end to end: the title screen has content
  (the ROM strings + men + score), the STORYLINE MOVIE has taken over after the
  12 s idle timeout (the ROM's HISTO text crawl — ~8.7% of the interior lit against
  the title's 1.8%), and a fire press hands back to the title. ~35 s. `--full`
  (~2.5 min) also waits out the movie and checks the attract DEMO. Run it whenever
  the title screen, the movie, the demo AI, or any state transition changes; it
  saves `attract-title.png` / `attract-story.png` / `attract-demo.png` /
  `attract-back-to-title.png` (gitignored) for the author's eyes.

## The task
Translate **Robotron 2084** (1982, Williams, 6809) into a **MonoGame .NET 10 OpenGL** desktop app that
**plays the same game**, implemented **idiomatically in MonoGame** — *not* a line-by-line ROM port.
Primary behaviour reference: original source (`ref/original-source/`, historicalsource/robotron @ da11ac0,
28 .ASM modules). Byte-level data source: verified blue-label ROM image (below).
**The user is the author of the reverse engineering — "trust me"; their hardware facts are authoritative.**

## PRINCIPLE: model the game, not the hardware (user re-confirmed 2026-08-30)
> "I don't need you to emulate robotron's hardware, just the functionality and gameplay.
>  But you definitely don't need to emulate the restrictions of the ancient hardware."

- **DO NOT model** (hardware mechanisms / 6809-era restrictions): ROM/RAM bus switch ($C900),
  blitter/DMA ($CA00-$CA07), beam tracking ($CB00, D-015), watchdog ($CBFF), PIA registers ($C8xx),
  4bpp screen-RAM storage, pair-major row packing (D-005), 1 MHz CPU timing, 16-line/frame DMA limits,
  staged line buffers, task-script machinery *as a mechanism*, ROM image loading as a runtime concept.
- **DO NOT model either — the OPERATOR side (D-019, author 2026-09-17):** the self-test /
  service mode's *hardware* pages and everything coin related. No `RRTEST*.ASM` screens, no switch /
  ROM / RAM / colour-RAM tests, no **bookkeeping totals** (credits, coins, "men played", average
  time/turns per credit), no free play or coin-door handling, no credit counting.
  *"This game is to look and play like the arcade but we don't need self test code or coin
  counting etc."* The coin-door START 1 / START 2 buttons ARE kept (they are how a player
  picks one or two players — `1` / `2` on the title screen), but nothing behind them.
  **Partly superseded 2026-10-03 (D-033, notes §131):** at the author's request the GAME ADJUSTMENT
  page's GAMEPLAY rows ARE built, on `F5` — extra-man score, turns per player, difficulty of play and
  the factory/high-score resets — while its coin/pricing rows, the bookkeeping totals and the
  self-test pages stay out.
- **DO model** (game functionality / what the player experiences): 304×256 screen, the 16-colour
  palette, 50 fps pacing, entities + their behaviours, waves + spawn counts, collision/scoring,
  pre-game screens, text, the *visible* partial-blit effects (D-015 — implemented as idiomatic
  effects, not as blits).
- The memory/screen layout sections below exist **to read data out of the ROM image** — they are
  reference knowledge, not a spec to emulate.

## Where we are (2026-09-19)

### Session 6 (2026-09-19) — THE FULL ATTRACT MOVIE (the intro screen and the whole storyline, notes §96)

- **"I want you to do the intro screen. ROBOTRON 2084, INSPIRED BY HIS NEVER ENDING
  QUEST FOR PROGRESS (etc.) — make it arcade faithful."** The intro screen IS the ROM's
  HISTO page script, so §95's decode became the implementation: the port now RUNS the
  arcade's own storyline — the story text crawl, the hero walking on and shooting, the
  family (MUMMY/DADDY/MIKEY with their name popups and the two deaths), the 14 grunts,
  the hulk's bounce, the spheroid/tank/enforcer scene with the brain reprogramming a
  human into a prog, and the score posts — all driven by the ROM's bytes.
- **Two interpreters, no transcription.** `Level/Attract/AttractPageMachine` is SPWAKE
  ($79DD) and `Level/Attract/AttractObjectMachine` is the object level ($7B58, all 28
  opcodes); both are MonoGame-free and unit-tested. `tools/extract-attract-scripts.py`
  generates `Level/Attract/AttractMovieData.cs` from the ROM: HISTO, the object scripts,
  the walk tables, ANATAB, the font width bytes, the twelve message strings and the four
  score-post masks.
- **The sequence is now title → STORYLINE MOVIE → the §94 demo game → title** (the
  arcade's FAMPAG/SPGSUB → HISTO → RUNIT). The movie is ~4785 ROM frames ≈ 96 s.
- **The author's report — "the player animations on the demo are not quite right" — was
  TWO defects, both caught by building it (notes §96.5/§96.6):** the generated `AnimTable`
  was **12 bytes instead of 4** (the generator's writer never truncated a short table, so
  ANATAB ran on into the following code and the hero cycled through arbitrary player
  frames), and MONO's colour operands were used as raw **slot values** where they are
  doubled-nibble **slot numbers** (`$BB` = slot 11) — an `IndexOutOfRangeException` in
  `StorylineState.DrawObjects` that killed the process ~80 s into the movie.
- **New art/figures:** the LARGE font's punctuation ('!' ',' '.' '-' at $3B-$40, plus a
  corrected ':'), the font's own pen advance (width + 1 px, not texture width + 1), the
  attract cruise missile (already extracted) and the four score-post masks; the story's
  title band uses the ROM's own row 36 (`$36,$24` is column 54, ROW 36 — §94.1 read the
  column as the row), which is why it survives the movie's clear-at-row-48.
- **Gates:** 0 warnings, **284 tests, 0 failed, 1 skipped** (+6), smoke OK,
  `verify-playfield.py` PASS, `verify-fonts.py` PASS (82), `verify-attract.py` PASS — now
  title → story → (fire) → title, with `--full` adding the demo phase.
- **2026-09-20 follow-up — the walk PHASE (notes §96.10).** Author: *"In the demo mode, I
  think either the humans are walking too fast, or the hulk is walking too fast, because
  the human only dies after the hulk walks past him!"* Both rates are the ROM's exactly
  (measured: hulk 3.5 px per 8 frames, family 1.5 px per 8 frames) — the walk ACTION slept
  the full step period after its LAST step, where `ANA2`/`BANA2` only sleep while steps
  remain (`DEC / BNE`, then `JMP [LEV2,U]`). Every MOVE opcode cost one extra period, so
  `FAMSCR`'s six MOVEs ran the mother's scripted death 48 frames late while `SCHULK`'s
  three put the hulk 24 frames early: the skull appeared five columns AFTER he passed her.
  Now they meet (both at column 59 on frame 2996, the skull on 3001) exactly as the arcade's
  choreography was written. An action that completes also returns into the script in the
  same pass now (the ROM's `JMP [LEV2,U]`). +1 test (**285**).
- **2026-09-20 — attract DEV KEYS, the hulk verified, the HUD live (notes §97).** Author:
  *"I need you to add a key that takes me directly to the 'attract' mode with the humans and
  hulks … How's about F1?"* — **F1** jumps straight into the attract STORYLINE movie, **F2**
  into the attract DEMO game (the phony player), **F3** HELD runs the movie's ROM frame clock
  8× so the hulk's walk is reached in ~7 s instead of ~51 s (`Input/DevKeys.cs` +
  `RobotronGame.Update`; port-only, no arcade claim). The author's other two reports:
  **(a)** *"the hulk in the demo mode is not instantly killing daddy and mikey when it walks
  into them"* is the §96.10 phase error, VERIFIED fixed from the port's own timeline —
  MIKEY's skull lands on frame 2675 with the hulk's box on him, the `FAMSCR` walk (the phase
  that wears the DADDY art) on 2994 with the hulk at c59, and the demo game's own
  hulk-vs-family kills happen on the FIRST overlapping tick (waves 2-3 measured);
  **(b)** *"when the player is rescuing family members in the attract mode, the score display
  is delayed"* was REAL and not only in attract: the HUD draws the session slots, which were
  only synced at a wave clear / death, so every point scored in between (a kill, a rescue's
  1000-5000, an earned spare man) was invisible until the wave ended. New
  `PlayField.SyncInto(slot)` is called every tick by both states (+1 test, **286**).
- **2026-09-20 — THE ARCADE'S HIGH SCORE TABLE (notes §98).** Author: *"add the high score
  table - make it look like the arcade's. We don't need to have the 'input your name' part just
  yet."* The port's Phase-11.7 placeholder (an XNA-font top-ten list swapped into the title, plus
  a "NEW HIGH SCORE / ENTER INITIALS" screen) is DELETED. In its place: `HighScoreTableState`
  draws RRTABLE's own screen — "ROBOTRON HEROES" (slot 7) over TODAY's ten rows in the LARGE
  font (5 per column × 2, from (26,53), 9 rows/52 columns apart), "ALL TIME HEROES" over the
  36-row SMALL-font list (12 per column × 3, from (20,136), 7 rows/40 columns apart), each row
  "N) XXX score" with the score at the ROM's fixed 11/12-column offset from the post-rank
  cursor, the operator's top entry at (21,122) as "( WILLY ELKTRIX ) 151782", the ROM's
  50%-dithered frame, the `CLSET` "you are here" highlight, a 12 s hold and a switch-to-leave.
  The model is RRTESTC's: TODAY's (10, reloaded from the ROM's `TODTAB` every run) + ALL-TIME
  (36, persisted) + the top entry, all seeded from the ROM's factory tables (`GODCHK`/`TODCHK`/
  `ALLCHK` insertion). The game-over screen is RRG23's too (string 40 "GAME OVER", large font,
  slot 10, (62,128), 2.4 s — no key wait) and the attract cycle ends in the table (`LOGG1`'s
  `JSR SCRCLR / JSR TABORG`), so: title → movie → demo → **table** → title, and a real game over
  → table with the posted scores highlighted. Open (notes §98.4): the frame's grow/erase
  animation + the LOOPP/COLA/COLC/COLD palette cycling, the initials/name entry screens, the
  score-field alignment question — and whether the arcade's attract demo posts its score.
  New dev key **F4** jumps straight to the table. +10 tests (**300**).
- **2026-09-20 — THE BRAIN'S REPROGRAMMING + THE DEMO'S STICK AND COLLISIONS (notes §97.4/§97.5).**
  Author: *"in the attract mode the brain behaviour isn't right. When mummy is touched by the
  brain, she isn't showing as being 'progged' and another brain flies over the screen!"* The
  cause was one line: `RPROG` (opcode 26) returned "keep reading", so the GHOSTed ONE-BYTE
  `PSHAKE` script ($868C) ran on into **BRAING** ($868D) — the shaking human's object executed
  `SETOB BRAIN / SETPOS (10,160)` on ITSELF and then streaked off at `SETXV $0200` (the "second
  brain"). `RunAction` also cancelled any action on a descriptor-less object (the same run-on,
  one layer up). RPROG now owns the process until the shake ends (R5 $7CD9: 64 two-frame
  iterations, base row restored, process freed) and only WALK needs a descriptor. Verified from
  the object timeline: MUMMY boxed `$AA`/`$BB` + shaking over frames 3943-4062, then the solid
  prog + three `$EE`-boxed clones from 4063. And *"in the demo where the 'AI' player is shooting
  automatically, there's a lot of jerking on the player sprite and the collision detection isn't
  working"*: **(a)** the AI's flee direction flipped on **1347 of 1800 ticks** and the port
  RESETS the walk animation on every facing change (R5 $3003-3009) — a direction now needs 3
  votes and must outlive the previous one by 9 ticks (**44** flips after); **(b)** the round-7
  playtest aid (`PlayerInvincibleForTesting`) applied to the DEMO too, so its phony player
  walked through robots, electrodes and missiles — the aid is per player now
  (`Player.InvincibleForTesting`) and `AttractState` builds its field with it OFF. That also
  un-skipped the round-7 electrode contact test (**0 skipped** from here on, +4 tests, **290**).
- **2026-09-20 — THE TABLE'S WALL AND THE PAGE'S COLOUR CYCLING (notes §98.5).** Author:
  *"There's colour cycling going on on the page, and there's a hatched 'wall' surrounding the
  scores, that also cycles."* Both are the ROM's and neither was built. **The wall** is
  `FRAMER`'s two passes, and the author's words corrected its SHAPE: it is not a rectangle
  (nor the two concentric marquees the last pass guessed from the photo's tones): each pass
  draws ~57 stroke OUTLINES, two a ROM frame, growing from (col 62, row 125)-(col 89, row 127)
  to a terminal point — `$060D` = (col 6, row 13)-(col 145, row 239) for the growing pass, then
  the SAME walk again in flavour 0 (BLACK, `CLR PD+14,U`) up to `$0E1D` = (col 14, row 29). The
  strokes tile the annulus and the erase pass retraces the inner ones, so what is left is a
  16-pixel band round the page — a HATCH, because MARQ lights exactly one pixel of every packed
  pair (the flavour's high nibble on one, its low on the next), i.e. one checkerboard of a
  single palette colour on black (`HighScoreFrameAnimation` + `HighScoreTableLayout.FrameStroke`
  / `FramePixelIsLit`). Verified with eight screenshots at 30× slow: the wall GROWS out, then
  the black pass eats the middle out. **The cycling** is the five processes `TABLE` starts for
  itself (`HighScorePalette`): `LOOPP` shifts COLTAB into slots 1-8 every 3 ROM frames — the
  wall is slot 8 and the headers (slot 7) trail it by one step — while `DECAZ`/`COLA` ramp the
  lists' slots 9/10 and `COLC`/`COLD` the highlight slots 12/13 from CATAB/CCTAB every 4 frames,
  OUT of phase for the DECAZ/COLC pair, with their `$00` terminators sending each ramp back to
  its table's start (so they pulse rather than stop). `FRAMER` also zeroes all sixteen slots, so
  the page comes up from black, and the page takes slots 10/12/13 off the in-game animator and
  hands them back when it leaves. **Two corrections while in there:** the two lists do NOT share
  a colour pair (today is `$99`/`$CC`, the top entry AND the all-time list are `$AA`/`$DD` —
  `NOINTS` prints the second list without re-setting them), and the author's photo settled
  §98.4's alignment question — the table's numbers PACK (no advance for a suppressed leading
  zero) and the ranks are unpadded. +14 tests (**314**).
- **2026-09-20 follow-up — THE PAGE BUILDS ITSELF (notes §98.6).** Author: *"The palette isn't
  cycling and the scores are being shown as the wall expands."* The second half was REAL and the
  port had it wrong: `TABLE` does not put a finished page up, it BUILDS one, and the port drew
  every element from frame 0. The ROM's order, now implemented: `MAKP LOOPP` → `JSR FRAMER`
  (**53 ROM frames with nothing else on screen** — the wall grows, then the black pass eats the
  middle) → `JSR PRJNK` for TODAY's list **four rows a ROM frame** (`TOD44`'s `LDA #4` + `TOD66`'s
  `NAP 1`; the first group prints at once and a list's last group does not sleep) → the top entry
  → the all-time list (four rows a frame) → **the headers LAST** (`SCRMES`/`WRD7V`) → and only THEN
  `MAKP DECAZ/COLA/COLC/COLD` and the 600-frame hold. Because the ramps come last, the rows that
  have just printed sit in the zeroes FRAMER left — so the text is drawn INVISIBLE for the ~0.2 s
  it takes to print and comes up dark red as `DECAZ`/`COLA` write their first `$07`. New
  `Hud/HighScorePrintSequence` (phases + the four-rows-a-frame clock), `HighScorePalette.Start`
  split from `StartRamps`, and a press during the printing is ignored (PRJNK has no switch check).
  Measured with a temporary probe + eight screenshots: wall alone for ~1.0 s, text red at ~1.2 s,
  then the two lists ramping out of phase (the all-time list white while today's is red). +7 tests
  (**321**). **For the author's eye:** the cycling RATE — the port reads `NAP n` as n ROM frames
  (16 steps/s for COLTAB, a 1.26 s lap); if the arcade's page cycles visibly slower, the A9
  "a pass is two frames" reading halves it (notes §98.6).
- **2026-09-20 follow-up 2 — THE WALL IS EIGHT COLOURS AT ONCE (notes §98.7).** Author: *"The
  wall surrounding the scores does change colour, but the arcade wall is split into multiple
  different cycling colours and this one isn't."* Real decode miss, in the one place §98.5 was
  confident: `GETA`'s `SUBA #$11` subtracts the flavour **IN PLACE**, so MARQ's strokes walk
  `$11, $88, $77, … $11, $88, …` — **a palette slot per stroke**, eight repeating. LOOPP's
  register of **exactly eight** slots was the tell: the visible band is the last eight strokes
  (the black pass eats strokes 0…48), i.e. slots **8…1**, so LOOPP's shift turns the band into a
  colour chase — eight COLTAB colours visible at once, three frames apart. Also corrected: MARQ's
  right edge is `RIGHT`/`RIGHT-1` (`DECA` before that `VLOW`), so the lit right column zigzags
  across `right-2`/`right-1`, not `right-1`/`right`. New `HighScoreTableLayout.FrameStrokeSlot` +
  `HighScoreFrameAnimation.DrawnStroke`/`ErasedStroke` replace the old outer/inner-RECT pair —
  a single band between two rectangles could only ever be one colour, which was the shape of the
  bug. `GameplayConstants.HighScoreFrameSlot` deleted. The old `DrawFrame` that refused to apply
  before compaction is now replaced by a per-stroke `DrawStroke`. +1 test (a band of
  `{8,7,6,5,4,3,2,1}`); pacing/geometry unchanged. **Cycle rate stands** (author: "seems OK, not
  a deal breaker").
- **2026-09-20 follow-up 3 — THE PAGE'S EXIT WAS BACKWARDS (notes §98.8).** Re-reading `TABLE`
  against the R5 after the wall work: `TAB888`'s 600-frame hold has **no switch check at all**
  (a press can never shorten the page), and `TAB999` then **leaves when the switches are CLEAR**
  (`BEQ $E059`) — a still-held switch *delays* the exit by one `$FF` count per four-frame check.
  The polarity is settled by `$3031`: `MOVE_PLAYER` indexes the movement table with PIA-A's four
  stick bits and entry 1 (bit 0 = "Move up") is the up delta, so a **set bit is a PRESSED
  switch**. The port had it inverted twice over: a press skipped the page, and an idle cabinet
  sat 32 s instead of 12 s. New `Hud/HighScorePageHold` + 4 tests (**326**). Also verified §98.7
  the hard way: a Python re-implementation of `FRAMER`/`MARQ` from the R5's byte writes diffed
  against a live screenshot — **0 pixels wrong in any of the four wall bands, no slot mis-coloured**.
- **2026-09-20 — CYCLOMATIC COMPLEXITY > 25 IS NOW A BUILD ERROR (notes §99, D-020).** Author:
  *"Can you make the cyclomatic complexity threshold of 25 a build error? CA1502 I think it is.
  I want well designed code."* CA1502 is off by default in .NET 10, and its threshold is not an
  editorconfig key: severity goes in `.editorconfig`, the 25 goes in `CodeMetricsConfig.txt`,
  and that file is registered as an `AdditionalFile` in `Directory.Build.props`. The wiring was
  verified both ways (threshold 60 = clean, 25 = the hits) so the file is proven to be READ.
  Two methods were over 25 and NEITHER was suppressed: `PlayField.ResolveCollisions` 46 → 2 (each
  ROM collision phase from plan 9.2 is now its own method, plus `KillPlayerOnContact<T>`) and
  `AttractObjectMachine.ReadOp` 34 → 8 (the 28-opcode ROM table split into six families behind a
  range dispatch). Bodies moved verbatim, comments and ROM citations intact; 326 tests and all
  six gates green.
- **2026-09-20 — THE BRAIN FACES THE HUMAN IT PROGRAMS (notes §100).** Author: *"When the brain is
  progging a human, the brain does not face the human it is progging!"* The ROM picks the brain's
  PICTURE with the placement — `BMUT00 LDD #BRLP1` (BRNAL frame 0, facing LEFT) when the human
  lands just left of the brain, `BMUT10 LDD #BRRP1` (BRNAR frame 0, RIGHT) when the XMIN case
  puts it 8px right, and `BMUT1 STD OPICT,X` stores it — so the pose holds for the whole 20
  iterations and shows through the `$BB` block (§72). `BeginReprogramming` did the placement but
  never set the facing, so the brain kept whatever the chase gave it. The four ABAC bases are now
  named (BRNAL/BRNAR/BRNAD/BRNAU, in `SpriteSet.BrainFrames` order) and set from the placement
  with `_frameStep = 0` (the direction's P1). +1 test (**327**); all six gates green.
- **2026-09-20 — THE TITLE MENU, THE DEFINITIONS PAGE AND PAUSE (notes §101).** Author: *"On the
  start page (SAVE THE LAST HUMAN FAMILY) I want you to have the following options: F1 ONE PLAYER
  GAME, F2 TWO PLAYER GAME (ALTERNATE) F3 TWO PLAYER (SIMULTANEOUS) AND F10 DEFINE INPUTS.
  Ensure that F1, F2, F3 work throughout all of the attract modes … Then I want you to create a
  DEFINE INPUTS page where player one and player two can define … MOVE UP … SHOOT RIGHT"* — and
  then *"use cursor up and cursor down to SCROLL to the player 2 section which is beneath player
  1"*, *"the inputs should be saved to a .INI file and loaded next time game started"*, *"There
  should be only 1 pause key. Also, use the full text 'LEFT STICK' instead of abbreviations."*
  **All port-only** (the cabinet has no menu, no rebinding, no pause) and all built: the title
  offers the author's four lines, and F1/F2/F3/F10 are handled from **every** attract screen via a
  new `IAttractState` marker (title, storyline movie, demo game, high score table). The DEFINE
  INPUTS page lists 17 lines (both players' eight actions, then the shared PAUSE) in a SCROLLING
  eight-line window with Enter-arms-then-press capture, `Del`/`R`/`F10`, and two small-font
  footers; values are uppercase and space-separated (`W`, `NUMPAD8`, `P1 A`, `P1 LEFT STICK UP`)
  **because the arcade's small font only has digits, A-Z and the two brackets on screen**. PAUSE
  is a single binding (`P` by default) and skip-level therefore moved from `P` to **`INS`**.
  Everything is saved to `%LocalAppData%\Robotron2084\controls.ini` (hand-editable, factory
  scheme on a missing file, unrecognised lines ignored rather than guessed). Two-player
  SIMULTANEOUS is offered but still starts a one-player field — deferred by the author. +11 tests
  (**400**); all six gates green. Two real bugs the screenshots caught: the armed "PRESS AN INPUT"
  prompt could never draw (`IsCursorOn` suppresses the cursor while armed, and the draw condition
  required both), and `>` is not in the small font so the cursor arrow never appeared.
- **2026-09-20 — the author's first look at that page (notes §101.9).** *"I don't like the control
  name flashing fast when unselected. Leave it as a static colour - white is fine … there's no
  separation between player 1's controls and player 2's controls - there should be a few blank
  lines … There's also no text saying 'Use up and down to move between P1 and P2's controls'."*
  Unselected names are now **static white** (slot 9 — they were in a cycling slot, which is why
  sixteen rows shimmered); the highlighted line still cycles, which is what the author kept.
  **Two blank lines** split the sections (the page is 21 lines and the cursor steps over the
  gaps); the floating "PLAYER n" heading is gone and every row is labelled `P1`/`P2` instead,
  because the heading contradicted the rows whenever one scroll showed both blocks; and the page
  says `USE UP AND DOWN TO MOVE BETWEEN P1 AND P2` under the title. Verified numerically (two
  screenshots 1.4 s apart: identical label pixels, changed highlight) and by the blank rows
  having zero lit pixels. **401 tests**, all six gates green.
- **2026-09-20 — the author's second look (notes §101.10).** *"Instead of LT, DN use LEFT DOWN -
  there's space on screen. Don't use abbreviations for directions."* then *"the controls don't
  clearly show that W OR stick up can be used. Maybe use some whitespace?"* The eight stick
  directions are now spelled out (`P2 RIGHT STICK DOWN RIGHT`), with the old `DN`/`LT`/`RT` forms
  still ACCEPTED when reading a controls file. A controlling line's value is now
  `W OR P1 LEFT STICK UP` — the word OR, because a hyphen is not in the arcade's small font and
  two spaces read as one sentence — and an unbound line says `NONE` rather than `-`, which was
  invisible for the same reason. The value column moved left (300 → 250) to pay for the longer
  text; the widest value ends around canvas x 580 of 640, checked on a screenshot of a hand-written
  `controls.ini` that set it. **402 tests**, all six gates green.
- **2026-09-20 — the author's third look (notes §101.11).** *"I think the word OR should be in a
  different colour. Also change ENTER SET THE INPUT to ENTER: SET THE INPUT, DEL CLEAR to DEL:
  CLEAR, R DEFAULTS TO R: DEFAULTS."* The `OR` between a line's two devices is now drawn in a
  colour of its own (the value became three runs: key, `OR`, pad) — and the colon was the
  interesting half: the arcade's SMALL font has exactly 38
  glyphs (digits, A-Z and the two brackets, matching the ROM's `(code - $30)` indexing of its font
  table), so it has **no** `:` at all — which is why the page's first vocabulary came out as
  `P1LSUP`. The ROM's `:` lives in the LARGE font, and `DrawSmallFontText` now falls back to that
  glyph, so the footers print with the arcade's own colon art (one row taller than the capitals)
  instead of dropping it or inventing a glyph. `F10: TITLE` got one too, for consistency. No model
  change, so no new tests — still **402**.
- **2026-09-20 — the author's fourth look (notes §101.12).** *"Replace the colons with hyphens -
  it doesn't look right. Also the yellow colour, can you change it to something a little less
  bright?"* The footers are now `ENTER - SET THE INPUT   DEL - CLEAR` / `R - DEFAULTS   F10 -
  TITLE` — hyphens render through the same large-font fallback the colon uses (the small font has
  no `-` either: its table stops at `)`), drawn in the arcade's own hyphen art. The separator
  colour went yellow -> amber -> **blue** (slot 7, `$C0` = (0,0,240), a fixed slot so it cannot
  cycle) as the author looked at each; verified by pixel count in two screenshots. Still
  **402 tests**.
- **2026-09-20 — the author's fifth look (notes §101.13/§102).** *"the lines for the input define
  rows could move 3-4 characters to the right so that they are centred correctly … the options to
  be moved up 3 lines as they overlap the wall. I'd also like REVERSE ENGINEERING AND DEVELOPMENT
  BY SCOTT TUNSTALL beneath 'Save the last human family'."* The definitions page's two columns
  moved from canvas x 40/250 to **75/285** (much further is impossible — the widest value, with a
  full stick direction, already ends near x 615). The title's port-only menu moved up three option
  lines, from `Scaled(134)` to **`Scaled(92)`** (canvas y 184), so it clears the playfield wall.
  And the title screen gained the author's **credit line** — a DELIBERATE port-only addition,
  labelled as such in the code: the arcade's title is the two ROM strings and nothing else. It is
  drawn in the arcade's small font one line under "SAVE THE LAST HUMAN FAMILY", in the title's own
  slot, and is the widest text the page carries (53 characters, ~530 of 640).
- **2026-09-20 — THE WILLIAMS PRESENTATION PAGE (notes §103).** Author: *"Change the SAVE THE LAST
  HUMAN FAMILY page to look like the attached image. You do not need the W's moving around the
  border … I haven't found where that [logo] lives in the ROM so you will need to look at the
  disassembly"*, then *"this game doesn't use credits so you don't need the credits symbol"*, and,
  asked directly, **drop "SAVE THE LAST HUMAN FAMILY" to match the reference exactly** with the
  port's menu at the bottom. **The screen is the ROM's own** (`$87F8`+): "PRESENTED BY" / "WILLIAMS
  ELECTRONICS INC." are the attract-mode WELCOME MESSAGE (CMOS `$CC24`/`$CC56`, default
  `def_wel_msg` $6F65), printed a character at a time in the LARGE font in slot 8 then slot 9 — the
  port's page now prints the ROM's default in exactly those slots. The "CREDITS: n" line ($8838)
  and the 28 moving "W" logos ($87D9) are dropped as asked; the Vid Kidz/copyright strings ($6D85/
  $6DB5) print in the small font. The wall and the score/men are gone from this page (they belong
  to the cabinet's other attract page, §94). **Open:** the big ROBOTRON:/2084 wordmark —
  `RENDER_GRAPHIC`'s three call sites are all the "W", so the wordmark is a blitted IMAGE, not a
  plotting graphic, and `ref/rom/` has only the 64K CPU ROM; the ROM's own "ROBOTRON 2084" string
  stands in at the top until that art is recovered. **And the page cycles colours now** (notes
  §103.3, author: *"I want the same colour cycling on the ROBOTRON: 2084 page as the arcade has"*):
  the reference shows the message and credits in ORANGE where their CRTAB defaults are grey/white,
  which proves the attract page drives the LOW slots too — so the page runs the arcade's own decoded
  process set via a new `HighScorePalette.StartProcesses` (no FRAMER blanking) plus `StartRamps`,
  stepping it each tick and restoring CRTAB on the way out. Flagged: the attract page's own call set
  is not separately decoded; this uses the high-score page's (validated §98.5) set. Still **402
tests**.
- **2026-09-20 — THE LOGOS ARE IN (notes §103.4, author: *"OK, do it"*).** The ROM cannot supply the
  wordmark (§103.2), so it is **traced from the author's own reference screenshot**, which is now in
  the repo as `ref/title-reference.png` (recovered from VS Code's attachment cache). New
  `tools/extract-title-logos.py` crops the measured bands, point-samples each source block, snaps
  every texel to the nearest arcade CRTAB colour and writes `Title_Wordmark` (213x29 arcade px) and
  `Title_2084` (79x34); `SpriteSet` loads them and the page draws them at the port's 2x sprite scale
  in the upper third, with the text rows moved up so all four menu lines fit. **Flagged in the notes
  as a traced stand-in** to be replaced if a dump of that release ever appears.
- **2026-09-20 — the traced logos strobed, and why (notes §103.4).** Author: *"there's some extra
  pixels there, which are strobing — nothing in the '2084' logo strobes."* The tracer's snap set
  contained `$CC` and `$81`, which are cycling-slot MARKER colours as well as CRTAB entries, so the
  texels that landed on them were remapped by the shader to slots 12/13/14's live colours and
  strobed. The snap set now excludes all six markers (10 slots remain) and the artwork threshold
  went from `sum < 60` to `< 120`, dropping the capture's blur halo — the other stray-pixel source.
  Verified by inspection: both sprites contain **zero** marker-coloured texels (5 and 4 palettes,
  all of them arcade reds/oranges/yellows), so the shader cannot remap anything.
- **2026-09-20 — the wordmark colour-cycles (notes §104).** *"On the title screen, the ROBOTRON in
  very large letters above the 2084 icon should colour cycle."* Its colours were **baked** into the
  trace, so nothing could move them. The arcade instead blits a SHAPE in a colour taken from the
  LIVE palette (blitter op `$1A`, the port's `DrawSpriteSolid` — the same mechanism that puts 28
  differently-coloured W logos round the real page: `$87E1` *"A = colour to draw W in"*), and
  §103.3's colour processes rewrite those slots — so the art had to become masks.
  `tools/extract-title-logos.py` now emits **`Title_Wordmark_Core`** (the letters' body) and
  **`Title_Wordmark_Rim`** (their one-pixel rim) as WHITE MASKS, split by a single erosion because
  the source capture is too soft for a per-texel colour test (its blends are the orange the first
  trace had to snap somewhere); the coloured sprite is deleted and the content pipeline
  regenerated (237 sprites). The page draws the body in **slot 1** and the rim in **slot 4** — both
  inside `LOOPP`'s `COLTAB` walk of slots 1-8, neither one of the ROM's message slots (8/9) — so the
  wordmark cycles with the page and no new timer exists. The shift register's first state is `$17`
  red + `$3F` yellow, i.e. the page comes up exactly like the reference screenshot, and the pair
  then travels the arcade's table three steps apart (measured: magenta/green, orange/blue,
  pink/magenta, violet, blue, green/orange, red/yellow, repeat). The "2084" mark keeps its traced
  colours. Also tidied in the same file: the stale class doc (it still described §94's wall +
  "SAVE THE LAST HUMAN FAMILY" page) and the dead `InnerBounds`/`CenteredHorizontal`/`using ...Hud`
  left by §103. Still **402 tests**, all six gates green.
- **2026-09-20 — the start keys on every intro screen (notes §105).** *"On each of the intro
  screens is it checking for F1, F2, F3, F10? (F1 start 1P game, F2 start 2p alternating, F3 start
  2P simultaneous, F10 define inputs) - if not, they should."* **They already do, on all four**:
  the shell handles those keys on any state carrying the `IAttractState` marker, and the whole
  attract cycle carries it (title, storyline movie, demo game, high score table); outside the cycle
  the cabinet's rule applies instead (no key restarts the machine under a player mid-game). Checked
  cell by cell on screen — 16 cells, all as expected — with a temporary harness, using the HUD's
  second score block for a 2P start and SPACE-after-F1 (fire hands an attract screen back to the
  title, but is just a shot in a game) for the two screens that already look like a live field.
  **New guard:** `AttractScreenTests` (+2 tests, **404**) fails if a future screen is neither an
  attract screen nor listed as deliberately not one — proved by adding a throwaway state.
- **2026-09-20 — the presentation page's own colour set (notes §106).** *"On the screen with the
  large 2084 (tell me what its name is) the PRESENTED BY WILLIAMS ELECTRONICS and DESIGNED BY VID
  KIDZ text actually cycles between orange and white."* **The screen is `TitleScreenState`** — the
  Williams PRESENTATION page (the cabinet's other attract page is the wall with "ROBOTRON 2084").
  The report decoded straight out of the ROM: `$8A3A` copies seven bytes ($8A70: red, blue,
  red-orange, green, magenta, **orange**, yellow) into palette entries **1-7**, and `$8A4F` sets
  **one** of them to WHITE every **3 frames**, stepping 2…7,1 — a white flash running through the
  seven. The text is drawn in entry **6** (the ROM's operand `$66`), so it is orange with a white
  flash for 3 frames in 21. New `PresentationPagePalette` replays it, `TitleScreenState` draws the
  message and the ROM's credit strings in slot 6 (the port's own lines stay slot 9 white), and the
  wordmark now cycles on the page's own art step (7…1, one step per 28 frames) with its rim one
  entry behind — at the wrap, the reference's own red body on a yellow rim. **This supersedes
  §103.3's stand-in** (the high score page's COLTAB walk) and §104.2's wordmark slots; §103.3's
  approximation is flagged in the notes as such. Verified on screen by burst capture (message
  orange 21 frames of 24, white 3; wordmark walking blue → red → yellow → magenta → green).
  **+6 tests (410)**, all six gates green.
- **2026-09-20 — the page's text alternates (notes §107).** *"There should be an empty row between
  PRESENTED BY and WILLIAMS ELECTRONICS INC. … ALTERNATE the [arcade text set] with the [port
  credit + shortcut keys] … render the shortcut key text in orange and white too"*, then *"Swap
  between the two text sets every 3 seconds."* **The empty row is the arcade's own**: the ROM
  prints the welcome lines from cursors `$86`/`$96` — the low byte is the row — so they are 16 rows
  apart on the LARGE font's 8-row grid = exactly one blank line, where §103's layout had them 18
  canvas px apart (a 12-px glyph, 6-px gap). So the page now has **two panes swapping every 3 s**
  (`GameplayConstants.TitleTextSwapSeconds`): the arcade's (welcome lines at 176/212 with the empty
  row, credit strings at 244/260/276) and the port's (the credit line at 176, the F-key menu at
  220/248/276/304). Both are drawn in the page's own text slot (the ROM's `$66`), so the port's
  lines flash orange and white with the arcade's; the old static white slot 9 is gone. Wordmark,
  2084 mark and the colour cycling are unaffected by a swap. **Verified on a Release build** (the
  author's Debug instance holds that exe — expected copy errors, not a build problem): ARCADE ~3 s
  → PORT ~3 s, repeating. Still **410 tests**; playfield/font/attract gates green on Release.
- **2026-09-20 — the credit block and the copyright's own colour (notes §107.3).** *"designed by vid
  kidz for williams electronics etc should be rendered in the small font. Then an empty row, then a
  copyright 1982 williams electronics inc. message (in a different cycling colour)"* The credit
  lines were already the SMALL font (they go through `DrawSmallFontText` — the arcade's 4x5 glyphs,
  as the reference shows); what changed is the block's shape: an **empty row** now sits between "FOR
  WILLIAMS ELECTRONICS INC." (260) and the copyright, which moved to **292** — the same gap the
  reference screenshot has — and the copyright is drawn in **its own entry, slot 2: the page's
  BLUE** (`$C0`). That is the colour the ROM's own string script writes for its `CREDITS:` line
  (`04 22` at `$6D95`, blue in the reference), and it cycles with the page — the white chase sweeps
  through it. Measured on screen: four orange lines, an empty row, then the copyright in blue.
- **2026-09-20 — the DEFINE INPUTS page in the arcade's adjustment-page dress (notes §108).**
  *"Change the DEFINE INPUTS page to look like the screenshot (different text of course) - headings
  and instructional text in WHITE, the changeable inputs in GREEN."* So: a centred **LARGE-font white**
  heading, the eight input rows in the **small font, green** (label column + value column), a cursor at
  the left of the current line, and the instructions in white under the list, with `F10 - TITLE` on its
  own below a blank row (the screenshot's separated "PRESS ADVANCE TO EXIT"). The cycling highlight is
  gone — the cursor marks the line. The OR keeps its §101.12 blue. **The page
  now writes its own three palette entries on entry**: F10 is handled by the shell, so the screen it
  came from never stands its colours down (the presentation page leaves entry 6 = its ORANGE, the
  table zeroes all sixteen) — the first build came out orange for that reason. New
  `SpriteSet.MeasureSmallText`/`MeasureLargeText` replace the duplicated centring loops in the title
  page and this one. Still **410 tests**; all six gates green.
- **2026-09-20 — the instructions go small, and the cursor becomes the arcade's own `->` (notes
  §108.4/§108.5).** *"The instructional text at the bottom of the page should be in small white font.
  Also the arrow that shows what row you're on is pointing the wrong way."* The three instruction lines
  are now the **small font** (still white, slot 9), with only the heading left large — and
  `R - DEFAULTS` joined the second line. The cursor is the arcade's **own glyph**: the ROM's GAME
  ADJUSTMENT page prints text string `$2C` in the SMALL font at column `$0C` on the current row —
  `SHOW_GAME_ADJUSTMENT_CURSOR` (`$71FE`), commented *"Display '->' cursor"* — and that string is
  `04 99` (colour 9) `5D` (one character: `SMALL_CHARACTER_TABLE` entry 45) `04 66` (back to the
  settings' green). Entry 45's record (`$EC14`, width `$07`, five rows of four bytes, ending exactly at
  the next pointer `$EC29`) decodes to a hyphen and a `>` chevron, so the cursor reads **"->"**. It is
  extracted as `Font_S_cursorright.png` (`tools/verify-fonts.py` now guards **83** glyphs) and drawn
  via the new `SpriteSet.CursorArrow` in slot 9 — the very entry the ROM sets. **§108.1 had the old
  glyph backwards:** the large font's glyph 39 is the ROM's *"<-" left arrow* (`$EC90`) and its art is
  a directionless 5x5 cross, so the first attempt's horizontal flip changed nothing visible;
  `SpriteSet.ArrowGlyphIndex` is deleted. Verified from the Release capture's pixels: the drawn shape
  is the ROM's glyph exactly. Still **410 tests**; **Debug and Release 0 warnings**, and the tests plus
  all three verify tools are green on both.
- **2026-09-20 — a plain-English, cross-referenced read of the Entities folder (notes §109).**
  *"Think you should go over the entities folder and ensure all the comments are in PLAIN ENGLISH,
  xref'ing the original arcade source where you can (e.g. if a method maps to a function in the source
  code, make sure you reference the method). Also some methods and constructors are missing
  summaries."* Comments only — no logic moved (both builds 0 warnings, 410 tests, all gates green).
  A short Python scan (nothing warns today because `GenerateDocumentationFile` is off) found **35
  members with no summary**: the interface plumbing (`Position`/`Bounds`/`LifeState`/`Update`/`Draw`) on
  every implementation, all four constructors whose `<param>` blocks had no `<summary>` above them, and
  the internal test hooks/private helpers. It now reports **none**. Each entity's comments name its
  source file and routine family (`ROBOT`/`ROB0`..`ROB11` in RRP8 for the grunt, `PSTKIL`/`PKPROC` for
  the electrode, `CIRCLE`/`CIRGO`/`CIRC3L` for the spheroid, `ENFNV`/`ENFSHT` for the enforcer,
  `BMUT`/`GCMDIR`… for the brain, `SQUARE`/`SQVEL`/`TNKDRP` for the quark, `MOVE_PLAYER`/`LTAB`/`LASDIE`
  for the player, `EXSTV`/`APSTV`/`PDTHV` for the explosions, `OPB80` for every generic mover). Three
  wrong references were fixed on the way: the appear engine is `APSTV`/`APSTZ` in RRX7/RRDX2 (not
  "RRG23's `APPEAR`"), the grunt "lumbs" (typo for lumbers) and a `TankShell` blurb calling its 8x7
  picture a "4x4". **One finding left alone:** `Enforcer.PickDestination` is dead code (see notes
  §109.4) — a one-line deletion when you want it (and since deleted by the author).
- **2026-09-20 — the entity docs split into port summaries and arcade remarks (notes §109.5).**
  *"The xmldocs `<summary>` in the entity code is talking about the original arcade game's source code
  implementation. I don't want that for the summary — I want the summary to explain WHAT the current
  class or method does … The original source code MUST be referenced in the `<remarks>` section."* So
  every doc block in `Entities/` is now split: the `<summary>` says what the class or member IS or does
  in this port's terms (behaviour, units, the rules a caller must know, with shorthand like ABAC or
  "the animation pointer" spelt out), and the `<remarks>` carries the arcade lineage that used to lead
  the summary — source file, routine names, R5 addresses, `notes §` pointers, decode history, author
  quotes, deviations — moved rather than deleted. Public and internal members also gained
  `<param>`/`<returns>` text. Verified: an audit that prints any summary line still matching arcade
  markers reports only the four spec-file citations; `git diff -U0` over the folder is nothing but
  `///` and blank lines (no code moved), both builds 0 warnings, **410 tests**, all gates green.
- **2026-09-20 — less explaining in the entities: the comments cut by 58% (notes §109.6).** *"I think
  there's overexplaining in the entities as a whole. This talk of fifths, ticks vs beats — why is this
  made so complicated when the code is simple?"* So: `<summary>` is now one line saying what the class
  or member is or does; `<remarks>` keeps the arcade lineage only (source file, routines, addresses,
  one `notes §` pointer, the hard numbers) with the history, re-quoted author lines and duplicate rules
  deleted; and the timing rule appears **once per file** in one sentence (a tick is 6/5 of an arcade
  frame, so ROM-timed counters work in sixth-ticks). **2,240 → 941 `///` lines**, every fact kept. Your
  field renames landed at the same time (`_fifths` → `_beatTimer`/`_stepTimer`, `BodyFifths` →
  `BeatPeriod`), and the four comments still saying "fixed-point fifths" now say sixth-ticks. The dead
  `Enforcer.PickDestination` you deleted is off the books too. Comments only, both builds 0 warnings,
  **410 tests**; `verify-fonts` and `verify-playfield` green — **`verify-attract` needed a re-run on a
  clear desktop**: its capture came back showing another window that was over the game (the old §99
  trap), not a regression. Re-run since: PASS (the same trap recurred during §121, with the same outcome).
- **2026-09-20 — plain timer words, and class docs that stay about the class (notes §109.7).** *"I don't
  like the term sixths or fifths — its not clear what its a fifth of … these are simple countdown
  timers. Also the class docs seem to talk about other class's behaviour a lot … If you want to xref to
  another class, use `<seealso>`."* "sixths", "fifths", "fixed-point" are gone from the Entities
  folder entirely; a timer is now called what it is (a countdown) and the clock is one plain sentence per
  file: *timers count 5 per tick and 6 per arcade frame, so an interval of N frames is due at 6 x N*. And
  every "the field does X with it" sentence is deleted, with `<seealso cref="PlayField"/>` (or `Brain`,
  `Human`, `Tank`…) in its place where the reader would want to go — 21 classes got one. Comments only;
  both builds 0 warnings; **410 tests**; `verify-fonts` green.
- **2026-09-20 — resolution: 640x400 is the floor (notes §110, SUPERSEDING that section's change).**
  *"Undo the rendering code you changed there. The minimum resolution this game will run at is 640 x 400
  and no lower. You do not need to break the working rendering code to accommodate tiny screens."* Done:
  `TunnelEffect`'s ROM-pixel mapping is back to its literals (`640f/304f`, `400f/256f`), `SpecScale` is
  back to 2 (640x400), and the guard test that came with my change is removed. Scaling above the canvas
  stays the window's job — the integer-scale blit, windowed or full screen (the author's own work).
  Left from the experiment: the measurement that a 3x canvas builds clean but fails 14 tests on baked
  expectations, which is worth knowing and not worth chasing.
- **PARKED for a later session — fix up before the game is finished (author, 2026-09-20).** *"Note it as
  something to be fixed next time, when we continue tomorrow. Or left until last as something to fix up
  before finishing the game."* The item: `TunnelEffect` maps ROM pixels with literal ratios
  (`640f/304f`, `400f/256f`) that are only right at the 640x400 canvas, so if the canvas ever changes
  (a `SpecScale` of 3 = 960x600) the tunnel is drawn at 640x400 inside the larger canvas — fix by
  deriving both from `ScreenSize` / `GameplayConstants.ArcadeScreenWidth`/`ArcadeScreenHeight`. Same
  trigger: the 14 tests with baked 640x400 expectations and the python gates' hardcoded
  `scale = img.size[1] // 400`. Nothing is broken at 640x400 — hence a fix-up, not a bug.
- **2026-09-20 — the comment bar (notes §111).** *"I am not happy with the terminology used like
  'wake up' and adding information to comments that may be subject to change. THE CODE SHOULD EXPLAIN
  HOW THE SYSTEM WORKS NOT THE COMMENTS. Only COMPLEX code should be commented, unless you need to
  xref the original arcade source."* Applied at once to the three files that carried the metaphor
  (`Entities/Brain.cs`, `Entities/Prog.cs`, `Level/Attract/AttractObjectMachine.cs`): the invented
  "wake up"/"wake-up" is gone — a periodic activation is a **beat**, which is the name your own field
  renames chose — and comments that only restated the line beneath them are deleted. The ROM's own
  `SPWAKE` stays, because that is the ROM's word. Comments only; 0 warnings; **450 tests, 0 failed**.
- **OPEN — the rest of the codebase under the new bar.** The same read as above over the rest of
  `Entities/`, then `Hud/`, `Level/`, `Rendering/`, `States/`, `Input/`: delete any comment that
  restates the code or states something the code could change. Not started.
- **NEXT SESSION (2026-09-21) — START HERE: the hard-coded values, `Entities/Spark.cs` first (notes
  §112).** *"The spark code is concerning me as there's so many hard coded values with poor
  explanations and no constants."* Two constants do most of the work: the port's timer unit (**5** per
  tick, **6** per arcade frame) is written longhand **106** times across `src/` — worst in `Spark.cs`
  (8 hits), `Enforcer.cs` (7), then `Quark.cs`/`Spheroid.cs`/`TankShell.cs`/`Brain.cs` (5 each). Add
  `GameplayConstants.TimerUnitsPerTick`/`TimerUnitsPerRomFrame` with xmldocs, use them everywhere, and
  delete the per-file prose sentence that exists only to explain them. Then `Spark.cs` itself:
  `ScreenSize.Scaled(2)` → `ArcadePixelsPerColumn`, the bare `_moveTimer = 6` seed, and a derivation
  xmldoc for every `Spark*` constant (`SparkVelocityScale`, `SparkAimDivisor`, `SparkAccelRomRange`,
  `SparkMaxSpeed`, `SparkLifeMin/MaxRomTicks`, `SparkFramePeriodRomTicks`, `SparkMoveIntervalRomTicks`) —
  that is the "poor explanations" half. Full write-up: notes §112, handoff B48i.
- **NEXT SESSION (2026-09-21) — SECOND JOB: what DOES "column" mean? (notes §113, handoff B48j).**
  *"Does that mean pixels? Its not clear what a 'column' means."* Answer, and the reason it matters:
  the ROM's video buffer is `column*256 + row` with **4 bits per pixel**, so **1 column = 2 pixels**
  (a prog's 2-column step is 4 px; the spark's ±16 columns is ±32 px). But the word is overloaded — the
  ROM's X unit, a text cursor's X step, and a table's list column — and it sits on top of four pixel
  spaces (**arcade px** 304x256, **spec px** 320x200, **internal px** = the 640x400 canvas, **canvas
  px**) that are never defined in one place. `Spark.cs`'s `columnPortPx = ScreenSize.Scaled(2)` calls a
  column *2 spec px* while `ArcadePixelsPerColumn` calls it *2 arcade px* — one of them is wrong. Define
  the units once, then make every "column" say which one it means.
- **2026-09-20 — resolution must be one constant (notes §110).** *"the code should be designed to
  scale to ANY resolution chosen. I may use 640 x 400, but next week change to 1024 x 768 and the
  engine should not fail."* The design already routes everything through `Core/ScreenSize` (render
  target, window integer scale, `ArcadeX/ArcadeY`), with one exception: `TunnelEffect` held the
  literal `640f/304f` and `400f/256f`, so a 3× canvas would have drawn the wave tunnel at 640x400
  inside 960x600. It now derives from `ScreenSize`, guarded by a new test. **Measured at 3×:** build
  clean, 397/411 tests pass; the 14 failures are baked expectations (400 vs 600, 222 vs 223, 100 vs
  64 …) rather than engine faults — writing those in terms of `ScreenSize` (and the python gates'
  hardcoded `// 400`) is the remaining work. Back at 2×: **411 tests, 0 failed**, 0 warnings.
- **Needs your eye:** the movie end to end (it is 96 s — start a build and wait 12 s, or
  press **F1** to jump straight in and hold **F3** to skim; **F2** goes straight to the demo
  game), the hero's walk, and whether the title screen should also move to the ROM's row 36
  (§96.3 flags it; that screen was left exactly as you signed it off).
- **PARKED by the author (2026-09-20, "not a deal breaker, it's something that can be fixed
  later"): the wall's pattern on its INNER parts** (notes §98.8's open item). The MARQ
  byte-diff cleared the interiors of all four bands (8 stripes, slots 8…1 inner→outer, 16 px,
  hatch phase included), so the next places to look are the **four corners** and the **inner
  boundary** (the erase's stroke 48 / the visible stroke 49) — neither was sampled — plus
  MARQ's `VLOW` 1-row overshoot past `LOWER`, which the port does not model. The definitive
  check needs a **photo or MAME capture of the arcade's own page**: diffing the port against
  the decode cannot catch a misreading the port and the decode share.
- **Known open (notes §96.8):** PDEAD's `PKPRCV` (the posts vanish rather than playing it),
  the POSTS table's unreferenced records, and FAMPAG's DUMPLR half — the arcade's title
  ALSO walks the "dumb player" family past the title (HELPME $8715) before HISTO starts;
  the script and the engine both exist, so that is wiring, not decode.
- **2026-09-24 — THE DEFINE INPUTS PAGE STROBES ITS SELECTED LINE (notes §115, D-021).**
  Author: *"…the selected input colour cycles (but not the keys or joystick button/input
  selected) - so 'move UP' will strobe. Ensure colour cycling is same as other intro pages."*
  The page is port-only, so the cycling borrows the intro pages' idiom (a page-owned palette
  process on the ROM-frame clock): the selected line's LABEL draws in palette slot 8, chased by
  a WHITE flash on the PRESENTATION PAGE'S OWN clock (3-ROM-frame steps, white one step in seven —
  the same rate and duty as the title's orange/white message, notes §106). New
  `Rendering/DefineInputsHighlight`; the line's VALUE (bound key or joystick input) and the
  heading/instructions/OR separator stay on the page's static CRTAB slots (notes §108), and
  slots 10-15 remain the in-game animator's. +5 tests (**455**); Debug/Release 0 warnings;
  smoke gate OK.
- **2026-09-24 — THE HIGH SCORE INITIALS ENTRY: ROM decode (notes §116).** Author
  (away from keyboard): finish the define-inputs cycling, then move on to the high
  score page, staying arcade faithful — the remaining arcade-faithful item there is the
  initials entry (§98.4 item 2, "not yet"). Decoded from `ref/original-source`, no code
  yet: the `ENDGAM`/`EGSUB` flow (the table itself is `LOGG1` at the end of the attract
  cycle — the port's signed adaptation shows it right after); the four messages with
  exact cursors/fonts/slots (RRET.ASM holds the full pointer table 40-126+ — CONG (95),
  GODMSP (94) out of scope per D-019, NOWMSP (96) defined but never printed, ONLY5P
  (100)); the `GETLET` input model (UP/DOWN cycle the preview letter held in the store
  location, alpha ring SPACE→A-Z→RUB with RUB only after the first commit, FIRE commits
  with typematic 32→4, FIRE on RUB deletes the last letter, `TIMPRC`'s 640-frame
  per-letter deadline, the raw-$99 frob markers at the echo region $4680 = (col 70,
  row 128)); and `SETBOT`'s all-time 5-entries-per-initials rule (today's list: no
  cap). Port plan: GameOver → CONG screen (when qualified) → table (posted scores
  highlighted) → title, input on player 1's BOUND controls (move-up/move-down cycle,
  fire commits) — next step is the implementation.
- **2026-09-24 — THE HIGH SCORE INITIALS ENTRY IS IMPLEMENTED (notes §117).** The arcade's flow is
  now the port's: GAME OVER (2.4 s) → the CONG initials screen for every score that qualifies → the
  table with the posted scores highlighted → title. New `States/ScoreEntryCeremony` (`ENDGAM`'s
  `EGSUB` queue, saved after each insertion — the CMOS write), `States/InitialsEntryState` +
  `Hud/InitialsEntryLayout` (message 95's cursors, fonts and colours), `Hud/InitialsEntryModel`
  (`GETLET`: the up/down ring with the rub marker, fire commits, the typematic 32→4, the 640-frame
  per-letter deadline — 10 unit tests) and `States/EntriesMaximumState` (`ONLY5P`).
  `HighScoreTable` gained `Submit(score, initials)`, `Qualifies*` (`TODCHK`/`ALLCHK`) and `SETBOT`'s
  5-per-initials all-time cap (4 for the top entry's own). The input is player 1's BOUND controls;
  the three cells sit at the port's own large-font advance because the ROM's echo stride is one
  column (2 px) — the §116 decisions. **A bug only the screen could show:** the table state
  re-loaded the table from the store, which deliberately does not persist TODAY's list, so a score
  just posted vanished from today's list — the ceremony now hands its live table over. New dev key
  **F9** jumps into the end-game flow, which is how the screens were verified (the posting in both
  lists under the `CLSET` highlight, today's tenth entry dropped off). +12 tests (**467, 0 failed,
  0 skipped**); Debug/Release 0 warnings; smoke, playfield and attract gates green. **Open:**
  `GNCIDE`/`CRINIT` are not modelled, so slots 10-15 keep cycling on these pages where the cabinet's
  are static, and the markers/cell advance are knowingly a few pixels from the ROM's (notes §117).
- **2026-09-24 — PIXEL-PERFECT COLLISION (notes §118; the author asked for it on 2026-09-06, PHASE C was skipped as "rect collision is the POC").** Every entity-vs-entity contact the playfield resolves now compares the two PICTURES' opaque pixels rather than their collision boxes — the arcade's own `COL0` ($D85C: walk both objects' picture bytes, `BEQ` = transparent, skip). New `Core/SpriteMask` (a picture's opaque pixels + the overlap test), `Level/IPixelCollision` + `Level/SpriteCollision` (the sprite-set-backed test, one mask per texture, cached) and `PlayField.Touches` at all eight contact sites (every laser-vs-robot test, the laser-vs-hulk knockback, grunt/hulk vs electrode, player vs electrode, the player-contact kills, hulk-vs-human and the rescue). Electrode, Human, Player, PlayerLaser, Spark and TankShell gained `IArtSource`, so "the picture I am showing" has ONE definition shared by `Draw` and the collision. `SpriteSet.ArtRect` is now the one placement definition (drawer and collision both use it). **The coarse test is on the DRAWN rectangles, never the boxes** — several pictures are drawn larger than the box that centres them (spark 8x7 art in a 4x4 box, laser 6x1/6x6 in the same), so a box pre-filter would drop the near misses the arcade counts. 8 new tests (**475, 0 failed, 0 skipped**); Debug/Release 0 warnings; smoke, playfield and attract (`--full`) gates green. **Playtest note: the spark's and the laser's hit areas are now picture-accurate, i.e. slightly LARGER than the old 4x4 boxes.** Left as boxes on purpose: the brain's catch offset, spawn placement, the wall tests, and the cruise missile (no picture of its own).
- **2026-09-24 — ADDING AN ENEMY IS NOW AN ENTITY CLASS AND ONE ROW (notes §119, D-024).** The author's third request: *"change the code, if required, so that new enemy types can be added."* It was required — a new robot needed six hand-copied edits in `PlayField` (a field, the spawn call, the update loop, the prune loop, the draw loop, the laser phase, the contact phase), and missing one gave a robot that never moved, never died or never drew. New `Level/RobotKinds.cs` holds `RobotKind` (the twelve kinds) and ONE `RobotKindInfo` row per kind carrying what used to be spread across the field: the wave count, the score, the laser phase, whether touching it is fatal, and its spawn. **The order of `All` is behaviour** — it is the order the laser phases resolve in, and a laser is spent on the first thing it meets, so the electrode's row is first (notes §61). New `Level/EntityList.cs` (`IEntityList` + `EntityList<T>`) owns the passes every list needs (`UpdateAll`/`PruneDead`/`DrawAll`), so the field walks its three orders (update, draw-behind-shots, draw-in-front-of-shots) in single loops instead of one loop per kind, while the collision code still reads the typed lists the ROM's own phases do; the materialisation guard stays in ONE place (`PlayField.UpdateEntity`/`DrawEntity`). `Destroy()` folded into `IRemovable.Kill()` (two names for one operation). `ListOf(kind)` throws rather than guessing. 7 new guard tests (`tests/.../Level/PlayFieldRobotRegistryTests.cs`) fail until the enum, the registry, the three orders and four hand-written tables (wave count, score, fatal-on-contact, entity type per kind) agree — the "forces the decision" pattern the attract tests use. Behaviour-preserving: **482 tests, 0 failed, 0 skipped**; Debug/Release 0 warnings; smoke, playfield and attract gates green.
- **Needs your eye (from the two earlier changes this session):** the spark's and the player laser's hit areas are now picture-accurate and therefore slightly LARGER than the old 4×4 boxes (notes §118) — worth feeling in play; and **F9** jumps straight into the high-score initials flow if you want to see the new screens without playing a game out.
- **2026-09-24 — THE COMPLEXITY BUDGET IS 15, NOT 25 (notes §120).** Author: *"Make it so that a cyclomatic complexity above 15 fails the build."* §99/D-020 wired CA1502 up at its default 25; `CodeMetricsConfig.txt` now says `CA1502: 15`, and the `.editorconfig` severity line turns a breach into a build error as before. Seven methods were over it and were split — all pure extractions in the ROM's own phase order, no suppressions: `PlayField.ResolveHumanCollisions` 24→5 (the ROM's four human sub-phases: the victim a dying brain releases, a brain's catch, a hulk's kill, the player's rescue), `Player.Update` 18→3, `Spheroid.Update` 18→7, `Brain.Update` 17→6, `RobotronGame.Update` 17→2 (the three key groups the comments were already separating), `DemoPlayerInputSource.SteerClearOfWalls` 17→3 (one wall test per axis), `Quark.Update` 16→7. **482 tests, 0 failed, 0 skipped**; Debug/Release 0 warnings; smoke, playfield and attract gates green. An orphaned `<summary>` the §118 refactor left above `PlayField.SpeedUpGrunts` was removed with it — two summaries on one member compile fine, so a clean build had never caught it.
- **2026-09-24 — ONE TYPE PER FILE, AnimationFrame, AND SpriteSet IN THE CONSTRUCTOR (notes §121).** The author: *"I don't think the code is quite right yet. There should be one class or record per file. I don't know why we're using the term 'Art' for Animation Frames, and unsure why spriteset has to be passed via a method to entities instead of via constructor - its not like we have multiple spritesets is it?"* (a) **18 files split, 40 types extracted** — one class or record per file everywhere in `src` and `tests`, with a scan recorded in the notes to keep it true. (b) **"AnimationFrame"** is now the word: `IAnimationFrameSource.CurrentAnimationFrame` (a property, not `CurrentFrameArt(SpriteSet)`), `SpriteSet.DrawnRect`, `MovieAnimation`, `MovieAnimationFrames`, `MovieDescriptor.Animation`. "Frame" alone was already the ROM-frame clock, so the full name is deliberate. (c) **`SpriteSet` goes in through the constructor** (first parameter, matching `PlayingState(SpriteSet sprites, …)`): `Draw(SpriteBatch)`, `IEntityList.DrawAll(batch, field)`, `PlayField.Draw(batch)` and ~40 threading sites lost the parameter, `LaserSlots` takes the set, and `ScoreBurst`'s `Func<SpriteSet,…>` hooks became the frame arrays. (d) The tests have no graphics device, so instead of faking a set the **device dependency was removed**: `SpriteSet(ISpriteSource)` with `ContentSpriteSource` in the game and `NoSpriteSource` in the tests — no pragma, no `null!` in production, and a `SpriteSet` is now constructible headlessly. **482 tests, 0 failed, 0 skipped**; Debug/Release 0 warnings; 12 s smoke OK; `verify-playfield` PASS. **`verify-attract` PASSES** (and `--full`, which adds the demo game): its first attempts failed only because a browser window sat over the game window in the screen capture.

### Session 5 (2026-09-17, night) — THE TITLE SCREEN AND THE ATTRACT DEMO (notes §94)

- **"Ignore the gameplay, just get the SCOTTOTRON 2084 out and the demo in."**
  The arcade's attract is two things: the TITLE SCREEN and the FANCY ATTRACT
  MODE (the machine playing a real game by itself). Both are in now, and the
  machine cycles title → demo → (you press anything) → title.
- **The title screen is the ROM's.** $79C7/$79AF set the wall to $CC (slot 12),
  draw the wall + the player's lives + the score, then print string 128
  "ROBOTRON 2084" and string 129 in the LARGE font, colour $AA = slot 10.
  **The tagline is "SAVE THE LAST HUMAN FAMILY"** — the author remembered
  "PROTECT"; the ROM says SAVE (RRET.ASM:982 / RRSCRIPT.ASM:913), and the ROM
  wins. `TitleScreenState` draws the wall in `TitleWallSlot = 12`, a real 1P
  session's score and men, and the two strings centred via the new
  `SpriteSet.DrawLargeFontText`. The port's conventions stay: **1** = one
  player, **2** = two, the blinking prompt, the 5-second high-score swap.
  After `TitleIdleSeconds = 12` with nobody at the machine, the demo takes
  over (the arcade's attract runs while the cabinet sits idle).
- **The demo is the machine playing a REAL 1P game.** `AttractState` runs a
  genuine session driven by `DemoPlayerInputSource`, the port's phony player.
  **Labelled placeholder, deliberately:** the arcade's AI is the OS ROM's
  writer of the fake joystick/fire bytes ATRSW2/ATRSW3 — that ROM is
  disassembly-only and its writer is not decoded in `robomame.asm`, so we do
  not have the arcade's AI and we say so in the code. The stand-in: flee a
  robot within 60 spec px (steering clear of the walls), fire at a robot
  within 120, drift to the field's centre otherwise, and pause one tick in
  sixteen so it does not look robotic. Wave clears go through the real
  tunnel (`WaveClearState` gained an `attract` flag) and back to the demo;
  a death rebuilds the field for the next man; losing ALL men silently starts
  a NEW demo game — no high-score entry (the OS ROM just replays the demo);
  and any human START/FIRE press takes the machine back to the title.
- **Supporting changes:** the shared HUD left `PlayingState` for `Hud/ArcadeHud`
  (title + demo + play all use it); `PlayField.NearestLivingRobotPositionTo`
  (Manhattan — the ROM's GETHTG rule, notes §90) feeds the AI; `SpawnTank` now
  returns the tank. New gate `tools/verify-attract.py` (the sixth) checks the
  whole loop with PNG captures.
- **Gates as of this state:** 0 warnings, **278 tests, 0 failed, 1 skipped**
  (+8: 5 demo-AI, 3 nearest-robot), 12 s launch smoke OK, `verify-playfield.py`
  PASS, `verify-fonts.py` PASS, `verify-attract.py` PASS (title 4.4% lit →
  demo 3.0% lit after the 12 s idle → fire → title again).
  **Needs your eye:** the demo's judgement calls are the placeholder's, not the
  arcade's — how well it plays, and whether the title screen reads right.

### Session 4 (2026-09-17, evening) — the PROG's death and the SPHEROID's escape (notes §90/§91)

- **"THE SPHEROID, AFTER GIVING BIRTH TO ALL THE ENFORCERS, LOOKS WEIRD ANIMATION WISE" — the
  escape was strobing (notes §91), and *"Yeah that's it!"* confirms the fix.** The escape phase
  (`CIRC3`) advanced its picture on every
  **port tick** instead of once per `NAP 2` **body** — 3.6× the arcade's rate, a 15 Hz flicker
  through four growth frames as it ran for the exit. It also had the picture COUNT wrong: `CIRCLE`
  and `CIRC3L` both wrap at **`CIRP4`** (`CMPD #$1502 / BLS` — the `BLS` STORES `CIRP4`), so those
  phases cycle **five** pictures, `CIRP0..CIRP4`, not §56.2's four (the idle pulse never reached
  the medium ring — the art is one growth animation: dot → plus → small ring → ring-with-hole →
  medium ring → big ring → opening ring → fragments). `Spheroid` now runs the ROM's chain: one
  pointer, advanced one entry per body, with the phase's last picture deciding the wrap, the
  countdown (and the escape's X exit test, once per five-picture cycle rather than every frame) on
  the wrap pass, the drop phase continuing from `CIRP4` into `CIRP5` (the port restarted at the
  dot), a spheroid born on `CIRP4` (MPROB stores the `MKPROB` picture in `OPICT`), and the freeze
  gate only on the SPIN phase (the ROM gates `CIRCLE` and neither `CIRC2L` nor `CIRC3L` — a gate is
  per routine, §88). One side-effect to expect: the spin's rotation is 15 frames, not 12, so a
  spheroid's FIRST enforcer now arrives a quarter of a rotation later.
- **Also flagged, NOT changed — three items parked as A10/A11/A12 (notes §91.3, all three in the
  handoff's work table).** (**A10**) The generic mover runs **20% fast**: `OPB80` adds the velocity
  once per ROM **frame**, but the port adds it once per 60 Hz **tick**, so the spheroid, the sparks
  and the missiles travel 60/50 faster than the arcade — a systemic change across several entities,
  parked for your call. (**A11**) The spheroid's drop countdown re-arm: `CIRC2L`'s `BRA $11DB`
  re-arms `RMAx(CDPTIM/4)` and the `$11E5` chain then DECrements the fresh value in the SAME body, so
  the arcade's cadence is `RND(1..CDPTIM/4) − 1` wraps — and a countdown that reaches 0 becomes
  `$FF` (a ~2-minute stall). Needs a MAME measurement before it is touched. (**A12**) The escape's
  exit columns are the port's own mapping of `XMIN+3`/`XMAX-10` (the left measured from the wall,
  the right absolutely) and interact with A9 — also unmeasured.
- **"WHEN I SHOOT THE PROGS THE EXPLOSION EFFECT LOOKS WEIRD" — two defects, and the loud one
  was the ART (notes §90).** (1) **`ProgBurst.png` decoded to NOISE.** It is the port's only
  *inline* sprite (`PGXPIC` is not in the R5 ROM, so `tools/Robotron2084.SpriteExtractor` carries the
  original source's `PGXD` bytes in the program), and nine of that array's sixteen rows had
  been written as EIGHT bytes instead of six — as if `FDB $AA00,$0000,$0AA0` were four 16-bit
  values. The writer reads exactly `w*h` = 96 bytes, so it walked a misaligned stream out of a
  114-byte array and emitted a plausible-looking PNG of slot-10/11 noise. Fixed from the
  listing and verified by decoding the PNG back to palette indices and diffing all 16 rows
  against `PGXD`; **the extractor now rejects inline data whose length is not exactly `w x h`**,
  which is the guard that would have caught it. (2) **The death was wrong in KIND.** The port
  put the prog in a `Dying` state and drew the whole 12×16 card as a 20-tick static "pop", but
  `PRGKIL` erases the seven trail images, swaps the object's **picture descriptor** to `PGXPIC`,
  clamps the corner and then calls the ordinary `EXST` (a RAM vector = `JMP EXSTV`) — so a prog
  dies in the **same direction-dispatched strip explosion as every other robot**, only fed the
  phony card instead of the human it was. `Prog` is now `IExplodable` (art = `ProgBurst`,
  `Kill()` instant, no `Dying` phase) and the new defaulted `IExplodable.ExplosionBounds` gives
  `EXSTV`'s rect — `UL = OBJX/OBJY` with the **picture's** W/H, i.e. the card's rect at the
  prog's corner rather than the card centred in the smaller human box. The prog kill also now
  plays the sound it was missing (`PGKSND` = `SoundTables.RobotDeath`).
- **The 468 baked font cycling variants are deleted (notes §92, handoff B9)** — the shader
  already receives the six live colours as uniforms, and a cycling-slot glyph is exactly
  "every non-transparent pixel of the white master becomes the slot's live colour", so
  `ColorCycle.fx` gained a pixel-only `GlyphCycle` pass (a new `SlotId` c7, 0-5 = slots
  10-15; unrolled if-chain — no arrays, notes §34). `FontLargeCycling`/`FontSmallCycling`
  are gone, `DrawGlyphSlot` drops its `cyclingGlyphs` parameter, and the M4-off fallback now
  tints the master with the slot's live palette colour (the old one drew the fixed marker,
  which never cycled). `extract-fonts.py` writes masters only and gate 5 checks the 78
  masters (was 546). The entity sprite markers are unchanged.
- **Gates as of this state:** 0 warnings (Debug + Release), **270 tests, 0 failed, 1 skipped**
  (new: `ShootingAProg_LeavesNoDyingPop_AndTheFieldShattersTheBurstCard`, plus
  `SpheroidAnimationTests` × 3), 12 s launch smoke OK, `tools/verify-playfield.py` PASS.
  **Needs your eye** — shoot a prog and watch a spheroid run out of enforcers.

### Session 3 (2026-09-17) — read this BEFORE the bullets below

- **EXPLOSIONS: "WHEN YOU SHOOT ENEMIES VERTICALLY AREN'T THEY SUPPOSED TO EXPLODE
  HORIZONTALLY? AND VICE VERSA?" — they are, and the two axes were swapped (notes §69).**
  Another of my decode errors (§61, inherited by §67): it read `EXSTV`'s first byte as the
  shot's *vertical* component, but it is the **X step** — so a shot with no X step is a
  **vertical** shot, and that is the branch that reaches the **HORIZONTAL** explosion. The
  disassembly agrees at `$5C1F`: a **vertical** shot builds its split from `$A6` (the
  collision's **column**) against the picture's **WIDTH**; a **horizontal** shot uses
  `$A7` (the **row**) against the HEIGHT. **So shoot up/down → the sprite is cut into
  COLUMNS flying apart left/right; shoot sideways → cut into ROWS flying apart up/down.**
  A diagonal is unchanged (§67's two halves leaning opposite ways). One line changed in
  `Explosion.Dispatch`.
- **THE REMAINING TIMING TRUNCATIONS ARE GONE — AND THE PORT NOW HAS EXACTLY ONE
  DELIBERATE DEVIATION FROM THE ARCADE (notes §70).** §65 left four "under 1-3%"
  approximations; they are now on the exact clock as well (the human's step, the
  enforcer's five grow pictures — which were changing ~6% early — the tank shell's life
  and the spark's life). The one thing that STAYS non-arcade is the **human walk: 16
  ROM frames a step instead of the Gospel's 8** (`RRH11`: `NAP 8,HUMAN` with the
  position committed every pass = one pixel every 8 frames). That is your round-8
  instruction ("the mommies are walking too fast"), not a decode shortcut, so I have
  left it — **say the word and it reverts to the arcade's 8 in one line.**
- **THE EXPLOSION IS ONE FAN THAT OPENS BOTH WAYS (notes §71).** Your report *"the
  vertical explosion only explodes upwards — it's meant to be up AND down at the same
  time"* was right again: §67's two-half split came from a **stale 1982 comment** (the
  `$473F` header mentions a `B` direction for a bottom half; the routine never reads
  `B`). The Gospel's own writer does `base = YCENT − step*YOF + step/2` and then marches
  its segments DOWN by `step` — the base climbs as the step grows, so **one fan opens up
  and down at once**. The diagonal case is unchanged in *direction* (rows + a lean) but
  the whole fan now leans the one way, twice as far as before.
- **YOUR NEXT TWO REPORTS, BOTH FIXED (notes §72).**
  1. *"When the brain progs a human, the brain sometimes turns into a square block!"* —
     the ROM's `DRAW_BRAIN_IN_PROGGING_STATE` ($1DAF) does **two** blits: it fills the
     brain's rectangle with colour `$BB` (slot 11) **and then draws the brain's own
     picture on top** (`JMP $D018`). §46/§47 read only the first blit, so the port drew
     the bare block. The block is a **backdrop** — the brain now appears as a slot-11
     card with the brain on it, as the arcade's does.
  2. *"the vertical explosion works sometimes, but doesn't last very long"* — the fan's
     **unit** was wrong for the vertical-shot engine: §71 counted it in byte columns
     (2 px), but `RRHX4`'s `WRITE` walks the picture's **pixels** (`ASLA` "DOUBLE FOR
     PIXEL WIDTH", `DECA`). At twice the arcade's rate the fan left the playfield by
     its third frame and showed as a sparse comb. It now spans `x21..x99` instead of
     `x0..x245` at the same moment, keeps 7-8 of its 8 strips on screen to the last
     frame, and its first frame reconstitutes the sprite exactly (`x50..x57`).
     **A measured check, not a guess:** a throwaway dump (deleted before commit) printed
     the visible strips for both engines at every split and position; the lifetime was
     re-derived too (`RRS22`'s `TIMER == 2` gate is ONE video field — `IRQV` counts
     twice per field — so 15 frames ≈ 0.30 s is right and unchanged).
- **THE EXPLOSION FAN IS MIRRORED NOW (notes §73) — your "not mirrored" report.**
  *"one side of the explosion is not mirrored on the other side … the half going UP is
  bigger than the half going DOWN, and … going LEFT is bigger than … RIGHT"*. The port was
  anchoring the fan at the **hit point**, and a laser only just reaches its target when it
  strikes, so the hit is always at the sprite's **near edge** — the up (or left) half got
  nearly all the strips and reached ~20 px while the other reached ~1 px. The ROM has the
  other path for exactly this case: **`NWCENT`** ("NO GOOD") uses the picture's **MIDDLE**,
  so the two halves are equal by construction. `Explosion.Start` now takes the middle for
  every kill. The zombie-strips at frame 0 still reconstitute the sprite exactly, and the
  **appears** always used this centre path (which is why a wave's materialisation never
  looked wrong). New tests pin it from both axes: `reachUp == reachDown`,
  `reachLeft == reachRight`.
- **…AND THE DIAGONAL FAN IS A MIRRORED CHEVRON NOW (notes §74) — your "still lop-sided".**
  §73 fixed the *reach*; what was left was the **lean**. The explosion has **three** engines
  and I had only ever read two: `RRX7` (rows), `RRHX4` (columns) and **`RRDX2` (diagonals)**.
  `RRDX2` places the strips from `XCENT − YOFF*XSIZE` and adds `XSIZE` per strip — so a
  strip's sideways shift is `(i − YOF) * XSIZE`, measured from the fan's **fixed point**, and
  the rows above it lean one way while the rows below lean the other. The port was shifting
  by `i * drift`, shearing the whole fan to one side; with the clip, the strips at one end
  left the playfield and were dropped, so half the burst vanished. **Straight shots are
  unchanged** (their slope is 0) and the frame-0 reconstruction is untouched.
- **THE FAN WAS BEING DRAWN AT HALF SIZE — and you confirmed the fix ("That worked!", notes §75).**
  `Explosion.Draw` divided the *texture* dimensions by `SpecScale`, but a texture is already in
  **art pixels** (`SpriteSet.CentredIn` is what scales it), so the fan spanned half the
  picture's rows and sampled every other one — while the anchor still came from the bounds, so
  `split` clamped to `extent−1`: five steps of reach above and **zero** below. Both §73 (the
  middle anchor) and §74 (the chevron) were right *in the model* and invisible on screen,
  because this unit error was discarding half the result before it was drawn. The fan now
  **draws the whole picture**, every row, centred where the art was — so expect explosions to
  look fuller than the last build.
- **HUMANS CAN NO LONGER SPAWN ON AN ELECTRODE (notes §77.1).** You were right — they were placed
  with a bare random point and no checks at all, and since a human won't step into a live
  electrode it was stuck there for the rest of the wave. Humans now use the same placement rule
  the electrodes and grunts get.
- **THE QUARKS' TANK DROP — I re-verified the whole algorithm and it matches the ROM** (the first
  countdown, the inter-drop roll, the re-roll after every drop, the 3-frame body, the wave's
  `TDPTIM` table and the 20-tank cap all line up). **One suspect left**, and it is the kind you
  reported: the ROM rolls the *number of tanks* from the wave's **enforcer** number (`ENFNUM`),
  while the port hands the quark the wave table's **tank** column — if that column is bigger, the
  quark drops proportionally more tanks. Notes §77.2 has the table and the next step.
- **Gates as of this state:** 0 warnings (Debug + Release), **247 tests (246 pass +
  1 skipped)**, 12 s launch smoke OK, `tools/verify-playfield.py` PASS, and the fifth gate
  `python tools/verify-fonts.py` PASS.
- **SOUND IS OFF BY DEFAULT (notes §68).** Author: *"The sound annoys me — can you disable
  it with a feature flag … So many beeps is annoying."* `Sound.Enabled` (in
  `Audio/Sound.cs`) is the master switch and now defaults to **false**; set it to `true`,
  or launch with `ROBOTRON2084_SOUND=1`, to hear it again. The stub beeper is the only
  sink we have (§36.2, blocked on you for the real note table), so nothing is lost — the
  sequencer, the ROM sound tables and their tests all still run.
- **AUTHOR PLAYTEST 2026-09-17: "the explosions are completely wrong and the grunts move
  fast too early" — both were my decode errors (notes §67).** The explosion is a
  **two-half SPLIT** at the collision (the disassembly's own header: the top half flies
  UP, the bottom half DOWN, each leaning its own way) — not the single downward fan §61
  built. The grunt speed-up's `×7/8` applies **only while it stays at or above the
  floor** (the port clamped down to the floor a kill early) and the ROM does **not**
  re-roll the survivors' pending countdowns (the port did, so every kill lurched the
  wave forward). Wave 1 now ramps 20→17→14→12→10 and stops.
- **THE PLAYER'S DEATH IS THE GOSPEL'S NOW (notes §66)** — it was a wall-clock 2-second
  placeholder drawing the player in its normal colours. RRX7's `PDTHV`: ten iterations of
  a SOLID-colour flash (`$99` = slot 9 for 2 frames, then a random `PDCTAB` colour — slots
  0/1/3/7 — for 6 frames), then the slot-12 fade where the DECAY colour process is killed
  off and `FF F6 AD A4 5B 52 09 00` is written into slot 12 a byte per 4 frames, ending
  with the player drawn black and erased. 129.6 port ticks. `DeathTimer.cs` is deleted; new
  `GamePalette.SuspendSlot`/`ResumeSlot` is the ROM's `KILL OFF DECAY`/`COLST`.
  **It cannot be seen yet: `PlayerInvincibleForTesting` is still ON.**
- **THE SHORT-DELAY SWEEP IS FINISHED (notes §65)** — the systemic `PortTicks()` truncation
  found in §52. The **grunt** body was running 20% fast (as were the prog and cruise
  missile, the spark's flicker and move interval, the brain's body and reprogram,
  the hulk's step, the electrode shrivel), and the **six palette colour processes**
  were counted in port ticks, so every colour cycle — the current player's score, the
  mini man, the posts, the wall — shimmered 20% too fast. All now run on ROM frames.
  **Expect the robots to feel slightly slower than the last build you played: that is
  the arcade's rate.**
- **SPHEROID + QUARK DEATH BURSTS (notes §64)** — they were the last enemies dying with the
  invented/generic strip explosion. Both use ONE ROM routine (the quark's `CIRKV` is
  `$1143: JMP $12FA`, i.e. the spheroid's `CIRKP` entered past its setup): the enemy's own
  pictures play as SOLID SILHOUETTES (spheroid in `$AA` = slot 10, the player-score slot;
  quark in `$DD` = slot 13) and then its "1000" picture appears down-right of the death
  spot. `P1KD` turned out to be a ROM constant pointing at the very "1000" art the port
  already ships for the rescue marker.
- **WAVE-START MATERIALISATION + the per-wave WALL/LASER-COLLIDE colours (notes §62/§63)**
  — while the author was away. (a) The robots no longer pop in: RRG23's `APPEAR` makes ONE
  appear record per FRAME, every FOURTH one with the horizontal column fan, anchored on the
  robot's own centre, while the robots are held OFF (`ROBOFF`) for the whole sequence — so
  an assembling robot neither acts nor draws itself until its chain converges. (b) `GTWCOL`
  has FOUR per-wave tables, not the two the port knew: `WALCOL` is the BORDER colour (the
  wave-1 border is ORANGE, not the port's cyan; wave 9's is BLACK), and `LASCOL` — RRF.ASM's
  "LASER WALL COLLIDE COLOR" — is the FLARE where a laser runs off the field (`LASDIE`),
  which the port never drew. Both wrap every 10 waves. Verified on screen.
- **EXPLOSIONS ARE THE GOSPEL'S NOW (notes §61, `e72b424`)** — the biggest item on the
  author's list, and the port had been wrong in KIND: one symmetric fan for every kill.
  RRX7's `EXSTV` is the dispatch: a diagonal shot fans the sprite's ROWS at 45 degrees
  (RRDX2), a pure vertical shot the ROWS with no lean (RRX7), a pure horizontal shot its
  COLUMNS (RRHX4); a non-laser kill is a row fan. The fan is anchored at the IMPACT (the
  laser/robot overlap centre — the ROM's `CENTMP`), the step is the ROM's own 16-bit
  accumulator (`$100` a frame: 15 draws, steps 2..16; the APPEAR runs backwards from
  `$1000` and converges), the pool is TEN records shared by explosions and appears, and
  strips outside the playfield are DROPPED, keeping the sprite's bottom rows.
  **§35.3 CORRECTED:** the player death is NOT a strip cascade — `PDEATH` is RRX7's
  `PDTHV` (the player drawn solid in $99/PDCTAB colours, then the DECAY process killed
  and the fade table written to slot 12) — so **that fade is the §33 death-fade
  mechanism**, still open with the author. Next explosion item: the wave-start APPEAR.
- **D-019: NO operator/service subsystem** (author: *"we do not need the service test or
  coin tests for this game ... we don't need self test code or coin counting etc."*) — no
  self-test/adjustment screens, no ROM/RAM/colour-RAM tests, no CMOS settings, no
  bookkeeping totals, no coin/free-play handling. START 1 / START 2 stay (they pick 1 or
  2 players). In `ledger.md` and in the DO-NOT-MODEL list above.
- **THE HUD IS NOW THE ARCADE'S (notes §58)** — the author asked to start here ("the
  score and lives display ... are not correct"). Decoded end to end from
  `DRAW_PLAYER_SCORES` ($DC13), `DRAW_LIVES_REMAINING` ($34E0) and the `$6291` string
  table: score at P1 col 21 / P2 col 85 on **row 14**, seven large-font digits with the
  ROM's leading-zero blanking (6 px blank vs a 7 px glyph) and the **last two digits
  always drawn** (a fresh game shows "00"); the CURRENT player's score in **slot 10 — a
  cycling slot** and an idle player's in slot 1; the spare men as the **6x8 mini man
  picture** (`MNPIC`, $3592/$3596) 8 px apart beside the score, capped at 7, with its own
  palette slots (its body is slot 11, so it shimmers); and the wave indicator at the
  **bottom** of the screen as "<n>  WAVE" (string 104). The old top-right "LEVEL n" is
  gone — in a 2P game that space belongs to player 2. **The port's previous layout
  (left-anchored score, full-size player sprites as life icons at the bottom-left) was
  never the arcade's.**
- **TWO-PLAYER MODE (notes §59)**: `1` starts a one-player game, `2` a two-player game
  (the arcade's START 1 / START 2; fire is kept as a 1P alias). `Level/GameSession` +
  `Level/PlayerSlot` hold each player's score, lives, wave and rescues, and the turn
  passes on a death while the other player has men (ROM `PLE1B`), with the ROM's
  "PLAYER n GAME OVER" pause and the "PLAYER n" turn announcement; a wave clear keeps
  the SAME player (the ROM never touches CURPLR there); both scores are offered to the
  high-score table at the end. `PlayerSlot.Input` is per-slot deliberately, so the
  SIMULTANEOUS mode the author wants later is a matter of plugging in a second input
  source and giving each player a field.
  **Caveat: the turn-passing paths cannot be playtested while
  `PlayerInvincibleForTesting` is ON** (a life can never end) — that switch is still the
  author-gated item, and the turn rules are covered by `GameSessionTests` until then.
- **FONT BUG FOUND AND FIXED (notes §60)** — the author looked at the new score digits
  and said "the font characters don't look correct". Every committed glyph PNG had the
  two pixels of each byte **swapped**: `tools/extract-fonts.py` wrote the LOW nibble to
  the LEFT pixel. All 546 PNGs regenerated, `tools/Robotron2084.SpriteExtractor` now skips font
  glyphs entirely, and `tools/verify-fonts.py` is the new guard (it re-decodes the ROM
  and compares every pixel of all 78 glyphs + 6 cycling variants each).
- **Open with the author:** playtest the new HUD (1P and 2P), the 2P turn flow (needs
  `PlayerInvincibleForTesting` OFF), and the font shapes.

### Session 2 (2026-09-16) — read this BEFORE the bullets below

- **Latest CODE commit `391befb` (with docs `f74691b` and this file's own commit on top).** Gates green: 0 warnings, **201 tests (200 pass + 1
  skipped)**, 12 s launch smoke OK, `tools/verify-playfield.py` PASS (~3% lit).
- **`docs/handoff-2026-09-16.md` was the read-first doc at the time** — the section-4
  addendum lists today's commits, section 5 has three new work items (B0 PortTicks
  sweep, B0b blocked tank art, B0c the open quark question) and section 7 has the three
  traps that cost time today. `docs/handoff-2026-09-13.md` is historical only.
- **Done since the bullets below were written** (all in `docs/arcade-fidelity-notes.md`
  §45–§52): electrode/post types are wave-dependent (§45); brains, progs and cruise
  missiles re-derived from the Gospel (§46); the blitter's COLOUR/REMAP modes decoded and
  a pixel shader built for the progs and posts (§47); the brain's BMUT reprogram
  animation implemented (§48); progs and cruise missiles are BLITTER objects, not
  sprites (§49); **every** enemy kill vector mapped — no enemy blinks when it dies, and
  "flashing X" in the spec means PALETTE CYCLING, not a visibility toggle, so five
  invented blink constants were deleted (§50); the quark's motion re-derived as a
  random-speed drift (§51, corrected in §52); the quark's body cadence was 17% fast and
  tanks now play their ROM **birth** sequence (§52). The tank's birth ART was then FOUND
  as well — "cannot be extracted" was a PARSER verdict (Pass B cannot read 6-byte
  animated descriptors), not missing data (§52, `99f5c00`). Finally the **spheroid and
  enforcer MOTION models are now the Gospel's** (§56): the spheroid accumulates a random
  acceleration and damps it by a 64th per body (so its speed is emergent), clamps at the
  walls instead of reflecting, and leaves by a sideways run at exactly 2 px/frame with no
  burst; the enforcer uses ENFNV's proportional approach (`v = 2 x offset`, so it crawls
  as it arrives) with both countdowns in BODIES and a 45-frame grow-up. Neither robot had
  a speed constant in the ROM, so `SpheroidSpeed` and the enforcer's step are deleted.
  **Then the PROG TRAIL was fixed from two more author reports (§57) — and the real
  fault was a RENDERING bug, not a decode.** `SpriteSet` binds its pixel shader with a
  bare `Passes[0].Apply()`, which is DEVICE state: with `SpriteSortMode.Immediate` the
  binding outlives the draw that made it, so the ghost card fill ran through
  `SolidRemap` in the previous silhouette's colour — black. `UsePassThrough()` now
  rebinds the pass-through pass before/after every non-remap draw. **The same leak is
  the cause of the earlier "the human that has been progged is solid black" report**
  (same helper): §53 was right that the colour pairs are correct, the renderer was
  wrong. The trail is also SEVEN ghosts now (was six — `PD` = 7 with `SPSIZE` = 31 puts
  the ring at byte offsets 17..29), each frozen in the pose it was born with.
- **Open with the author:** the quark's perceived speed (the port matches the Gospel and
  the unit is proven five ways — **do not re-litigate without new evidence**, §52); the
  spheroid's and enforcer's motion models (§56) and the fixed prog trail (§57 — worth
  also checking a brain reprogramming a human, which uses the same draw path); movement
  models can only be judged by PLAYING, never by a screenshot;
  `PlayerInvincibleForTesting`
  is still ON.

- **The 12-phase spec.txt rebuild: COMPLETE** (2026-09-05) — the game builds, runs,
  and passes its gates.
- **Arcade-fidelity ROM-port follow-up: COMPLETE through playtest round 13** as of the
  bullets below, which predate the session-2 block above (newest commit `74a5c3f`). Every entity's behaviour/tempo/spawn rule/collision/score is
  implemented and ROM-verified where the author flagged it; rounds logged in
  `docs/arcade-fidelity-notes.md` (progress (11)–§31).
- **Gates green: build 0 warnings; 201 tests (200 pass + 1 skipped); launch smoke OK;**
  **playfield render check OK (`tools/verify-playfield.py` — new §40 guard).**
- **`GameplayConstants.PlayerInvincibleForTesting` is STILL ON (temporary)** — flip it
  off when the author confirms gameplay, then un-skip the contact test (Next steps #2).
- Frills: spark flicker DONE (614d36a); **explosions (RRX7) DONE (§35)** — the dying
  sprite shatters into 16 horizontal strips that fan out over 16 ticks, biased by the
  killing laser's direction (ROM: 7 × 242-byte slots, $BA per-strip offset grows per
  frame; see notes §35 — **fan MAGNITUDE "fixed" 2026-09-16 (`a070290`) but that
  model was then RETRACTED — see notes §35.1-§35.5.** The authoritative decode is
  §35.5 (Gospel: `ref/original-source/RRDX2.ASM`, `RDXORG $4680`): the draw loop's
  `ADDD XSIZE` reads the 16-bit word `(XSIZE, YSIZE_high)`, so one step advances
  BOTH axes — a deliberate 45° diagonal, not the straight-down fan the port draws.
  `EXSTZ` = start an explosion (rows diverge), `APSTZ` = start an appear (rows
  converge) — so `$46E6` is an APPEAR and the player-death cascade is ~12 APPEAR
  records, not explosions. Straight shots use RRX7's struct (no XSIZE) = a
  vertical row-spread. The fan is impact-anchored and rows are DROPPED by four
  clip passes (YMAX 234, YMIN 24, XMAX $8F, XMIN 7). Work order in
  `docs/handoff-2026-09-16.md` B1); colour-cycle shader BUILT, wired & TICKED (M4 — unrolled .fx, ps_3_0, six
  named Live10..15 uniforms; author go-ahead 2026-09-16) and the "only the wall
  renders" regression it introduced is **FIXED (notes §40)**: the effect had
  declared its own vertex shader, which replaced SpriteBatch's for the rest of
  the batch and performed no projection, so every entity (and even the
  effect-less HUD text and life icons) fell outside the clip volume. The pass
  is now **pixel-shader only**, which leaves SpriteBatch's own sprite VS bound
  and preserves pixel-perfect rendering. **Verified on screen** via
  `tools/screenshot-map.py` + a driven SPACE press: entities, electrodes, the
  player, "LEVEL 1" and the life icons all draw, in live (cycling) palette
  colours. **If a custom VS is ever needed, the draw must move to
  `SpriteBatch.Begin(effect: ...)`.** A playtest by the author is the one
  outstanding check; font glyphs drawn
  in cycling slots use marker-baked variants through the same effect —
  blitter-remap semantics (notes §39);
  red screen BLOCKED on author's answer to the §33 question (which mechanism:
  full-screen flash vs per-wave wall slot vs slot-12 death fade). Frills session 2
  (notes §36) researched the remaining frills: **score font — UNBLOCKED & DONE
  (notes §38)** (the author's sprite-editor offsets pin the glyph ROM source:
  large font @0xEC93, small @0xEA2B, same 4bpp format as sprites; all 78 glyph
  PNGs + 468 cycling-slot marker variants regenerated from the ROM and the
  HUD now draws the real arcade score font — large digits, 7-px advance,
  leading zeros suppressed, slot-1 blue; cycling variants for the demo-screen
  text, notes §39)
  and **sounds**
  (single-voice priority sequencer, $D3C7; 29 call sites decoded; the
  note→frequency map is sound-board hardware, not in the CPU ROM). Optional
  checks done: hulk tempo (already ROM-derived, no action), tank shells +
  electrode placement (documented; shell-speed + electrode-model questions
  parked to author). Remaining unblocked: marquee (needs author asset).
- **Sound engine DONE with flagged stub (notes §37)**: `Audio/SoundEngine.cs`
  (line-for-line port of the $D3C7/$D3E0/$D3B6 sequencer — priority
  preemption, (dur,len,note) entries, one tick ≈ one vblank),
  `Audio/SoundTables.cs` (every decoded ROM table with its address),
  `Audio/MonoGameSoundSink.cs` (8-bit square waves; **STUB scale** 110×2^(n/12)
  Hz — the real note table is sound-board hardware → BLOCKED on author), wired
  into laser fire / robot death / player death / shell fire / shell bounce /
  brain spawn / bonus life. 171 tests (170 pass + 1 skipped).

## ROM folder locations
- **Source (verified blue-label set):** `E:\roms\MAME ALL ROMS - DO NOT DELETE\robotron\`
  - 12 game ROMs (4KB each): `2084_rom_1b_3005-13.e4` … `2084_rom_12b_3005-24.e7`
    (label = ROM number + board socket: .e4/.c4/.a4 = board positions E4/C4/A4, etc.)
  - 2 decoder PROMs (512B): `decoder_rom_4.3g` (universal horizontal, P/N A-5342-09694),
    `decoder_rom_6.3c` (universal vertical, P/N A-5342-09821)
  - Subsets: `robotron12/`, `robotrontd/`, `robotronun/` (clone ROMs — do not use for our build)
  - **All 12 game ROMs' CRC32+SHA1 verified against MAME master (2026-08-30) → confirmed solid blue label.**
- **Repo (byte-level extraction authority):** `ref/rom/robotron64k.bin` — 64KB image, 12 ROMs at their
  CPU offsets, $09000-$0CFFF (CPU $9000-$CFFF) zeroed. In the working tree (gitignored —
  `ref/` is reference-only per D-1, author directive 2026-09-05; NOT committed, deliberately).
- **Original source:** `ref/original-source/` (28 .ASM modules @ da11ac0).
- **Disassembly:** `asm/robomame.asm` (user's annotated 64K listing; 34-byte delta vs verified ROM — see live thread).

## Memory layout (REFERENCE for extraction — NOT to be emulated)
Main-CPU 64K address space (MAME `williams_b1` → `main_map_blitter`; user's RRF.ASM equates agree):

| CPU range | Contents | Port relevance |
|---|---|---|
| $0000–$8FFF | ROM1–9 (36K) when switch=ROM; **48K RAM (video + main) when switch=RAM** | read code/data only |
| $9000–$BFFF | RAM (always) — game state; base-page RAM $9800 | RAM layout docs (disasm lists it) |
| $C000–$C00F | palette RAM (CRAM), 16×4-bit, write-only | palette concept (see screen layout) |
| $C804–$C807 | PIA-A (user: PIA2) — keyboard/panel | ignore (input in MonoGame) |
| $C80C–$C80F | PIA-B (user: PIA0) — panel; port B $C80E = sound tokens | ignore (D-003) |
| $C900 | ROM/RAM select (RWCNTL) | ignore |
| $CA00–$CA07 | blitter (DMACTL/CON/ORG/DES/SIZ) | ignore |
| $CB00 | vertical beam counter (read) | ignore (D-015) |
| $CBFF | watchdog (write) | ignore |
| $CC00–$CFFF | CMOS battery-backed NVRAM (BCD, 4-bit writes, checksum $CC8C) | **functionality: persisted credits/settings** |
| $D000–$FFFF | ROM10–12 (12K), always ROM | read data only |

- RAM model: MAME uses one 48K block (`m_videoram`) at $0000–$BFFF. Layout (user-confirmed):
  - **$0000–$97FF: screen RAM (38K)** — 304×256 pair-major 4bpp = 2 px/byte, **256 bytes per
    2-pixel column**, 152 columns = **exactly 38,912 B (38K)**
  - **$9800+: game state** (palette copy $9800–$980F, entity lists, credits, …)
- Known RAM addresses (from disasm annotations — resolve against DP=$98 where `_d`): base-page RAM
  $9800–$980F (palette copy), entity list pointers $9811–$9823, task list $9815, task alloc $D1E3,
  credits $984F–$9851, player object ~$985A, `num_players` $9840 (direct $40).
- **Sound CPU (separate 64K — out of scope):** MC6808 @ 3.579545 MHz (÷4 → ≈894.886 kHz),
  `video_sound_rom_3_std_767.ic12` @ $F000 (4K).
- **PROMs (separate 4K — not needed):** the two decoder PROMs above.
- **Clocks:** master 12 MHz; 6809E = 12 MHz / 3 / 4 = **1.0 MHz**. Game logic tick = 50 fps (user RE).
  MAME raster: 8 MHz pixel clock, 512×260, visible 6..298 × 7..247 — reference only.

## Screen layout (game functionality — DO model the look)
- **304 × 256 pixels, 16 colours, 4 bits/pixel** (user's hardware RE — authoritative, D-004;
  corrected from 255 on 2026-08-30).
  MAME's raw geometry (293×241 visible in 512×260) is an emulator approximation — ignore.
- The **16-colour palette is a game feature** — keep it. The 4bpp storage format is not:
  the port can render into a 304×256 texture using the 16-colour palette (SpriteBatch/tiles),
  no pair-major packing (D-005).
- **Palette chain (RESOLVED — full details in `ref/palette-notes.md`):** pixel nibble → ROM default
  16-colour palette at **$DA51** (`00 07 17 C7 1F 3F 38 C0 A4 FF 38 17 CC 81 81 07`, byte-verified
  against the ripper's "Robotron @da51" table) → copied to RAM **$9800** at startup (code $D795)
  → $9800 drives the colour hardware ($C000) → **analog resistor network** (NOT the decoder PROMs):
  8-bit value = 3-bit R (1200/560/330Ω) + 3-bit G (same) + 2-bit B (560/330Ω) → monitor. MAME models
  it in `williams_state::palette_init` (`src/mame/williams/williams_v.cpp` @340). **T-008:** port that
  → 256-entry base palette constants; 16-slot RAM palette (mutable — the game rewrites it for
  colour-cycling/red-screen effects).
- Screen RAM: **$0000–$97FF** (38K, user-confirmed) — pair-major: each byte = 2 px side-by-side,
  **256-byte vertical 2-px columns, 152 columns**; incrementing the 256-byte page bit (bit 8 of the
  address) moves the view one column (2 px) right — user-confirmed 2026-08-30. Historical context
  only (port renders a 304×256 texture, no pair packing, D-005).
- Beam/vertical counter: not modelled (D-015).
- 50 fps pacing; original per-frame speeds → px/s via ×50 (D-012, `Speeds.cs`).
- Player object coordinate ranges: **x 7..140, y 24..223** (object coords → pixels still open, Q-001).
- Text: message strings live in ROM (e.g. "…IN YOUR PATH" @ ~$83A0), phrases via RRET.ASM table,
  text colour is a script action; font glyphs in ROM (big ASCII font).

## The verified ROM + live thread (34-byte discrepancy)
- Cross-check of `asm/robomame.asm` (46,160 uniquely listed ROM bytes) vs verified image:
  **34 mismatches in 8 small local regions — 99.93% match** → the disassembly targets the blue label.
- Pattern: local byte-shifts (disasm byte N = ROM byte N±k in a few-byte window), e.g.
  0x7904–0x7907 ROM `8E 79 75 10` vs disasm `10 8E 79 75`.
- **Regions:** `115B-115D, 135F, 2C4A, 41F0-41F3, 4D1C-4D1F, 7904-7907, 8392+83A1-83AD, 8411, E316-E317`
- **Rule:** use the verified ROM image as byte-level authority; near those 8 regions re-derive
  addresses from the image (annotations may be off by 1–4 bytes).
- Open question for the user: *hand edits in the disasm, or a dump quirk?* (one question, not a blocker)

## Disassembly coverage (extraction aid)
- ROM: 46,160 bytes listed; unlisted ~2.9KB (read from image):
  `07C7-07D4, 1174-117C, 1FCC-1FFB, 28DA-28FD, 305C-3070, 3237-3278, 382B-3835, 41E6-41EF,
   41F4-420D, 4CF1-4D0F, 5CF9-5D47, 6395-6934(1440B), 6F67-6F98, 6FD5-7088, 7A08-7A1B,
   7B5A-7B6F, 7B72-7B83, 7B86-7B8F, 80F0-80FD, 8870-88BE, D4A8-D4FB, DE8A-DEDD, E194-E1E2,
   E46C-E589, F7F0-F887, FFD7-FFEF`
- $9000–$CFFF (CPU): fully listed in the disasm (16,384/16,384) = RAM layout documentation
  (initial values + semantics).

## Facts settled this session
- **DP register = $98** for main game code (base-page RAM at $9800, `SETDP RAM>>8` in RRF.ASM).
  Disasm header `_d` EQUs are **direct-page offsets, not absolute addresses**
  (`credits_d $0051` → $9851, `num_players_d $0040` → $9840). Port does not model DP.
- **Palette:** $DA51 ROM default → $9800 RAM (runtime source) — user-confirmed + code-verified.
  Full colour construction: pixel nibble → 16-entry RAM palette (8-bit values) → 256-entry
  **resistor-network** palette (3/3/2 bits: R/G taps 1200/560/330Ω, B taps 560/330Ω) → analog RGB.
  The 7641-5 decoder PROMs are decoder timing, **not** colour. $DA51 bytes verified byte-identical to
  the ripper's built-in "Robotron @da51" palette. → **`ref/palette-notes.md`** (MAME code, ripper
  snippets, the 16 default colours with approx RGB, port plan).
- **Screen = 304 × 256** (user-confirmed 2026-08-30, correcting the earlier 255). Explains the
  pair-major layout: each 2-px column is exactly a 256-byte block, so carry into bit 8 of the address
  moves a pixel column along.
- **Sprite storage format (T-007) — VERIFIED:** entry = 4 bytes **[width][height][ptr_hi][ptr_lo]**
  (width = bytes/row, 2 px/byte; height = pixels; pointer big-endian to first frame data). Entries
  sit in tables of consecutive 4-byte entries; frames contiguous, pitch = w×h bytes. All 17 known
  entries + every frame pitch verified against the ROM image (skull 12×11 @$043B, 5-frame 12×5
  table @$0485, mommies 8×14, daddies 10×13, mikeys 6×11, …) → ALL OK. → `ref/palette-notes.md`.
- **Credits:** runtime `total_credits` = **$9851** (direct $51); **persisted in CMOS $CD00** (BCD,
  2 bytes, byte 0 = high nibble) — user-confirmed + code-verified ($2729). Also `paid_credits` $CD14,
  `credits_played` $CD2C, `bonus_credit_counter` $984F, `units_required_for_credit_counter` $9850;
  unit settings CMOS: $CC0C (units for credit), $CC0E (units for bonus credit), $CC10 (min units for
  any credit) — all BCD.
- **Waves (ref/robowaves.md, seanriddle.com):** wave setup routine **$2B7C** (unique data for waves
  1–40, then repeats 21–40); enemy counts table **$2E24** (Grunts 1–40, then Electrodes, Mommies, …);
  ~12 other params table **$2C12** (9 decrease with wave, 3 increase; modified by difficulty).
  Wave = 8-bit, wraps after 255 (shown 55); display is 2 decimal digits (100 shown as 0).
  Full 40-wave count table captured in the repo.
- **Partial-blit fx (deferred, D-015):** explosions ≈1 row/frame reveal, 16-frame life (→ 50 rows/s,
  0.32 s, fire-and-forget); appearances ≈½ row/frame (→ 25 rows/s, tracks its object). Mechanism
  details in plan §2b. First release: instant sprites; Phase 3: `RevealEffect` (SpriteBatch
  source-rect clip).
- **MAME set = blue label:** `robotron` = Release 5 solid blue (verified). Other sets: `robotronyo`
  (R4 yellow), `robotronr3` (R3 censored proto), `robotron87` (1987 "shot in the corner" fix, R6),
  `robotron12` (2012 "wave 201 start" hack), `robotrontd` (2015 tie-die V2). Same 3005-13..24 labels
  exist on yellow/red with **different data** — do not mix (see ref/mame-notes.md).

## File map
```
C:/Users/scott/source/repos/Robotron2084/        (git repo, branch main)
  plan.md            original rebuild plan (phases, mechanism mapping, §2b partial blits)
  ledger.md          original RE decision log (D-001…D-018, Q-001…Q-005, T-001…T-032) — historical
  rebuild-ledger.md  rebuild + arcade-fidelity checkpoint log (every commit, gates, next step)
  status.md          ← this file
  docs/handoff-2026-09-13.md      current session handoff (state, playtest checklists, constants)
  docs/arcade-fidelity-notes.md   master ROM-vs-port research log (resume: after §31)
  .gitignore
  asm/robomame.asm   user's annotated 64K disassembly (blue label; 34-byte delta — see above)
  ref/original-source/   28 .ASM modules — primary behaviour reference
  ref/mame-notes.md      MAME driver notes (versions, ROM layout + hashes, memory map, clocks)
  ref/robowaves.md       40-wave enemy tables + $2B7C/$2E24/$2C12 notes (seanriddle.com)
  ref/palette-notes.md   colour chain (resistor network), MAME palette_init, 16 default colours,
                         sprite storage format (4-byte header, Linear layout)
  ref/rom/robotron64k.bin  64KB verified image — byte-level authority (gitignored per D-1)
  spec.txt           BANNED (D-007)

E:\roms\MAME ALL ROMS - DO NOT DELETE\robotron    verified blue-label ROMs + decoder PROMs (source)

C:\Users\scott\source\repos\WmsGfxSpriteRipper    Sean Riddle's Williams sprite ripper (MFC C++);
    Form1.h @787 built-in palettes ("Robotron @da51" verified vs ROM), @871-901 4-bit RGB conversion

/tmp/romtool/        scratch C# tool (hash verify, 64K build, disasm cross-check, wave parse)
                     (/tmp = C:/Users/scott/AppData/Local/Temp)
/tmp/williams.cpp    MAME driver scratch copy (mamedev/mame @ master)
```

- **THE TUNNEL'S BARS ARE ITS PALETTE — the ROM's colour-cycling RAMP (notes §86).**
  Author: *"Its not the colours at fault, its the size of the bars making up the tunnel -
  they looked a bit slim."* **Measured, not eyeballed:** the arcade reference's centre column
  is **40 bright / 39 dark runs — 4.32 ROWS bright against 0.86 dark** (bars of five rows with a
  one-row seam, three to a colour cycle); the port drew fifteen ONE-ROW stripes with no dark runs
  at all. The ring geometry was not at fault (§85's one-ROM-pixel edges and tiling rows stand) —
  **the walk leaves one palette slot per ROW**, so the bar structure is the PALETTE's, and the
  arcade's slots hold a RAMP with **three of the fifteen blacked out**. The tables are in the
  walker's own ROM block ($576D: twelve ramp descriptors + data): `$59B1` picks a ramp and a
  window at random, `$59D0` writes fifteen consecutive values into slots 1-15, blacks `1+A`,
  `6+A`, `11+A` with `A` walking 4,3,2,1,0, and slides the window one value a pass. New
  `Rendering/TunnelPalette.cs` (generated from the ROM's tables) + `WaveClearState` wiring
  (colour processes suspended while the ramp owns the palette, `CRTAB` restored after). **The port
  now measures 38 bright / 38 dark runs at 3.96 / 1.57 rows — the arcade's bar structure.**
  **§85.2's "just a colour-shifted photo" verdict is CORRECTED:** it compared only the bright
  pixels' hue mix and threw away the run structure that carried the answer.

- **THE PROG'S STEP IS 2 COLUMNS, AND THE QUARK'S FIRST TANK COUNTS ANIMATION CYCLES
  (notes §87).** Author: *"Fix the prog movement, the quark birth speed."* (a) `PRGAL/PRGAR`'s
  ±2 delta is added to `OX16` — a `column*256 + row` SCREEN ADDRESS — so it moves two COLUMNS
  (4 px) a body, and the vertical tables' ±4 ROWS give the same 4 px: the port stepped 2 spec px
  (half speed, the reported "horizontal movement seems a little slow") and read the column as a
  pixel. The aim offsets and wrap margin are columns too (±28 columns = ±56 px). (b) The quark's
  `DEC PD2,U` sits on the WRAP branch of its idle animation, so the first tank is due 1..TDPTIM
  cycles of SIX BODIES: measured, the first drop went from **0-47 ticks to 139-379 ticks** while
  the drop-phase cadence was already right. §77.2's "tank column" suspicion is cleared.
  **Flagged:** RRS22's SLEEP dispatcher (`DEC PTIME,U / BNE`) makes `NAP n` wake every n passes,
  contradicting §83's two-frames-per-pass for the tunnel; one unit is wrong for every
  task-driven body and it needs the same MAME measurement.

- **THE FAMILY WALKS FROM THE FIRST MOMENT OF A WAVE, AND THEY STAY OFF THE POSTS
  (notes §88).** Author: *"At the start of the level, the family members wait too long before
  they start moving. Also can you check if they should spawn on top of electrodes? I don't think
  they should."* The ROM creates the family BEFORE the robots assemble, writes the stagger
  (`SEED&7+1`) straight into the process timer so the wake-up IS the first step, and `HUMAN` is
  the one robot routine with **no STATUS check** — the port held them behind `RobotsFrozen` (the
  2 s grace) plus an extra step period (~2.4 s of standing). Fixed, with the corollary that no
  brain or hulk may touch a human while the robots are held (the ROM's collision process is
  created immediately before `CLR STATUS`). The electrodes: the ROM's own placement is a bare
  `RANDXY`, so the arcade CAN leave a human stuck inside a post — the port's rule against it is a
  **deliberate deviation at the author's request** (the second, after the human walk period), now
  documented as one and made airtight: the last-resort placement scan used to stride by the whole
  entity size and then fall through to an UNCHECKED random point. Two new tests cover six levels
  × 120 seeds.

- **SESSION 3 WRAP-UP — read this first (notes §89).** The day's traps in the order they bit
  (a header is a lead not evidence; a hit is not a centre; textures are ART px and bounds are
  PORT px; an effect owns its palette and tables; an accumulating effect must accumulate; map
  geometry onto the real 640x400 screen; thickness is mapping; compare reference STRUCTURE not
  hue mix; a ROM coordinate's X byte is a COLUMN; a countdown can be gated on an animation
  wrap; a gate is per ROUTINE; an unchecked fallback breaks its caller), **the port's exactly
  TWO deliberate deviations** (the human walk period 16 vs `NAP 8`; humans never spawning on an
  electrode), and the open questions (the task-pass unit — needs a MAME measurement; the scoring
  report's laser-hit question; A8 the progging brain's pose; §72.6's `2W−1`; the tunnel's
  `PassFifths`). End-of-session gates: 0 warnings both configurations, **266 tests, 0 failed,
  1 skipped**, smoke OK, both render gates PASS.

## Next steps (priority order, 2026-09-17)

0. **Session-3 carry-over — what is actually left (the rest of this list is history):**
   the ONE open algorithmic question is **what a task pass is worth** (notes §87.4/A9: `NAP n`
   wakes on the n-th pass per RRS22's `SLEEP`, but §83 needed two frames per pass for the
   tunnel's ~2 s — it decides the body length of every task-driven object and needs a MAME
   measurement, not a guess). Then **simultaneous two-player** (the author's stated wish;
   `PlayerSlot.Input` is already per-slot and nothing but `SwitchToPlayerWithMen` assumes
   alternation). **DONE since this list was written:** the spheroid bubble burst + the quark's
   `CIRKV` burst (§64), the whole wave-complete tunnel (§79-§86), the prog's step and the
   quark's drop timer (§87), the family's start of wave (§88), the prog's death — the
   `PGXPIC` + `EXST` strip explosion plus the corrupt `ProgBurst` art (§90) — and the
   spheroid's picture chain (§91) — and **A10, DONE (notes §93)**: the five generic-mover
   entities (spheroid, enforcer, quark, spark, tank shell) now integrate their velocity once
   per ROM FRAME on a sixths accumulator with raw per-frame velocities; the sweep also caught
   ENFNV's `ASLB/ROLA` as a signed HALVE (the enforcer had been 4x fast) and measured the
   spheroid's escape at the ROM's `CIRC3` `$100` = 0.25 col/frame (the "±1 column/frame"
   wording in the §91 bullet above is superseded) — and **the title screen +
   attract demo, DONE (notes §94, author's priority this session)**: the ROM's
   title ("ROBOTRON 2084" / "SAVE THE LAST HUMAN FAMILY" over the $CC wall with
   the score and men) and a real 1P game the machine plays itself after 12 s
   idle, driven by the labelled-placeholder `DemoPlayerInputSource` (the
   arcade's real AI is the OS ROM's ATRSW2 writer — undecodable from what we
   have), with wave clears through the tunnel and any human input back to the
   title. **The author playtested that build: "i expected a proper demo mode"** —
   the arcade plays a SCRIPTED STORYLINE first, and notes §95 now decodes it
   completely (build = handoff work table **B28**, pending): the story text
   crawl with the hero, the family, 14 grunts, the hulk, the spheroid scene
   with the brain reprogramming MUMMY, the score posts, then the phony game.
   **TWO OPEN QUESTIONS remain, parked in the
   handoff's work table and detailed in notes §91.3:** (**A11**, needs a MAME measurement) the spheroid's drop-countdown re-arm is decremented again
   in the same body by the ROM, and a countdown that reaches 0 becomes `$FF` (a ~2-minute stall);
   (**A12**, needs a measurement) the escape's exit columns are the port's own mapping and
   interact with A9. The ROM's colour
   processes **are** modelled — `Rendering/PaletteAnimator.cs` drives slots 10-15, and §86
   suspends and resumes them while the tunnel's ramp owns the palette.
1. **BUILD THE STORYLINE MOVIE (B28, notes §95) — the author's call on the first
   demo: "i expected a proper demo mode".** Follow §95.9: embed the HISTO and
   object-script bytes verbatim from the ROM, write the two interpreters, render
   the movie between the title's 12 s idle and the §94 demo game, extract the
   missing sprites (POINTS/SKULLV/POSTS/SQUARE + verify CRUSM/YOU), resolve the
   §95.10 open items as they come up, keep all six gates green. Then **the author
   playtest**: watch the full movie (mummy, daddy, mikey, grunts, hulk, brain,
   posts) and confirm it reads like the arcade. (The earlier playtest of the
   partial attract is DONE: title OK, demo OK, but not "a proper demo mode".)
   Then the rest:
   the tunnel (its bars,
   its 2-second pace, and the fact that it now runs over a colour-cycling ramp palette — the
   colours sweep through the wheel), the progs walking **twice as fast horizontally as the last
   build**, quarks whose first tank now arrives 2-6 s after they appear rather than instantly,
   and a family that starts walking the moment a wave starts (and never stands on an electrode).
   **Shooting a prog now shatters the 12×16 PHONY CARD in the ordinary strip explosion (§90)**
   instead of flashing a 20-tick blob — and the card's art itself was noise before this build.
   **A spheroid that has dropped its last enforcer now pulses at the arcade's rate while it runs
   for the exit, and its idle pulse reaches the medium ring again (§91).**
   Older items still worth a look: the materialisation (§62/§63), wave 9's invisible border
   (faithful — slot 0), and the explosions' shot-direction shatter (notes §35).
2. **Flip `GameplayConstants.PlayerInvincibleForTesting` to `false`** once gameplay is
   confirmed; un-skip `PlayerWalksIntoElectrode_BothStartDying`
   (`tests/Robotron2084.Tests/Level/PlayFieldCollisionTests.cs`) and update
   `PlayerInvincibilityTests` (it asserts the flag is on).
3. **Frills (author: last)** — DONE: spark flicker (SPKP0..3, 614d36a), explosions
   (RRX7, §35), **score font (§38)** — real ROM glyphs extracted (author's
   sprite-editor offsets; tools/extract-fonts.py) and wired into the HUD.
   Researched in session 2 (notes §36), now **BLOCKED on author**:
   - **Sounds: engine DONE with a flagged stub (notes §37)** — sequencer + event
     wiring built and wired (laser / robot death / player death / shell fire /
     shell bounce / brain spawn / bonus life); 171 tests green. The note→
     frequency + waveform map is sound-board hardware (not in the CPU ROM). Need
     author: the note table (or a recording to match by ear) to replace the stub
     scale in `MonoGameSoundSink.StubFrequency`.
   - **Red screen** (RRFRED) — still BLOCKED on the §33 question.
   - **Marquee** — needs an author asset.
   Colour-cycle shader built & wired (M4) — TICKED with the author's go-ahead
   (2026-09-16); font glyphs in cycling slots now draw through the same
   effect (notes §39). The M4 regression that hid every sprite is FIXED
   (notes §40 — the effect no longer declares a vertex shader; it must stay
   pixel-shader-only, or the draw must move to `SpriteBatch.Begin(effect:)`).
4. Optional ROM checks (never flagged by the author): hulk tempo — DONE (already
   ROM-derived, no action). Tank-shell speed + electrode placement — researched
   (notes §36.3/36.4); both parked behind the author (shell: constant vs
   accuracy-table scaling; electrode: player-distance vs per-wave safe-rectangle).

## Tool working notes
- Disasm parser rule that works: a byte = **full whitespace-delimited field of exactly two hex digits**
  (followed by space/EOL). NEVER consume hex-looking runs inside mnemonics ("ADDD" contains AD+DD —
  that bug caused a false 1,649-mismatch count; the true count is 34).
- ROM hole in the 64K image: $9000–$CFFF (16K) zeroed. RAM initial values = disasm listing of that range.
- CRC32 = standard (poly 0xEDB88320 reflected, init/fin xor 0xFFFFFFFF) — matches MAME.
- Bash `/tmp` = `C:/Users/scott/AppData/Local/Temp` (C# needs the Windows path).

## CODE-REVIEW REMEDIATION (2026-09-24) — where it stands

The author wrote `docs/code-review-issues.md` (~120 items, sections A-K plus J for their own decisions) and
said: *"Ignore C06 and C07 - do the rest, as long as it keeps the game arcade faithful"* (C06/C07 are really
J01/J02). **60 items are committed**, one per commit with the item ID, Debug + Release + the test exe run
after every one (485 tests, 0 failed, 0 skipped; 0 warnings). See **notes §122** for the full account and
**ledger D-027** for the decision.

- **Landed:** A01-A03 · B01-B33 · C01-C05, C08-C13 · D01, D05-D12 · E10 · G05, G12, G16, G18 · H01, H02, H07
  · I05 · K01 (stage 1) · K02.
- **New code:** `Core/ArcadeClock` (the port's clock unit: 5 units a port tick, 6 a ROM frame — the single
  definition), `ScreenSize.ArcadePixels`/`ScreenSize.Columns` (with `ArcadePixelsPerColumn` moved to `Core`),
  `tools/lint-conventions.ps1` (the one-type-per-file and clock-literal scans; exits non-zero on a hit).
- **Waiting on the author:** **A04** — the laser-wall flare dithers in 2-row bands while its comment says one
  row (code untouched); **D03** waits on that answer. **A05** — START 1/START 2 read pad 1 whichever player is
  playing, while fire reads the player's own pad (possibly intended). **K01 stage 2** — with
  `<GenerateDocumentationFile>` on, CS1591 reports **419** public members with no summary, over the item's
  "more than about 150 → stop and report" threshold, so none were written and the flag stays OFF (the build
  must stay green). **C06/C07** are J01/J02.
- **Still open:** D02-D04 · E01-E09, E11, E12 · F01-F05 (F03 waits on J12, F05 on J03) · G01-G04, G06-G11,
  G13-G15, G17, G19-G21 · H03-H06, H08-H10 · I01-I04. Each has its own instructions in the work list; the
  suggested order there is D, G, H, E, I, then F.

**A01 matters for a playtest:** the tank's tread used to advance on every tick as well as every beat (twice
`TANK3`'s rate, and it advanced while frozen or being born). It now advances on a beat only — that is a
visible change to the tank.

## THE MIKEY BUG, REPRODUCED (2026-09-26) — notes §125, ledger D-028

The author asked for the arcade's known bug: *"On the very first brain wave, all of the brains should go for
mikey - that's a known bug in the arcade and one I want to see reproduced."* It is in, and it is the ROM's own
mechanism rather than a special case:

- A brain's target is a **family-list slot**, not a person. `BEGIN_WAVE` creates the brains before the family,
  and a brain picks its target as it is created — so every brain of a wave leaves holding slot 0, and slot 0 is
  Mikey (`HUMSTV` spawns the kids first). Wave 5 is 15 brains and one Mikey, so the whole wave piles onto her.
- The brains keep that slot until it empties (progged, rescued or killed), then re-search the nearest member;
  with no family left they go for the player.
- The brain's catch test now runs against its OWN target, as `BRNL1`'s tail does.
- Two decode corrections came with it: the target distance is the ROM's |Δcolumn| + |Δrow| (the port used
  port-pixel Manhattan) and a tie goes to the later list entry.
- **Both a behaviour change and a deliberate one:** the port used to chase the nearest human, which never
  showed the bug. On a brain wave the brains now converge on Mikey — expect to see the pile-up on wave 5.
- **Open question for the author:** the same routine's X dead zone and catch reach are in those same column
  units in the ROM (±2 columns = 4 px; ±3 columns = 6 px on X) where the port has ±2 px and ±3 px. They were
  left alone because the port's pair is self-consistent and moving only one would stop the brain ever
  catching; say the word and both move together.
- Tests: `WaveFive_EveryBrainStartsOnMikeysFamilySlot`, `Brains_AllChaseMikey_EvenWhenAnotherFamilyMemberIsNearer`,
  `Brains_TargetTheNearestMember_OnceMikeysSlotIsFree` (**509 tests, 0 failed, 0 skipped**; Debug + Release 0
  warnings; 12 s launch smoke green).

## CLOSED 2026-12-28 (notes §129.1): the sound sequencer's tempo is right — was OPEN (2026-09-27), notes §129, ledger Q-007

**Do not change this without asking.** Found while answering whether the sound runs independently of the
game (it does: playback is on XNA's audio thread, and the sequencer is frame-locked exactly as the arcade's
`SNDSEQ` is driven from the frame interrupt). The measurement that fell out:

- the ROM's table format comment says `SNDTMR(16MSEC)`, but the arcade frame is 20 ms and §127's MAME
  measurement of the laser (`LASSND` = 8 units) came to **~150 ms**, i.e. ~18.75 ms a unit;
- the port counts **one port tick (16.67 ms)** per unit, so every sequenced sound is **~10-15% fast** —
  the laser repeats in ~133 ms instead of ~150;
- the fix is one line in the `ArcadeClock` idiom (5 units a tick, fire at 6 a unit), **but** it moves
  `WVSND`'s last ask from tick 113 to ~135 and so re-opens `SoundTuning.WaveEndMusicTicks` (the window
  becomes ~135-318), which the author has just tuned by ear to 236.

So: measure it against MAME first (§126/§127's harness), then ask. Author, 2026-09-27: *"Make a note of it,
and next time we continue, ask me."*


## THE SOUND BOARD IS NATIVE; THE GAME NEEDS NO ROM (2026-10-03) — notes §130, ledger D-032

- **Rule (author):** the game must not depend on ANY ROM to run, and holds no emulator. Anything it needs
  from a ROM is translated into committed source; ROM readers and emulators live only in `tools/` and tests.
- `src/Robotron2084/Audio/Synthesis/` ports the sound ROM's program from `VSNDRM3.SRC`
  (`ref/original-source/sound/`, from `historicalsource/williams-soundroms`) for the 19 sound numbers the
  game sends. `SoundBoard` answers a number as the ROM's `IRQ` does; `SoundBoardRenderer` plays any
  `ISoundBoard`. `RobotronGame.StartSound` reads no file; the csproj copies no ROM.
- The 6800/6821 emulator now lives only in `tools/Robotron2084.SoundPlayer/Emulation` (`EmulatedSoundBoard`).
  The **Robotron sound player** (`dotnet run --project tools/Robotron2084.SoundPlayer -- play WaveEnd`) plays any
  game sound or sound number on the emulated board (the real ROM).
- Fidelity (`tests/Robotron2084.SoundPlayer.Tests`, skip without the ROM): every sound number identical to the
  real ROM change for change over 4 s; every game sound through the sequencer within 4 cycles over 6 s.
- **620 tests, 0 failed, 0 skipped** (551 game + 69 player). Not yet heard by the author in the game: a
  playtest by ear is the remaining check.
