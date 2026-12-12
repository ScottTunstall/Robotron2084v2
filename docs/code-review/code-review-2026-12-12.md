# Code review: Robotron 2084 port (non-test code)

Date: 2026-12-12. Branch: main. Written for: the author (Scott), as the list of what needs changing. Nothing has been edited in the repo.

## Scope and method

- In scope: `src/Robotron2084/**/*.cs`, `tools/RobotronSoundPlayer/**`, `tools/SpriteExtractor/**`, and the project and config files (`*.csproj`, `Directory.Build.props`, `.editorconfig`, `CodeMetricsConfig.txt`, `global.json`, `.gitignore`, `.gitattributes`, `.mcp.json`, `Robotron2084.slnx`, `Content.mgcb`, `ColourCycle.fx`, `app.manifest`).
- Out of scope: everything under `tests/` and `docs/`. The docs were read as the standard, not reviewed.
- Method: 12 read-only reviewers, one per slice, each judging against `docs/coding-standards.md` and citing its rule IDs. Each reviewer was capped at 40 findings, so lower-priority items were dropped in some slices. Those gaps are noted per slice.
- Not built or run. The build writes `bin/` and `obj/`. The SpriteExtractor reviewer built a copy in the scratchpad and confirmed its compile error and CA1502 errors there.

## Checked before writing

1. **Doc-comment errors are not build breakers today.** `GenerateDocumentationFile` is set only in `tools/RobotronSoundPlayer/RobotronSoundPlayer.csproj`. So CS1572, CS1573, CS1570 and CS1591 never run for the game, the tests or SpriteExtractor. Several reviewers called their doc findings "build breakers". They break the build only once doc generation is turned on, which CMT-8 requires. Turning it on for the game will also raise many CS1591 errors, and `TreatWarningsAsErrors` is on.
2. **Confirmed:** `Level/PlayField.cs:137` defaults `playerInvincibleForTesting = true`, and `Tuning/PlayerTuning.cs:157` is `PlayerInvincibleForTesting => true`. The shipping game starts invincible unless something overrides it. `docs/arcade-fidelity-notes.md` §25 calls this a documented aid, so it needs your decision.
3. **Confirmed:** `Tuning/SparkTuning.cs:42` is `MaxActiveSparks = 10`. The comment in the same file gives the ROM limit as 20, and the notes say 20 is "the real limit". No departure entry for 10 was found.
4. **Confirmed:** `Persistence/HighScoreTable.cs:43` is `MaxScore = 9_999_999`. Eight-digit scores are described in notes §139.
5. **Unverified, needs a build:** `Entities/FamilyMember.cs:420` applies a `with` expression to MonoGame's `Rectangle`, which is a struct. That should fail with CS8858. Build to confirm.

## Decisions needed from you

1. Should invincibility be on by default? (`PlayField.cs:137`, `PlayerTuning.cs:157`, `Player.cs:146`)
2. Is a spark cap of 10 in CLASSIC a documented departure? If not, it should be 20. (`SparkTuning.cs:42`)
3. Should a CUSTOM CSV replace the CLASSIC waves? If so, that should be an explicit setting. (`WaveParamsGenerator.cs:19-25`)
4. Does `BrainVictimReleaseRule` release the victim only past BMUT3, as its remark says, or unconditionally, as the code does? (notes §3636 is ambiguous)
5. Which NAP convention is canonical: truncate (`ToPortTicks`) or round up (`ToPortTicksRoundedUp`)? And for Tuning files, `n` or `n+1`?
6. Should `FieldEntities.AreEnemiesGone` count the port-only BerzerkRobots and Gorfs, given the arcade rule is six kinds? (`FieldEntities.cs:121-134`)
7. Are the `KillsPlayerOnContact` defaults in `RobotKinds` (Electrode, Spheroid, Enforcer, Quark, Tank = false) correct against the ROM?
8. Should `GenerateDocumentationFile` be turned on for the game? It will produce a large batch of CS1591 errors.
9. Should `TexturePaths`, `SpeechLinePaths` and their generator (`tools/generate-mgcb.py`) exist at runtime at all?
10. Fixing the `Random` consumption in `WaveClearState` and `StorylineState` changes which random rolls happen. FID-1 says the rolls must match the arcade, so this needs your sign-off before it changes.
11. Should a line already speaking stop when attract muting starts? (`Speech.cs:143`)
12. Should `FieldEntities.AreEnemiesGone` and the `KillsPlayerOnContact` findings wait for the answers above? Yes, they depend on them.

## Cross-cutting themes

- Invincibility defaults to on (Level, Tuning, States, Entities).
- Doc-comment rules are not enforced by the compiler (see Checked item 1), so malformed XML and missing summaries got through.
- Retired vocabulary in comments and names: "spec", "picture", "slot" for a palette index, "level" for a wave, "points" for a rescue bonus, "men", "warp-in" for the transporter.
- Citations to sources not in the repo (`ref/original-source`, `VSNDRM3.SRC`, `spec.txt`). Those citations could not be checked.
- `Random` is consumed by objects that are built and then discarded (`PlayingState`, `WaveClearState`, `StorylineState`), and `Random.Shared` is used in places the game says should use its one shared source (`RobotronGame.cs:372`, `SettingsState.cs:143`, `SpriteTestState.cs:130`).
- Predicates and commands mixed in one method (`bool`/`out`/returns that mutate), at NAM-4, NAM-13 and NAM-23. Very widespread.
- Files over the 500-line cap (STR-1a): `Level/PlayField.cs` 1159, `Entities/Brain.cs` 797, `Audio/Synthesis/WaveTableSound.cs` 553, `AttractMode/Models/MovieProcess.cs` 558, `Entities/Player.cs` 639, `Entities/Hulk.cs` 589, `Entities/StripEffect.cs` 587, `Entities/Prog.cs` 576, `Entities/Spheroid.cs` 569, `Audio/Synthesis/SoundBoard.cs` 515, `Entities/Tank.cs` 507, `tools/SpriteExtractor/Program.cs` 886 (class 836).
- Port-only things (Gorf, Berzerk robot, protected player, Extended) are often not labelled "Port only" in their summaries (FID-4, FID-4a).
- Duplicated logic: inside-wall tests, sub-pixel movers, centring helpers, input edge detection, and the DefineInputs/Settings/Sound-test states.
- Magic numbers throughout (NUM-1).

---

## Must fix

### Level (top level and Models)

- `Level/PlayField.cs:137`: `playerInvincibleForTesting` defaults to `true` in production. `PlayingState.cs:302` does not pass it, so invincibility is on. Change the default to `false` and have `PlayingState` pass `DeveloperKeys.PlayerInvincible` explicitly. (TEST-2)
- `Level/PlayField.cs:1`: 1159 lines. Split out a second job, for example player-state and rejoin handling (about 983-1024). (STR-1a)
- `Level/FieldEntities.cs:121-134`: the remark says the arcade counts six kinds, but line 134 also counts `BerzerkRobots` and `Gorfs`, which are port-only. Remove them or say they are port-only. (FID-4a, CMT-3)
- `Level/PlayfieldWall.cs:36-40`: `<param name="cycle">` should be `wallColourCycle`. (CMT-8; a build break only once doc generation is on)
- `Level/SpawnPlacement.cs:78, 100, 109`: `<param name="point">` should be `avoidedPosition`. Same note as above.
- `Level/Models/WaveParams.cs:37`: the `SpheroidDropDelay` doc says "the most times a spheroid spins before it drops an enforcer". It is a wait time. Fix the wording. (CMT-3)
- `Level/Models/GameStyle.cs:10`: "For now it plays the same as Classic" is false. Delete it or describe the real differences. (CMT-3)
- `Level/PlayfieldLayout.cs:10-11`: the comment refers to static initialisers, and both members are methods. Rewrite it. (CMT-3)
- `Level/RobotKinds.cs:18-21`: the remark says `GetList` is in `PlayField`. It is `FieldEntities.cs:157`. (CMT-3)
- `Level/RobotKinds.cs:35`: `public static readonly RobotKindRow[] All` is a mutable public array. Expose `IReadOnlyList<RobotKindRow>`. (NUM-7)
- `Level/WaveParamsGenerator.cs:19-25, 152-168`: a CUSTOM CSV silently replaces the CLASSIC waves, with no setting and no port-only marking. Make it an explicit setting, or mark it port-only in a remark. (FID-1, FID-4)

### Entities (top level)

- `Entities/Spheroid.cs:452-453`: the left escape exit adds `bounds.X` and the right exit does not. The tuning file says both are absolute columns, so the left exit lands about 40 px too far right. Make the two symmetric after checking the ROM values. (FID-1, likely behaviour bug)
- `Entities/FamilyMember.cs:420`: `GetBounds() with { X = ..., Y = ... }` on a struct. Likely CS8858. Replace with `new Rectangle(possibleNextPosition.X, possibleNextPosition.Y, GetBounds().Width, GetBounds().Height)`. Confirm with a build.

### Entities (subfolders)

- `Entities/Collections/GruntList.cs:8`: the summary says "the most beats" and a gap "between steps". The method returns the shortest wait. Fix the summary. (CMT-11, NAM-16)
- `Entities/Models/StripEngine.cs:14-15`: `$5B40`, `$4680` and `$F000` are JMP stubs or `RESET`, not strip routines. Use the routines `StripEffectList.cs:18` cites (`$5B6C`, `$F03A`, `$46B2`), after checking which is vertical, horizontal and diagonal. The same fix applies to `Strip.cs:21`, `StripEffectKind.cs:10` and `StripFanAxis.cs:10-11`. (CMT-11)

### States

- `States/Attract/TitleScreenState.cs:178-183`: two stacked summaries on `Close`. Delete the stale one. (CMT-8, CMT-3)
- `States/DeveloperTools/SpeechTestState.cs:79-81`: two stacked summaries on the constructor. Keep one. (CMT-8)
- `States/DeveloperTools/DeveloperToolsState.cs:135`: `_defineInputsHighlight.Start(palette)` runs in the constructor. Palette index 8 is never restored, there is no `Stop`, and the state is not `IClosableGameState`. Implement `IClosableGameState` and stop the highlight in `Close`. The same leak is in `MainMenuState.cs:166`, `SettingsState.cs:101`, `DefineInputsState.cs:114` and `SpriteTestState.cs:148`. (Reviewer's claim; I did not check it.)
- `States/Gameplay/PlayingState.cs:268, 376`: NAP waits use `ArcadeClock.ToPortTicks`, which truncates. Use `ToPortTicksRoundedUp`. (TIME-2, FID-2)
- `States/ScoreEntry/GameOverState.cs:29` and `EntriesMaximumState.cs:29`: the same truncation. Use `ToPortTicksRoundedUp`. (TIME-2, FID-2)
- `States/Gameplay/WaveClearState.cs:131-141`: builds a `PlayingState` and possibly an interlude, then discards one. Each build consumes the shared `Random`. Decide first, then build only the chosen state. Needs your decision (decision 10). (PROC-2, TIME-3)
- `States/Attract/StorylineState.cs:62-64`: an `AttractMovie` is built, then replaced by `AttractMovie.CreateAtPage(...)` when `startPage` is set. `Random` is consumed twice. Pick one by a single branch. Needs your decision (decision 10). (PROC-2, TIME-3)
- `States/ScoreEntry/GameOverState.cs:41-53`: optional `ControlSettings?` and `GameSettings?` fall back to defaults, which can overwrite the player's saved settings. Make both required and pass them from the caller. (STR-15, TEST-2)

### Audio (top level and Models)

- `Audio/SpeechChannel.cs:118-128`: `_speechPriority` is set only when the channel is idle. A queued Normal taunt that starts speaking still counts as Important, so a new Important line queues behind it. Add a priority to `SpeechChannelEntry` and set `_speechPriority` in `Tick` after `Dequeue()`. (behaviour)
- `Audio/Models/BerzerkVoiceSetting.cs:36`: the summary says the method makes a control byte. `CreateFromControlByte` does the reverse. (CMT-10)
- `Audio/Sound.cs:64-66`: the summary says "looping music", but `IsLooped = false` at line 70 and the interlude plays once. (CMT-11)
- `Audio/XnbSoundEffectReader.cs:110-111`: the shared-resource count is read and discarded, so any non-zero count reads the wrong bytes with no error. Throw `InvalidDataException` when it is non-zero.
- `Audio/BerzerkVoice.cs:5-17`: the Berzerk robot is port-only, but the summary does not say so, and the remarks cite MAME `berzerk.cpp` as the source. Say "Port only" and reword the reference. (FID-4a, FID-4)

### Audio/Synthesis

- `Audio/Synthesis/SoundBoard.cs:1`: 515 lines. Move the background logic and the routine table into their own classes. (STR-1a)
- `Audio/Synthesis/WaveTableSound.cs:1`: 553 lines. Move the pattern search (`SearchPattern`, `FindPlayableRange`, `IsPlayable`) into its own class. (STR-1a)
- `Audio/Synthesis/CrowdRoarSound.cs:1`: 474 lines, about 20 private fields, two jobs (noise and whistle). Split them. (STR-1)
- `Audio/Synthesis/CrowdRoarSound.cs:23-25`: the remark admits ADDX carry cycles are approximated. No deviation entry exists in `docs/arcade-fidelity-notes.md`. Add one and cite it. (FID-1, FID-4)
- `Audio/Synthesis/WhistleSound.cs:77`: `byte time = 0` is a local, so the RAM carry-over between sounds (notes §130) is not modelled. Hold TIME in `BoardMemory`, or record the deviation. Unverified against the ROM. (FID-1, FID-4)
- `Audio/Synthesis/SirenSound.cs:19-20, 89`: the same carry problem. (FID-1, FID-4)
- `Audio/Synthesis/OscillatorSound.cs:285`: `ChangeNoise(out int? noise)` returns bool and also passes a value out. Return a record, or keep the value in a field. (NAM-23, NAM-4)
- `Audio/Synthesis/WaveTableSound.cs:525`: `SearchPattern` returns `int?` and also assigns `_patternStart`. Split the command from the query. (NAM-13, NAM-23)
- `Audio/Synthesis/Models/FilteredNoiseParams.cs:29-31`: a ternary-with-throw in a property initialiser. Move the check into the constructor. (FMT-2)
- `Audio/Synthesis/WaveTableSound.cs:550`: `return hasStart ? place + 1 : null;` mixes a ternary and arithmetic. Use `if`. (FMT-2)
- `Audio/Synthesis/ElectricSound.cs:96-100`: `CountRound` decrements inside `return --_countsLeft == 0;`. Make the decrement its own statement. (NAM-4, NAM-23, FMT-2a)
- `Audio/Synthesis/ElectricSound.cs:138`: `if (HoldHalfWave(period) || CountRound()) break;` runs two commands in one short-circuit condition. Call each on its own line. (FMT-2a)
- `Audio/Synthesis/SquareWaveSound.cs:91-96`: the public mutable `LowWait` setter is used by `SpinnerSound.cs:61` after `Load`. Pass it into `Load` or `Play`. (STR-15)
- `Audio/Synthesis/SingSound.cs:207`: `CyclesBeforeEcho(bool setsLoudness)` is always called with `true`, so the false branch is dead. Remove it. (DEAD-1, DEAD-2)
- `Audio/Synthesis/ScreamSound.cs:114, 147`: `LowerPitches` returns bool and mutates; `MixTones` returns a byte and mutates. Split each. (NAM-4, NAM-13, NAM-23)
- `Audio/Synthesis/FilteredNoise.cs:213`: `ShrinkLimit` returns bool and mutates `_limit`. Split the command from an `IsAtFloor` query. (NAM-4, NAM-23)
- `Audio/Synthesis/CrowdRoarSound.cs:434, 460`: `TestWhistleEnd` returns bool and mutates; `WriteWhistle` returns an `OutputChange` and mutates. Split them. (NAM-4, NAM-13, NAM-23)
- `Audio/Synthesis/OscillatorSound.cs:297`: `ChangeNoise` writes the random generator without a preceding `Pass()`, which notes §130 requires. Add it or cite the ROM line that makes it unnecessary. Unverified. (FID-1)

### Hud, Input, Palette, Tuning

- `Tuning/SparkTuning.cs:37-42`: CLASSIC uses a spark cap of 10. The ROM limit in the comment is 20. Restore 20 for CLASSIC, or make 10 an EXTENDED-only value with a marker and a notes entry. `tests/.../SparkLimitTests.cs:36` pins 10. Needs your decision (decision 2). (FID-1a, FID-4)
- `Tuning/PlayerTuning.cs:157`: `PlayerInvincibleForTesting => true` is the production default, and `DeveloperKeys.cs:59` and `Player.cs:146` read it. Needs your decision (decision 1). (TEST-2, TEST-3)

### Graphics

- `Graphics/ArcadeText.cs:220`: `MeasureText` advances a space by `HudSmallFontBlankAdvancePixels` (4), but `DrawSmallFontText` advances by `HudSmallFontSpaceAdvancePixels` (2) at line 124. `MeasureText` also skips the large-font fallback glyphs (`: ! , . -`) that `DrawSmallFontText` draws. Small text centred with `MeasureSmallText` is off-centre on several screens. Use one shared glyph-advance helper for both. (behaviour)
- `Graphics/TextureSet.cs:111-174`: the constructor is 60 non-blank lines, over the 50-line cap. Extract named load helpers. (STR-2a)
- `Graphics/TunnelEffect.cs:157`: "takes two fiftieths of a second" is wrong. A pass is `PassClockUnits` (17) clock units, about 2.8 fiftieths. Drop the figure. (CMT-4)
- `Graphics/TextureFactory.cs:9-12`: "Builds every sprite at runtime ... no Content pipeline assets needed" is false, since `TextureSet` loads most sprites from the content pipeline. Also "spec's" (NAM-22). (CMT-3)
- `Graphics/FontPaletteIndices.cs:7-8`: "with marker-baked variants" is stale. `BlitterDraw.cs:85-86` says the pass makes those unnecessary. (CMT-3)
- `Graphics/SpriteMask.cs:101-102`: `GetSharedScreenEdges` returns four edges, and a miss is "left not less than right, or top not less than bottom". The summary says it returns an empty rectangle on a miss, which is not what it does. (CMT-10)
- `Graphics/ArcadeText.cs:66-73`: the summary says a glyph advances by the score-digit constant, which is a fixed 7. The code advances width plus `HudSmallFontGlyphGapPixels`. (CMT-3)

### Level (collisions and spawning)

- `Level/Collisions/RobotVsElectrodeCollisionRule.cs:13`: the remark cites `RRP8.ASM PSTKIL` for the whole rule, including the port-only BerzerkRobot, and the summary does not say so. Limit the arcade citation to grunt and hulk and mark the BerzerkRobot port-only. The same applies to `CollisionResponder.cs:60` and `Models/BerzerkRobotHitElectrodeResult.cs:5`. (FID-4a, FID-4)
- `Level/Spawning/BerzerkRobotWaveSpawner.cs:8`: the summary does not say the BerzerkRobot is port-only. Add "Port only." (FID-4a)
- `Level/Spawning/MidWaveSpawner.cs:18`: "each plays the sound the ROM asks for" is false for `SpawnDoorwayGrunt`, `SpawnGrunt`, `SpawnProg` and `SpawnReturningGorf`, which play nothing. Reword, or add the sound where the ROM has one. (CMT-3)
- `Level/Spawning/ElectrodeWaveSpawner.cs:24`: the clearance test uses a default-sized square, and the wall clamp on line 25 moves the electrode afterwards. The placed electrode is never checked at its real width, so the summary's "clear of each other" is false. Test the clamped box at `Electrode.GetCollisionSize(wave)`. (behaviour)
- `Level/Spawning/FamilyWaveSpawner.cs:11`: electrode-free placement is a deliberate departure (notes §88.2 says "deliberate, on request"). The remark has no "do not revert without asking" marker and no pointer. Add both, and a Disassembly bullet. (FID-4, CMT-11)
- `Level/Spawning/BrainWaveSpawner.cs:16`: `INITIALISE_ALL_BRAINS` is at `$1AF4` (asm/robomame.asm:2357-2358), not `$1AF6`. (CMT-11)
- `Level/Collisions/BrainVictimReleaseRule.cs:13`: the remark says the ROM frees the victim only when the brain is past BMUT3. The code (line 25, and `CollisionResponder.cs:80-85`) releases it unconditionally. Needs your decision (decision 4). (FID-1)

### Attract, Score, Persistence, Core, Events, root

- `Persistence/HighScoreTable.cs:43`: `MaxScore` is 9,999,999, but the port keeps eight-digit scores (notes §139). `Submit` (line 183) never clamps, so a score above the cap is saved and then silently clamped on the next load (`MakeUsable`, lines 241-244). Set `MaxScore` to `99_999_999`, clamp in `Submit`, and fix the summary at line 42. `Score/ScoreBoard.cs:51` also has no cap. (behaviour)
- `Persistence/AtomicFile.cs:25-26`: `File.WriteAllText` then `File.Move(..., true)` never flushes to disk. A power cut after the rename can leave an empty or short save where the old one was. Write through a `FileStream` and `Flush(true)` before the move. (behaviour)
- `Persistence/HighScoreStore.cs:30-31`: a file whose JSON is the literal `null` makes `Deserialize` return null. `Load` then returns the factory table, and the next `Save` overwrites the player's table. Throw `PersistenceException` when it is null. (ERR-1)
- `Persistence/HighScoreTable.cs:300`: `EnforceMaxAllTimeInitials` removes a row and never refills the list. After a new top score the all-time list holds 35 rows. Call `Fill(_allTime, AllTimeCapacity)` after `RemoveAt`. (behaviour)
- `AttractMode/Models/MovieProcess.cs:1`: 558 lines, a behaviour-heavy interpreter in `Models/`. Move it out of `Models/` and split the opcode readers (97-336) and the walk and mono steps (372-557). (STR-1a, STR-15)
- `Core/ArcadeFrameTimer.cs:24-35, 49-57`: the remarks XML is not well-formed. A `<para>` is nested in a `<para>`, and `<list>` and `<item>` are not closed. Breaks the build when doc generation is on. (CMT-8)
- `AttractMode/AttractPageMachine.cs:29-37`: the same malformed XML. (CMT-8)

### RobotronSoundPlayer tool

- `tools/RobotronSoundPlayer/CommandLine.cs:67`: `double.TryParse` with `NumberStyles.Float` accepts `NaN` and `Infinity`, and `NaN <= 0` is false, so `--seconds NaN` gets through. Check `double.IsFinite` and add an upper cap. (behaviour)
- `tools/RobotronSoundPlayer/Program.cs:114`: `File.ReadAllBytes` is unguarded, and `EmulatedSoundBoard` throws on any ROM that is not 4096 bytes, so a wrong `--rom` file crashes with a stack trace. Catch `IOException`, check the length, and print a message naming the file. (behaviour)
- `tools/RobotronSoundPlayer/Program.cs:68`: `WriteToFile` is outside the `try` that handles `NoAudioHardwareException`, so an unwritable `--wav` path throws unhandled. Wrap it, print the path, and return `CannotPlay`. (ERR-1)
- `tools/RobotronSoundPlayer/Program.cs:66`: `--wav out.wav` with no sound named falls through to the interactive menu, and the file is silently dropped. Fail with a message. (behaviour)

### SpriteExtractor and project configuration

- `tools/SpriteExtractor/Program.cs:467`: compile error CS0103. `FromColourValue` does not exist; the method is `CreateFromColourValue` (line 472). Confirmed in a scratch build. Also make `Colours` an `IReadOnlyList<Rgb>` (NUM-7).
- `tools/SpriteExtractor/Program.cs:53`: `Main` has cyclomatic complexity 43, a CA1502 build error (confirmed in the scratch build), and runs 300 lines. Split into argument parsing and one method per pass, each at complexity 10 or less. Do not suppress.
- `tools/SpriteExtractor/Program.cs:376`: `ExtractOne` has complexity 20 (CA1502 error) and runs 73 lines. Extract row parsing, the PNG write and the preview.
- `tools/SpriteExtractor/Program.cs:531`: `CollectData` has complexity 15 (CA1502 error). Extract the symbol skip and the byte collection.
- `tools/SpriteExtractor/Program.cs:51`: the class runs about 836 lines (STR-1a). Move `GamePalette`, `Rgb`, the PNG writer, the Pass B parser, the ROM extras and the map-name functions into their own files.
- `tools/SpriteExtractor/Program.cs:376-418`: single-sprite mode has no font-glyph guard. `--sprite smallfont0` maps to `Font_S_0`, which `tools/extract-fonts.py` owns, and it overwrites the file. Add an `IsFontGlyph` check.
- `Directory.Build.props:3-6`: `GenerateDocumentationFile` is set only in the sound-player csproj. Move it to the props file, and remove the copy there. Expect CS1591 errors in `src` until every public member has a summary. Turning it on is decision 8.
- `Robotron2084.slnx:15-17`: `tools/SpriteExtractor/SpriteExtractor.csproj` is missing from the solution, so `dotnet build Robotron2084.slnx` never builds it. Add it under `/tools/`.

---

## Should fix

### Level (top level and Models)

- `PlayField.cs:86-89`: the summary for "Ticks left of the freeze" sits above the wrong field. Add summaries to the other undocumented fields. (CMT-8)
- `PlayField.cs:127-181`: the constructor takes 16 parameters. Pass a parameter object. `this` is handed to collaborators before `_waveStartSequence` is assigned (line 175), while spawn code runs at 165-168. (STR-15, STR-8)
- `PlayField.cs:184-214`: `Player`, `PlayerInputSource`, `PlayerLaserSlots`, `RescuesThisLife` and `ScoreBoard` are properties that look up `_playerStates[0]`. Make them methods. `Players` (193) allocates a new list each call. (NAM-10)
- `PlayField.cs:361-364, 465-476, 504-562`: pass-through forwarders to `_midWaveSpawner` and others. Have callers reach the collaborator, or drop them. (STR-11)
- `PlayField.cs:946-953`: `TryFirePlayerLaser` is a command with a bool result. Split into `HasFreeLaserSlot` and `FirePlayerLaser`. (NAM-4, NAM-23)
- `PlayField.cs:998-1024`: `BringBackDeadPlayers` runs state-machine logic on `RejoinTicksRemaining`. Move it into `PlayerState`. (STR-8, STR-10)
- `PlayField.cs:1036-1041`: `GetDistanceSquared` belongs on `IntVector2`. (STR-8)
- `PlayField.cs:659-675`: `CountRescuedFamilyMembers` increments state inside a getter-style method. (NAM-23)
- `RobotKinds.cs:171-174`: `GetInfo` indexes `All[(int)kind]`, which relies on enum order matching row order. Look up by kind, or remove it if only tests use it. (SOLID-O, NAM-19)
- `RobotKinds.cs:57, 69, 115, 125, 134, 147, 155, 163`: bare positional `true` for `KillsPlayerOnContact`. Use named arguments. (STR-15)
- `RobotTaunts.cs:289-330`: `IsChickenTaunted`, `IsTwoPlayersOnField` and `IsFamilyWithHulksOrBrains` work only on `GameSession` and `FieldEntities` data. Move them there. `IsTwoPlayersOnField` duplicates `GameSession.IsTwoPlayer`. (STR-8)
- `RobotTransporter.cs:122-124`: `Begin` restarts image numbers at 0, so a second call reuses the first batch. Confirm whether a second call is reachable. (possible bug)
- `TransportImage.cs:123-134`: `TryGetPixelIndex(..., out int pixel)` uses the banned TryGet-with-out pattern, and its summary does not match a bool return. (NAM-13, CMT-10)
- `WaveMaterialisation.cs:99, 127`: `PassesBeforeRobotIsDrawnWhole = 32` duplicates `AppearExtraPasses = 32` in `WaveStartSequence.cs:44`. Keep one. (CON-2)
- `WaveParamsGenerator.cs:118-129, 115`: the wave column is parsed but never stored, so the wave in the input is ignored. Bad rows are skipped without a message. `TryParseRow` uses the out pattern. (ERR-1, NAM-4)
- `Models/WaveParams.cs:70-88`: numeric defaults are unnamed and test-favouring. Name them from `PlayerTuning` or `SpawnTuning` and make the record require its values. (NUM-1, STR-15)
- `DifficultyTuning.cs:21-29`: the remark says every record is at "the table at $2C20", but the record headers give different addresses. (CMT-3)
- `FieldEntities.cs:157-176`: the `GetList` switch throws without saying where a new kind goes. Name the place in the message. (SOLID-O)
- `GameSession.cs:149-150`: `gameSettings?.TurnsPerPlayer ?? ...` uses the raw parameter while the line above uses `chosenGameSettings`. Use one. (FMT-2)
- `Models/PlayerSlot.cs:49, 52, 61, 86, 101, 130-145`: public setters on `Wave`, `FamilyMembersLostThisWave` and `SavedWaveParams`. `Score` and `Lives` reach into other objects. HUD layout is calculated in a Models file. (STR-15, NAM-10)
- `PlayerAppear.cs:159-160`: the row fans call `Explosions.Add` without the `HasRoomFor` check the other fans use. (STR-16)
- `WaveStartSequence.cs:86`: `DiagonalPlayerAppearNapArcadeFrames` is documented as the nap before the game is switched on. The name describes another event. (NAM-3)
- `GruntSpeedProgression.cs:37-40, 128-131, 140-142, 214-218`: field docs describe how each is used, not what the value is. (CMT-15)
- `PlayfieldWall.cs:129-136, 177-187`: `Intersects` calls `GetOuterBounds()` six times. Compute it once. (STR-8)
- `WallDoors.cs:78-96`: a repeated top/bottom test and grunt size computation. Extract a helper each. (STR-8, STR-17)

### Entities (top level)

- `Player.cs:369` vs `:381`: the Rejoin summary says "facing down", but the body sets `Direction8.Up`. Fix the summary. (CMT)
- `Quark.cs:224-225`: the remark says "YMIN+2 or YMAX-14", but the code has no such offsets. Add them or fix the remark. (FID-1, CMT-14)
- `Enforcer.cs:313`: `delta.X / ApproachDivisor` halves the port delta. Notes §56.3 says the ROM velocity is 2x the offset. Confirm with the author, and add a source to `ApproachDivisor` at line 45. (NUM-1, FID-1)
- `TankShell.cs:102-103`: `BouncedThisUpdate` is a public poll flag that drives sound. Raise a game event instead. (STR-16, STR-13)
- `IEntity.cs:29`: every implementer ignores `GameTime gameTime` in `Update`. Remove the parameter from the interface and every implementer. (SOLID-I, DEAD-1)
- `ScoreBurst.cs:85`: `AnimationFrameIndex` has no caller in src or tests according to grep. Delete it or confirm. (DEAD-1)
- Duplicated sub-pixel movers in `Spark.cs:236-244`, `Enforcer.cs:283-295`, `Spheroid.cs:350-356`, `Quark.cs:403-415` and `TankShell.cs:404-436`. They round differently (`/` vs `>>`). Move to one helper and pick one rule. (CON-1)
- Duplicated inside-wall tests in `Brain.cs:603-614`, `Prog.cs:458-464`, `BerzerkRobot.cs:242-243`, `Quark.cs:360-374` and `TankShell.cs:390-402`. Move them to `PlayfieldWall`. (STR-11)
- STR-1a, class length: `Brain.cs` 797, `Player.cs` 639, `Hulk.cs` 589, `StripEffect.cs` 587, `Prog.cs` 576, `Spheroid.cs` 569, `Tank.cs` 507. Split helpers out. (STR-1a)
- STR-5 ordering: `Update` should come before `Draw` in `Prog.cs:253`, `FamilyMember.cs:203`, `Gorf.cs:137`, `Player.cs:187`, `BerzerkRobot.cs:154`, `Brain.cs:346`. Internal members sit above public ones in `Prog.cs:249`, `Gorf.cs:130-133`, `Player.cs:176`, `BerzerkRobot.cs:45, 58`. (STR-5)
- Test hooks not labelled or not last: `Player.cs:146, 350-355, 391-395`, `Prog.cs:419-435`, `Hulk.cs:457-470`. Label "(test hook)" and move last. (TEST-1, CMT-9)
- `StripEffect.cs:116-127`: a private constructor with 11 parameters, six defaulted. Group into a `StripEffectOptions` record. (STR-15)
- `entityParams.Random` read directly in `Gorf.cs:100`, `FamilyMember.cs:149-151`, `Spheroid.cs:227-235`, `Quark.cs:140`, `Tank.cs:191-192`, `TankShell.cs:95-99`, `Enforcer.cs:119`, `Brain.cs:285-288`. Use each class's `_random` field. (CON-1)
- `Gorf.cs:324`: `GetDropCount` writes its own distribution, with a magic 2. Its summary says it picks the way a spheroid does. Use `ArcadeRandom.PickUpTo` and share the halving helper. (NUM-1, CON-1)
- Walk-frame index duplicated in `Prog.cs:178, 402`, `Player.cs:72, 290`, `Brain.cs:458-461`. Move to one helper. (NUM-1, CON-1)
- `Electrode.cs:34` and `Hulk.cs:408-418`: mutable arrays exposed. Return a read-only view. Rename Hulk's `GetFrames` to `GetAnimationFrameIndices`. (NUM-7, NAM-13)
- `StripEffect.cs:438, 478, 571, 577`: `>> 8` as a magic 8 in five places. Add `GetWholeSpacing` with a named constant. (NUM-1, duplication)
- `StripEffect.cs:471-523`: `GetStrips` is 52 lines. Move the per-strip loop out. (STR-2a)
- `Player.cs:418-428`: the muzzle table uses `(2, DirectionSigns.Up)`, which uses a direction sign as a pixel offset. Cite a source and use a proper value. (NUM-1)
- `BerzerkRobot.cs:248`: the summary documents a `textureSet` parameter the method does not have. Delete it. (CS1572, doc drift)
- `Hulk.cs:252-253, 344`: `_playfieldBounds` is null until `Update` runs, so `ApplyKnockback` skips the clamp silently. Make bounds a constructor dependency. (STR-15)
- Private fields with no summary: `Prog.cs:181-209`, `FamilyMember.cs:106-108`, `Player.cs:74-111`, `BerzerkRobot.cs:96-102`, `StripEffect.cs:39-43, 84-87`, `Brain.cs:219-223, 228`. (CMT-8)
- Values in comments: `BerzerkRobot.cs:39, 49, 53`, `Brain.cs:666`, `Tank.cs:90-97`, `Hulk.cs:130-158`, `Spheroid.cs:301-307`, `Gorf.cs:132`. Replace with names. (CMT-4)
- `Hulk.cs:275-277`: a garbled remark ("The time between beats is set by the wave / of a second"). Rewrite. (CMT)

### Entities (subfolders)

- `Collections/FamilyList.cs:95`: "(notes §18.8)" points at nothing. Cite the real section. (CMT-3)
- `Collections/FamilyList.cs:92-95, 118-120`: remarks describe Brain's and Hulk's behaviour, which go stale. Move them to those classes. (CMT-17)
- `Collections/FamilyList.cs:36-37`: the constant doc says how it is used. Say what it is. (CMT-15)
- `Collections/FamilyList.cs:50, 61`: no Disassembly bullet. Add one for `Add` (`INITIALISE_FAMILY_MEMBERS`, `$02B2`) and `AnyAvailable`. (CMT-11)
- `Collections/FamilyList.cs:62`: `AnyAvailable` returns bool without `Is` or `Has`. Rename `HasGraspableMember()` and update `Brain.cs:793`. (NAM-4, NAM-9)
- `Collections/FamilyList.cs:97`: parameter `from` is named after a keyword. Rename `fromPosition`. (NAM-26)
- `Collections/EntityList.cs:39`: `FieldEntities` means "every entity in this list", while `Level/FieldEntities` means all the lists. Rename to `AllEntities`. (NAM-9)
- `Collections/EntityList.cs:57, 63`: `AnyAlive` and `AreAllDead` lack `Is` or `Has`. Rename. (NAM-4)
- `Collections/EntityList.cs:94-97`: the explicit `IEnumerable.GetEnumerator` sits between public methods and has no summary. Move it and summarise. (STR-5, CMT-8)
- `Collections/ElectrodeList.cs:13`: `electrode.GetBounds().Intersects(bounds)` reaches through the electrode. Add a method on `Electrode`. Same chain at `FamilyMember.cs:397`. (STR-11)
- `Collections/GruntList.cs:23`: the summary says when it is called. Describe what it does. (CMT-17)
- `Collections/SpheroidList.cs:6, 10-11, 14, 17, 18`: the constant gives no source; the summary writes the value; `startedWith` is unclear (rename `spheroidsAtLifeStart`); no Disassembly bullet. (NUM-1, CMT-4, NAM-19, CMT-11)
- `Collections/StripEffectList.cs:23-24`: a pattern variable is declared in one `||` operand and used in the other. Rewrite. (FMT-2a)
- `Models/StripClip.cs:36-40`: four computed arguments inline, and the port-to-arcade division inline. Name them. (NAM-11, NUM-4)
- `Models/StripEngine.cs:3-6, 24-27`: the summary says how each routine works, in words a reader does not know ("store of records"). Keep the summary to what it is. (CMT-10, CMT-11)
- `Models/StripFanAxis.cs:5, 8`: the sentence on routines is wrong, and the file bullet has no routine label. (CMT-11)
- `Models/Strip.cs:4-8, 15`: two `<remarks>` blocks. Merge them. (CMT-8)
- `Models/WalkSequence.cs:4-5, 10`: the summary writes `* 3` and a code identifier. "Pictures" is the retired word. (CMT-4, CMT-13)
- `Models/FamilyMemberKind.cs:9`: "walk pictures" is retired. (CMT-13)
- `Models/BrainWaveParams.cs:21`: "in arcade frames" in a comment. Write "in fiftieths of a second". (glossary)
- `Models/GorfDropParams.cs:6-7, 28`: `MinimumMaxDropsX2` uses "Minimum". Rename `MinMaxDropsX2`. (glossary)
- `Models/GorfPlayfieldParams.cs:10, 17, 20, 23, 30`: `PlayerBoxToAvoid` must end in Bounds. Rename `PlayerBoundsToAvoid`. (NAM-19)
- `Models/QuarkWaveParams.cs:6, 9, 12`: default constants give no source. Add one or move to `Tuning/`. (NUM-1)
- `Extensions/EntityExtensions.cs:11`: `GetAs<T>` is a downcast used by the callbacks in `RobotKinds.cs:67, 132, 142, 153` and `PlayField.cs:826, 844`. Give those callbacks a typed target and delete `GetAs`. (SOLID-L)
- `Extensions/FamilyMemberKindExtensions.cs:16`: `GetAnimationFrames` returns `Texture2D[]`. Rename `GetAnimationFrameTextures` and update its callers. (NAM-19)
- `Extensions/FamilyMemberKindExtensions.cs:45`: "Unknown family member kind." does not say where a new case goes. Say so. (SOLID-O)

### States

- `States/DeveloperTools/SpeechTestState.cs`, `SoundTestState.cs`: duplicated AdvanceLine, AutoLine, ExitLine, rows, DrawLarge/DrawSmall, IsPressed, MoveTo and centring. Extract a shared base or helper. `SpeechTestState.cs:102` calls `SoundTestState.ToDisplay` statically. (duplication, SOLID-D)
- `States/DeveloperTools/DeveloperToolsState.cs:81-95, 188-208`: parallel arrays `Options` and `screenMakers` must line up by index. Use one registry. (STR-6)
- `States/DeveloperTools/DeveloperToolsState.cs:287-296`: edge detection duplicated across six states. Move to a shared input helper. (STR-8)
- `States/DeveloperTools/DeveloperToolsState.cs:125-131`: optional stores default to new instances. Require them. (STR-15)
- `States/Gameplay/PlayingState.cs:190`: `InvincibleForTesting` is forced every tick. It is a documented aid (notes §25). Keep it, but add a tracked "temporary, author-gated" marker. (TEST-2, TEST-3)
- `States/Gameplay/PlayingState.cs:142, 153, 158, 171, 174`: repeated `_gameSession.GetCurrent().Wave` chains. Add a `CurrentWave` accessor. (STR-11)
- `States/Gameplay/PlayingState.cs:98, 319`: `player.Lives <= 0` directly; use `!player.HasLives()`. (CON-1)
- `States/Gameplay/PlayingState.cs:50` and `Attract/AttractState.cs:92`: `WaveCounterWrap = 255` and `% 255 + 1` duplicate the same rule. One constant. (NUM-1, CON-2)
- `States/Gameplay/PlayingState.cs:411-429` and `Attract/AttractState.cs:91-94`: duplicated `HandleWaveCleared`. Extract once. (duplication)
- `States/Gameplay/PlayingState.cs:26-42, 132, 178`: class summary carries ROM labels and mechanism. `Draw` and `Update` have no summaries. (CMT-10, CMT-8)
- `States/Gameplay/WaveClearState.cs:25-26`: "Temporarily off" with no tracking item. Add one. (TEST-3)
- `States/Gameplay/WaveClearState.cs:43-46, 97, 99, 117-119, 147-151, 170`: a history clause in the summary, a magic 15, raw values in comments, `ShouldPlayInterlude` as a predicate name, and `Wave == 4`. (CMT-3, NUM-1, NAM-4)
- `States/ScoreEntry/GameOverState.cs:15-24, 60-90, 83-84`: class summary carries mechanism; `Draw`/`Update` lack summaries; a misplaced comment after an early return. (CMT-10, CMT-8, FMT-3)
- `States/ScoreEntry/InitialsEntryState.cs:44`: `RestorePalette()` runs from the constructor. Move it to a `Start` method. (SOLID-O)
- `States/ScoreEntry/InitialsEntryState.cs:56`: `_initialsEditor.Tick` returns bool. Split command and query. (NAM-23)
- `States/ScoreEntry/InitialsEntryState.cs:72, 77`: `_textureSet.ArcadeText.` chains. (STR-11)
- `States/ScoreEntry/InitialsEntryState.cs:101, 130-133`: "frob" and "two-pixel" are jargon and units; palette indices 4 and 9 in a summary. (CMT-11, CMT-14, CMT-4)
- `States/ScoreEntry/InitialsEntryState.cs:DrawLarge`: duplicated with `GameOverState` and `EntriesMaximumState`. Extract one helper. (duplication)
- `States/ScoreEntry/ScoreEntryCeremony.cs:38-47, 56-61`: `NextScreen()` returns a value and dequeues. `Submit` saves and computes. Split each. (NAM-13, NAM-23)
- `States/Attract/AttractState.cs:65, 124-126`: positional `false` arguments for `isSpareLivesVisible` and `playerInvincibleForTesting`. Name them. (NAM-27)
- `States/Attract/AttractState.cs:100`: `GetCurrent().SavedWaveParams` chain. Add an accessor. (STR-11)
- `States/Attract/HighScoreTableState.cs:92`: `_highScoreStore.Save` runs in the constructor. (STR-14)
- `States/Attract/HighScoreTableState.cs:150`: `_highScorePageHold.Tick` returns bool. Split. (NAM-23)
- `States/Attract/HighScoreTableState.cs:166`: `AnySwitchHeld` needs `Is` or `Has`. (NAM-4)
- `States/Attract/HighScoreTableState.cs:185-211, 311-342`: `rank - 2`, `rank - 1` and `* 2` are magic. `DrawTodayList` duplicates `DrawAllTimeList`. (NUM-1, duplication)
- `States/Attract/HighScoreTableState.cs:17-52`: class summary gives coordinates and values. Describe behaviour. (CMT-4)
- `States/Attract/TitleScreenState.cs:87-93, 164-169, 243-244, 263-265, 320-322`: "row 323" and "58 canvas px" in comments; inline centring; tombstone comments. Delete the tombstones. (CMT-4, CMT-3, NUM-4)
- `States/Attract/StorylineState.cs:107-110`: `familyMember` holds an input state. Rename `playerInputState`. (NAM-19)
- `States/Attract/StorylineState.cs:135-144`: `exploded.Column * 2`, and deeply nested arguments. Use `ScreenSize`. (NUM-3, FMT-2b)
- `States/Attract/StorylineState.cs:147-151`: a manual reverse loop. Use `RemoveAll`. (STR-18)
- `States/Attract/StorylineState.cs:164, 39`: "canvas pixels" should be port pixels, and `SPGSUB` is in backticks in a summary. (CMT-4, CMT-11)
- `States/Attract/StorylineState.cs:67-103`: `Draw` mixes glyph loop detail with high-level steps. Extract the glyph loop. (STR-2b)
- `States/Attract/AttractNavigation.cs:72`: literal ±1 from callers. Use `DirectionSigns`. (NUM-1)
- `States/Attract/MovieExplosionSource.cs:28`: `Position` allocates each call. Store it. (NAM-10)
- `States/Attract/MovieExplosionSource.cs:30-32, 54-56`: empty `Draw` and `Update` forced by `IEntity`. Split the interface. (SOLID-I)
- `States/DeveloperTools/DeveloperToolsState.cs:159-161`: literal ±1. Use `DirectionSigns`. (NUM-1)
- `States/DeveloperTools/DeveloperToolsState.cs:41`: `CursorColumn = 57` duplicated in `DefineInputsState.cs:44` and `SettingsState.cs:36`; the comment in SettingsState says "column $0C", a unit mismatch. One constant. (CON-1)
- `States/DeveloperTools/SoundTestState.cs:30-34, 172-174`: remarks give "every 64 vblanks" and "63"; a complex `new string` expression. (CMT-4, FMT-2b)
- `States/Menus/MainMenuState.cs:46, 85`: "picture" is retired. (CMT-13)
- `States/Menus/MainMenuState.cs:127-131`: the remark quotes the author. Move the rationale to the notes. (CMT-3)
- `States/Menus/MainMenuState.cs:138`: literal `0x65` for `CreateFromControlByte`. Name it. (NUM-1)
- `States/Menus/MainMenuState.cs:170`: `Line` is an index. Rename `LineIndex`. (NAM-19)
- `States/Menus/MainMenuState.cs:282, 404-410`: literal ±1 for `ChangeValue`. Use `DirectionSigns`. (NUM-1)
- `States/Menus/MainMenuState.cs:221`: `||` mixes side-effecting calls. Split. (FMT-2a)
- `States/Menus/MainMenuState.cs:321, 325`, `DefineInputsState.cs:293`, `SettingsState.cs:174`: `null` passed positionally to `DeveloperToolsState`. Name it or pass the store. (STR-15)
- `States/Menus/MainMenuState.cs:366`: `2 * ShadePadding` and four computed arguments. Extract locals. (NUM-1, FMT-2b)
- `States/Menus/MainMenuState.cs:440`: `IsAnyKeyOrButtonPressed` says "went down", but it also fires on release. (CMT-4, correctness)
- `States/Menus/DefineInputsState.cs:153, 260`: `DefineInputsMenu.GetAction(line)!.Value` null-forgives. Check for null. (NAM-23)
- `States/Menus/DefineInputsState.cs:166`: `Assign` returns bool. Split. (NAM-23)
- `States/Menus/DefineInputsState.cs:230`: `DrawValue` has a `paletteIndex` parameter that is always the same. Remove it. (dead parameter)
- `States/Menus/DefineInputsState.cs:50-63`: summary gives hex values and palette indices. Describe roles. (CMT-4)
- `States/Menus/SettingsState.cs:143, 222`: `Sound.PlayVolumePreview(Random.Shared)` uses hidden randomness. Use `_gameStateParams.Random`. (TIME-3)
- `States/Menus/SettingsState.cs:124, 126`: literal ±1 for `Change`. (NUM-1)
- `States/Menus/SettingsState.cs:204-209, 58-59, 264`: ternaries as arguments; "24 small-font glyphs ≈ 240 px" in a comment; `note` declared too early. (FMT-2, CMT-4, STR-14)
- `States/Interlude/EnhancedInterludeState.cs:31, 37-41, 79-84`: magic `? 2 : 1`; a computed count through `InterludeScene`; a ternary with `&&`. (NUM-1, NAM-10, FMT-2)
- `States/Interlude/InterludeScene.cs:46, 48, 52`: properties allocate arrays per access. Make them methods. (NAM-10)
- `States/Interlude/InterludeScene.cs:42-43`, `InterludeFormation.cs:17, 35, 52, 67`: computed arguments, magic 2. (FMT-2b, NUM-1)
- `States/Interlude/InterludeFormation.cs:58-59`: a local named `field` (a Rectangle). Rename `playfieldBounds`. (NAM-26)
- `States/Interlude/InterludeFormation.cs` `GroupSpacing`, `ChaseGap`, `BrainQueueGap`: no units, no summaries. (NAM-2, NAM-21)
- `States/Interlude/InterludeSprite.cs:17, animationIntervalTicks`: `Frame` indexes into textures; name `CurrentFrameTexture`. A hand-rolled tick timer. (NAM-19, TIME-1)
- `States/Interlude/InterludeSpriteFactory.cs`: `FamilyAnimationIntervalTicks = 10`, `BrainAnimationIntervalTicks = 10`, `PlayerAnimationIntervalTicks = 3` are arcade timings in ticks. Express them as arcade frames. (TIME-1). `GetBrainWalkFrames` returns `Texture2D[]` named "Frames" (NAM-19). `ToPortSize` has no summary (CMT-8).
- `States/Interlude/MusicPacer.cs:40-43`: `HasPhaseEnded(bool haveLeftScreen)` ignores its parameter. (SOLID-I, SOLID-A)
- `States/Interlude/MusicPacer.cs:53-62`, `IInterludePacer.cs:19`: `TakeStep()` advances and returns. Split or document. (NAM-23)
- `States/Interlude/MusicPacer.cs:23, 29-30, 56-58`: magic 2; complex clamp; ternary with a cast. (NUM-1, FMT-2b, FMT-2)
- `States/Interlude/FixedSpeedPacer.cs:13-16`: `CoverEntryStep` is an empty no-op on the interface. Remove it from `IInterludePacer`. (SOLID-I, SOLID-A)
- `States/Interlude/FixedSpeedPacer.cs` FlightSpeed: `PlayerTuning.PlayerSpeedX * 2` has a magic 2. (NUM-1)
- `States/SpriteTest/SpriteTestState.cs:130`: `private readonly Random _random = new();`. Use `gameStateParams.Random`. (TIME-3)
- `States/SpriteTest/SpriteTestState.cs:216-223`: `AddHeld` with four bool parameters and `ref` results. Pass an input record. (NAM-23, FMT-2b)
- `States/SpriteTest/SpriteTestState.cs:226-239`: `GetWayName` default arm `_ => "UP LEFT"` hides `UpLeft`. Make the arms explicit. (FMT-3, correctness)
- `States/SpriteTest/SpriteTestState.cs:251-252`: `new GamePadButtons()` per call; positional bool to `GamePadSticks.Read`. (FMT-2b)
- `States/SpriteTest/SpriteTestState.cs:67, 293`: literal 10; complex `Math.Clamp`. (NUM-1, FMT-2b)
- `States/SpriteTest/SpriteTestEntries.cs:60-92, 147, 164-185`: deeply nested arguments; a ternary as a local; nested `Select` with unary minus. Extract locals. (FMT-2b, FMT-2)
- `States/SpriteTest/SpriteTestEntries.cs:97-100`: `CreateBerzerkRobot` summary does not say port-only. (FID-4a)
- `States/SpriteTest/SpriteTestAnimator.cs:71-74`: `PickHold` uses the banned "Pick". Rename `GetRandomHold`. (NAM-13)
- `States/SpriteTest/SpriteTestAnimator.cs:36`: `FrameCount` reaches into `_cycle.Frames.Count`. Expose on `SpriteTestCycle`. (NAM-10)
- `States/SpriteTest/SpriteTestWalkOnRun.cs:37-54`: `while (_clockUnitsToNextStep <= 0)` spins forever if the interval is zero or negative. Guard in the constructor. (correctness)
- `States/SpriteTest/Models/SpriteTestCycle.cs:51-55`: `CreateFromTicks` is used only by tests. Mark it or move it. (DEAD-1)
- `States/SpriteTest/SpriteTestState.cs:152`: `Index` is placed before public members. (STR-5)
- `States/SpriteTest/SpriteTestState.cs:154, 172`: `<inheritdoc />` on `Draw` and `Update`. Write summaries. (CMT-8)
- `States/Attract/AttractState.cs:122`: `BozoMode.Apply` uses default starting lives, which differs from `PlayingState`. Confirm intent. (note)

### Hud, Input, Palette, Tuning

- `Hud/InitialsEditor.cs:9-13`: the summary says the entry "moves on" after a timeout. It does not; the letter stays blank until the player acts (notes §116). (CMT-11)
- `Hud/InitialsEditor.cs:288-303`: `_repeatClockUnits = CycleIntervalClockUnits` discards the overshoot, so repeats land every 4 frames instead of 3.5. Use `+=`. (FID-2)
- `Hud/HighScoreFrameAnimation.cs:84-100`: on the growing-to-erasing transition, `_strokesDrawn = 2` is followed by a third stroke in the same call. Return after the transition. (FID-2)
- `Hud/ArcadeHud.cs:34`: centring advances a space by 4, but `ArcadeText.cs:124` advances 2. Confirm the ROM width and use one constant. (NUM-1, FID-2)
- `Hud/PauseToggle.cs:15-20`: `Reset()` has no production caller, and its summary "Clears the latch when leaving the game" is false. Delete it or wire it in. (DEAD-1, CMT-10)
- `Input/ControlSettings.cs:28-30`: `SkipWaveKey` summary says "test keys" but not TEMPORARY. Add "TEMPORARY debugging key; remove only when asked." (memory: skip-wave keys are temporary)
- `Input/ControlSettings.cs:35-36, 47-48`: `StartOneButton` and `StartTwoButton` use `<inheritdoc>` pointing at keyboard docs. Give each its own summary. (CMT-8, CMT-11)
- `Hud/DefineInputsMenu.cs:152-156`: `ResetAll` does not disarm, unlike `ClearHighlighted`. An armed page stays armed after R. Use the same disarm path. (behaviour)
- `Tuning/SparkTuning.cs:35`: NAP 4 maps to 4, while Enforcer, Quark, Spheroid and Reprogram use n+1. Needs decision 5. (FID-2)
- `Tuning/SoundTuning.cs:26-27`: "four ticks" is wrong; (1 - 0.2) / 0.15 is about 5.3, so six. (CMT-4)
- `Tuning/AttractTuning.cs:15-18`: "three ticks a frame" contradicts the glossary (1 arcade frame = 1.2 port ticks). Restate in arcade frames and redo the comparison. (CMT-4)
- `Tuning/HudLayout.cs:49-55, 144-146, 156-165, 171-181`: column constants say "arcade pixels" but are columns. `TitleOptionRowStepPixels` says arcade pixels, and its remark says port only. (CMT-14)
- `Tuning/WallDoorTuning.cs:13`: `ExtraTicksBetweenOpeningsRange` uses "Range". Rename `...MaxExclusive`. (NAM-24)
- `Tuning/CollisionSizes.cs:61, 91, 94`: "The father's", "The son's", "The mother's". Use "Daddy's", "Mikey's", "Mommy's". (NAM-15)
- Citations to `spec.txt` (not in repo): `Tuning/CollisionSizes.cs:8, 22, 28, 35`, `PlayerTuning.cs:129, 133`, `SpawnTuning.cs:7, 15, 20, 60, 64, 68`, `SpheroidTuning.cs:60-68`, `WavePaletteTables.cs:36`, `Palette/WallColourCycle.cs:12`. Replace with the ROM citation or notes section. (NAM-22, CMT-11)
- `Tuning/WavePaletteTables.cs:55, 82, 101`: `...ByWaveMod10` arrays hold doubled-nibble bytes, not palette indices. Rename `...ColourByWaveMod10`. (NAM-9)
- `Palette/TunnelPalette.cs:195-198`: `BlackOffset` and `RampIndex` are labelled "(test hook)" but used in production. Drop the label. (CMT-9)
- `Palette/HighScorePalette.cs:123`: `LoopPaletteIndex = 0` uses a real palette index as the "no loop" marker. Use a nullable or a bool. (sentinel collision)
- `Palette/PaletteAnimator.cs:159-199`: `Update` mixes laser flash with six processes. Split. The tick logic is duplicated in `HighScorePalette.Update`. (STR-2b)
- `Input/DemoPlayerInputSource.cs:66-67, 94`: reaches through `playField.Player.Position` and similar. Pass a snapshot into `Poll`. (STR-11, STR-8)
- `Input/PlayerControls.cs:87-116`: repeated parameter clump; `InputSnapshot` already holds those three. (STR-15)
- `Input/ButtonEdgeDetector.cs:16`, `Input/SkipWaveDetector.cs:18`, `Hud/DefineInputsMenu.cs:95`, `Hud/HighScorePageHold.cs:62`: `Advance`, `Tick` and `Assign` return a value and change state. Split. (NAM-23, NAM-1)
- `Hud/SettingsMenu.cs:316-356`: `ChangeSwitch` and `ChangeVolume` repeat a switch per row. Move per-row behaviour onto `SettingsRow`. (STR-8, SOLID-O)
- `Hud/InitialsEditor.cs:346-369`: `Step`'s `default:` falls through to `RepeatTypematic`. Add an explicit case and make `default` throw. (SOLID-O)
- Magic numbers in `Hud/ArcadeHud.cs:125-132`, `Hud/ScoreFormatter.cs:59, 100, 102`, `Hud/HighScoreTableLayout.cs:98, 111-114, 130-132`, `Hud/SettingsMenu.cs:110-133`. (NUM-1)
- `Hud/ScoreFormatter.cs:37-40`: `DrawnDigits` is public, used only by tests, and labelled "Kept for callers". Make it internal and label "test hook", or assert through `DrawGlyphs`. (DEAD-1, CMT-9)
- `Hud/InitialsEditor.cs:261`, `Hud/HighScoreTableLayout.cs:146`, `Input/DemoPlayerInputSource.cs:87, 92, 114, 131, 152, 175`: `NextLetter`, `TodayPosition`, `Choose`, `Steer`, `Hold` return values without `Get`. `HoldDirection` also changes state. (NAM-13, NAM-23)
- Public and private members with no summary across `Hud/` and `Input/` and `Palette/`. (CMT-8)

### Graphics

- `Graphics/BlitterDraw.cs:58-61`: `GamePalette` and `ColourCycleEffect` are settable with null defaults, and null silently gives plain draws. Make them required constructor arguments. (STR-15)
- `Graphics/BlitterDraw.cs:104, 142`: a `?:` with `??` and a call in a `var` initialiser; line 142 repeats `GetPaletteIndexColour`. (FMT-2, FMT-2b)
- `Graphics/BlitterDraw.cs:119-131`: the `effects` parameter of `DrawGlyphPaletteIndex` is passed by no caller and dropped on the cycling path. Delete it. (DEAD-2)
- `Graphics/ArcadeText.cs:49-64, 84-90, 131-147, 188-190`: unnamed glyph indices; "draw a glyph and advance" written four times. Name them and extract `DrawGlyph`. (NUM-1, duplication)
- `Graphics/DefineInputsHighlight.cs:63-67`: hand-rolled `_chaseClockUnits`. Use `ArcadeFrameTimer.Tick`. `DefaultPaletteValues[6]` is unnamed. Bare ROM addresses at lines 26 and 51. (TIME-1, NUM-1, CMT-11)
- `Graphics/ITextureSource.cs:9-19`, `ContentTextureSource.cs:26-35`: generated textures are never disposed, and the interface does not say who owns them. Document ownership, make `TextureSet` `IDisposable`, and dispose its generated textures. (GPU resource ownership)
- `Graphics/IPixelCollision.cs:1`, `LargeTitleLetterAppear.cs:4-6`: Graphics depends on Entities while Entities depends on Graphics. Move `IPixelCollision` and `SpriteCollision` to `Level/Collisions`. (STR-4)
- `Graphics/LargeTitleLetterAppear.cs:17-22, 28`: the disassembly bullet has no address (CMT-11b). "picture" is retired. (CMT-11, CMT-13)
- `Graphics/LargeTitleLetterAppear.cs:113`: `Draw` says it draws one letter as strips, but several can be in strips at once. Fix the summary. (CMT-3)
- `Graphics/LargeTitleLetterAppear.cs:145, 63-70, 135`: passes an unused `GameTime` to `StripEffect.Update`. Remove the parameter. Nested calls in the constructor. (SOLID-I, FMT-2b)
- `Graphics/SpriteMask.cs:77-86`: `Overlaps` derives the second sprite's cell from the first mask. Correct only by accident. Compute the second cell. (hidden coupling)
- `Graphics/SpriteMask.cs:35-39`: `CreateFromPixels` is public and test-only. Make it internal and label it. (TEST-1, CMT-9)
- `Graphics/SpriteMask.cs:11-16, 60-69`: "$D85C" with no label; "as plan.md requires" (CMT-5); the Overlaps summary gives entity sizes. (CMT-11, CMT-5, CMT-10)
- `Graphics/RobotronColour.cs:18`: `CreateFromByte` converts a byte, so it must be `ToColour`. (NAM-13, NAM-8)
- `Graphics/RobotronColour.cs:21-34`: unnamed masks and scales; `Math.Min(255, ...)` can never clamp. Delete it. (NUM-1)
- `Graphics/TextureFactory.cs:43-197, 29, 115`: bare-literal shape calls. `LaserDiagonalSize` is used as the height of the laser column. (NUM-1, NAM-3)
- `Graphics/TextureFactory.cs:43-197`: every `Build…Pattern` returns an array and allocates. Rename `Create…`. (NAM-13)
- `Graphics/TextureFactory.cs:37, 107-111, 174`: public constructor has no summary; a dated note at 108; `// ----` dividers. (CMT-8, CMT-3, STR-1)
- `Graphics/TexturePaths.cs:10`: mutable public array; nothing in src or tests reads it. Stop the generator writing it, or expose read-only. (NUM-7, DEAD-1)
- `Graphics/TextureSet.cs:18-19, 172-173`: about 45 properties, and it builds `BlitterDraw` and `ArcadeText`. Split by area. (STR-1)
- `Graphics/TextureSet.cs:112-172, 115-120, 154-157`: nested calls; counts 2, 3 and 6 as literals; laser sizes that restate `TextureFactory`. (FMT-2b, NUM-1, NUM-6)
- `Graphics/TextureSet.cs:232-337`: public properties with no summary. (CMT-8)
- `Graphics/TextureSet.cs:194-207, 252-253, 240-242`: BerzerkRobot and Gorf summaries need "Port only." The font summary omits the four punctuation glyphs. (FID-4a, CMT-10)
- `Graphics/TunnelEffect.cs:10-46, 59`: class summary is a multi-paragraph write-up with bold and backticks. Cut to one sentence; move the rest to remarks. (CMT-10)
- `Graphics/TunnelEffect.cs:50-74, 136-149, 183-217, 243`: constant summaries say how they are used; test hooks are not last or labelled; `GetRowY` is a `Get` conversion with no summary; history in comments. (CMT-15, STR-5, TEST-1, NAM-13)
- `Graphics/TunnelEffect.cs:303, 315-316, 329-330, 367, 371-373`: `* 2` and `column * 2 + 1` instead of `ArcadePixelsPerByte`; two-dot call to `textureSet.BlitterDraw.GetPaletteIndexColour`; unnamed limits 255 and 151. (NUM-3, STR-11, NUM-1)
- `Graphics/WilliamsLogoBorder.cs:17, 59-61`: the 28 W's are "palette indices" but they are slots. (glossary)
- `Graphics/WilliamsLogoBorder.cs:30-39, 42-55, 87`: `Width` and `Height` have no units. Rename `WidthInArcadePixels` and `HeightInArcadePixels`. Fix the `<param name="logo">` tag. (NAM-2, CMT-8)
- `Graphics/WilliamsLogoPath.cs:16-74, 165, 179`: constant summaries say how they are used; `_inset * 2` converts columns inline. (CMT-15, NUM-3)
- `Graphics/FontPaletteIndices.cs:13-17`: three public members have no summary. (CMT-8)

### Level (collisions and spawning)

- `Level/Collisions/CollisionResponder.cs:28`: ten lambdas cast the base result to a concrete type. Add one generic `Register<TResult>` helper. (SOLID-L)
- `Level/Collisions/CollisionResponder.cs:172`: nested arithmetic in `new IntVector2(...)`. Name the pieces. (FMT-2b, NAM-11)
- `Level/Collisions/CollisionResponder.cs:176`: protected-player response is port-only; the summary does not say so. (FID-4)
- `Level/Collisions/CollisionResponder.cs:54`: an unhandled result type throws `ArgumentOutOfRangeException`. It is a missing response, so throw `InvalidOperationException`. (SOLID-L)
- `Level/Collisions/PlayerContactKillRule.cs:34-39`: `FindDeadlyThingTouching` should be `GetDeadlyThingTouching`. The LINQ chain reaches through to `.FieldEntities`. Rename `robot` to `kindRow`. (NAM-13, STR-11)
- `Level/Collisions/LaserCollisionRule.cs:18-22`: `robot` holds a `RobotKindRow`. The reach-through `GetList(...).FieldEntities` repeats in two other rules. Give `FieldEntities` one method. (NAM-19, STR-18)
- `Level/Collisions/ProtectedPlayerContactRule.cs:11, 20`: remark lists which kinds die, which goes stale. Delete it and point at `RobotKindRow.DiesTouchingProtectedPlayer`. (CMT-4, CMT-17)
- `Level/Collisions/PlayerVsElectrodeCollisionRule.cs:17`: duplicates `RobotVsElectrodeCollisionRule.cs:39-41`. Move to one `ElectrodeList` method. (CON-1, STR-18)
- `Level/Collisions/ICollisionRule.cs:11`: "Finds every pair that is touching" is false for `BrainVictimReleaseRule`. (CMT-12)
- `Level/Collisions/ICollisionScene.cs:21`: `RobotsFrozen()` is a predicate without `Is`. Rename `AreRobotsFrozen()` and update the glossary line 20. (NAM-4)
- `Level/Collisions/CollisionRules.cs:12, 17`: `InArcadeOrder` is a mutable array, and it includes the port-only rule. Expose a read-only list and reword. (NUM-7, FID-4)
- `Level/Collisions/Models/RobotTouchedProtectedPlayerResult.cs:10`: member `Robot` also holds electrodes. Rename `TouchedEntity`. (NAM-19)
- `Level/Collisions/CollisionResponder.cs:92, 128`, `HulkVsFamilyMemberCollisionRule.cs:9-10`, `PlayerRescueRule.cs:10-12`, `HulkWaveSpawner.cs:75-85`: arcade routine cited without a Disassembly bullet, or the reverse. (CMT-11)
- `Level/Spawning/HulkWaveSpawner.cs:18, 36-37, 43-44`: "one hulk in four" and "about three in four" restate the ratio; summaries say how constants are used. (CMT-4, CMT-15)
- `Level/Spawning/HulkWaveSpawner.cs:63-68`: the lambda reads `hulk!.Position` from a variable assigned later. Pass the position as a parameter. Split the `??`. (FMT-2b, null-forgiving)
- `Level/Spawning/HulkWaveSpawner.cs:86`: `FindNextLeftOverSlot` breaks NAM-13. Rename `GetNextLeftOverSlot` and move the search onto the type that holds the places. (NAM-13, STR-18)
- `Level/Spawning/MidWaveSpawner.cs:24, 34`: `_random` is assigned and never read. Remove it. (DEAD-1, STR-15)
- `Level/Spawning/MidWaveSpawner.cs:151`: `SpawnTank` changes the field and returns the tank; its caller discards it. Make it `void`. (NAM-23)
- `Level/Spawning/MidWaveSpawner.cs:61-68, 100-108`: duplicated grunt sizing and clamp. Move the clamp to one helper. (duplication, NAM-11)
- `Level/Spawning/MidWaveSpawner.cs:136-138, 163-164`: rules about Spark and TankShell live in the spawner's remarks. Move them to those classes. (CMT-16, CMT-17)
- `Level/Spawning/MidWaveSpawner.cs:42, 128-129, 142, 170`: nested calls as arguments. Name the pieces. (FMT-2b, NAM-11)
- `Level/Spawning/MidWaveSpawner.cs:47, 82-83, 120`: port-only methods do not say so in summaries; "A wave holds only so many" is vague. (FID-4)
- `Level/Spawning/MidWaveSpawner.cs:86`: `SpawnGrunt(IntVector2 from, IntVector2 landing)` reads only `landing.Y`. Use `int landingY`. `from` is a contextual keyword. (NAM-26)
- `Level/Spawning/MidWaveSpawner.cs:39, 73, 114, 136, 150, 163`: `.ASM` file cited without a routine label or address. (CMT-11, CMT-11b)
- `Level/Spawning/TankWaveSpawner.cs:30, 15`: unnamed `true` for `startFullyGrown`; "the tank start routine" cites no label. (NUM-1, CMT-11b)
- `Level/Spawning/BrainWaveSpawner.cs:33`, `TankWaveSpawner.cs:29`, `BerzerkRobotWaveSpawner.cs:24`: brains, tanks and robots placed with a constant named for hulks or grunts. Give each its own constant. (NAM-9, NUM-1)
- `Level/Spawning/GruntWaveSpawner.cs:12`: one value, four names. Use one interval name with its unit. (NAM-9, NAM-16)
- `Level/Spawning/QuarkWaveSpawner.cs:10`, `SpheroidWaveSpawner.cs:10-11`: remarks describe the entity's choice, not the spawner's. (CMT-16, CMT-17)
- `Level/Spawning/FamilyWaveSpawner.cs:40`: nested call and a three-dot chain. Use `waveSpawnParams.FieldEntities`. (NAM-11, STR-11)
- `Level/Spawning/Models/WaveSpawnParams.cs:45`: spawners reach the same list two ways. Use one. (CON-1, STR-15)
- `Level/Spawning/BerzerkRobotWaveSpawner.cs:18-27`: duplicates `GruntWaveSpawner.cs:21-27`. Extract the shared placement loop. (duplication)
- `Level/Spawning/BrainWaveSpawner.cs:37`: nested `new BrainWaveParams(...)` and `GetNearestSlot`. Name them first. (NAM-11, FMT-2b)

### Tools: RobotronSoundPlayer

- `CommandLine.cs:16`: magic 2 for the word limit. Name it. (NUM-1)
- `Program.cs:133`: usage text hard-codes "at most 15 s", duplicating `PlaybackLength.LimitSeconds`. Build it from the constant. (CMT-4)
- `Program.cs:135, 110`: the search also looks in a `Roms` folder that neither message mentions. Document it or delete it.
- `SoundCatalog.cs:22`: `SoundNumbers` starts at `$00`, which the board drops. Start at 1 and print `$01 to $3F`. (behaviour)
- `PlaybackLength.cs:48`: quiet is counted from the first tick, so a sound that opens with silence reports "went quiet" at once. Count only after the first non-quiet tick. (behaviour)
- `Emulation/Mc6800InstructionSet.cs:46, 167`: `ImmediateByteCycles` is never used. Pass it on line 167. (DEAD-1)
- `Emulation/Mc6800InstructionSet.cs:203`: literal `-1`. Name it. (NUM-1)
- `Emulation/Mc6800Opcodes.cs:14, 17`: the base summaries say "the next byte" only; they cover all addressing modes. (CMT-11)
- `Emulation/Mc6800Cpu.cs:61`: `IsInterruptRequested { get; set; }` is public and settable. Make the setter `internal`. (encapsulation)
- `Emulation/EmulatedSoundBoard.cs:98`: `Run` ignores `maxCycles`, which is documented as unused. Loop or drop it from the interface. (SOLID-I, DEAD-1)
- `Emulation/Pia6821.cs:59, 63`, `EmulatedSoundBoard.cs:78`: computed properties that should be methods (`IsInterruptRequested()`, `GetPortAPins()`, `GetOutputLevel()`). The last is declared on `ISoundBoard`. (NAM-10)
- `PlaybackLength.cs:32, 35, 38, 41`: computed getters should be methods, and bools should be `Has`/`Is` predicates. (NAM-10, NAM-4)
- `SoundCatalog.cs:37, 75, 79-81`; `SoundRomLocator.cs:15`: `Find`, `FindInRefRomAbove` and `ReadSoundTables` should be `Get…`. `playField` here is a `FieldInfo`. Rename `fieldInfo`. (NAM-13, NAM-25)
- `CatalogPrinter.cs:19, 26`, `SoundCatalog.cs:40`: `sound` is an `ISoundRequest`. Rename `soundRequest`. (NAM-25)
- `SpeakerOutput.cs:21, 52`: `Play` and `WaitForQueueToEmpty` return bool and act. Split. (NAM-23)
- `Emulation/Mc6800Alu.cs:50, 184, 195, 238`: ternaries in initialisers with `&&`. Use `if`. (FMT-2)
- `Emulation/Mc6800InstructionSet.cs:228, 278`: ternaries in initialisers. (FMT-2)
- `Emulation/EmulatedSoundBoard.cs:92`: arithmetic and an index in a ternary branch. (FMT-2, FMT-2b)
- `PlaybackLength.cs:35, 48`: ternaries inside arithmetic. (FMT-2, FMT-2b)
- `SoundCatalog.cs:47`: `&&` in a ternary condition with arithmetic in a branch. (FMT-2)
- `SoundPlayback.cs:18`: `wasStopped ? "Stopped." : DescribeEnding(...)` inside `Console.WriteLine`. Use `if`. (FMT-2)
- `PlayerAudio.cs:7, 27, 30`: `PortTicksPerSecond = 60` copies the game's `ArcadeClock`; `-1f` literal; `(byte)(value >> 8)`. Use the game constant and name the rest. (NUM-2, NUM-1)
- `WavFileWriter.cs:50, 52`: literal 8 for bits per byte; nested arithmetic in `file.Write`. (NUM-1, FMT-2b)
- `PlaybackLength.cs:12-13`: `PortTicksPerSecond * 3 / 4`, and a summary that restates it. Name `QuietSecondsToFinish`. (NUM-1, CMT-4)
- `SoundCatalog.cs:16` and `Emulation/EmulatedSoundBoard.cs:56`: `SoundNumberCount = 64` and `SoundLines = 0x3F` duplicate each other. Derive one from the other. (CON-2)
- `Emulation/Mc6800Instruction.cs`, `Mc6800Accumulator.cs`, `Mc6800ConditionCodes.cs`: not in `Emulation/Models/`. Move them. (STR-15)
- `SoundTableRequest.cs:15`, `SoundNumberRequest.cs:13`, `ISoundRequest.cs:9`: `Description` and `Name` are computed; make them `Get…` methods. (NAM-10)
- `SoundNumberRequest.cs:24`, `SoundTableRequest.cs:36`: empty `Tick` bodies ignore the sound engine. Split start-only requests into their own interface. (SOLID-I)
- `BoardSink.cs:11`: `LastPortTick` hands out the mutable buffer. Replace with `CopyLastPortTickTo(Span<float>)`. (mutable state)
- `Emulation/EmulatedSoundBoard.cs:7, 17`, `Emulation/Pia6821.cs:15`: summary names a code identifier; `$D3B6` should cite its label `PLAY_SOUND`. (CMT-11)
- `Emulation/Mc6800Alu.cs:48`, `Mc6800Cpu.cs:132, 193`: value-returning helpers without `Get`, or confirm mnemonic names are an accepted exception. (NAM-13, NAM-23)
- `Emulation/Pia6821.cs:75, 122`: register 3 only in the default arm. Add it explicitly. (correctness of intent)
- Private fields with no summary across the tools. (CMT-8)

### Tools: SpriteExtractor and config

- `tools/SpriteExtractor/Program.cs:561, 586`: the Pass B parser reads a following header line `LABEL FCB w,h` as data and can complete the count with wrong bytes. Check the header first. (behaviour)
- `tools/SpriteExtractor/Program.cs:571-572`: FDB words are written low byte first, but the 6809 FDB is big-endian. Write the high byte first. (behaviour)
- `tools/SpriteExtractor/Program.cs:455, 495`: `GamePalette` and `Rgb` are nested in `Program`. Give each its own file. (STR-3)
- `tools/SpriteExtractor/Program.cs:8-9, 31-39, 170-174, 177-182, 205-209, 739, 742-743`: dated quotes, playtest rounds, history, and a "reverted" anecdote in comments. Keep the present-tense rule. (CMT-3, CMT-5)
- `tools/SpriteExtractor/Program.cs:781, 784, 791-794, 799, 805-809, 856, 474-491, 521`: magic numbers for bytes per pixel, PNG bit depth, CRC polynomial, size caps. (NUM-1)
- `tools/SpriteExtractor/Program.cs:265, 436, 635, 649, 725, 771, 789, 794, 856`: ternaries with calls or arithmetic. (FMT-2)
- `tools/SpriteExtractor/Program.cs:53, 360, 376, 511, 531, 595, 651, 688, 748, 779, 812, 823, 848, 871`: private members with no summary. (CMT-8)
- `tools/SpriteExtractor/Program.cs:144, 346, 513, 519-520, 788-790, 798, 814-815, 823, 873`: names like `off`, `w`, `h`, `m`, `b`, `c`, `fs`, `ms`, `zs`, `dir`. Rename. (NAM-26, NAM-5, NAM-6)
- `tools/SpriteExtractor/Program.cs:1`: LF line endings; the repo requires CRLF. (.editorconfig, .gitattributes)
- `src/Robotron2084/Content/Effects/ColourCycle.fx:1-2, 16, 20-21, 158-159`: a milestone ("M4") and a progress log in the header; "used to" and an author quote. Keep the present-tense rule and delete the rest. (CMT-3, CMT-5)
- `Directory.Build.props:11-12`: Roslynator 5.0.0 (5.0.1 exists) and Threading.Analyzers 18.12.1 (18.13.4 exists). Bump, then rebuild. (versions)
- `global.json:1-5`: no SDK pin. Add `"sdk": { "version": "10.0.405", "rollForward": "latestPatch" }`, and pin `LangVersion`. (build reproducibility)
- `.gitignore:440-441`: `.claude/settings.local.json` is not ignored. Add it. (secrets and local settings)
- `.gitattributes:10-11`: the comment says "265 sprite sheets" and "only .png"; the repo has 280 PNGs and 45 ogg files. Fix the comment. (CMT-4)
- `src/Robotron2084/Content/Content.mgcb:28-29` (and every sprite entry): `ColorKeyEnabled` and `ColorKeyColor` are inert now but would delete any magenta texel later. Remove them. (behaviour risk)
- `.editorconfig:36-40`: CS1591 block is duplicated; no final newline. (formatting)
- `tools/encode-berzerk-word.json:2-74`: one-space indent; `.editorconfig` wants two. (formatting)

---

## Nit

Grouped by slice. Each is minor; the reviewers' one-line wording is kept.

- **Level:** "spec" in `PlayField.cs:290, 617`; `PlayField.cs:273-294` numbered step comments; `LivesCounter.cs:6` "men"; `WallDoor.cs:22, 24` missing field summaries; `PlayerKilledSpeech.cs:15` `Handle` name; `PlayfieldWall.cs:14` stale cref; `DifficultyTuning.cs:213-214` indentation.
- **Entities:** `EntityList.cs:9-13` "and" four times in the summary; `GruntList.cs:27, 35` duplicated filter; `FamilyList.cs:70`, `SpheroidList.cs:18` return int without `Get` (the standard's own examples disagree, so the author should choose); `FamilyList.cs:78` "slot" vs "Index" rule conflict; `StripEffectKind.cs:16` `Explode` is a verb; `QuarkWaveParams.cs:43-44` `MaxSpeed` has no unit; `EntityLifeExtensions.cs:10-12` hard-wrapped remark.
- **States:** the many nits in the States list above, including `SettingsState.cs` `Close` vs `Leave` naming, `MainMenuLine.cs:1` unused using, `MainMenuState.cs:455` cached `TimeSpan`, `ScoreEntryCeremony.cs:34` mixed idiom, `PlayingState.cs:202-203` SkipWave not marked temporary (memory: skip-wave keys are temporary), `InterludeSprite.cs:22, 42` `with` on Rectangle (compile not verified).
- **Audio:** `Sound.cs:179, 181` "level" for a wave; `PcmSound.cs:9` mutable array in a record; `StereoPanner.cs:18-23` tuning value outside `Tuning/`; `StereoPlacement.cs:22` `offsetFromCentre` name; `Sound.cs:195` sound-number range "1 to 63" vs "0 to 63"; `BoardSound.cs:3` restates count; `SpeechFolders.cs:11, 18` "GORF" vs "Berzerk" casing and repeated `"Speech/"`; `SoundTables.cs:45, 189` stray period line.
- **Synthesis:** `LightningNoise.cs` duplicated constants; `WhiteNoise.cs` summary omits a cycle; `HyperSound.cs:141` summary names the wrong instruction; `SpinnerSound.cs:75` returns and mutates; `FilteredNoise.cs:168, 179, 238-239` vocabulary and unexplained arithmetic; `OscillatorSound.cs:269, 381` bare verb and unclear name; `ScreamSound.cs:43-46` summary vs `MixTones`; `SingSound.cs:52, 63, 61` summaries and literals; `SquareWaveSound.cs:131, 148, 78-82` mutating bools and missing summaries; `WaveTableData.cs:70, 172` name clash and long line.
- **Graphics:** `BlitterDraw.cs:24, 36, 113` "SlotId" shader parameter is a retired word (rename `PaletteIndexId` in the `.fx` too); `Presentation.cs:2-4` blank line in usings, and the name is close to the glossary's "presentation page"; `SpriteCollision.cs:26`, `IPixelCollision.cs:16`, `SpriteMask.cs:102` parameters `a` and `b`.
- **Hud/Input/Palette/Tuning:** `Hud/HighScorePageHold.cs:60`, `HighScorePrintSequence.cs:40-47`, `Palette/HighScorePalette.cs:152` predicates without `Is` or `Has`; `HighScoreTableLayout.cs:48` test-only constant; `Input/Models/InputBinding.cs:31-38, 76, 85, 212` magic 3 in direction math; `Input/Models/ActionBinding.cs:19-37` property computes text; `Input/ControlCapture.cs:49, 55` `pad` is an index; `Palette/GamePalette.cs:149-153` and others, magic numbers; `Tuning/WavePaletteTables.cs:22-24` palette "slots"; `Tuning/ScoreBurstTuning.cs:17, 48, 63` "palette slot" and an unclear name; `Tuning/CollisionSizes.cs:40, 82` port-only not stated; `Tuning/TransporterTuning.cs:15-17, 22, 37-42, 97-99` broken wraps.
- **Attract/Score/Persistence/Core/root:** `AttractMovie.cs:42` "test hook" but public; `Core/ArcadeRandom.cs:6` `RRF.ASM` without label; `GameSettings.cs:3-41, 264-265` summary as a ROM address list; `AttractObjectMachine.cs:7`, `AttractSequence.cs:23` "post" (glossary); `RobotronGame.cs:129-130` `_renderTarget2D` and `_spriteBatch` never disposed.
- **SpriteExtractor:** `Program.cs:150, 408`, `144, 399-403` `int` products can wrap (use `long`); `Program.cs:399-412` malformed rows skipped silently; `Program.cs:61` ROM read before argument checks; `Program.cs:850-860` CRC table rebuilt per call; `Program.cs:270-271` `sourceDir` array of one; `Program.cs:320-332` duplicate `TankShell.png` row; `CodeMetricsConfig.txt:4-6` comment lists only part of what counts; `SpriteExtractor.csproj:8-9` duplicates the props file; `Program.cs:733` `SolidNames` placement.

---

## Notes for the author

- The reviewers' Should-fix and Nit lists are condensed above. Where a reviewer capped at 40, some lower-priority items were dropped. Those were listed in each reviewer's report as "not reported" and are not repeated here.
- Items marked "unverified" or "reviewer's claim" were not checked by me against the ROM, the notes, or a build.
- The most valuable single change is turning on `GenerateDocumentationFile` for the game, once the CS1591 backlog is planned. It is also the only way the CMT-8 rule can be enforced by the compiler.
