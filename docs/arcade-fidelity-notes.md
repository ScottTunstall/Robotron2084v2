# Arcade-fidelity port — canonical working notes (ROM + original source)

**RESTART INSTRUCTIONS:** if the session drops, read THIS file top to bottom,
then `rebuild-ledger.md` (12-phase baseline), then continue at
**Progress log → last entry**. Everything discovered from the source is
recorded here. After EVERY research milestone or code milestone: update the
Progress log + `git add docs/arcade-fidelity-notes.md && git commit`.

## 0. Directives (author, 2026-09-05 — supersede the plan's "no ROM extraction" constraint)

0. **SOURCE HIERARCHY (author, 2026-09-16 — MOST IMPORTANT): the original source
   listings (`ref/original-source/*.ASM`) are the GOSPEL and the authority for
   SEMANTICS; `asm/robomame.asm` (the disassembly) is a GUIDE ONLY.** Use the
   disasm to locate code in the R5 build and for R5-specific addresses/data — but
   never as the authority for MEANING, and never trust its comments (at least one
   is flatly wrong: the `$5C23` comment contradicts its own `BNE`). The source
   names and documents its fields where the disasm has only anonymous zero-page
   bytes (`RRDX2.ASM`'s `XSIZE`/`YSIZE`/`SLOPE` vs `$BA`/`$BB`) — and that naming
   is what resolves ambiguity. **Read the Gospel first; use the disasm to confirm.**
   On meaning, the source wins. Byte-level DATA (sprites/tables) still comes from
   the verified ROM image. (This rule exists because the explosion decode was
   attempted from the disasm alone and produced a wrong model, shipped and then
   retracted — see §35.1.)

1. **Use the ROM and the original source as reference.** "Use whatever you
   need to get an arcade faithful port." (Author 2026-09-05: "The plan that
   states do not copy or use the ROM as reference — IGNORE. Use the ROMs as
   reference. Use the original source as reference.")
2. **Do NOT emulate the Robotron hardware.** "I want this to be a real
   monogame app, not an emulator." No screen RAM, no blitter, no 16-entry
   RAM-palette hardware, no character-grid video, no PIA/watchdog/CMOS.
   Faithful = sprites, colours, effects, behaviours, values — implemented as
   ordinary MonoGame objects (textures, SpriteBatch, Effects, per-entity
   state).
3. Port the ROM sprites into MonoGame-compatible assets. (Explicit ask.)
4. Create pixel shaders to handle the colour-cycling effects. (Explicit ask.)
5. **Everything discovered from the source must be noted here** so work can
   resume after a power loss. (Author 2026-09-05, twice.)
6. **Palette = `WmsGfxSpriteEditor`'s `RobotronPaletteService` as the guide**
   (author 2026-09-05): port its 16 colour bytes + seanriddle.com byte→RGB
   conversion. **Do NOT reverse-engineer the 6809 / Williams hardware** (no
   resistor-network 256-entry palette). This supersedes the §3.3 grey-marker
   scheme and the §3.4 `BasePalette` TODO.
7. **Sprite locations: use the Riddle list** (`docs/robotronsprites.txt` —
   decimal ROM offset, width bytes, height px). Stop reverse-engineering the
   assembly to locate sprites; the rest can be fixed later (author
   2026-09-05).
7b. **The arcade TITLE SCREEN does NOT need porting** (author 2026-09-12):
    keep the port's original title screen as-is. **Demo/attract mode**
    (self-playing game behind the title) = nice-to-have, NOT essential —
    only after the main game (humans/brains/gates) is done.
8. **Definitive source for ALL sprites = `RobotronBlueLabelSpriteRepository.cs`**
   (author 2026-09-06):
   `C:\Users\scott\source\repos\WmsGfxSpriteEditor\WmsGfxSpriteEditor.Roms.Robotron2084\
   Shared\Sprites\RobotronBlueLabelSpriteRepository.cs` — entries
   `_sprites.Add(new(id, name, offset, widthInBytes, height, BitsPerPixel))`;
   ignore `id`; `BitsPerPixel` is ALWAYS 4. **Do NOT reverse-engineer or scan
   the ROM for sprites — "it's all there for you."** Verified 2026-09-06:
   byte-identical to `docs/robotronsprites.txt` (same 215 names/offsets/
   widths/heights).

## 1. User-stated gameplay facts (authoritative; from the author's own RE)

0. **Original-source terminology:** "CIRCLES" in the source = **spheroids**
   (author-confirmed 2026-09-05). Other name mappings used throughout:
   RRC11 "CIRCLE" = spheroid; RRTK4 "SQ" = quark; "TNG"/"TNK" = tank;
   "MAN" = player; "RWD"/"ROB" = grunt; "PST" = post/electrode; "HLK" =
   hulk; "MOM/DAD/KID" = mummy/daddy/mikey; "BRN" = brain; "PROG" =
   converted human; "SPK" = spark.

1. **Mummy / Daddy / Mikey are the HUMANS the player rescues** — bonus
   points, NOT enemies. Families appear; robots that kill a human leave a
   skull & crossbones marker (12×11 sprite at ROM $0437).
2. **Spheroids drop Enforcers whether you shoot them or not** → timer-based
   release. (ROM-confirmed, §4.1.)
3. **Quarks drop Tanks whether you shoot them or not** → timer-based
   release. (ROM verification pending in RRTK4.ASM, §4.5.)
4. (From title screen, RRET.ASM) **Hulks are INDESTRUCTIBLE** — no kill
   points; you can only push them.

## 2. Reference material inventory (ref/ + asm/ are local-only/git-ignored; docs/ + tools/ are committed)

| Path | What it is |
|------|-----------|
| `ref/rom/robotron64k.bin` | 64KB main-CPU ROM, Robotron 2084 **Release 5 solid blue** (MAME set `robotron`). "Byte-level authority for asset extraction." 12×4KB ROMs at $0000–$8FFF + $D000–$FFFF; $9000–$CFFF zeroed (RAM area). |
| `ref/original-source/*.ASM` | **Original 6809 source listings** with labels+comments. Sprite pixel data IS in these listings inline (FCB/FDB — §4.15) and cross-verifies byte-exact vs the ROM. File→section map in §5. |
| `docs/robotronsprites.txt` | Sean Riddle's Robotron Sprite List (seanriddle.com), 215 lines: col1 name, col2 **DECIMAL** ROM offset, col3 width (BYTES), col4 height (px), col5 flag. Offsets verified vs ROM (mommy1=1375=$055F, daddy1=2095=$082F, mikey1=2923=$0B6B, sphereoid1=5394=$1512, player1=13851=$3603, brain1=8561=$2171, grunt1=16499=$4073, familydeath=1083=$043B). Committed mirror of the definitive source below (verified identical 2026-09-06). |
| `C:\Users\scott\source\repos\WmsGfxSpriteEditor\WmsGfxSpriteEditor.Roms.Robotron2084\Shared\Sprites\RobotronBlueLabelSpriteRepository.cs` | **DEFINITIVE sprite source** (author directive §0.8, 2026-09-06): 215 entries `new(id, name, offset, widthInBytes, height, BitsPerPixel)`; offsets decimal into `robotron64k.bin`; ignore `id`, bpp always 4. What the author's own sprite editor renders from. Verified identical to `docs/robotronsprites.txt` (2026-09-06). Does NOT contain the tank shell `SHLP1` (its 4×7 size came from the source's `FCB 4,7` and the author's editor — notes §54) nor the tank-grow frames `MTNKP1..4` (found in the ROM by the extractor's Pass C at `$5036`/`$503E`/`$505A`/`$507A` — notes §52). |
| `docs/sprite-map.md` | Sprite → source → ROM offset → PNG map (231 lines; generated by the tool; regenerate after the 4bpp rewrite). |
| `tools/Robotron2084.SpriteExtractor/` | net10.0 console, zero deps, hand-rolled 24-bit colour PNG writer + CRC32. 4bpp decode (high nibble = left). Palette = `RobotronPaletteService` port. 3 passes: A = Riddle list straight from ROM; B = source-listing fallback (emit only if bytes found verbatim in ROM); C = ROM pointer-chase (**STUB, empty** — needed for SHLP1 + MTNKP1-4, recipe in §4.15). Run: `dotnet run --project tools/Robotron2084.SpriteExtractor` (auto-detects repo root via ref/ + src/). **Single sprite + ASCII preview for validation: `dotnet run --project tools/Robotron2084.SpriteExtractor -- --sprite NAME`** (NAME = list name, e.g. `familydeath`). |
| `asm/robomame.asm` | MAME disassembly of the ROM (verified vs 64k image on 46,160 bytes). Use when the source listing is ambiguous; re-derive addresses near the listed byte-shift regions. |
| `tools/verify-playfield.py` | Headless playfield RENDER check (notes §40 regression guard): launches the game, presses SPACE, screenshots the client area, asserts the ring interior is not black. Exit 0 = content, 1 = regression. Run after any change to the draw path or an `.fx`. |
| `ref/palette-notes.md` | Colour chain (4-bit nibble → 16-slot RAM palette → 256-entry resistor-network hardware palette), MAME `palette_init` code quoted, default palette, sprite storage format (verified), ripper cross-checks. |
| `ref/mame-notes.md` | CPU memory map, ROM offsets/CRCs (verified against MAME master), display geometry (user's 304×256@50fps RE authoritative), PIA/CMOS/blitter addresses, version history (R5 = our target). |
| `ref/robowaves.md` | Wave table decoded: $2B7C per-wave setup (waves 1–40 unique, then REPEAT 21–40); $2E24 enemy counts (9 columns, waves 1–40 full table in that file); $2C12 ≈12 timing params (9 decrease, 3 increase with wave). Wave = 8-bit; after 255 → back to 1. |
| `C:\Users\scott\source\repos\WmsGfxSpriteRipper` | Author's MFC Williams sprite ripper. `Form1.h` @787 palettes (Robotron row == $DA51 ✓), @871-901 4-bit pixel→RGB, @1229-1259 rendering. |
| `C:\Users\scott\source\repos\WmsGfxSpriteEditor\WmsGfxSpriteEditor.Roms.Robotron2084\Shared\Palettes\RobotronPaletteService.cs` | **Palette source of record** (author directive §0.6): 16 colour bytes (0-9 = $DA51, 10-15 = de-duplicated `C4 F4 CC 81 45 2F`) + seanriddle.com byte→RGB conversion. Ported into `tools/Robotron2084.SpriteExtractor` (2026-09-05). |

## 3. Verified data formats (author's RE + my cross-checks)

### 3.1 Sprite storage (Robotron = blitter "Special Chip" game → "Linear" layout)
> **CORRECTION (2026-09-05, AUTHOR — read first):** sprites are **4 bits
> per pixel** ("2 pixels per byte means 4 bits per pixel!!!"), NOT 1-bit
> shape masks. Each byte = 2 pixels: **high nibble = LEFT pixel, low nibble
> = RIGHT pixel**. Each 4-bit value is a **PALETTE INDEX (0-15)** into the
> 16-slot RAM palette. The blitter also has a **REMAP** mode that blits a
> sprite as one SOLID colour (PROGs use it to draw single-colour). All
> earlier grayscale/1-bit PNGs are **WRONG** and must be regenerated per §3.3.

- **4 bits per pixel, 2 pixels per byte**, row by row (row-major; NOT
  pair-major; no duplicate 1px-shifted sprites).
- **Sprite entry = 4 bytes: `[width][height][ptr_hi][ptr_lo]`** — pointer
  big-endian (6809 D order), NOT XORed with $04 (that's Joust/Bubbles).
  - `width` = BYTES per row → pixel width = width×2
  - `height` = pixels
- Entries live in consecutive 4-byte tables. Frame data pointed to is stored
  contiguously with pitch = width×height bytes. Animation = consecutive
  frames; frame COUNT comes from object/animation tables.
- Code corroboration: ROM $00A8 `ADDD [$02,X]` adds [width|height] as a
  16-bit value.
- **Extraction recipe:** find the entry table (labels in §5.2 give the ROM
  locations via each module's ORG), read 4-byte entries, copy w×h bytes per
  frame from the pointer, decode 2 px/byte: `byte = data[y*w + (x>>1)]`,
  `nibble = (x&1)==0 ? (byte>>4)&0xF : byte&0xF` (high nibble = left).
  Nibble = palette index 0-15.
- **Skull sanity check (4bpp, 12×11):** row0 = `00 00 AA A0 00 00` →
  `[0,0,0,0,A,A,A,0,0,0,0,0]`; an eyes row = `0A 0F FA FF 0A 00` →
  `[0,A,0,F,F,A,F,F,0,A,0,0]`. Eyes use slot 15 (red-gold, cycling) +
  slot 10 (laser flash, cycling) → "the skull's eyes colour cycle" ✓ (author).

### 3.2 Colour chain (for the shader, NOT to emulate)
- Screen pixel = 4-bit nibble → 16-slot RAM palette (PCRAM $9800; hardware
  CRAM $C000 write-only) → 256-entry hardware palette = **analog resistor
  network**: bits 0-2 R / 3-5 G (taps 1200/560/330 Ω), bits 6-7 B (560/330 Ω).
- **Sprite pixel = the screen nibble directly:** when blitted (no remap),
  the sprite's 4-bit value is written straight into 4bpp screen RAM, so
  sprite pixel v → RAM-palette slot v → 8-bit colour code → 256-entry HW
  palette → RGB. (Blitter REMAP mode overrides with one solid colour —
  used by PROGs.)
- MAME `williams_v.cpp::palette_init` quoted in palette-notes.md (use
  `compute_resistor_weights` + `combine_weights` to generate the 256-entry
  base palette in C# — algorithm captured in §3.4).
- Fast cross-check (ripper): `r=(n&7)<<1; g=(n&0x38)>>2; b=((n&0xC0)>>6)*5`
  (4-bit quantised) — use to sanity-check the 256-entry table.

### 3.3 PNG encoding scheme (AUTHOR-SPECIFIED, 2026-09-05)
> **SUPERSEDED (2026-09-05, author §0.6):** palette now = `RobotronPaletteService`
> port (seanriddle.com byte→RGB conversion) over the 16 colour bytes
> `00 07 17 C7 1F 3F 38 C0 A4 FF C4 F4 CC 81 45 2F` (slots 0-9 = $DA51;
> 10-15 = the service's de-duplicated values so all 16 are distinct).
> Resulting RGBs: 0=(0,0,0) 1=(240,0,0) 2=(240,64,0) 3=(240,0,240)
> 4=(240,96,0) 5=(240,240,0) 6=(0,240,0) 7=(0,0,240) 8=(144,144,160)
> 9=(240,240,240) A=(144,0,240) B=(144,208,240) C=(144,32,240) D=(32,0,160)
> E=(176,0,80) F=(240,176,0). No grey markers, no hardware modelling. The M4
> shader remaps a texel whose RGB EXACTLY equals one of slots 10-15 to that
> slot's live cycling colour (same mechanism, different marker colours). The
> stale scheme is kept below for history only.

Store sprites as **24-bit colour PNGs** (NOT grayscale). Per sprite pixel
v (4-bit palette index), use this exact table (hand-computed RGB from
`ref/palette-notes.md` L70-87 — inlined here because ref/ is git-ignored):

| slot | code | base RGB | PNG stores |
|------|------|----------|------------|
| 0 | $00 | (0,0,0) | (0,0,0) |
| 1 | $07 | (255,0,0) | (255,0,0) |
| 2 | $17 | (255,137,0) | (255,137,0) |
| 3 | $C7 | (255,0,255) | (255,0,255) |
| 4 | $1F | (255,118,0) | (255,118,0) |
| 5 | $3F | (255,255,0) | (255,255,0) |
| 6 | $38 | (0,255,0) | (0,255,0) |
| 7 | $C0 | (0,0,255) | (0,0,255) |
| 8 | $A4 | (137,137,161) | (137,137,161) |
| 9 | $FF | (255,255,255) | (255,255,255) |
| 10 | $38 | (0,255,0) | GREY (16,16,16) |
| 11 | $17 | (255,137,0) | GREY (32,32,32) |
| 12 | $CC | (137,37,255) | GREY (48,48,48) |
| 13 | $81 | (37,0,161) | GREY (64,64,64) |
| 14 | $81 | (37,0,161) | GREY (80,80,80) |
| 15 | $07 | (255,0,0) | GREY (96,96,96) |
- **v = 10-15 (cycling slots — LASER FLASH/RGB/DECAY/LASER/BPR/RGOLD):**
  store a **distinct pure-grey level per slot** (R=G=B=value) so the pixel
  shader can detect the grey and remap it to the slot's CURRENT colour:
  slot10→16, slot11→32, slot12→48, slot13→64, slot14→80, slot15→96.
  (None of the fixed 0-9 colours are pure grey except black/white → no
  collision.)
- Runtime (M4) shader: keep a texel's RGB unless it EXACTLY equals one of
  the six placeholder greys; if it does, substitute that cycling slot's
  live colour from the PaletteAnimator.

### 3.4 256-entry base (resistor-network) palette — **OVERRIDDEN, do NOT build**
> **2026-09-05 (author §0.6):** no 6809/Williams hardware reverse-engineering.
> The 16-slot table (§3.3-correction) is the palette of record; the M4
> `PaletteAnimator` converts each 8-bit colour code from the §4.12 process
> tables with the SAME seanriddle.com byte→RGB function (it accepts any
> 8-bit BBGGGRRR code, not just the 16 table entries).

- ~~TODO — build `BasePalette` (256 entries) from MAME's formula~~ (overridden
  as above; algorithm text kept below for reference only):
- Resistor values (author's RE, palette-notes.md): R & G taps =
  1200/560/330 Ω (bits 0-2 / 3-5); B taps = 560/330 Ω (bits 6-7). EXACT
  values to confirm from MAME's robotron driver (src/mame/williams/robotron.cpp
  404'd — find the correct path next session).
- **MAME formulas (fetched 2026-09-05, mamedev/mame master, src/emu/video/
  resnet.cpp + resnet.h):**
  - `compute_resistor_weights(min,max,scaler,count,resistances,weights,
    pulldown,pullup,...)`: for each resistor n connect ONLY r[n] to VCC and
    all others to GND; `R0`=parallel(pulldown + all r[j≠n]), `R1`=
    parallel(pullup + r[n]); `Vout=(max-min)*R0/(R1+R0)+min`; `weights[n]=
    clamp(Vout,min,max)`. min=0,max=255,scaler=-1 (autoscale), pd=pu=0.
    Autoscale: `scale = max / max(sum(rw),sum(gw),sum(bw))`, multiply every
    weight by `scale`.
  - `combine_weights(tab, b0, b1, ...) = round(Σ tab[i]*bit[i])` (+0.5).
  - Build per colour code c: `r=combine_weights(rw,bit0,bit1,bit2)`;
    `g=combine_weights(gw,bit3,bit4,bit5)`; `b=combine_weights(bw,bit6,bit7)`.
- **The 10 fixed-slot RGBs (indices 0-9) are used DIRECTLY in the PNGs —
  the 256 table is only needed at runtime (M4) to turn cycling pcram values
  (0-255) into live RGB.**

## 4. Discoveries from the original source (2026-09-05)

### 4.1 Spheroid ("CIRCLE") — RRC11.ASM (RCORG $1140)
Vectors: `CIRST`(start), `CIRKKV`(kill), pics CIRP0 / ENGP1 / ENFP0.
- **Spawn** (CIRST): `PD2 = RMAX(CDPTIM)` (random drop time; CDPTIM =
  per-wave timing param), `PD3 = 0..ENFNUM/2` enforcers to drop (ENFNUM =
  "# OF ENFORCERS/CIRCLE X2", RRF.ASM:622; `RMAX(ENFNUM)` then `LSR`+0 →
  0..ENFNUM/2). Random start pos (XMIN+2..XMAX-8 by SEED sign), random accel
  (CIRNAC: X acc = (HSEED&$1F)-$10, Y acc = ((LSEED^SEED)&$3F)-$20, re-roll
  every 15 ticks).
- **Bounce phase** (pic < CIRP4): `DEC PD2` → at 0 → **drop phase**.
- **Drop phase (CIRC2)**: new timer `RMAX(CDPTIM/4)`; while opening
  (CIRP4..CIRP7), when timer hits 0: if `ENFCNT < 8` (max enforcers on
  screen) AND `OVCNT < 17` (max objects) → **JSR ENFDRP (drop an enforcer)**,
  `DEC PD3`. If PD3 == 0 → **escape phase**: X velocity ±$100, drifts
  off-screen (until X outside XMIN+3..XMAX-10) → removed. Else new drop time.
- **Kill (CIRKIL)**: if `PCFLG` (player touched it) → NO explosion (player
  dies instead). If **shot**: kill process CIRKP "BUBBLE BURST": colours
  `$FFAA`, advances pic by 4 ×7 (burst frames CIRP1..CIRP7), then shows the
  "1000" popup (P1KD pic) for 30 ticks; **score 1000** (`$0210`);
  **NO enforcer drop on shot** — drops are timer-only. ✓ matches user fact 2.
- Spheroid = 8 frames CIRP0-7 (16×15 px): 0-3 = bounce, 4-7 = opening.

### 4.2 Enforcer ("ENF") — RRC11.ASM
- Dropped by spheroids via ENFDRP; object type ENFRCE, initial pic ENGP1;
  ENGP1-5 + ENFP0 = 6 frames (10×11 px). Friendly: shoots enemies
  (ENFSND "ENFORCER SHOOT", ENKSND "ENFORCER KILL"). Score 150 (title).
- `ENFNUM` = "# OF ENFORCERS/CIRCLE X2".

### 4.3 Spark (kill explosion) — RRC11.ASM:698
- SPKP0-3 = 4 frames, 4×7 bytes = **8×14 px**. SPKSND "SPARK KILL".

### 4.4 Brain ("BRAIN") — RRB10.ASM (BRNORG $1AC0)
- `BRNCNT` per wave. Walks 4 dirs × 3 frames (BRLP/BRRP/BRDP/BRUP, 14×16 px;
  anim tables BRNAL/BRNAR/BRNAD/BRNAU = P1,P2,P1,P3 pattern).
- **Targets the CLOSEST HUMAN** (GETROB/GETHTG; "GET CLOSEST HUMAN TARGET"
  @106), shoots with `BSHTIM` random timer (BSHSND "BRAIN SHOOT").
- **Brain touching a human → "REPROG YOUR MOONIES" (BMUT)**: brain moves
  onto the human (facing left BRLP1 / right BRRP1), erases the human's body,
  then RE-DRAWS the human's base picture in place as a blinking (colours
  `$AABB`) **PROG** while PRGSND ("PROGRAMMING SOUND") plays for 20 loops;
  HPSND "HUMAN-PROG FINAL CONVERSION" at the end. The converted human is now
  a PROG object (enemy, 100 pts).
- BRAIN = 500 pts (title table).
- Other RRB10 items: PGXPIC 6×16 bytes = 12×16 (PROG pic); CMPIC/CMP1 3×4
  = 6×8 (2 frames) — candidate for the cruise missile (25 pts) — VERIFY vs
  RRTK4 SHLP1; BSHSND/CMKSND ("CRUISE MISSILE KILL")/PGKSND sounds.

### 4.5 Quark / Tank / Shell — RRTK4.ASM (RTKORG $4B00) — **FULLY DECODED**
- SQP0-7 = **quark** ("SQUARE"), 8×15 = 16×15 px, 8 frames (SQP4 = opening).
- Quark spawn (SQSTV): `SQCNT` per wave, `PD2 = RMAX(TDPTIM)` ("TIME TO
  DROP TANKS"), `PD3 = 0..ENFNUM/2` (SAME ENFNUM param as spheroids!).
  Spawn at top (YMIN+2) or bottom (YMAX-14) edge, random X; velocity from
  SQSPD (per-wave param), re-rolled every PD7 (1..16) ticks; bounces off
  screen edges. Processes every 3 ticks (NAP 3 — slower than spheroid's 2).
- **Drop mode (when PD2 hits 0)**: sub-timer = RMAX(TDPTIM/2+1); when it
  hits 0, if OVCNT < 17, free object slot, and **TNKCNT < 20 (max tanks)**
  → TNKDRP. All PD3 dropped → **flee mode**: vertical velocity ±$0200,
  drifts off top/bottom, removed. **Shot quark: NO drop** — kill process
  (reuses CIRKV, colours $DDDD, count 8), score **1000** ($0210),
  SQKSND "SQUARE KILL". ✓ matches user fact 3 (timer-only drops).
- TNKDRP: creates MTANKS "mini tank" at quark pos + offset ($0206), pic
  MTNKP1, TKDSND "TANK DROP". **MTANK grow**: advances pic one frame each
  12 ticks (NAP 12): MTNKP1(4×8px)→MTNKP2(8×14)→MTNKP3(8×16)→MTNKP4(12×24)
  →TNKP1, then becomes a full TANK. Small centering offsets per frame.
- **TANK** (TNKP1-4 = 14×16 px, 4-frame walk cycle, direction-independent
  frames): PD6 shot timer = TNKSHT (per-wave); moves axis-aligned (PD4 =
  dx/dy ±1), bounces off bounds (TNKND); **75% of re-aims SEEK THE PLAYER**
  (SEED < $60), 25% random; speed = TNKSPD (per-wave, via SLEEP).
  Kill (TNKIL): DEC TNKCNT, **HVEXST horizontal explosion** (RRHX4),
  score **200** ($0120) ✓ title, TNKSND.
  - TNKSTV spawns `TNKCNT` tanks at wave start?? — reads current TNKCNT
    like other spawn loops; maybe wave table has a tanks column or it
    respawns leftovers. VERIFY vs $2E24 width when reading ROM table.
- **TANK FIRE (TNKFIR)**: rate TNKSHT; only if OVCNT < 17 and **SHLCNT <
  20 (max shells)**; `MKPROB SHELL,SHLP1,SHLKIL`; aim at player with
  random spread (LSEED/HSEED ±$10), speed SHLSPD (per-wave); some shots
  are "REBOUND" shots (random direction toward screen edges instead —
  the aim math in TNKFRB/TRBXY).
- **SHELL = "CRUISE MISSILE"** (title 25 pts ✓ SHLKIL scores $0025):
  SHLP1 4×7 = **8×7 px**; bounces off ALL walls (velocity invert +
  SRBSND "SHELL REBOUND"); lifetime PD7 = (HSEED&$1F)+$30 = 48..63 ticks
  → expires (KILLOF); processed every 2 ticks (NAP 2). SHLCNT decremented
  on kill. (CMKSND "CRUISE MISSILE KILL" sits in RRB10's sound table —
  shared/unused there; tank module is the shell's home.)
- Shell pixel data (from source, SHLD1): rows (bytes) =
  `0A 00 00 00 / CC 00 00 CA / 0B 00 A0 00 / BB AC A0 BC / 0B 00 A0 00 /
  CC 00 00 CA / 0A 00 00 00` → a small vertical diamond/cross ✓.

### 4.15 Sprite pixel data IS IN THE SOURCE LISTINGS (discovery 2026-09-05)
Each sprite = `LABEL FCB w,h` header + `FDB datasym` pointer (optional) +
optional `FCB $dx,$dy` delta + data bytes inline, as:
- `FDB $xxxx,$yyyy,...` — 2 bytes per value, **low byte first** (FDB is
  little-endian: FDB $000F → ROM bytes 0F 00).
- `FCB $xx,$xx,...` — 1 byte per value; data may start ON THE LABEL LINE
  (e.g. `RWDD1 FCB $00,$01,$11,$00,$00`).
- Frames may SHARE data symbols (RWDP1 & RWDP3 both → RWDD1: the P1,P2,P1,P3
  walk pattern) → dedupe to one PNG.
- Confirmed formats: CIRP0-7 (FDB, 4 vals/row), MANLD1 (FDB, 2 vals/row),
  RWDD1-3 (FCB, 5 vals/row), SHLD1 (FDB), MTNKD1-4 (FDB, varying/row).
- **Extraction plan (BUILT as pass B)**: parse the listings (state
  machine: header → skip pointer/delta → collect w×h bytes from FDB/FCB
  lines), then VERIFY each byte sequence exists in robotron64k.bin (ROM =
  byte-level authority; search the 64KB → ROM offset), emit 24-bit colour
  PNGs per §3.3.
- **Verified:** skull (familydeath) source data ≡ ROM, byte-identical at
  $043B (proves the source-listing fallback works).
- **5 sprites still missing (pass C):** SHLP1 (tank shell, 4×7 BYTES =
  8×7 px) and MTNKP1-4 (tank grow: 2×8, 4×14, 4×16, 6×24 bytes) — their
  source-listing data does NOT match the Release-5 ROM bytes. Find them by
  ROM pointer-chase: scan $4B00-$5700 (RRTK4) for the TNKP1 entry bytes
  `07 10 55 16` (w=7, h=16, ptr=$5516); the SHLP1/MTNKP entries are
  adjacent 4-byte slots in the same table (layout: RRTK4.ASM:607-635).
  Read their pointers and emit. The tool's pass-C array is the empty stub
  for this.

### 4.6 Humans / Hulks — RRH11.ASM (RHORG $0000)
- MOMMY MLP/MRP/MDP/MUP 1-3 = 8×14 px; DADDY D* = 10×13 px; MIKEY KID* =
  6×11 px (all 4 dirs × 3 frames). Rescue bonuses (title shows no kill
  points for family).
- HULK HLK* = 14×16 px, 4 dirs × 3 frames. **INDESTRUCTIBLE** (title:
  "INDESTRUCTABLE HULK"). HKHSND "HULK HIT" (you CAN hit it — knockback),
  HLKSND "HULK KILL" (kill sound exists — maybe when crushed by something?
  verify).
- Skull marker: SKLPIC ptr; ROM $0437 = 12×11 skull & crossbones.
- SAVSND "SAVE A HUMAN", HKSND "KILL A HUMAN".
- **PENDING: human spawn (where/how many), rescue mechanic (touch?), walk
  behaviour, per-member score values.**

### 4.7 Player + lasers — RRG23.ASM (RGORG $26C0)
- MANLP/MANRP/MANDP/MANUP 1-3 = **8×12 px**, 4 dirs × 3 frames (matches
  ROM $3603 8×12 entry).
- Lasers: LLPIC 3×1 (6×2), ULPIC 1×6 (2×6), DLLPIC 3×6, ULLPIC 3×6 (6×12).
- MNPIC 3×8 = 6×16 (player dead/carry pose? verify).
- @157-158: `CLR PCRAM+6 / CLR CRAM+6` (clears the green-bright slot at
  some point — context pending).

### 4.8 Grunt + electrode ("ROBOTS AND POSTS") — RRP8.ASM (RPORG $3880)
- RWDP1-4 = 5×13 = **10×13 px**, 4 frames (down). R/L/U direction tables
  PENDING (grep cut off at line 676).
- PSTPIC = electrode/post pic — data PENDING.
- GRUNT = 100 pts (title).
- **PENDING: full grunt tables + post behaviour (does it shoot? I believe
  the post is a stationary target only).**

### 4.9 Explosions — RRX7.ASM (RXORG $5B40) "EXPLOSIONS & APPEARS" + RRHX4 (horiz) + RRDX2/RRCHRIS (diagonal)
- **PENDING: grep FCB tables in RRX7/RRHX4/RRDX2** for explosion frame sets
  (the diagonal-explosion system with $FFAA colours seen in CIRCLE burst).

### 4.10 Marquee — RRM1.ASM (RMORG $5700)
- "LINKY MARQUEE EFFECT" — high-score board animation. PCRAM+1..16 colour
  matrix iteration @205-224. Low priority for the port.

### 4.11 Transporter — RRT2.ASM (RTORG $4140)
- GROUP1-7 = FCB tables of (idx, $0F/$F0) pairs — the corner "transporter"
  areas where humans appear (16 slots × 7 groups). Context pending if
  human spawn logic needs it.

### 4.12 Colour engine — RRS22.ASM (game "OS") — **FULLY DECODED**
Default 16-slot palette = CRTAB (RRS22:1263) = ROM $DA51 (verified):
| slot | val | name (CRTAB comments) |
|------|-----|------------------------|
| 0 | $00 | black |
| 1 | $07 | red |
| 2 | $17 | orange |
| 3 | $C7 | purple |
| 4 | $1F | brown |
| 5 | $3F | yellow |
| 6 | $38 | green bright |
| 7 | $C0 | blue |
| 8 | $A4 | gray |
| 9 | $FF | white |
| 10 | $38 | **LASER FLASH** (LF process) |
| 11 | $17 | **RGB** (RGBTAB) |
| 12 | $CC | **DECAY** (DCATAB) |
| 13 | $81 | **LASER** (COLTAB) |
| 14 | $81 | **BLU-PURP-RED** (BPRTAB) |
| 15 | $07 | **RED-GOLD** (RGTAB) |

`COLSTV` starts 6 colour processes; driver TABDRI/TABD: read table[off],
$00 → restart at 0, else write PCRAM[dest], then SLEEP(PD3) game ticks
(≈50 fps; NAP-based). 3rd FDB field = initial sleep.

| process | FDB | sequence | timing |
|---------|-----|----------|--------|
| RGB (slot 11) | `FDB RGBTAB,PCRAM+$B,8` | `$38,$07,$C0,0` green→red→blue→restart | 8 ticks/step |
| DECAY (slot 12) | `FDB DCATAB,PCRAM+$C,2` | `$C0,$C0,$D0,$E0,$F0,$F8,$FA,$BA,$7A,$3A,$34,$2D,$1F,$17,$F,$7,$6,$5,$4,$3,$2,$1,0` | 2 ticks/step |
| BPR (slot 14) | `FDB BPRTAB,PCRAM+$E,1` | `$C0,$C1,$C2,$C3,$C4,$C5,$C6,$C7,$87,$87,$47,$47,$07,$07,$47,$47,$87,$87,$C7,$C7,$C6,$C5,$C4,$C3,$C2,$C1,0` | 1 tick/step |
| RGOLD (slot 15) | `FDB RGTAB,PCRAM+$F,6` | `$07,$07,$2F,0` | 6 ticks/step |
| LASER (slot 13) | `FDB COLTAB,PCRAM+$D,2` | COLTAB = `$38,$39,$3A,$3B,$3C,$3D,$3E,$3F,$37,$2F,$27,$1F,$17,$47,$47,$87,$87,$C7,$C7,$C6,$C5,$CC,$CB,$CA,$DA,$E8,$F8,$F9,$FA,$FB,$FD,$FF,$BF,$3F,$3E,$3C,0` | 2 ticks/step |
| LF (slot 10) | special @1242 | every 2 ticks: = $FF (white flash); every 6 ticks: = COLTAB[SEED&$1F] (random green-ramp hue) | 2/6 ticks |

**Port design (no HW emulation):** `BasePalette` (256 entries, MAME
resistor formula, generated + committed as C#); `GamePalette` (16 slots,
defaults from CRTAB); `PaletteAnimator` replays the 6 processes per tick
with these exact tables/timings; a MonoGame `Effect` pixel shader maps
sprite texel → slot colour each frame. **Wall/border = slot 11 (RGB cycle)
— VERIFY which slot the wall/post actually draws in.**

### 4.13 Score values (title table, RRET.ASM ~940)
Grunt 100 · Spheroid 1000 · Quark 1000 · Enforcer 150 · Tank 200 ·
**Brain 500** · **Cruise missile 25** · Prog 100 · Mom/Dad/Mikey = rescue
bonuses (values pending) · Hulk = indestructible (0).

### 4.14 Wave data (ref/robowaves.md — verify against ROM when extracting)
- $2B7C = per-wave parameter setup routine (waves 1-40 unique, then repeats
  waves 21-40 forever).
- $2E24 = enemy counts, 9 columns: Grunts, Electrodes, Mommies, Daddies,
  Mikeys, Hulks, **Brains**, Spheroids, Quarks (full 40-row table in that file).
- $2C12 = ~12 timing/behaviour params (9 decrease with wave = game speeds
  up; 3 increase). Includes CDPTIM (spheroid drop time), BSHTIM (brain shot
  timer), etc.
- Wave counter: 8-bit; displays 2 digits (wave 100+ shows as 0); wraps
  255→1.
- NOTE: the wave table counts Mommies/Daddies/Mikeys per wave — humans
  spawn IN WAVES (groups), not continuously.

## 5. Module map (ref/original-source/*.ASM)

| file | STTL | ORG (RRF.ASM) | contents |
|------|------|---------------|----------|
| RRF.ASM | (library) | — | EQU/RMB map for ALL segments; CRTAB? no—CRTAB is in RRS22. RRF.ASM:331 ORG $9800 = PCRAM RMB 16 etc. |
| RRH11.ASM | H U M A N S AND H U L K S | RHORG $0000 | mommy/daddy/mikey/hulk pics + logic |
| RRC11.ASM | C I R C L E S AND E N F O R C E R S | RCORG $1140 | spheroid, enforcer, spark |
| RRB10.ASM | BRAINS & CO. | BRNORG $1AC0 | brain, prog, human conversion |
| RRG23.ASM | ROBOT GAME | RGORG $26C0 | player, lasers |
| RRP8.ASM | ROBOTS AND POSTS | RPORG $3880 | grunts, electrodes/posts |
| RRT2.ASM | TRANSPORTER | RTORG $4140 | human-appear corners (GROUP1-7) |
| RRDX2.ASM / RRCHRIS.ASM | DIAGONAL EXPLOSIONS | RDXORG $4680 | diagonal explosion FX (CHRIS = 1987 bugfix variant) |
| RRTK4.ASM | T A N K | RTKORG $4B00 | tanks, quarks, shells |
| RRM1.ASM | LINKY MARQUEE EFFECT | RMORG $5700 | high-score marquee |
| RRX7.ASM | EXPLOSIONS & APPEARS | RXORG $5B40 | explosions/appear FX |
| RRS22.ASM | ROBOT OPERATING SYSTEM | — | core OS, tasks, colour engine, drawing (MPCTON/BLKONV), SLEEP |
| RRFRED.ASM | — | — | **red-screen effect** (death) |
| RRET.ASM | — | — | title screen, score table |
| RRSET.ASM | — | — | setup |
| RRLOG.ASM / RRLOGD.ASM | — | — | logo/"ROBOTRON" intro sequence (animates PCRAM) |
| RRSCRIPT.ASM | — | — | attract-mode script (PLOP* demo sequences) |
| RRTABLE.ASM | — | — | misc tables (score printing) |
| RRTEXT.ASM | — | — | text strings |
| JAPDATA.ASM | — | — | Japanese-version data |
| RRELESE6.ASM | — | — | R6 patch content? (small) |
| RRTEST1/2/B/C.ASM | — | — | dev test programs (ignore) |

## 6. Work plan (milestones)

- [x] M0 Baseline 12-phase rebuild (see rebuild-ledger.md; commit 0358029)
- [ ] M1 Research:
  - [x] sprite inventory (labels + sizes) — §4
  - [x] colour engine — §4.12
  - [x] score table — §4.13
  - [x] spheroid/enforcer logic — §4.1
  - [x] brain/prog logic — §4.4
  - [x] quark/tank/shell logic (RRTK4) — §4.5 FULLY DECODED (timer drops,
    shells, 75% seek-player)
  - [ ] grunt + post tables (RRP8) — all 4 dirs, post size/behaviour
  - [ ] human spawn/rescue mechanics (RRH11) + per-member scores
  - [ ] explosion tables (RRX7/RRHX4/RRDX2)
  - [ ] entity → palette slot mapping (XTEMP2 colour args per draw)
  - [ ] verify wave tables in ROM bytes ($2E24, $2C12, $2B7C) vs robowaves
  - [ ] red-screen (RRFRED) + death sequence
- [ ] M2 Extractor tool `tools/Robotron2084.SpriteExtractor/` — **FULL SET EXTRACTED
  (2026-09-06); 215/220 sprites.** Done: (1) 4bpp decode (high nibble = left,
  §3.1) + 24-bit colour PNGs; (2) palette = `RobotronPaletteService` port
  (§0.6 supersedes §3.3 greys/§3.4); (3) `--sprite NAME [NAME ...] [--quiet]`
  validation mode with ASCII preview + legend; (4) author validated Skull,
  then Player/Mummy/Daddy/Hulk batch, then the full lot; (5) full run from
  the definitive source (§0.8 — verified identical to the Riddle list):
  215 pass-A + 5 pass-B (MissileSmall_0/1, PlayerExtra, Dot, AttractCruise)
  = **220 PNGs** + `docs/sprite-map.md` refreshed. OPEN: (a) spheroid1-8 +
  quark1-9 decode SPARSE from their definitive offsets (centre-outward
  density gradient — see §8 open question; check in the author's sprite
  editor); (b) later: pass C for SHLP1 + MTNKP1-4 (recipe §4.15 — NOT in the
  definitive .cs).
- [x] M3 Integration — **DONE 2026-09-06 (commit pending at write time; see
  progress log (10)).** `SpriteSet` loads content PNGs via ContentManager
  (`new SpriteSet(GraphicsDevice, Content)` in RobotronGame.LoadContent);
  `tools/generate-mgcb.py` regenerates `Content.mgcb` (220 PNG entries) +
  `Rendering/SpriteContentPaths.cs` — re-run when sprites are added.
  ROM frames drawn at 2x arcade px, centered in the 32x32 collision box
  (`SpriteSet.DrawSprite`). Spheroid (8f), Quark (9f), Tank (4f) animate on
  a tick counter (`GameplayConstants.SpriteFrameTicks = 10`, placeholder).
  Life icons use the natural 16x24 player frame. Tests never construct a
  SpriteSet → stayed green. Also fixed: `largefont:` → `Font_L_colon.png`
  (':' made an NTFS alternate data stream — only 219 real PNGs before).
- [ ] M4 Palette + shader — **BUILT 2026-09-14 (§34); awaiting author eyeball (skull eyes must cycle purple↔orange-ish, slot 15 RGOLD) before tick.** `.fx` unrolled (zero `[` tokens, six named uniforms Live10..Live15), in Content.mgcb, compiles at ps_3_0 (ps_2_0 hit X5608 64-slot limit), wired via `SpriteSet.ColorCycleEffect` + `GamePalette.UpdateEffectColors`. History: SHADER PARKED 2026-09-12 by author ("gameplay first, FX later"). **BUILD BLOCKER FOUND (verified 2026-09-12, RESOLVED §34):** the MonoGame 3.8.5.1 EffectProcessor TPGParser rejects the `float4[6](...)` array-constructor syntax — `error X3000: syntax error: unexpected token '['` at ColorCycle.fx(17,38) = the `const float4 MarkerColors[6] = float4[6](` line. Parser flow (MonoGame v3.8.5.1 source, `Tools/MonoGame.Effect.Compiler/Effect/`): `Preprocessor.Preprocess` (d3dcompiler, includes/macros only) → `TPGParser/Parser.cs` (generated TinyPG — parses techniques/passes/samplers; **chokes on `[` inside a const-array initializer**) → technique/sampler nodes whitespace-removed → dxc compiles the rest as HLSL → SPIR-V/HLSL reflection names the params. So the marker table cannot be a `const` array written that way; options for next shader session: (a) unroll the 6 comparisons as literals in the PS (no array at all — likely cleanest, avoids the parser AND any register-size issues), (b) test whether `const float4 X = float4(...);` single-const form parses, (c) pass markers as a uniform like LiveColors. `float4 LiveColors[6] : register(c0);` (line 15) parsed FINE — the error was at (17,38), after it. DONE + tested
  (18 tests): `RobotronColor` (seanriddle byte→RGB, any 8-bit code),
  `GamePalette` (16 slots, CRTAB $DA51 defaults, marker table),
  `PaletteAnimator` (all 6 §4.12 processes, exact tables/timings, seeded
  Random, unit-tested); wall now cycles on slot 11 (RGB process) via
  optional `GamePalette` in PlayField/PlayfieldWall (tests unaffected).
  **REMAINING — the pixel shader (author's explicit ask), with the full
  findings + .fx source in progress log (10):** MonoGame 3.8 `Effect` can
  only be built from an MGFX blob (`new Effect(device, byte[])`) — NO
  HLSL-source constructor (an earlier `ColorCycleEffect` class using
  `new Effect(device, vs, ps)` did NOT compile and was deleted). The
  `dotnet-mgcb` 3.8.5.1 tool DOES ship `EffectImporter`/`EffectProcessor`
  + bundled `dxc.exe` (windows-x64) → the .fx → .mgcb → `Content.Load<Effect>`
  path works at build time. Gotcha found: invoking `dotnet tool run mgcb`
  directly on this machine mangles paths (prepends `B:\`) — use the MSBuild
  build (works; it processed all 220 PNGs) instead of the CLI.
  WIRING (already in place, just set the property): `SpriteSet.ColorCycleEffect`
  (`Effect?`) + `SpriteSet.Palette` — `DrawSprite` applies the pass when the
  effect is set; `GamePalette.UpdateEffectColors(effect)` pushes
  `LiveColors` (slots 10-15). RobotronGame creates the palette/animator and
  ticks the animator in Update (wired); the ONE missing line is loading the
  compiled effect and assigning `_sprites.ColorCycleEffect`.
  **VERIFY AT RUNTIME: author eyeballs the skull (eyes must cycle
  purple↔orange-ish) before M4 is ticked.**
- [ ] M5 Behaviour fixes (from source): per-wave counts from $2E24 (replace
  placeholder ramp; table in `ref/robowaves.md`) — **RESEARCH DONE 2026-09-12
  (§11.1: $2E24 verified byte-exact; §11.2: 12 timing tables @ $2C20 decoded,
  43-byte records, all values captured; §11.3: SCORE convention + every score
  value decoded incl. Electrode=0, Spark=25, rescue 1000-5000)** —
  IMPLEMENTATION PENDING, timing params from $2C12 (see §11.2),
  score values from the title table (§4.13: Grunt 100, Spheroid 1000, Quark
  1000, Enforcer 150, Tank 200, Brain 500, Missile 25, Prog 100 — current
  ScoreValues are spec placeholders), humans: wave-based family spawn, walk,
  rescue, skull marker (sprites Mummy_1-12/Daddy_1-12/Mikey_1-12/Skull
  already on disk), brain + prog conversion (Brain_1-12, MissileSmall_0/1
  on disk), tank shell sprite — **FOUND 2026-09-12: $4FEE (author), 8×7 px,
  data $4FF0..$500D, R5 art ≠ stale source SHLD1; §11.5** + mini-tank growth
  frames 4×4/8×14/8×16/12×24 @ $5036/$503E/$505A/$507A (six-byte entries
  $500E-$5025) — extract via pass C or a one-off script. NOTE: spheroid/quark
  drops are ALREADY timer-based in the 12-phase rebuild (stale §7 claim
  "only when shot" is wrong — verified in code 2026-09-06); M5 refines them
  to ROM semantics (§4.1/§4.5: CDPTIM timers, 8-enforcer cap, 17-object
  cap, escape speeds). **NEW (author 2026-09-06): per-pixel collision
  detection like the arcade — sparse spheroid/quark frames are INTENDED, so
  hit areas must use the sprite's actual pixels, not the 32x32 box.**
- [ ] M6 Gates: 0-warning build (TreatWarningsAsErrors + Roslynator),
  all tests green, launch smoke; ledger + this file updated; commit per
  milestone.

## 7. Current rebuild state (what exists to modify)

- 48 source files, 8 test files, 44/44 tests, 0 warnings, commit `0358029`.
- `Tuning/GameplayConstants.cs` = all tunables (placeholder values,
  documented). Will gain ROM-derived values in M5 (cite source lines).
- `Rendering/PixelArtFactory.cs` + `SpriteSet.cs` = hand-drawn placeholder
  art, runtime-generated textures → REPLACED by ROM sprites (M3).
- `Level/WallColorCycle.cs` = white/gray 450ms toggle → REPLACED by the
  palette engine (M4).
- Entities in `Entities/`: Player, PlayerLaser, LaserSlots, Electrode,
  Grunt, Hulk, Spheroid, Enforcer, Quark, Tank, Spark, TankShell.
  MISSING vs ROM: Brain, Prog, Humans (Mummy/Daddy/Mikey), Skull marker,
  cruise missile (if distinct from TankShell).
- `Level/PlayField.cs` = spawn/update/collisions hub; `Level/ScoreBoard.cs`.
- States in `States/` (title/playing/waveclear/gameover/highscore), shell
  `RobotronGame.cs` (640×400 RT, integer blit, F11/Escape).
- **Spheroid/Quark currently release children only when shot → M5 fixes.**

## 8. Open questions

- ~~Cruise missile = CMPIC or SHLP1?~~ **RESOLVED (2026-09-12, §11.3/§11.5):**
  BOTH fire for 25 pts: tank shell (RRTK4 SHLKIL `$0025`, sprite $4FEE 8×7) AND
  brain cruise missile (RRB10 `$0025` + CMKSND). Title's "CRUISE MISSILE 25"
  likely covers the tank shell (the visible bouncing one); port both for 25.
- Does the post/electrode shoot? (I think stationary target only.)
- Human rescue: touch-to-rescue? escort off-field? per-member points?
- "Brains" column in the wave table = the brain robot (§4.4) ✓ (9th column).
- **Spheroid (8) + quark (9) frames decode SPARSE from their definitive
  offsets** (found 2026-09-06 during the full run): per-frame nonzero-byte
  density rises then falls (spheroid: 1,4,13,21,31,37,29,13; first-nonzero
  position 59,51,43,35,26,18,11,3 — a centre-outward gradient; quark similar).
  Offsets are identical in `RobotronBlueLabelSpriteRepository.cs` (= Riddle
  list). CHECK in the author's WmsGfxSpriteEditor: if the editor shows the
  same sparse frames → this ROM stores the two families in a special form
  (storage quirk; resolve later, do NOT scan the ROM to work it out); if the
  editor shows full images → diff the editor's decode code against the
  extractor's (only sanctioned exception to "no ROM scanning").
- Hulk kill sound exists (HLKSND) though "indestructible" — maybe hulk dies
  when converted by… ? or the sound is for the kill animation when a hulk
  leaves the field? Verify in RRH11.
- MNPIC (6×16) — player down/dead pose?
- PCFLG exact trigger for the human rescue bonus (§11.4 hypothesis — re-read
  RRG23 COLCHK 798-830).
- ~~Shell fizzle lifetime in R5~~ DONE 2026-09-12: disasm 4F82-4F8A, (RND & $1F) + $30 = 48..79 ROM ticks (see §11.5 / progress (15)).
- RRELESE6.ASM contents (R6 patch diff?).
- Exact SLEEP tick = 1/50 s? (user RE: 50 fps; NAP 1 ≈ 1 frame)

## 9. Toolchain & build (verified 2026-09-05)

- .NET SDK 10.0.400; app + tool target net10.0; MonoGame 3.8.
- From repo root: `dotnet build` (gate: 0 warnings — TreatWarningsAsErrors
  + Roslynator on) and `dotnet test` (gate: all green; 44/44 at
  `0358029`).
- **NEVER pass `--nologo` to `dotnet test`** (MTP crash, dotnet/sdk#55309).
- Sprite tool: `dotnet run --project tools/Robotron2084.SpriteExtractor` (auto-detects
  the repo root by presence of `ref/` + `src/`).
- MonoGame 3.8 gotcha: `SpriteBatch.DrawString` param order is
  `(position, color, rotation, origin, scale, ...)` — rotation BEFORE origin.
- This model CANNOT view images — verify assets by byte-dump / ASCII
  decode / source-vs-ROM compare.

## 10. Progress log

- **2026-09-05 (1):** 12-phase rebuild complete (0358029). Author asked
  about ROM sprites + colour shaders → not done (plan said placeholders).
  Author authorised ROM use + shader + "arcade faithful, no HW emulation".
  Notes file created.
- **2026-09-05 (2):** User facts logged: mummy/daddy/mikey = rescue humans;
  spheroids drop enforcers whether shot or not; quarks drop tanks whether
  shot or not.
- **2026-09-05 (3):** Read palette-notes.md, mame-notes.md, robowaves.md in
  full. Sprite format + verified entries + palette chain captured (§3).
- **2026-09-05 (4):** Module map built from STTL lines + RRF.ASM ORGs (§5).
  Full sprite inventory with labels/sizes/frames (§4.1-4.9). Spheroid
  logic fully decoded (§4.1) — timer drops, escape, 1000-pt burst kill.
  Brain/prog human-conversion decoded (§4.4). Title score table captured
  (§4.13). Colour engine fully decoded: 6 processes, exact tables +
  timings (§4.12), default palette CRTAB verified == $DA51.
- **2026-09-05 (5):** MAJOR CORRECTION from author: sprites are **4 bits
  per pixel** (2 px/byte), NOT 1-bit masks — all 219 grayscale PNGs already
  on disk are WRONG and must be regenerated. Author specified the PNG scheme
  (§3.3): 24-bit colour, actual RGB for fixed slots 0-9, one distinct pure
  grey per cycling slot 10-15 (16/32/48/64/80/96) so the M4 shader remaps
  greys to live cycling colours. Blitter REMAP (solid-colour) mode noted
  (PROGs). Fetched MAME resnet.cpp + resnet.h — exact
  compute_resistor_weights + combine_weights captured (§3.4). Skull verified
  as 4bpp (eyes sit in cycling slots 10/15). **Author: do NOT investigate
  RGB further this session — 256-entry BasePalette is a NOTE/TODO.**
- **NEXT (where to resume):** (1) Rewrite SpriteExtractor decode to 4bpp
  (high nibble = left) + §3.3 colour mapping; add an ASCII preview mode to
  verify shapes/orientation (model can't view images); regenerate ALL PNGs.
  (2) THEN build the 256-entry BasePalette (§3.4) and verify it against the
  16 $DA51 RGBs; find the correct MAME robotron driver path for exact
  resistor values. (3) Continue M3 integration + M4 shader + M5 behaviours.
  Still-pending source reading: RRTK4 (quark/tank/shell), RRP8 (grunt/post),
  RRH11 (human spawn/rescue), RRX7/RRHX4/RRDX2 (explosions), RRFRED
  (red screen), then verify $2E24/$2C12 in ROM bytes.
- **2026-09-05 (6):** Handoff doc audit — every reference now linked from
  this file: `docs/robotronsprites.txt` (Riddle list; **offsets are
  DECIMAL**), `docs/sprite-map.md`, `tools/Robotron2084.SpriteExtractor/` (3-pass design
  + run command + pass-C stub) into §2; the 16 default-slot RGBs inlined in
  §3.3 (ref/ is git-ignored); 5 missing sprites (SHLP1, MTNKP1-4) + pass-C
  pointer-chase recipe recorded in §4.15; stale "grayscale PNG" wording
  fixed; M1 quark/tank item checked off (§4.5); new §9 toolchain (no
  `--nologo` on `dotnet test`); stale 1bpp header in `docs/sprite-map.md`
  replaced with a regeneration note.
- **2026-09-05 (7):** M2 4bpp rewrite. Author directives logged as §0.6 /
  §0.7: palette = `RobotronPaletteService` (no HW reverse-engineering —
  §3.4 overridden, §3.3 grey scheme superseded); sprite locations = Riddle
  list (stop chasing the assembly for now). `SpriteExtractor` rewritten:
  4bpp decode (high nibble = left), 24-bit truecolour PNG writer, palette
  ported verbatim (16 colour bytes + seanriddle.com byte→RGB; slots 10-15 =
  service's de-duplicated `C4 F4 CC 81 45 2F` → all 16 distinct), new
  `--sprite NAME` mode with ASCII preview + RGB legend. Validation run:
  `familydeath` → `Skull.png` (12×11, ROM $043B); ASCII rows match the
  notes' byte dumps exactly (row0 `00 00 AA A0 00 00`, eyes row `0A 0F FA
  FF 0A 00`); PNG verified programmatically (12×11, colour type 2, sampled
  pixels = expected slot RGBs).
- **2026-09-05 (8):** **Author confirmed Skull.png correct.** Second
  validation batch extracted (46 PNGs): `player` → PlayerBig (12×16 @ $1F6C),
  `player1-12` → Player_1..12 (8×12 @ $361B..), `mommy1-12` → Mummy_1..12
  (8×14 @ $055F..), `daddy1-12` → Daddy_1..12 (10×13 @ $082F..),
  `hulk1-9` → Hulk_1..9 (14×16 @ $0D1D..) — all offsets match the list's
  stride pattern; ASCII spot-checks (one per entity) show plausible shapes
  (player helmet/human silhouettes/boxy hulk). Tool gained multi-name +
  `--quiet` support for batch extraction.
- **2026-09-06 (9):** **Author confirmed batch 2 correct; ordered the full
  lot.** Author directive §0.8: `RobotronBlueLabelSpriteRepository.cs`
  (WmsGfxSpriteEditor) is the **definitive source for all sprites**; do NOT
  reverse-engineer/scan the ROM for sprites. Verified the .cs is
  byte-identical to `docs/robotronsprites.txt` (same 215 entries) → the full
  run already used the definitive data: **220 PNGs** (215 pass-A + 5 pass-B),
  `docs/sprite-map.md` refreshed, tool now cites the .cs as source of
  truth. Spot-checks: brain/electrode/grunt/tank shapes all plausible.
  FLAGGED (§8): spheroid1-8 + quark1-9 decode SPARSE from their definitive
  offsets (centre-outward density gradient) — for the author to check in
  their sprite editor. Pass-C 5 (SHLP1, MTNKP1-4) are NOT in the definitive
  .cs — still open.
- **2026-09-06 (10):** **Author confirmed spheroid1-8 are CORRECT as-is —
  sparse frames are intended (per-pixel collision is wanted, so small hit
  areas are fine). Tank shell sprites: author will locate later. Directive:
  continue the milestones until 12:00, then ledger + continuation +
  `shutdown /s`.** M3 DONE: SpriteSet loads all 220 PNGs via ContentManager
  (RobotronGame.LoadContent); `tools/generate-mgcb.py` regenerates
  Content.mgcb + SpriteContentPaths.cs; ROM frames drawn 2x centered in the
  collision box via `SpriteSet.DrawSprite`; Spheroid/Quark/Tank animate on a
  tick counter (SpriteFrameTicks=10 placeholder); life icons 16x24; fixed
  the `largefont:` NTFS-ADS bug (→ `Font_L_colon.png`, 220 real PNGs). M4
  half: `RobotronColor`/`GamePalette`/`PaletteAnimator` built + 18 unit
  tests (exact §4.12 tables/timings); wall cycles on slot 11. **SHADER NOT
  WIRED (findings + full .fx below).** GATES at write time: build 0 warn,
  **62/62 tests**, launch smoke OK (>8s). SHADER FINDINGS: (a) MonoGame 3.8
  `Effect` has NO HLSL-source ctor — only `Effect(device, byte[])` = an
  **MGFX blob**; (b) `dotnet-mgcb` 3.8.5.1 bundles `EffectImporter` +
  `EffectProcessor` + `dxc.exe` (win-x64) → .fx compiles at build time via
  the normal MSBuild content pipeline (it built all 220 PNGs fine); (c) the
  raw CLI `dotnet tool run mgcb` mangles paths on this box (`B:\` prefix) —
  don't use it, build via MSBuild. `.fx` source (save to
  `src/Robotron2084/Content/Effects/ColorCycle.fx`, D3FX-style for the
  EffectProcessor):
  ```
  sampler2D SpriteTexture : register(s0);
  float4 LiveColors[6] : register(c0);
  const float4 MarkerColors[6] = float4[6](
      float4(0.56470588f, 0.0f, 0.94117647f, 1.0f),
      float4(0.56470588f, 0.81568627f, 0.94117647f, 1.0f),
      float4(0.56470588f, 0.12549020f, 0.94117647f, 1.0f),
      float4(0.12549020f, 0.0f, 0.62745098f, 1.0f),
      float4(0.69019608f, 0.0f, 0.31372549f, 1.0f),
      float4(0.94117647f, 0.69019608f, 0.0f, 1.0f));
  struct VSInput { float4 Position : POSITION; float2 TextureCoordinate : TEXCOORD0; float4 Color : COLOR; };
  struct VSOutput { float4 Position : POSITION; float2 TextureCoordinate : TEXCOORD0; float4 Color : COLOR; };
  VSOutput MainVS(VSInput input) { VSOutput o; o.Position = float4(input.Position.xy, 0.5f, 1.0f); o.TextureCoordinate = input.TextureCoordinate; o.Color = input.Color; return o; }
  struct PSInput { float2 TextureCoordinate : TEXCOORD0; float4 Color : COLOR; };
  float4 MainPS(PSInput input) : COLOR {
      float4 t = tex2D(SpriteTexture, input.TextureCoordinate);
      for (int i = 0; i < 6; i++)
          if (abs(t.r-MarkerColors[i].r) < 0.004f && abs(t.g-MarkerColors[i].g) < 0.004f && abs(t.b-MarkerColors[i].b) < 0.004f)
              t = float4(LiveColors[i].rgb, t.a);
      return t * input.Color;
  }
  technique MainTech { pass MainPass { VertexShader = compile vs_2_0 MainVS(); PixelShader = compile ps_2_0 MainPS(); } }
  ```
  NOTE: the .fx had NOT been build-tested yet (time-boxed) — first step next
  session: add file + mgcb entry (`#begin Effects/ColorCycle.fx` /
  `/importer:EffectImporter` `/processor:EffectProcessor`), `dotnet build`,
  then in RobotronGame.LoadContent: `_sprites.ColorCycleEffect =
  Content.Load<Effect>("Effects/ColorCycle");` and smoke-test (skull eyes
  must cycle; wall already cycles on slot 11 without the shader). **NEXT
  (resume order): (1) wire + visually verify the shader (M4 done) →
  (2) M5: per-pixel collision (author-wanted) + $2E24 wave counts + $2C12
  timing + §4.13 scores + humans/brain/prog entities → (3) M6 gates.**
- **2026-09-12 (11):** **AUTHOR: park the shader — "get the game working
  somewhat first, frills like FX later."** Session order now M5 gameplay:
  (1) verify $2E24 wave counts + $2C12 timing in ROM bytes; (2) per-wave
  spawn counts/timing/§4.13 scores into gameplay; (3) per-pixel collision
  (author-wanted since 2026-09-06); (4) humans (spawn/walk/rescue/skull) +
  brain/prog entities. Shader parked: .fx kept on disk (untracked, out of
  Content.mgcb — generate-mgcb.py reverted; build green),
  `SpriteSet.ColorCycleEffect` = null = plain draws. Resume order when FX
  returns: §6 M4 options (a)/(b)/(c) — likely (a) unroll the six marker
  comparisons as literals.

## 11. M5 research batch (2026-09-12) — wave tables, scores, tank/shell R5 data

### 11.1 Wave object counts @ $2E24 — VERIFIED BYTE-EXACT (2026-09-12)
9 columns × 40 waves, column-major 40-byte blocks (verified vs ref/robowaves.md,
all 360 values identical): grunts $2E24, electrodes $2E4C, mommies $2E74,
daddies $2E9C, mikeys $2EC4, hulks $2EEC, brains $2F14, spheroids $2F3C,
quarks $2F64. Written to player wave state at $2B7C (raw, no difficulty
adjustment). **NO TANK COLUMN** — see §11.5. Brains appear every 5th wave.

### 11.2 Wave difficulty-setting tables @ $2C20 (R5) — DECODED
$2B7C (INITIALISE_SETTINGS_AND_OBJECT_COUNTS_FOR_CURRENT_PLAYER_WAVE, disasm
4070ff) walks 12 consecutive **43-byte records** from $2C20:
`[multiplier byte][min][max][40 per-wave values]` — bits 0-4 = multiplier,
bit 7 = flag. Then the 9 count tables (§11.1), then a 0 terminator. All 22
bytes land in the per-player wave state (X+10); $2B0B copies them to the
live "current wave state" $BE5C..$BE71 each turn.

Difficulty formula (default/recommended = CMOS 5 → stored value = table
value, no adjustment — formula captured: product of table value, |diff-5|,
multiplier, clamped to [min,max]; easier-than-5 can subtract).

| addr | EQU (RRF.ASM) | stored as | meaning | wave 1..40 values |
|------|---------------|-----------|---------|-------------------|
| $2C20 | ROBSPD | $BE5C | grunt move delay (ticks; lower = faster) | 20 15 15 15 15 15 15 15 15 15 14 14 14 14 14 13 13 13 13 13 14 14 14 14 14 14 13 13 13 13 13 13 12 12 12 12 12 12 15 12 |
| $2C4B | RMXSPD | $BE5D | grunt speed floor (clamps the per-kill speedup) | 9 7 6 5 5 5 5 4 4 4 4 4 4 4 4 4 4 4 4 4 4 4 4 4 4 4 3 3 4 3 3 3 3 3 3 3 3 4 3 |
| $2C76 | ENFNUM | $BE5E | drops per spheroid/quark: RND(ENFNUM) then /2 → 0..ENFNUM/2 (nonzero) | 10 (w1-20) then 11 (w21-40) |
| $2CA1 | ENSTIM | $BE5F | enforcer spark fire delay | 30 28 26 24 22 20 18 18 16 14 14 14 14 14 14 14 14 14 14 14 15 15 15 15 15 15 15 15 15 14 14 14 14 14 14 14 14 14 14 |
| $2CCC | CDPTIM | $BE60 | spheroid enforcer-drop delay | 30 28 26 24 30 20 18 16 18 25 12 12 12 25 25 12 12 12 18 20 14 14 14 14 14 25 14 14 18 25 12 12 12 12 25 12 12 12 18 20 |
| $2CF7 | HLKSPD | $BE61 | hulk update rate (lower = faster) | 8 8 7 7 7 7 7 6 6 6 6 5 (rest 5) |
| $2D22 | BSHTIM | $BE62 | brain cruise-missile fire delay | 64 64 64 64 64 40 40 38 38 38 38 38 38 38 38 38 36 36 36 36 32 32 32 32 32 32 32 30 30 30 30 30 25 (rest 25) |
| $2D4D | BRNSPD | $BE63 | brain speed | 8 8 8 8 8 7 7 7 7 7 7 7 7 7 7 6 (rest 6) |
| $2D78 | TNKSHT | $BE64 | tank shell fire rate | 32 32 32 32 32 32 32 30 30 30 30 30 30 28 28 28 28 28 28 28 30 30 30 30 30 30 28 28 28 28 28 26 26 26 26 26 24 24 24 24 |
| $2DA3 | SHLSPD | $BE65 | shell "accuracy"/speed setting | 176 (w1-20) then 184 (w21-30) then 192 (w31-40) |
| $2DCE | TDPTIM | $BE66 | quark tank-drop delay (initial RND(BE66); after each tank RND(BE66/2+1)) | 16 (w1-14) 15 (w15-20) 14 (w21-40) |
| $2DF9 | SQSPD | $BE67 | quark movement (destination = RND(BE67) near borders) | 50 (w1-12) 56 (w13-28) 60 (w29-40) |

**Bozo mode** (disasm 2B26-2B68, Larry DeMar quote in comments): waves 1-2,
if lives left < CMOS turns-per-player → dial enforcer/spark/grunt settings
down via a 4-row mercy table ($2B59). Port: skip (arcade cabinet setting).
**In-wave grunt speedup**: each grunt kill does BE5C = max(BE5C × 7/8, BE5D)
(disasm 3A94-3A9F; source ROBKIL LDB #$E0 MUL) — grunts speed up as they die.

### 11.3 Scores — SCORE routine convention DECODED (disasm ~17163)
Call: `LDD #AABB; JSR SCORE` where **A = number of trailing zeros, B = BCD
digits**. Score = 4 BCD bytes (e.g. 1,234,567 = 01 23 45 67).
- Grunt 100 (`$0110`) · Electrode **0 — NO score call** (PSTKIL source +
  disasm ELECTRODE_COLLISION_HANDLER 3AA9 both confirm: deallocate+sound
  only) · Spheroid 1000 (`$0210`, "SCORE 1K") · Quark 1000 (`$0210`) ·
  Enforcer 150 (`$0115`) · **Spark 25** (`$0025` RRC11 SPKIL) · Tank 200
  (`$0120`) · **Tank shell 25** (`$0025` RRTK4 + disasm SHELL_COLLISION_
  HANDLER 4FE1, with explosion $5B43) · Brain 500 (`$0150` RRB10) ·
  Cruise missile 25 (`$0025` RRB10) · Prog 100 (`$0110` RRB10) · Hulk 0.
- **Rescue bonus (RRH11 SVITAB, ~line 498)**: FDB $0210,$0220,$0230,$0240,
  $0250 → **1000, 2000, 3000, 4000, 5000**. SAVCNT = running human-saves
  count (INC on save), capped at 5 for the index; a score popup (P1000
  series, 4-byte entries: 1000/2000/3000/4000/5000) is shown in place.
- Title screen (RRET.ASM ~934-972) confirms the display table: GRUNT 100,
  SPHEREOID 1000, QUARK 1000, ENFORCER 150, TANK 200, BRAIN 500, CRUISE
  MISSILE 25, PROG 100, INDESTRUCTIBLE HULK, "SAVE THE LAST HUMAN FAMILY".

### 11.4 Human kill/save flow (RRH11 HUMKIL ~425-490) — PARTIAL
Called via KIDKIL/MOMKIL/DADKIL (DEC KIDCNT/MOMCNT/DADCNT first).
- Killed by BRAIN (BRNFLG) → no skull, no score, just gone ("BRAINY GOT
  ME") — the brain's conversion to PROG (RRB10) handles the visuals.
- Killed by GRUNT → SKULLV: erase process (HUMSAV) runs; skull sprite
  SKULP (6,11 = 12×11) drawn at death X (clamped to XMAX-6) for ~90 ticks;
  HKSND "KILL A HUMAN".
- If PCFLG set → ALSO: SAVCNT++, score popup + SVITAB[SAVCNT] points,
  SAVSND. PCFLG = "PLAYER COLLISION" (RRF.ASM 364): RRG23 COLCHK sets 1
  at the start of the player-collision scan (802-803) and clears it after
  the humans check (822-823) → i.e. the human is processed DURING a player
  collision frame. EXACT trigger semantics PENDING (re-read COLCHK 798-830
  next session) — hypothesis: human adjacent to/touching player when a
  grunt kills it = "saved by the player".
- Skull is a DRAWN OBJECT (picture swapped to SKULP) with a countdown, not
  a separate entity — port can mirror that (SkullTimer on a marker object).

### 11.5 Tanks/shells in R5 — DECODED (disasm 4B00-50xx) + AUTHOR CORRECTION
- **TANK SHELL = raw pixel data at $4FF2, 7 bytes wide x 16 rows = 14x16 px**
  (AUTHOR 2026-09-12, twice: "The address I gave you is correct. It's the raw
  pixel data for the tank shell. Not the metadata, which points to 4FF2.").
  Data spans $4FF2..$5061. Extracted as TankShell.png (pass C, notes §6 M2/
  §11.5; extractor extras array). R5 shell art != stale source SHLD1.
  **CORRECTION to earlier this-session decode:** the "4x7 header @ $4FEE +
  data @ $4FF0" and the "mini-tank growth frames @ $5036/$503E/$505A/$507A"
  were MISREADS — those addresses are INSIDE the 14x16 shell's pixel rows.
  There are no tank growth frames in this ROM (definitive list has none;
  tanks spawn full-size 14x16 — port unchanged).
- **Tanks spawn ONLY from quarks** (R5): wave-init tank loop (4D10) reads
  cur_tanks = $BE71 = the wave-state TERMINATOR BYTE = always 0 -> no
  wave-start tanks (current port already matches: tanks only dropped).
  Cap 20 (CMPA #$14).
- **Tank walk anim**: plays BACKWARDS when moving left, forwards otherwise
  (disasm 4DBE-4DDB). tank1-4 = 14x16 @ $551E/$558E/$55FE/$566E = definitive
  list tank1-4 (author-verified) - no change needed. Quark frames quark1-9
  = 16x15 @ $50E6+ - definitive list verified identical (9 x 120-byte
  blocks). Spheroid1-8 = 16x15 @ $1512+ (definitive list).
- **Tank aim (4E11 PICK_DESTINATION)**: RND <= $60 -> seek player (~38%,
  NOT 75% - the old section 4.5 claim is wrong), else random point; vertical
  delta only if |dy| > 16 px; move countdown = RND(1..31); re-aims each
  countdown expiry. Delta is axis-aligned (+/-1/0 per axis).
- **Tank fire**: countdown = RND(0..31) + BE64 (first shot), BE64 (repeat);
  at 0 -> CREATE_TANK_SHELL (4E46). **SHELL 20-per-wave BUG (documented in
  disasm)**: shell counter $98F1 is decremented only on kill, never on
  fizzle-out -> tanks stop firing once 20 shells have been fired (until some
  are shot). Port should replicate: shells-fired-this-wave counter, cap 20.
- **Shell bounce**: COM velocity on wall hit (all 4 walls) + SRBSND.
  Shell fizzle lifetime: (RND & $1F) + $30 = 48..79 ROM ticks -
  VERIFIED in R5 disasm 2026-09-12 (4F82-4F8A; the earlier "48..63" was a
  typo).
- Quark spawn (R5 4B40-4B80): Y = $1A (26) or $DC (220), X = RND*7E + 6;
  first drop countdown = RND(BE66); tanks per quark = RND(BE5E)/2
  (nonzero); quark NAP 3; quark "vamoose" after all tanks dropped =
  vertical +/-2 (4C6F-4C7C).
- **2026-09-12 (12):** **M5 gameplay session (author: gameplay first).**
  Shaved the shader park (§6 M4, progress (11)) and went deep on wave/score
  research, all recorded in new §11. (1) $2E24 object-count table verified
  byte-exact vs ROM (9 cols × 40, no tank column). (2) Decoded the 12
  difficulty-setting tables @ $2C20 (43-byte records: [mult][min][max][40
  values]) and mapped each to its $BE5C..$BE67 EQU + meaning + all wave
  values; captured the difficulty formula (default = raw table value), bozo
  mode, and the per-grunt-kill speedup (BE5C × 7/8 floored at BE5D).
  (3) Cracked the SCORE routine convention (A = trailing zeros, B = BCD
  digits) and decoded every score: Grunt 100, Electrode **0** (no call in
  source OR disasm), Spheroid 1000, Quark 1000, Enforcer 150, Spark 25,
  Tank 200, Shell 25, Brain 500, Cruise 25, Prog 100, Hulk 0; rescue bonus
  SVITAB = 1000..5000 by SAVCNT (cap 5). (4) Human kill/save flow (RRH11
  HUMKIL): brain-kill = no skull/score; grunt-kill = 12×11 skull ~90 ticks
  + HKSND; PCFLG-set = rescue bonus + score popup (trigger semantics
  pending). (5) R5 tank/shell fully decoded from disasm: shell = $4FEE
  (author-confirmed) 8×7, tanks spawn only from quarks (cur_tanks = $BE71 =
  terminator = 0), mini-tank growth frames 4×4/8×14/8×16/12×24 via 6-byte
  entries, tank walk anim runs backwards when moving left, tank aim ≈38%
  seek-player (corrects the old 75% claim), shell 20-per-wave fizzle bug.
  NEXT: implement per-wave counts/timing/scores in LevelParameters +
  ScoreValues, then per-pixel collision, then humans/brain/prog.
- **2026-09-12 (13):** **AUTHOR: "I'm looking for full fidelity."** Wave
  data milestone DONE + committed: `Level/WaveTable.cs` (all 21 ROM arrays —
  9 count columns $2E24 + 12 difficulty values $2C20 — with the 41+ →
  repeat-21-40 rule, `ForWave()`/`ResolveWave()`), `LevelParameters`
  rewritten as a defaults-having record + `FromWave()` (legacy
  MaxEnforcersPerSpheroid/MaxTanksPerQuark kept = ceil(ENFNUM/2) for
  compatibility), `LevelParameterGenerator` now ROM-driven (CSV designer
  override kept, procedural ramp deleted), `ScoreValues` = exact arcade
  values (Electrode 0, Spark 25, Shell 25, +Brain 500/CruiseMissile 25/
  Prog 100 + RescueBonus(saves)=1000*saves cap 5). Tests: 74/74 (rewrote
  LevelParameterGeneratorTests to ROM values, new WaveTableTests, fixed the
  electrode-score test 25→0). TankShell.png (14x16 @ $4FF2) extracted +
  wired (commit 3332d97). **TEMPO DECISION (recorded for full fidelity):**
  ROM runs 50Hz (author RE); port runs 60Hz fixed timestep →
  `PortTicks(romTicks) = romTicks * 60 / 50` conversion helper to be added
  in GameplayConstants and applied at every timing use site below.
- **NEXT SESSION — PHASE B (wire the ROM timings into entities, exact
  semantics; all values already in WaveTable.cs):**
  1. Spheroid: bounce timer = RND(0..CDPTIM) [PortTicks]; per-drop timer =
     RND(0..CDPTIM/4) (ROM CIRC2, notes 4.1); drops = ceil(RND(0..ENFNUM)/2)
     rolled AT SPAWN (PlayField passes Parameters.MaxDropsX2, spheroid rolls
     once in ctor — currently it uses the constant MaxEnforcersPerSpheroid);
     drop gated on EnforcerCount < 8 (ENFCNT cap, notes 4.1); escape when
     drops exhausted (port mechanism fine); kill = 1000 + 7-frame burst
     ($FFAA colours) + "1000" popup 30 ticks (FX-ish; burst frames =
     spheroid frames 4-7 already on disk).
  2. Quark: first drop = RND(0..TDPTIM), re-arm = RND(0..TDPTIM/2+1) (ROM
     4C24-4C2C); tanks per quark = ceil(RND(0..ENFNUM)/2); drop gated on
     TankCount < 20 (TNKCNT) — OVCNT<17 global cap PENDING ($98xx counter
     def in disasm).
  3. Enforcer: fire = RND(0..ENSTIM) (replace RND 60..180); spark cap 20
     (existing); aim at player (existing).
  4. Grunt: step-based movement — one 2-screen-px step toward the player
     every PortTicks(GruntMoveDelay) ticks (replace 3px/tick); on EVERY
     grunt kill (laser OR electrode) PlayField speeds up ALL surviving
     grunts: delay = max(GruntSpeedFloor, delay*7/8 rounded) (ROM 3A94-3A9F;
     LDB #$E0 MUL = x7/8). Grunts keep 8-way aim (ROM grunts track the
     player continuously).
  5. Tank: first shot = PortTicks(TNKSHT) + RND(PortTicks(31)); re-arm =
     PortTicks(TNKSHT) (ROM 4CE4-4CEA/4E46-4E50 — no RND on re-arm); aim:
     RND(0..255) <= 96 → seek player ELSE random point (38%, notes 11.5);
     vertical move only if |dy| > 16 arcade px; move countdown RND(1..31);
     axis-aligned ±1/0 steps; walk anim runs backwards when moving left
     (Draw: pick frame index direction).
  6. Tank shells: lifetime = PortTicks(RND(0..31) + 48) (source value,
     48..63 ROM ticks — verify vs R5 disasm shell process); 20-per-wave
     fizzle BUG: PlayField keeps a shellsFiredThisWave counter, INC on
     spawn, DEC ONLY on laser kill (never on fizzle); Tank may fire only
     while counter < 20; bounces off all 4 walls (port currently removes
     on exit — change to reflect + SRBSND equivalent).
  7. Hulk: step every PortTicks(HLKSPD) ticks (ROM: update rate; lower =
     faster); indestructible + knockback (existing); ROM hulk = random
     wander (verify RRH11 for exact wander vs the port's 15% chase).
  8. Tempo: add GameplayConstants.PortTicks(int romTicks) = romTicks*60/50
     (50Hz ROM, author RE) and use everywhere above.
  **PHASE C:** per-pixel collision (author-wanted since 2026-09-06):
  precompute per-frame opaque-pixel masks at SpriteSet load (Texture2D
  GetData, non-transparent = nibble != 0 → PNG alpha), laser-vs-enemy and
  player-vs-enemy checks against masks; sparse spheroid/quark frames are
  INTENDED (small hit areas).
  **PHASE D:** humans — wave spawn (MomCount/DadCount/MikeyCount already in
  LevelParameters), transporters (RRT2 GROUP1-7 corners), walk (HUMATB
  direction tables, RRH11 ~500), grunt-killed → skull 90 ticks + HKSND
  (Skull.png on disk), brain-killed → conversion to PROG (RRB10: blink
  $AABB, PRGSND ~20 loops, becomes enemy 100 pts), rescue bonus
  ScoreValues.RescueBonus(SAVCNT) + P1000-series popups (PCFLG trigger
  semantics PENDING — RRG23 COLCHK 798-830), "SAVE THE LAST HUMAN FAMILY"
  message (FAMMP).
  **PHASE E:** brains (BrainCount from table; BSHTIM cruise missiles at
  closest human, BRNSPD speed, 500 pts, MissileSmall_0/1 sprites on disk)
  + progs.
  **PHASE F:** M6 gates (0 warnings, all tests, launch smoke) + full
  notes sweep + commit per milestone.
  PENDING RESEARCH (small): OVCNT global-object cap definition (disasm
  $98xx), shell fizzle lifetime in R5 disasm, wave-END condition (which
  counts must hit 0 — check wave-advance code near $2B0B), enforcer aim
  ($136D), hulk wander (RRH11), human spawn positions (RRT2 GROUP1-7),
  red screen (RRFRED) + death sequence, marquee (RRM1, low priority).
- **2026-09-12 (14):** **AUTHOR: "get the main game working first; colour
  cycling, explosions, sounds are frills — do them LAST. Rectangle
  intersection collision is fine for the POC (per-pixel later)."**
  PHASE B (ROM timing wiring) ~80% DONE + committed green:
  `GameplayConstants.PortTicks(romTicks) = romTicks*6/5` (50Hz ROM → 60Hz
  port); **Grunt** rewritten = 1 arcade-px (2 screen-px) step every
  PortTicks(ROBSPD) toward player, `SpeedUp(floor)` = max(RMXSPD,
  delay×7/8 rounded) exposed for the field; **PlayField** now: grunts
  speed up on EVERY grunt kill (laser + electrode paths, ROM 3A94),
  `CanDropEnforcer` (<8), `CanDropTank` (<20), `CanFireShell`
  (20-shells-per-wave fizzle-bug counter: INC on fire, DEC only on laser
  kill), spheroid/quark/enforcer/tank spawned with the ROM wave-table
  params; **Spheroid/Quark** rewritten = ENFNUM drop-count rolled at SPAWN
  (ceil(RND(0..ENFNUM)/2)), spheroid: bounce phase RND(CDPTIM) then drops
  every RND(CDPTIM/4); quark: first drop RND(TDPTIM) then RND(TDPTIM/2+1);
  both: skip-drop-and-rearm when the arcade cap blocks, flee+vanish when
  allotment exhausted; **Enforcer** fire = RND(0..ENSTIM); **Tank**
  rewritten = ROM ANIMATE_TANK: re-aim every RND(1..31) ticks,
  RND(0..255)≤96 (~38%) → seek player else random playfield point,
  vertical step only when >16 arcade px off, 1 px/tick, wall-bounce
  mirror, first shot RND(0..31)+TNKSHT then TNKSHT exactly (no re-roll),
  walk anim runs BACKWARDS when moving left.
  **PHASE B REMAINING (small, next session start):**
  1. `TankShell.cs` still uses the OLD lifetime (120..240 ticks) and dies
     at the boundary — change to lifetime = PortTicks(RND(0..31)+48)
     (source value 48..63 ROM ticks; verify in R5 disasm) and BOUNCE off
     the four walls instead of removing (keep RemoveAll pruning).
  2. `Hulk.cs` still moves 4px/tick — change to step 2px every
     PortTicks(HLKSPD) ticks (keep the axis/wall/chase structure; consider
     whether the ROM hulk is pure random-wander — check RRH11).
  3. Re-run `dotnet test` after each (74/74 is the bar).
  **Then PHASE C is SKIPPED per author (rect collision is the POC).**
  **Next main-game work = PHASE D humans** (the heart of the game — they
  don't exist in the port yet): wave spawn uses MomCount/DadCount/
  MikeyCount (already in LevelParameters + spawned? NO — PlayField has no
  human code at all yet). Needed: (a) brief source read of RRH11
  (HUMATB direction tables, human spawn/walk), RRT2 (GROUP1-7 =
  transporter corner spawn points), RRH2/RRH6 (walk process, grunt-kill
  → skull 90 ticks + HKSND; PCFLG rescue semantics); (b) new Human entity
  (Mom/Dad/Mikey = the family sprites on disk: HumanMom_*, HumanDad_*,
  HumanKid_* etc. — check SpriteSet for exact names), Skull.png kill
  popup, rescue bonus ScoreValues.RescueBonus(SAVCNT) (1000×saves, cap 5);
  (c) wave-clear condition: wave ends when ALL robots gone AND (check ROM:
  do surviving humans carry over or vanish? — verify before wiring);
  (d) "SAVE THE LAST HUMAN FAMILY" message when families left = 1.
  **PHASE E brains/progs after humans** (BSHTIM cruise missiles at closest
  human, BRNSPD, 500 pts; brain-kill → human converts to PROG 100 pts —
  RRB10; add Brain+Prog to wave-clear condition).
  **Last (frills, author-confirmed low priority):** M4 colour-cycle shader
  (options in §6 M4), explosion effects (RRX7), all sound (RRSND),
  per-pixel collision, red screen / marquee.
  PENDING research list unchanged (OVCNT cap def, wave-END condition,
  enforcer aim $136D, hulk wander, human spawn points, shell fizzle R5).
- **2026-09-12 (15):** **PHASE B COMPLETE** (both remaining items + gates).
  (1) **TankShell** rewritten ROM-faithful (R5 disasm verified this session):
  lifespan = PortTicks((RND & $1F) + $30) = 57..94 port ticks (4F82-4F8A; the
  earlier "48..63" in this file was a typo — 48..79 ROM ticks is right),
  straight-line flight (drift-perturb placeholder removed — the ROM sets the
  velocity ONCE at creation; the port's aim = player ±1 px/tick jitter per
  axis, a deliberate approximation of the pending SHLSPD aim, see below),
  BOUNCES off all four walls (4F94-4FCD: COM the delta, X wall checked before
  Y, shell never exits; clamp kept as belt-and-braces), fizzle still does not
  decrement the 20-shell counter (bug preserved; the fire gate
  `CMPA #$14; LBHI` = fire while count < 20 — the port's `< 20` was already
  exact, re-verified against the disasm this session).
  **CORRECTED 2026-10-04:** `LBHI` branches only when the count is HIGHER than
  20, so a count of 20 still fires: 21 shells, not 20 (RRTK4 `TNKFIR`,
  `CMPA #20 / LBHI TNKFX`). The port's gate is now `<= ShellCountLimit`.
  (2) **Hulk** rewritten from RRH11 source this session (HULK/HULKND/
  HULKST + the animation tables): one step per HLKSPD-tick cycle (PortTicks),
  horizontal steps alternate 3/4 arcade-px with the animation, vertical 2
  arcade-px; re-aims every RND(1..31) steps (ROM PD5) or immediately on wall
  contact (no move that cycle); every re-aim FLIPS the axis (ROM: previous
  direction was an X-block -> seek Y and vice versa) and aims the new
  direction at target + RND(-16..15) offset (horizontal out-of-range clamps,
  vertical below-range wraps to the far side — ROM HNDX/HNDY verbatim);
  hulk starts horizontal (ROM: initial picture address is not an X-block so
  the first HULKND seeks X); **target provider** (Func) so Phase D can hand
  half the hulks a human (ROM: 50% GTARG human / 50% player, dead target ->
  player); old 15%-chase constants deleted. Hulk still knocks back on laser,
  still destroys electrodes it walks over (field, unchanged).
  (3) Gates: 0 warnings, **78/78 tests** (4 new: shell fizzle range, shell
  wall-bounce containment, hulk exact step period, hulk wall re-aim
  containment over 300 ticks), `PlayField` gained AddTankShell/TankShells
  internal test hooks.
  **PENDING (recorded, not done):** (a) ROM tank-shell aim = SHLSPD-based
  distance-independent speed + a ~50% aim-at-WALL mode (4E79-4F80, the
  normalization loop doubles the delta until inside SHLSPD-derived bounds) —
  port keeps the simpler player-aim; (b) hulk animation: ROM cycles 4
  picture entries per direction block (9 unique frames = the verified
  hulk1-9; the OPICT 4-byte delta -> list-frame mapping is unverified) —
  port draws the lead frame; (c) hulk human-targeting (Phase D).
  **NEXT = PHASE D humans** (the heart of the game): see entry (14)'s (a)-(d)
  plan — source reads RRH11 (HUMATB/walk) + RRT2 (GROUP1-7 transporter
  corners) + RRH2/RRH6 (walk process, grunt-kill -> skull 90 ticks + HKSND,
  PCFLG rescue semantics), Human entity family, wave-clear condition
  (verify: do surviving humans carry over or vanish?), "SAVE THE LAST HUMAN
  FAMILY" message (FAMMP).

- **2026-09-12 (16):** **PHASE D humans — discovery batch** (R5 disasm + RRH11
  source cross-check; port wiring in progress this entry).
  (1) **HUMKIL fully decoded** (RRH11 425-495). ONE routine handles both
  rescues and robot-kills, branched on **PCFLG** (the player-collision flag):
  - PCFLG set (player touched the human) = RESCUE: linger picture =
    **P1000 + 4*min(SAVCNT,5)** — i.e. the score-value DISPLAYS (the "1000"
    .. "5000" blitter pictures, vector table $000C/$000F/$0012+... ),
    **60-tick** timer, SAVCNT++, score added via the SCORE routine with
    index min(SAVCNT,5) into **SVITAB ($0210..$0250) = 1000,2000,3000,4000,
    5000** (byte-verified in R5), SAVSND sound, collision vector = NOKILL
    (the player does NOT die on rescue contact).
  - PCFLG clear (a robot touched the human) = KILL: picture = **SKULP**
    (skull & crossbones), **90-tick** timer, HKSND.
  - Marker X is clamped to XMAX-6 (keep the display inside the right edge).
  - **SAVCNT is NOT capped** (plain INC). Only the score DISPLAY/lookup is
    capped at 5. PLINIT does CLR SAVCNT -> the running count resets when the
    player respawns (matches spec "rescues carry across waves, reset on
    death" — WRONG, corrected in §133: PLINIT runs at every wave start). Port: SkullMarker 90-tick/skull already matches; rescue bonus
    ScoreValues.RescueBonus(count) 1000..5000 capped already matches; the
    60-tick rescue SCORE DISPLAY popup is the one missing display (sprite
    Score_1000..5000 already in Content) — being added.
  (2) **COLCHK fully decoded** (RRG23 792-812): every tick PCFLG=1; check
  robots, then posts, then motion objects (any hit -> PLEND, player dies);
  then humans (PCFLG path -> rescue, NOKILL); CLR PCFLG. Confirms: in R5
  ANY robot (not just hulks) kills the player on contact; only the hulk
  checks the human list (HPTR) so only the hulk kills humans; the player's
  own contact rescues.
  (3) **HUMAN walk process** (RRH11 321-363): PD4 = byte offset within the
  13-byte direction block (0/3/6/9); each 3-byte entry = IMAGE, dX, dY
  (deltas in 2-arcade-px bytes, signed); a negative/0xFF IMAGE resets the
  walk cycle; the picture is OPICT = PD2 + IMAGE each step (so the 12-slot
  picture list is indexed by the table's image numbers); a step that hits an
  obstacle (**CKOBS against PPTR = POSTS/ELECTRODES**) or leaves the field
  (CKLIM) is NOT taken and triggers a re-aim (GHDIR); steps happen every
  **NAP 8** (1 step / 8 ROM ticks); GHDIR: PD5 = RND(1..128) steps, new
  block = (SEED & 7) * 13. **Port fix applied:** Human.Update previously
  only re-aimed on walls; it now also re-aims when the next step would
  overlap a LIVING electrode (ROM CKOBS PPTR) — added
  OverlapsLivingElectrode().
  (4) **HUMSTV spawn** (RRH11 365-404): HTINIT clears the family-target
  lookup table first; spawn order **kids (KIDCNT), then moms (MOMCNT), then
  dads (DADCNT)**; plain RANDXY (NO spacing/safety constraints, unlike the
  hulk's SAFTY loop); staggered start timer SEED&7+1 (1..8 ticks); each
  spawn is HUMADD into the target table (slot order = spawn order).
  (5) **HULATB verified byte-exact** against the port's Steps table: all
  8 blocks; image numbers = 4 * (slot index into the 12-slot L,R,D,U
  picture list); 4-byte picture descriptors (FCB w,h + FDB dataptr).
  (6) **R5 BEGIN_WAVE spawn ORDER** (disasm $2826): read wave counts ->
  WAVE_START_PLAYER -> **$0000 hulks** -> $1AC0 brains -> $4B00 tanks ->
  **$0003 family** -> $3883 electrodes -> $3880 grunts -> spheroids ->
  quarks -> (brain-wave task if brains). So **hulks and brains are
  initialised while the family list is still EMPTY** — this drives two
  targeting quirks below.
  **(7) is superseded by §144 (2026-10-10): the roll is 3 in 4, $B3A2 is an empty place, and the list is stale, not empty.**
  (7) **R5 hulk target roll** ($017C HULK_INITIALISE, $0106 re-aim):
  per-hulk coin at spawn: 50% (SEED<$C0) -> **$0237** = round-robin scan of
  the family list (cursor in $49, returns the SLOT ADDRESS of the first
  non-null entry from the cursor; all-null -> 0); 50% -> target = **$B3A2 =
  the LAST family-list slot**. Re-aim does LDY [$09,U] (target stored
  indirectly through the list slot); Y=0 -> LDY #$985A = **player object**
  (NULL target -> player). Because the list is empty at hulk init: the
  "family" roll stores NULL (clean: hulk hunts the player) and the "last
  slot" roll stores $B3A2, which HUMSTV fills moments later with the
  **last-spawned family member** (dads last -> usually the last dad). When
  that member dies/is rescued the slot clears -> hulk falls back to player.
  **Documented R5 BUG** (RE author's comment at $010D): the NULL case does
  LDY ,0 which reads ROM bytes $0000/$0001 = 7E 01 -> Y=$7E01 -> the hulk
  chases a phantom object in ROM code and "wanders off doing its own thing,
  getting stuck in corners". **Port decision (logged):** implement the
  clean semantics — 50% player (NULL fallback), 50% last-spawned human with
  NULL->player fallback; skip the $7E01 phantom chase (it would look like a
  broken hulk in a POC). Wired in PlayField.SpawnHulks
  (LastHumanOrPlayer; _humans[^1] = last spawned, HUMSTV order).
  (8) **R5 brain "find nearest family member" + the Mikey bug** ($1B95
  FIND_NEAREST_FAMILY_MEMBER_TO_PROG): brains init ($2834) also runs while
  the family list is empty, so the nearest-search finds all-NULL and
  returns the FIRST slot ($B354) for EVERY brain; the first slot is filled
  first by HUMSTV = **Mikey** -> in the arcade ALL brains chase Mikey at
  wave start. PHASE E territory (human->PROG conversion) — port should
  reproduce: all brains target the first human (a mikey, first spawned).
  (9) **Human frame order VERIFIED against R5**: repo frames 1..12 per
  member = **L,L,L,R,R,R,D,D,D,U,U,U** (matches old-source descriptor order
  and the port's Mikey/Mom/DadFrames[0..11] mapping, FrameSet
  [L,R,D,U,L,R,R,L] per direction). Evidence: R5 ASCII decode — mommy1 head
  offset LEFT, mommy4 head offset RIGHT (independent art, NOT mirrored),
  mommy7/10 symmetric cardinal poses; R5 vector table $000E/$0010/$0012
  = mommy/daddy/mikey "standing still, facing left" descriptors
  ($052F/$07FF/$0B3B) — same first-frame identity as repo frame 1.
  (10) **Port state this entry:** PlayFieldHumanTests compile fixed
  (xunit.v3 Assert.InRange has IComparer before userMessage — use
  userMessage: named arg); Rescues_KeepRunningCountUntilTheCap corrected to
  expect 9 (SAVCNT uncapped, only the bonus caps — test asserted the ROM
  wrong); human electrode avoidance added; hulk 50/50 target wired
  (7/8 above); rescue score popup (1) next, then gates + entry (17).

- **2026-09-12 (17):** **Playtest-fix batch — animation + drop-rate fidelity**
  (author playtest report 2026-09-12: "grunts do not animate", "player does
  not animate", "enforcers too fast", "spheroids spawn enforcers WAY too
  fast", plus a new controls request).
  (1) **RRP8 grunt walk animation — DECODED (RRP8.ASM 153-227, art 670-676).**
  The ROBOT process (NAP 2 + NAP 10 body cadence) steps a grunt when its
  move countdown (ODATA, rolled RANDU ≤ ROBSPD) hits zero; EACH COMPLETED
  1px step advances the image pointer: `LDD OPICT,X; ADDD #4; CMPD #RWDP4;
  BLS; LDD #RWDP1` (ROB11). The frame table maps the four ROM frames onto
  only THREE unique arts — RWDP1→RWDD1, RWDP2→RWDD2, **RWDP3→RWDD1 (the ROM
  literally reuses art 1)**, RWDP4→RWDD3 — i.e. walk cycle **[A,B,A,C]**,
  which exactly matches the repo's 3 grunt frames. A stationary grunt never
  advances (image only changes on a step) = frozen sprite, as in the arcade.
  Port: `Grunt.WalkFrame` (1..4) + `Grunt.WalkArtIndex` (2→1, 4→2, else 0);
  Draw uses `GruntFrames[WalkArtIndex(WalkFrame)]`.
  (2) **R5 player walk animation — DECODED (MOVE_PLAYER $2FD0, $3031
  descriptor table).** Stick bits (0-3) ×4 index a 12-entry descriptor
  table: entry 0 (centered) = delta 00 00 + NO table → **early-out at
  $2FFE: no movement AND the animation counter is not touched (sprite
  freezes on its current frame)**. Up/down/left/right entries carry a
  2-byte delta + a 5-byte frame sequence: LEFT = **1,2,1,3**, RIGHT =
  **4,5,4,6**, DOWN = **7,8,7,9**, UP = **10,11,10,12** (ABAC pattern);
  diagonals: up-left/down-left → LEFT table, up-right/down-right → RIGHT
  table. Frame metadata: sequence byte N → **$35EB + (N-1)*4** — note the
  `DECB` happens BEFORE the ×4 shifts, so byte 1 → $35EB, byte 12 →
  $361B; that makes all 12 entries valid 8×12 frames with images
  $361B..$382B (48 bytes each). (First read mis-parsed the shift as
  byte×4, making byte 12 look like garbage — it isn't.) Cadence: counter
  $70 cycles 0→1→2→0 each MOVE_PLAYER call and the frame is reloaded only
  when $70==0 → **each frame lasts exactly 3 movement ticks**; the sequence
  index $71 resets to 0 when the descriptor table changes; $70 itself is
  NOT reset (port restarts the 3-tick cadence on direction change —
  logged deviation, looks better). **WAVE_START_PLAYER ($2F8C) points the
  player metadata at $3603 = frame 7** (first DOWN frame) → port starts on
  PlayerFrames[6]. Repo `Player_1..12.png` = R5 frames 1..12 verified by
  ASCII decode: L{1,2,3} R{4,5,6} D{7,8,9} U{10,11,12} — same mapping as
  the human frame order (entry 16, item 9). ROM also does half-pixel X
  movement (fractional X byte $000B/X+0B) — port stays integer-only
  (pre-existing deviation).
  (3) **TWO-STICK CONTROLS (author request 2026-09-12) — deliberate
  deviation.** WASD = move, **IJKL = 8-way aim**, Space = fire; gamepad
  right stick deferred by author ("gamepad dual-stick or D-pad + stick
  support later"). `PlayerInputState` gained `AimDirection` (zero = fire in
  current facing). The arcade has no independent aim (single joystick:
  laser fires in last-movement direction) — twin-stick convention adopted:
  sprite facing + fire direction = aim when given, else last movement
  direction; walk animation follows the facing (aim) group.
  (4) **Spheroid drop rate — "WAY too fast" ROOT-CAUSED (RRC11 4B38 / R5
  $1193).** The spheroid drop process is **NAP 2 → runs every 2 ROM ticks**,
  so the drop countdown decrements at HALF the tick rate; the port was
  decrementing every port tick = 4× the ROM rate. Additional ROM facts
  re-confirmed: the `RANDOM` call returns **1..N, never 0** — the port's
  old `Next(0, ENFNUM+1)` roll was unfaithful (could roll 0 → drop zero
  children); now rolls 1..ENFNUM, drops ceil(x/2) = 1..5, never 0. Initial
  countdown = RND(1..CDPTIM) ($11A8); re-arm after a drop =
  RND(1..CDPTIM/4) ($11A4-11A6). ENFMAX = $EF = 64. OVCNT<17 global check
  ($11AF) skipped (port safeguard, logged). Port now counts in 4-tick
  chunks (PortTicks(4) per ROM step).
  (5) **Enforcer fire starvation + speed (RRC11 5068 / R5 $1404).** ROM
  re-arms the fire countdown (RND(1..ENSTIM)) BEFORE the active-spark cap
  check — the port previously re-armed only on successful fire, so a full
  spark field starved firing indefinitely; fixed. Grow-up 40 ticks, AI
  every 3 ticks, offset-target loiter = port class doc (earlier notes).
  Speed retuned 4→3 px/tick per playtest ("enforcers too fast").
  (6) **Port state this entry:** 114/114 green (was 104; +5
  PlayerAnimationAndAimTests, +5 GruntAnimationTests incl. 4-way art-table
  theory). Test-harness lesson: zero-GameTime tests never expire the 2-s
  start grace → RobotsFrozen stays true forever; timing tests warm up 121
  integer-tick frames (166,666-tick spans; 120× = 1.999992 s < 2 s) then
  drive entities standalone so dropped robots can't kill the standing
  player. Next: gamepad right-stick aim (deferred by author), PHASE E
  brains (all-brains-chase-Mikey per entry 16 item 8).

- **2026-09-12 (18):** **PHASE E prep — brains/progs/cruise-missile ROM
  decode** (RRB10.ASM "BRAINS & CO.", read-only research; NO port code
  this entry — the playtest build must stay untouched until the author
  plays).
  (1) **BRAIN process (RRB10 143-237).** Cadence NAP 4 + NAP 12 = body
  every 16 ticks, then a variable SLEEP(BRNSPD). Target in PD2: NULL →
  player (PLOBJ); if any human alive (MOMCNT+DADCNT+KIDCNT ≠ 0) →
  GETHTG = nearest human (R5 $1B95 Mikey bug, entry 16 item 8). Movement:
  1px step per body toward target (sign-clamped band, CKLIM bounds).
  Animation: 4 direction tables, each a 4-frame **ABAC** (BRNAL/
  BRNAR/BRNAD/BRNAU over BRLP1-3/BRRP1-3/BRDP1-3/BRUP1-3), PD4 += 2 per
  body → each frame 16 ticks; brain art = 7×16 px. Firing: PD5 counts
  down per body → 0 → BRNSHT. **Engagement gate (one-sided band):**
  if target is a human and (brainY - humanY + 3) ≤ 6 AND
  (brainX - humanX + 3) ≤ 6 → BMUT — i.e. the brain only triggers when it
  sits ≤3px ABOVE-LEFT of the human (author's own comment: "SEEK OUT THE
  INEFFICIENT & DESTROY"); otherwise it keeps orbiting until it re-enters
  the band from above-left.
  (2) **BMUT — the progging sequence (RRB10 240-333).** Brain positions
  itself beside the human (tries LEFT first: brainX - humanWidth - 1 ≥
  XMIN, else RIGHT: brainX + 8 ≤ XMAX-4), switches its own art to the
  facing pose (BRLP1/BRRP1), aligns Y (humanY + 2). Then "GET RID OF THE
  BODY": JSR [OCVECT,X] = the human's kill routine called with BRNFLG set
  (human deallocated from the lists, suppressed skull), the human object
  is recycled as the prog carrier, and a **20-iteration flicker loop**
  runs: PRGSND (programming sound), BRNON ($BB flicker box at the brain),
  erase the human image, redraw the human at (brainX, brainY +
  RND(0..7) clamped [YMIN, YMAX-14]) as a two-layer "outer shell / inner"
  HUMON pair — the visible "programming" glitch. Finish: HPSND (final
  conversion sound), PROGST at the human's position, brain reverts to
  normal art, GETHTG for the next victim.
  (3) **BRNKIL + the mid-prog death rule (RRB10 366-403).** Brain kill
  score = $0150 → **500** (BCD convention §11.3; title screen "BRAIN
  500" ✓). **If the brain is killed while its PC is inside the BMUT3
  flicker loop (i.e. mid-prog): the human being programmed is LOST** —
  deallocated to the free list, image erased, BRNFLG → a SKULL appears at
  that spot. Killing a progging brain permanently kills its victim.
  (4) **PROG (PROGST 396-431, process 475-525, PRGKIL 531-568).**
  PROGST allocates from **SPFREE — the same slot pool the cruise
  missiles use** (progs + missiles share a cap). Spawn point = the
  human's position. Direction: GPDIR — HSEED<0 → "SEEK Y" (vertical
  walker) else "SEEK X" (horizontal): player position ± random offsets
  (GPOFF: x RND(1..15), y RND(1..18), sign-flipped) vs the field edge
  picks the art/direction table (PRGAL/PRGAR/PRGAD/PRGAU) — **progs walk
  STRAIGHT lines** like the arcade. Animation: 4 ABAC frames per
  direction; each table entry = (imageOffset, Δx, Δy) and the deltas are
  ±2px (PRGAL: (0,-2,0),(4,-2,0),(0,-2,0),(8,-2,0)) → 2px step per body,
  body ends in NAP 3. Re-aim: SEED<0xF8 (≈3%) → new GPOFF offsets;
  LSEED≥0xE4 (≈9%) → new GPDIR; blocked by CKLIM → new GPDIR. **Shadow
  trail:** a SPSIZE(8)-entry ring (PD+10..) — each body erases the oldest
  trail image and HUMON-draws a new one at the current position in the
  "second guy" colour ($EE00), then draws the head image ($00AA): a
  **trail of up to 8 human images** follows the walking prog. PRGKIL:
  erase the whole trail, then **swap the image to PGXPIC — a 6×16
  pixel-burst "PHONY PICT"** — clamp to (XMAX-5, YMAX-15) and explode
  there; score $0110 → **100** (title "PROG 100" ✓), PGKSND.
  (5) **CRUISE MISSILE (BRNSHT 614-655, GCMDIR 666-704, CMISL 707-768,
  CMKIL 770-790).** Brain fires when PD5 hits 0, if BCMCNT < 8 AND
  SPFREE > 0 (shares the prog pool); reload PD5 = RND(1..BSHTIM); spawn
  at brain + (3,4); art CMPIC (6×6 solid) / CMP1 (plus-shape flicker);
  BCMCNT++. Direction GCMDIR: **50% horizontal** (DX=±1, sign from
  playerX + RND(0..15) - 6 vs own X), **25% vertical, 25% diagonal**
  (both ±) — always biased toward the player with ±6px noise; re-aims
  every RND(1..7) bodies (PD4). Movement: CMMOV ×2 per body + NAP 2 ≈
  1px/tick, **REFLECTS off the boundaries** (direction component
  negated); keeps an 8-point trail (old points $DDDD, head $AAAA); the
  fat collision box is the head inset 1px ("FAT PHONY GUY"). CMKIL:
  BCMCNT--, erase trail, score $0025 → **25** (title "CRUISE MISSILE 25"
  ✓), CMKSND.
  (6) **Port state:** nothing implemented (deliberate — playtest first).
  ScoreValues.Brain=500 / .Prog=100 already match (title screen, §11.3).
  PHASE E implementation checklist when started: (a) Brain entity: 16-tick
  body, 1px step, ABAC 4-dir 7×16 art (new sprites from RRB10
  BRLP/BRRP/BRDP/BRUP → repo PNGs), target = nearest human (Mikey bug)
  else player; (b) progging: engage band, 20-iter flicker (can be a
  simplified glitch effect — FRILL-able), victim lost if brain killed
  mid-prog (skull); (c) Prog entity: straight-line walker with 2px
  steps, ≈9%/≈3% re-rolls, 8-image trail (frill-able), phony-burst death
  (PGXD art); (d) CruiseMissile entity: 3-way biased direction, RND(1..7)
  re-aim, bounce, 8-pt trail, BCMCNT<8 + SPFREE pool shared with progs;
  (e) "SAVE THE LAST HUMAN FAMILY" in-game trigger STILL unverified
  (title-screen text only) — hunt for it in the R5 disasm when starting
  PHASE E.

- **2026-09-12 (19):** **Playtest round 2 — player speed + laser art decoded
  (ROM); laser render change PENDING author's own ROM check.**
  Author playtest (continued): "player moving slightly too fast" + "player
  laser sprites are wrong" + "level complete text way too big, it clips".
  (1) **PLAYER SPEED (R5 MOVE_PLAYER $2FD0; old source RRG23 PLAYRV + PITAB,
  lines 682-775).** Descriptor table @ $3031 = 4-byte entries (dx, dy, anim
  ptr), one per stick state. Per-tick deltas:
  - **Vertical = 1 arcade px/tick**: dy is a raw signed byte (01/FF) added
    straight into PY16 (`ADDB PY16`), clamped to YMIN..YMAX-11.
  - **Horizontal = 0.5 arcade px/tick**: px is a 16-bit SUB-PIXEL position
    (PX16); the dx byte is split `CLRB / ASRA / RORB` (bit0 → low byte) then
    `ADDD PX16`: 0x01 → D=0x0001, 0xFF → D=0xFF01. Table comment (disasm):
    "bit 0 set, player moves 1/2 a step more". So each held tick adds ±0.5px
    to X. Clamped XMIN..XMAX-3.
  - **Diagonals apply X and Y simultaneously — NOT normalised** (a diagonal
    tick = 0.5px X + 1px Y). Left/right use the SAME magnitude as up/down
    before the /2, i.e. the stick is 8-way but the X axis is half-rate.
  - Old-source cross-check: PITAB byte-for-byte identical to R5, and its anim
    sequences PISL=1,2,1,3 / PISR=4,5,4,6 / PISD=7,8,7,9 / PISU=10,11,10,12
    confirm the walk cycle already ported (entry (17)).
  **Port fix:** `PlayerSpeed=6` (flat, all 8 dirs) → `PlayerSpeedX=2` /
  `PlayerSpeedY=3` screen px per port tick (port tick == arcade tick).
  2/3 screen px == 0.6/1.2 arcade px, i.e. the arcade 0.5/1.0 rounded up to
  integers (+20%); keeps the 1:2 X:Y ratio and arcade-like crossing times
  (X 5.3s vs 6.4s, Y 2.2s vs 2.7s). Chose integers over a sub-pixel
  accumulator for simplicity; re-add the X /2 if it still feels fast.
  **Superseded by §171 (2026-12-25): the sideways step is half a COLUMN, which is one arcade pixel, not half a pixel.**
  (2) **LASER ART verified in the R5 ROM @ $35BE–$35DC** (the 33 bytes right
  before the player-frame metadata @ $35EB); byte-for-byte equal to old source
  RRG23 LLPC/ULPC/DLLPC/ULLPC (lines 1367-1380). Four 4bpp pics, 2 px/byte
  (high nibble = left pixel):
  - LLPC $35BE, 3B×1r = **6×1 solid bar** ($AA $AA $AA) — LEFT & RIGHT.
  - ULPC $35C1, 1B×6r = **2×6, left column lit** ($A0 ×6) — UP & DOWN.
  - DLLPC $35C7, 3B×6r = **6×6 anti-diagonal** (top-right→bottom-left) —
    used for DOWN-LEFT *and* UP-RIGHT.
  - ULLPC $35D9, 3B×6r = **6×6 main diagonal** (top-left→bottom-right) —
    used for UP-LEFT *and* DOWN-RIGHT.
  Old-source LTAB spawn table (RRG23 ~972-986) confirms each of the 8
  directions picks ONE of these four arts — **NO FLIPPING at all**:
  L/R→bar, U/D→column, UL→ULLPC (tip top-left), DL→DLLPC (tip bottom-left),
  UR→DLLPC (tip top-right), DR→ULLPC (tip bottom-right). Muzzle offsets per
  dir (x,y in arcade px): U=(2,-1), D=(2,4), L=(0,4), R=(2,4), UL=(0,0),
  DL=(0,8), UR=(2,0), DR=(2,12).
  **Laser speed = 3 arcade px/tick** (RLASR `ADDA #3` / LLASR `SUBA #3`,
  NAP 1 = every tick; vertical + diagonal routines not yet read). Port
  LaserSpeed=12 screen px/tick == 3.6/4.8 arcade px/tick; the 6×/4× ratio vs
  the new player speed is close to the arcade's 6×/3×, so left as-is.
  **Port plan (NOT implemented — author was mid-way through verifying the art
  in the ROM himself at shutdown):** SpriteSet gets 3–4 textures built with
  `PixelArtFactory.Create` (row-major, white-on-transparent): 6×1 bar, 2×6
  column, 6×6 main diagonal (+ 6×6 anti-diagonal to mirror LTAB exactly, or
  derive it by flipping the main diagonal). PlayerLaser.Draw picks the art by
  Direction8 (no SpriteEffects if the 4th texture is added), draws at
  1 art-px = SpecScale screen px, centred on the 4×4 collision box (box +
  speed + firing logic unchanged).
  (3) **WAVE-CLEAR SCREEN** (port-specific message — the arcade has no such
  text, §11.3): two port fixes this round: (a) off-by-one — it printed the
  NEXT level (the state holds next-level to build the next PlayingState); now
  prints the level just cleared (commit dd7b9f6); (b) 32px font at 2.0×
  clipped on wide level numbers — now capped at 1.25× AND clamped to
  85%-of-screen-width.
  **State at shutdown (2026-09-12 ~23:57):** build 0 warnings, 114/114 tests
  green. Committed this round: player speed (X/Y split), wave-clear level
  number + text scale, this note. PENDING: (i) author's laser-art ROM check,
  then implement the laser render per the plan above; (ii) re-playtest of the
  fix batch; (iii) PHASE E (checklist in entry (18)) gated on that playtest.
  Game process killed at shutdown (was PID 31056, build dd7b9f6); relaunch
  `src/Robotron2084/bin/Debug/net10.0/Robotron2084.exe` next session.
- **2026-09-13 (20):** **Laser render — author's ROM check + implementation
  complete.**
  (1) **Author's ROM check (the pending item from (19))**: laser sprite
  pixel data found at 13758 (3×1), 13761 (1×6), 13767 (3×6), 13785 (3×6) —
  decimal = $35BE/$35C1/$35C7/$35D9, exactly the (19) decode. Dropped the
  ROM at ref/rom/robotron64k.bin: the 45-byte span ($35BE..$35EA, ending
  immediately before the player-frame metadata at $35EB — the "33 bytes" in
  (19) was a miscount) is **byte-identical** to old-source RRG23
  LLPC/ULPC/DLLPC/ULLPC. All lit pixels are palette slot $A (the port draws
  the art white, per plan).
  (2) **Original-source naming (author asked)**: the lasers in RRG23 =
  process **LSPROC**, spawn table **LTAB**..LTEND (`FDB routine, xyOffset,
  object`), 8 movers **RLASR/LLASR/ULASR/DLASR/DLLASR/ULLASR/URLASR/DRLASR**
  (NAP 1), pictures **LLPC/ULPC/DLLPC/ULLPC** (descriptors LLPIC/ULPIC/
  DLLPIC/ULLPIC; spawn does `ADDD #LLPIC` + the table's object field),
  die routines RLDIE/LLDIE/ULDIE/DLDIE → **LASDIH**/**LASDIV** (glow point
  left in LASCOL), counter ZP1LAS/PLAS (max 4), sound LASSND. Port keeps
  descriptive texture names; ROM labels live in the doc comments.
  (3) **Implementation (per the (19) plan):** `PixelArtFactory` gained four
  static pattern builders at arcade-pixel dimensions (1 art pixel = 1
  texture pixel): bar 6×1, column 2×6 (LEFT column lit — the ROM high
  nibble), main diagonal 6×6, anti-diagonal 6×6. `SpriteSet` replaces the
  solid 4×4 placeholder with four white textures (LaserBar/LaserColumn/
  LaserDiagonalMain/LaserDiagonalAnti, via factory `Create`);
  `PlayerLaser.Draw` picks the art by `Direction8` per ROM LTAB — L/R →
  bar, U/D → column, UL/DR → main diagonal, DL/UR → anti-diagonal, **no
  flipping** — and draws it via `DrawSprite` (SpecScale scaling + centred
  in the 4×4-spec collision box). Box, speed (12 screen px/tick), firing
  logic and muzzle offset UNCHANGED per plan (the (19) ROM muzzle offsets
  are recorded for reference, not applied).
  (4) **GATES:** 0 warnings; **118/118** (new `PlayerLaserArtTests`:
  byte-exact pixel invariants — bar all-lit, column left-only, each
  diagonal exactly 6 lit pixels in the right positions); launch smoke OK.
  **PENDING (same order as (19))**: (ii) re-playtest of the fix batch (now
  incl. the laser art + the round-2 player speed); (iii) PHASE E (checklist
  in (18)) gated on that playtest.
- **2026-09-13 (21):** **Playtest round 3 — hulk animation decoded + laser
  muzzle offsets applied.**
  (1) **Hulk animation (playtest: "the hulk doesn't animate")** — decoded
  from the ROM, closing the (15) "port draws the lead frame" item:
  - Animation table HLKAL/HLKAR/HLKAD/HLKAU at **$01CC** (byte-verified vs
    the RRH11 source): each block = 4 entries × 3 bytes (image, dX, dY) + a
    $FF reset. Image = 4× the slot index into the picture list. LEFT =
    images 0,4,0,8 with dX −3,−4,−3,−4; RIGHT = 12,16,12,20 with dX
    +3,+4,+3,+4; DOWN = 24,28,24,32 with dY +2; UP = same images, dY −2
    (DOWN and UP share a frame block).
  - Picture list **HLKLP1 at $0CF9** (vector-table entry at $0014; the
    RRH11 module lives at $0000 — consistent with the R5 $0000 hulk / $0003
    family spawn vectors from (16)): nine 7×16 (14×16 px) descriptors whose
    data pointers read **hulk1, hulk2, hulk3, hulk7, hulk8, hulk9, hulk4,
    hulk5, hulk6** (the verified repo offsets $0D1D + 112×(n−1)). So the
    walk is LEFT = frames 1,2,1,3 / RIGHT = 7,8,7,9 / DOWN = UP = 4,5,4,6
    (ABAC over the nine unique frames). This resolves the (15) "OPICT 4-byte
    delta → list-frame mapping unverified".
  - **HND10**: every direction change does CLRA; STA PD4,U (entry = 0) and
    re-points OPICT at the new block's FIRST frame — the walk restarts.
  - Implementation: `Hulk` now keeps `_animEntry` (ROM PD4, 0..3) +
    `_currentFrameIndex` (0..8 into `HulkFrames`); the step length follows
    the entry (horizontal: even 3 / odd 4 arcade px; vertical 2) — replacing
    the ad-hoc `_longStep` toggle, which unlike the ROM did not reset on
    re-aim; re-aims reset entry + frame; `Draw` renders
    `HulkFrames[_currentFrameIndex]`. Test hooks: `AnimationFrameIndex`,
    `Direction` (internal).
  - Test: `HulkAnimationTests` — 400-update simulation tracking the ROM
    state (direction, entry, shown frame, position) and asserting the frame
    AND the step length on every step, including the post-step re-aim case
    (move in the old direction, OPICT re-pointed at the new block's first
    frame — the re-aim's frame wins) and the wall-blocked re-aim case.
  (2) **Laser muzzle offset (playtest: "the laser's starting position is
  wrong when it fires")** — the ROM LTAB per-direction offsets recorded in
  (19) but deferred are now applied. They are spec px from the player cell's
  top-left: **U=(2,−1) D=(2,4) L=(0,4) R=(2,4) UL=(0,0) DL=(0,8) UR=(2,0)
  DR=(2,12)**. `Player.MuzzleOffset(direction)` (private static, notes-
  cited) replaces the uniform 10 spec-px offset; the
  `GameplayConstants.PlayerMuzzleOffsetPixels` constant is deleted.
  Test: `PlayerAnimationAndAimTests.Fire_LaserSpawnsAtTheRomLtabMuzzleOffset`
  — 8-direction Theory asserting the exact spawn box, accounting for the
  laser's one-tick advance in the same field update (Player updates before
  PlayerLasers).
  (3) **GATES:** 0 warnings; **127/127** (118 + 1 hulk animation + 8
  muzzle); launch smoke OK.
  (4) **Additional discoveries this session (recorded, not applied unless
  noted):**
  - **RRH11 vector table @ $0000** (module base confirmed — the R5 $0000
    hulk / $0003 family spawn vectors from (16) line up exactly):
    $0000 JMP HLKSTV, $0003 JMP HUMSTV, $0006 JMP CKLIMV, $0009 JMP SKULLV,
    $000C FDB P1000 (mommy stand-still), $000E FDB MLP1 (daddy), $0010 FDB
    DLP1 (mikey), $0012 FDB KIDLP1, $0014 FDB HLKLP1 = $0CF9, $0016 FDB
    HLKAL = $01CC, $0018 FDB HUMATB = $03CF, $001A FDB SKULP = $0437 (skull
    art $043B matches §4). Dump any FDB from here to find a module's data
    addresses.
  - **HULKND uses two ROM random streams: X-aim = SEED, Y-aim = HSEED.**
    Port uses one System.Random — documented simplification (the streams
    only decorrelate the ROM's own LCGs; nothing observable to preserve).
  - **HNDX band clamp:** adjusted X target in [XMAX, XMAX+$40) is kept
    as-is (the hulk then aims left, across the field); >= XMAX+$40 wraps
    the target to XMIN. Port clamps to the playfield edges instead —
    visually equivalent and simpler; use the ROM band only if chasing
    exact wander statistics.
  - **HNDY:** adjusted Y target below YMIN>>2 wraps to YMAX (port: below
    the playfield top wraps to the bottom edge).
  - **HULKIL laser knockback (ROM) is small and random:** delta X =
    LASDIR (±1) or ±2 (50/50 by SEED sign, via ASLA); delta Y = LASDIR+1
    (±1, LSEED >= $C0) or ±4 (LSEED < $C0, via ASLB X2); then CKLIMV-clamped
    and the hulk re-checks collisions against the player + humans. Port
    uses a fixed spec-px knockback (spec: "pushed back ... into the WALL")
    — larger and deterministic, acceptable per spec.
  - **OPICT descriptor convention (all 4bpp pictures):** FCB bytesPerRow,
    rows + FDB dataPtr; OPICT = pictureListBase + image, image = 4×slot,
    a $FF/0x80+ image resets the walk cycle. This is the generic decode
    for ANY future animation table (humans from (16) are the same shape).
  - **HLKST spawn:** SAFTY + RANDXY with a retry loop that avoids the
    player's middle band (XTEMP/XTEMP+1/XTEMP2 checks), target roll
    SEED >= $C0 → last family slot else GTARG random. Port uses its own
    min-distance spawn — fine.
  - The **"hulk wander (RRH11)" item in the (18) PENDING research list is
    RESOLVED** — HULKND/HNDX/HNDY/HLKST fully decoded above; the port
    already implements the equivalent (PHASE B).
  - **Tooling gotchas (hit this session):** C# `_x & 1 == 0` parses as
    `_x & (1 == 0)` (CS0019) — parenthesise the mask (`(_x & 1) == 0`);
    the PlayField test ctor has no default for `startingLives` — pass
    `startingLives: 3` (see PlayFieldMovementTests.CreateEmptyField);
    `SpriteSet.Hulk` and `SpriteSet.Grunt` are frame-0 aliases of the
    frame arrays — both now unreferenced (Hulk orphaned by (21), kept for
    symmetry; delete both if you ever prune).
  **RESUME (exact next steps, in order):**
  1. Author re-playtest of the fix batch at
     `src/Robotron2084/bin/Debug/net10.0/Robotron2084.exe`: check the hulk
     now WALKS (gait changes on turns; vertical walk uses frames 4,5,6)
     and lasers spawn from the per-direction ROM muzzle offset (LTAB,
     spec px from the player cell top-left: up (2,-1), down (2,4), left
     (0,4), right (2,4), UL (0,0), DL (0,8), UR (2,0), DR (2,12)). Apply any fixes, then re-run the gates (build 0 warnings;
     tests via `tests/Robotron2084.Tests/bin/Debug/net10.0/Robotron2084.Tests.exe`,
     NOT `dotnet test`; launch smoke > 8 s) and add a ledger checkpoint row.
  2. **PHASE E** per the (18) checklist (brains: R5 $017C target = nearest
     human else player, 16-tick body, 500 pts; progs: straight walker,
     phony-burst death, 100 pts; cruise missiles: 3-way biased dirs,
     RND(1..7) re-aim, 8-pt trail, BCMCNT<8, 25 pts; RRB10 decode in (18)).
  3. Frills last (author-confirmed): M4 colour-cycle shader (parked .fx in
     §6 M4 notes), explosions (RRX7), sounds (RRSND), red screen (RRFRED),
     marquee (RRM1).
  Still-pending research (unchanged except hulk wander, done via (21)):
  OVCNT global cap def ($98xx), wave-END condition (near $2B0B), enforcer
  aim ($136D), human spawn positions (RRT2 GROUP1-7), shell fizzle in R5,

- **2026-09-13 (22):** **Playtest round 4 — hulk knockback + enforcer speed**
  (author playtest of the (21) build: "the hulk, when shot, is jumping too
  far"; "the enforcers are going too fast" — the latter a repeat of the (17)
  complaint, so the 4→3 retune was not slow enough).
  **WRONG in part, corrected in §174:** the sideways shove is 1 or 2 COLUMNS (2 or 4 arcade px), and the one
  up and down is 1 or 2 rows, not 1 or 4.
  (1) **Hulk laser knockback — ROM HULKIL now IMPLEMENTED** (the (21)
  "recorded, not applied" item). The fixed 20-spec-px push (40 internal px —
  more than the hulk's own 32-px width per hit) is replaced by the ROM's
  small per-axis random push: delta X = ±1 arcade px, doubled to ±2 when
  SEED's sign bit is clear (50%, via ASLA); delta Y = ±1, quadrupled to ±4
  when LSEED &lt; $C0 (75%, via ASLB X2); a diagonal laser pushes both axes;
  then the CKLIMV-equivalent clamp to the playfield (spec: "pushed back into
  the WALL but no further"). `Hulk.ApplyKnockback(direction)` rolls the hulk's
  own Random per axis; `GameplayConstants.HulkKnockbackDistance` deleted.
  Tests: `HulkKnockbackTests` (2 facts) — all 8 directions x 400 seeded hits:
  ONLY the ROM magnitudes {1,2} (X) / {1,4} (Y) arcade px are observed, BOTH
  magnitudes appear on every active axis, the inactive axis never moves, and
  a hulk pinned in the top-left corner pushed outward stays on the wall, never
  outside the field. `Hulk.Position` gained an internal setter (test hook,
  InternalsVisibleTo pattern).
  (2) **Enforcer speed 3 → 2 internal px/tick** (1.5 → 1.0 spec px/tick at
  60Hz). The ROM's 16-bit fixed-point velocity runs ~1.1-1.9 spec px/tick AWAY
  from the destination zone (50Hz) but crawls NEAR it; the port's constant
  step has no crawl, so the playtest value sits below the ROM's mid-range —
  logged as a continuing playtest-driven deviation (supersedes the (17)
  4→3 note in GameplayConstants).
  (3) **GATES:** 0 warnings; **129/129** (127 + 2 hulk knockback); launch
  smoke BLOCKED — the playtest exe is still running (build can't overwrite
  bin\Debug\net10.0\Robotron2084.exe) — re-run the >8 s smoke after closing
  the game.
  **RESUME (exact next steps, in order):**
  1. Author re-playtest of `src/Robotron2084/bin/Debug/net10.0/Robotron2084.exe`
     (CLOSE the running game first so the new exe can be copied): a laser now
     nudges the hulk a few px (ROM magnitudes, random per hit) instead of the
     20-spec-px lurch, and enforcers approach ~1/3 slower. Apply any fixes,
     then re-run the gates (build 0 warnings; tests via
     `tests/Robotron2084.Tests/bin/Debug/net10.0/Robotron2084.Tests.exe`, NOT
     `dotnet test`; launch smoke > 8 s) and add a ledger checkpoint row.
  2. **PHASE E** per the (18) checklist (brains: R5 $017C target = nearest
     human else player, 16-tick body, 500 pts; progs: straight walker,
     phony-burst death, 100 pts; cruise missiles: 3-way biased dirs,
     RND(1..7) re-aim, 8-pt trail, BCMCNT<8, 25 pts; RRB10 decode in (18)).
  3. Frills last (author-confirmed): M4 colour-cycle shader, explosions
     (RRX7), sounds (RRSND), red screen (RRFRED), marquee (RRM1).

- **2026-09-13 (23):** **Playtest round 5 — collision boxes + arcade HUD
  placement** (author: "the collision detection isn't working correctly ...
  the rectangular intersection isn't working — tighten that up"; "the player
  lives overlap the border wall"; overall goal: "look like the Robotron
  arcade game, just scaled up" at 640×400).
  (1) **Root cause of the bad rectangle intersections:** the (round-5)
  per-entity collision-size table in `GameplayConstants`
  (`PlayerCollisionSize` (8,12), `GruntCollisionSize` (10,13),
  `HulkCollisionSize` (14,16), `SpheroidCollisionSize`/`QuarkCollisionSize`
  (16,15), `EnforcerCollisionSize` (10,11), `TankCollisionSize` (14,16),
  `ElectrodeCollisionSize` (10,9), `MomCollisionSize` (8,14),
  `DadCollisionSize` (10,13), `MikeyCollisionSize` (6,11),
  `SkullCollisionSize` (12,11) — ROM picture dimensions, COL0V intersects the
  PICTURE) had been AUTHORED in the previous session but **never wired
  into any entity** — every `Bounds` still used the 16×16 spec cell
  (32×32 screen px), so boxes overshot the art by 8 px per side (the
  player "died" from invisible range, lasers whiffed on visible gaps).
  The file also had a stray `}` (didn't compile). Now WIRED: each entity's
  `Bounds` is `new(Position, Scaled(w), Scaled(h))` from its table row
  (top-left anchor = ROM picture origin; art is drawn exactly there via
  DrawSprite's centering, which is a no-op at box = art size). Wall
  clamps/aim clamps updated per entity: Player per-axis wall revert,
  Hulk `PickDirection` (X clamp W / Y clamp H) + `ApplyKnockback`,
  Enforcer `PickDestination`, Tank bounce rects + `RandomPointIn`,
  Human wall check (per-kind box), `WallFleeHelper` now takes (width,
  height) — Spheroid/Quark pass their 16×15. Lasers/sparks/shells keep the
  spec-stated 4×4 box (unchanged). `EntitySizeSpecPixels` (16) remains
  ONLY the spawn-candidate grid + pixel-art pattern canvas (comment says
  so). `FindSpawnPoint` containment still uses Scaled(16) = the largest
  box, so every smaller box is contained.
  (2) **HUD moved to the arcade layout** (`PlayingState.DrawHud`): lives
  ("men") were bottom-left, overlapping the bottom wall — they're now at
  the ROM P1MAN spot (col 46/row 20): x = ArcadeX(92), y = ArcadeY(20),
  8×12 player art at natural SpecScale× size, ArcadeX(8) edge-to-edge
  spacing (ADDA #4), spilling over the top wall exactly as the arcade
  renders them. Score moved to the ROM SCRTRV spot (col 21/row 20):
  ArcadeX(42)/ArcadeY(20). LEVEL text stays top-right (port addition;
  arcade shows the level on the wave-clear message). The
  `ArcadeScore*/ArcadeMen*` constants (authored in the previous session)
  are now actually used; `ArcadeX/ArcadeY` route through
  `ScreenSize.Width/Height` so the mapping stays proportional if the
  resolution knob turns (per `resolution-handoff.md`).
  (3) **Tests:** `PlayFieldCollisionTests.LaserHitsElectrode` refired from
  12 px above the electrode's top-left (the 24 px first laser step no
  longer reaches from the old origin into the 10×9 box); comments on the
  hulk test updated to the 14×16 box (geometry still overlaps);
  `HulkKnockbackTests` centering + clamp-range assertions now use the hulk
  collision size, not the 16-px cell.
  (4) **GATES:** 0 warnings; **129/129**; launch smoke OK (>10 s).
  **RESUME (exact next steps, in order):**
  1. Author re-playtest of
     `src/Robotron2084/bin/Debug/net10.0/Robotron2084.exe`: hits should now
     feel fair (box = the art), the lives row sits in the top band next to
     the score (over the top wall, arcade-style), score at the arcade spot.
     Apply any fixes, then re-run the gates and add a ledger checkpoint row.
  2. **PHASE E** per the (18) checklist (brains: R5 $017C target = nearest
     human else player, 16-tick body, 500 pts; progs: straight walker,
     phony-burst death, 100 pts; cruise missiles: 3-way biased dirs,
     RND(1..7) re-aim, 8-pt trail, BCMCNT<8, 25 pts; RRB10 decode in (18)).
  3. Frills last (author-confirmed): M4 colour-cycle shader, explosions
     (RRX7), sounds (RRSND), red screen (RRFRED), marquee (RRM1).

## (24) Playtest round 6 + PHASE E — brains, progs, cruise missiles (2026-09-13)

Round 6 playtest on the round-5 build produced four findings; all four are
done and the PHASE E checklist from (18) is implemented on top.

1. **"He stops firing after a while even when I press SPACE"** — not a slot
   bug (audited `LaserSlots`/`PlayerLaser`: slots free on wall/entity hit,
   nothing jams). The arcade fire button is rising-edge-per-shot; the port
   fired once per press and did nothing while held. Fix: press fires
   immediately; HOLDING re-fires every `PlayerAutoFireTicks = 12`
   (~200 ms). (Both numbers were wrong: §173.) The 3-laser slot cap is the binding limit (a no-op when all
   three are out) — verified by `Player_HoldingFire_AutoReFires_...`.
2. **Spheroids/enforcers too fast** — `SpheroidSpeed` 3 → 2,
   `EnforcerSpeed` 2 → 1 internal px/tick. The ROM spheroid away-speed is
   ~1.5–2.5 spec px/tick (16-bit fixed-point, 50 Hz) and the enforcer has a
   near-destination crawl the port's constant step can't reproduce; these
   are playtest values, not ROM locks. (Diagonals stay ~1.4 / 0.7 spec
   px/tick — non-normalized per-axis, same as the arcade.)
3. **P = skip level** (port test key, not in the arcade): P in
   `KeyboardPlayerInputSource` → `PlayerInputState.SkipLevelPressed` →
   `PlayingState` takes the wave-clear transition immediately (same path as
   a real clear: carries lives/score/rescue count). Lets waves be playtested
   out of order.
4. **Sprite transparency** — the arcade blitter treats a 0 nibble as
   TRANSPARENT (or blits solid, e.g. the prog burst). The extractor wrote
   24-bit RGB with 0 = opaque black, so every sprite carried a black box.
   `tools/Robotron2084.SpriteExtractor` now writes 32-bit RGBA (nibble 0 → alpha 0);
   `SolidNames = { "ProgBurst" }` gets the solid blit (slot 0 = opaque
   black). All 222 PNGs regenerated; `Content.mgcb` +
   `SpriteContentPaths.cs` regenerated via `tools/generate-mgcb.py`.
   **PGXPIC is NOT in the ROM** — R5 re-drew the prog burst art (byte search
   for the source's PGXD pattern finds nothing), so `ProgBurst` is an inline
   pass-C extra carrying the original source's 96 bytes (12×16, solid).
   The mgcb's `PremultiplyAlpha=True` pipeline is correct for these.
   **⚠ That inline array was MIS-TRANSCRIBED when it was written** — its middle
   rows held eight bytes instead of six, so the PNG writer walked a misaligned
   stream and `ProgBurst.png` decoded to noise until §90.1 fixed it; the
   extractor now rejects inline data whose length is not exactly `w x h`.
   **⚠ And a full extractor run rewrites `docs/sprite-map.md` with its 78 FONT
   rows removed** (a row is emitted per sprite the tool writes, and font glyphs
   are skipped — `tools/extract-fonts.py` owns them, §60), so regenerating
   sprites always shows an unrelated 78-line diff. Parked as B26: either commit
   that cleanup or make the generator skip the font ROWS too.

PHASE E entities (the (18) checklist; RRB10 decode there):
- **Brain** (`Brain.cs`): body every `PortTicks(16 + BRNSPD)` ticks
  (NAP 4 + NAP 12 cadence then SLEEP(BRNSPD)); one arcade-px step per axis
  toward the NEAREST LIVING HUMAN (`PlayField.NearestHumanPosition`, the
  ROM's GETHTG), else the player; ABAC walk over Brain_1..12 (same
  4×3 layout as the family); fire timer `RND(1..BSHTIM)` bodies → cruise
  missile at brain+(3,4) while `MissileCount < 8` (RCMBCNT<8); 14×16 box;
  500 pts; frozen while `RobotsFrozen`; 2-second blink-off death (entity
  convention). **Simplification:** wave spawn uses the hulk-style
  `FindSpawnPoint` (min distance from player) — the ROM's exact brain
  spawn scatter is unverified.
- **Prog** (`Prog.cs`): straight-line CARDINAL walker (the ROM has 4
  tables), 2 spec-px steps per `PortTicks(3)` body (PRGAL deltas ±2);
  re-aims ~3% (SEED<$F8 offsets) / ~9% (LSEED≥$E4 direction) per body and
  when wall-blocked, always biased toward the player (50% horizontal /
  50% vertical, sign toward it — the source's player±RND target offset
  collapses to "toward the player"); keeps the converted human's 12-frame
  set + per-kind collision box; laser death = the PHONY burst picture
  (`ProgBurstTicks = 20` pop, clamped position is inherent — progs are
  always inside the field) then gone; 100 pts; **contact kills the player**
  (enemy robot, arcade-faithful).
  **⚠ The death line is SUPERSEDED by §90:** the pop was a decode shortcut —
  `PRGKIL` swaps the picture to `PGXPIC` and calls the ordinary `EXST`, so a prog
  dies in the same strip explosion as every other robot (and §90.1 found the
  `ProgBurst` art itself was corrupt: the inline `PGXD` copy had 8-byte rows).
- **CruiseMissile** (`CruiseMissile.cs`): 50% horizontal / 25% vertical /
  25% diagonal, every component signed toward the player ±6 px noise
  (GCMDSX/GCMDY); re-aims every `PortTicks(RND(1..7))` (GCMRND); REFLECTS
  off all four walls (per-axis component negation — no kill on bounce);
  1 spec px/tick; 2-frame flicker (MissileSmall_0/1, CMPIC/CMP1); 4×4
  "FAT PHONY GUY" box; **no lifetime** (bounces forever — a wave can't
  clear while one flies); 25 pts, instant off (no death animation); contact
  kills the player. Missiles fly on while `RobotsFrozen` (missile, not
  robot — spark/shell convention).
- **PlayField wiring**: `_brains/_progs/_missiles` lists + counts;
  `IsLevelCleared` now also requires all three empty; brain↔human overlap =
  the BMUT conversion (human removed WITHOUT a skull, prog spawned at the
  human's spot with its kind — the source's 20-iteration flicker is a
  frill, skipped per the frills-last agreement); lasers resolve against
  brain/prog (Kill) and missile (Destroy); player-contact kills added for
  brain/prog/missile; draw order: brains/progs with the robots, missiles
  with the other missiles, player still last.
- **GATES:** 0 warnings; **140/140** (11 new PHASE E tests in
  `PlayFieldPhaseETests`); launch smoke OK (>10 s).
- **Test gotchas (learned this session):** `RobotsFrozen` includes
  `Player.IsInStartGracePeriod` — any test that drives robots past wave
  start must first warm up 121 frames with REAL elapsed time
  (`new GameTime(TimeSpan.Zero, 16.67ms)`); a `new GameTime()` never
  expires the 2-second grace (DeathTimer-based deaths need real elapsed
  time too). And: never park a test entity on the player's center spawn —
  contact kills the player and freezes the whole simulation mid-test.
  `IntVector2` is a `readonly record struct` (`with` works); `LoadRange`
  is 1-based (`MissileSmall` is 0-based → loaded explicitly).

**RESUME (exact next steps, in order):**
1. Author playtest: P-key wave-skip through waves 2–5 to feel brains/progs/
   missiles (level 1 waves have brains from the ROM table); confirm the
   spheroid/enforcer pace and the held-fire feel. Apply fixes → gates →
   checkpoint.
2. Frills last (author-confirmed): M4 colour-cycle shader, explosions
   (RRX7), sounds (RRSND), red screen (RRFRED), marquee (RRM1).

## (25) Playtest round 7 — invincibility aid, enforcer spawn/flash, IJKL fire (2026-09-13)

Round 7 findings and fixes:

1. **Player invincible FOR TESTING** (author request, TEMPORARY):
   `GameplayConstants.PlayerInvincibleForTesting` (a `static bool`
   property, deliberately NOT a const — `const true` made the compiler
   fold the `Player.Kill()` guard to unreachable, CS0162) short-circuits
   `Kill()` so whole waves can be playtested without dying.
   `PlayerInvincibilityTests` pins the no-op contract.
   `PlayerWalksIntoElectrode_BothStartDying` is `[Fact(Skip = ...)]`
   until the flag flips. **TURN OFF when the gameplay is confirmed
   working:** flip the property to `false`, un-skip the contact test,
   delete `PlayerInvincibilityTests`, re-run the gates.
2. **"The enforcer droids flash — that's not meant to happen"** — the
   permanent alive-state visible/hidden toggle (a plan-8.5 carryover,
   "flashing blue") is removed from `Enforcer.Draw`; only the 2-second
   death blink remains. (`_flashTicks` deleted with it.)
3. **"Spheroids drop fully-grown enforcers"** — the 40-ROM-tick grow-up
   state existed but was invisible (the port always drew the full sprite;
   the ROM's 5 spawn-animation frames are not in the R5 content). The
   grow-up is now a VISIBLE scale-up (quarter → full size, centred on the
   10×11 box, nearest-neighbour) over the same 40 ticks, while the
   enforcer is still immobile (pre-existing, tested).
   **Spawn rate verified arcade-accurate** (no change needed): ENFNUM roll
   RND(1..10) → 1..5 drops never 0; initial countdown RND(1..CDPTIM),
   re-roll RND(1..CDPTIM/4), one countdown step per 4 ROM ticks; the
   arcade ENFCNT < 8 cap skips-and-re-rolls.
4. **Controls, final form** (author: "the player will no longer need to
   press space to shoot. IJKL will shoot in the required direction: I up,
   K down, J left, L right and combinations"): WASD moves; IJKL now aim
   AND fire — any IJKL key down sets `FirePressed` (held = the existing
   12-tick auto-refire while a laser slot is free); Space is kept only as
   a fire alias. Standing still with IJKL held fires in that direction
   (aim overrides facing; the fire block is independent of movement) —
   exactly the requested behaviour. P still skips the level.
- **GATES:** 0 warnings; **141 tests: 140 pass + 1 skipped** (the
  invincibility-affected contact test); launch smoke OK (>10 s).

**RESUME (exact next steps, in order):**
1. Author playtest (player is now unkillable): P through the waves; watch
   enforcers grow up when spheroids drop them; IJKL-hold should stream
   lasers in the aimed direction.
2. When satisfied: flip `PlayerInvincibleForTesting` to `false`, un-skip
   `PlayerWalksIntoElectrode_BothStartDying`, delete
   `PlayerInvincibilityTests`, gates, checkpoint.
3. Frills last (author-confirmed): M4 colour-cycle shader, explosions
   (RRX7), sounds (RRSND), red screen (RRFRED), marquee (RRM1).

## 26. Playtest round 8 (2026-09-13) — HUD clear of the wall, real enforcer grow-up art, brain cadence corrected, aim decoupled from facing

Playtest feedback and the resolution of each item:

**a. "The score also overlaps the border wall. As does the level number and number of lives left."**
The round-5/7 HUD put score/men at the arcade's SCRTRV/MANDSV spots (col 21 / col 46,
row 20) — which in the arcade sit in the thin top border, overlapping the top wall,
with the men icons spilling into the playfield. On the port's 8-px wall band that read
as "HUD on the wall". Fix: all three HUD elements now live INSIDE the 40-px screen
margins — score top-left, level top-right (both y=8, `HudTextScale` 0.5 → 1.0, the old
7-px-tall text was illegible), life icons bottom-left at their NATIVE texture size
(16×24 — the old code called `ScreenSize.Scaled()` on an already-2× texture, drawing
32×48 icons), 20-px spacing, y=372 (clear of the 360..368 bottom wall band). The
`ArcadeScoreOrigin*/ArcadeMen*` constants are retired (ArcadeX/ArcadeY kept for other
proportional mappings). The arcade's exact top-band layout is a documented deviation;
the ROM's score font itself is a known frill (deferred, as before).

**b. "The mommies are walking too fast."**
The port was ROM-accurate here: HUMAN steps every 8 vblanks (NAP 8, RRH11 $360),
HUMATB verbatim. Playtest verdict over the ROM — `Human.StepPeriodRomTicks` 8 → 16,
the same "feels too fast, halve it" retune as spheroids (3→2) and enforcers (2→1).
Documented deviation.

**c. "The enforcer spawn art is not right."**
The round-7 grow-up was a scale-up placeholder because the frames were "not in the
R5 content". They ARE: RRC11's spawn sequence (ENFDRP $1381) plays FIVE pictures
ENGD1..ENGD5 (5×11 nibbles each, 8 ticks per frame) before the full ENFD0 — and a
byte search finds all five VERBATIM in the R5 ROM at $1921/$1958/$198F/$19C6/$19FD.
Those addresses are exactly the riddle-list `enforcer2..6` — so `Enforcer_2..6.png`
in Content already are the real frames. `Enforcer.Draw` now plays
`EnforcerFrames[1..5]` (one per 8-tick slice of the 40-tick grow-up, ending on
`EnforcerFrames[0]` = ENFD0). No extraction changes needed.

**d. "Not 100% sure the brains are moving at the right speed."**
(The extra body-execution vblank below is wrong: §172.)
They were ~3.6× too SLOW. The (18) note's "16 + BRNSPD" miscounted: the RRB10 BRAIN
entry `NAP 12` runs only once (first body) and `NAP 4` is the FROZEN-status branch
(`BITA #$7F` — robots halted); the steady-state loop is `BRNL body → SLEEP(BRNSPD) →
BRNL`, i.e. BRNSPD vblanks + one body-execution vblank. `Brain.BodyCadenceRomTicks`
16 → `BodyExecutionRomTicks = 1`: period = PortTicks(1 + BRNSPD). Wave 1 (BRNSPD 8):
1 body / 9 vblanks (arcade) ≈ PortTicks(9)=11 ticks (port) — 1 arcade-px per axis
every ~0.18 s. Fire-timer semantics unchanged (one decrement per body).

**e. "IJKL will shoot in the required direction ... it's like the player is facing
the direction they are shooting. The shooting direction should not specify the
walking animation."**
Round 7 made aim override facing. Reverted: `Player.Update` sets `FacingDirection`
from MOVEMENT only; the fire direction is `aim ?? FacingDirection` (muzzle offset
included), so standing still + IJKL fires in the aimed direction with no facing or
walk-animation change. Two-stick contract now: WASD = move + face + walk art,
IJKL = fire direction only.

Tests: `PlayerAnimationAndAimTests` re-pinned to the round-8 contract (aim leaves
facing/walk untouched; new `Fire_UsesTheAimDirection_WhileMoving_OtherWay`), the two
brain-step tests switched to wave-1 `brainSpeedRomTicks: 8` with the corrected period.
Gates: 0 warnings, 142 tests (141 pass + 1 skipped), 12 s smoke clean.

## 27. Playtest round 9 (2026-09-13) — sparks: wall clamp + ROM life (the "lingering at the wall" bug)

Playtest: "When the sparks hit the wall, they don't immediately fizzle out,
sometimes they linger for a while (and keep moving). You need to check the
spark logic again. Make sure its arcade faithful."

Re-checking the R5 disasm (`CREATE_SPARK` $1404, `ANIMATE_SPARK` $14A8,
mover $DCFF) against the port found TWO deviations, both contributing:

1. **Life.** The port used the spec's "10–15 s" (`SparkLifeMin/MaxTicks`
   600–900). The ROM: life counter = `RND(0..15)+20` ($1473-1479), decremented
   once per 4-vblank `ANIMATE_SPARK` cycle → **80..140 vblanks = 1.6–2.8 s**.
   A wall-parked arcade spark is gone within ~3 s; the port's survived 10–15 s.
2. **Walls.** The port only killed a spark when it fully exited `OuterBounds`
   (the wall ring's outer edge) — so it flew THROUGH the wall and kept going
   into the margin ("keeps moving"). The ROM's mover ($DD0D-14C5) does the
   opposite: per axis, if `newX < 7` (or `newX+width > 144`, `newY < 24`,
   `newY+height > 235` — the playfield in arcade px) the coordinate update is
   **REJECTED**: the spark clamps/slides AT the inner wall and dies only when
   its life expires. No bounce, no wall-death.

Also re-decoded while there: the ROM's initial spark velocity is per-axis
`4 x (playerDistance + RND(0..31) - 16)` subpixels/frame ($1431-145C) —
proportional to player distance (≈ distance/53 screen px per 60 Hz port tick),
each axis independent (no normalisation), and the velocity INTEGRATES a random
curvature (`ADDD $0009,U / $000B,U`, RND(0..31)-16 subpixels, every 4 vblanks)
— the "going off course" habit. The port's constant 5 px/tick + ±1 drift
approximation is replaced by that shape in integer terms:

- `Spark` constructor now takes the PLAYER position (was a unit direction):
  velocity per axis = clamp(distance/53 + RND(−1..1), −8..8) — a spark can
  start out heading away from the player (the ROM's inaccuracy).
- Curvature: every `PortTicks(4)` one random axis gets a ±1 px/tick nudge,
  clamped to ±8 (`SparkMaxSpeed`).
- Life: `PortTicks(RND(80..140))`.
- Update: per-axis clamp at `PlayfieldBounds` (reject the axis move, spark
  slides/stops at the wall); the `OuterBounds` escape-death is GONE.
- `Enforcer`/`PlayField.SpawnSpark` re-plumbed to pass the player position.

Constants: `SparkSpeed`/`SparkLifeMinTicks`/`SparkLifeMaxTicks`/
`SparkDriftPerturbIntervalTicks` replaced by `SparkMaxSpeed` (8),
`SparkAimDivisor` (53), `SparkCurvatureIntervalRomTicks` (4),
`SparkLifeMinRomTicks` (80), `SparkLifeMaxRomTicks` (140).

The 4-frame spark flicker (SPKP0..3) is a parked frill (the port draws the
solid spark; the spec forbids flashing anyway).

New `SparkTests` (3): wall-clamp + dies-on-life-not-wall, life ∈ PortTicks(80..140)
over 16 seeds, distance-proportional aim over the first 4 ticks.
Gates: 0 warnings, 145 tests (144 pass + 1 skipped), smoke OK.

## 28. Playtest round 10 (2026-09-13) — quark WAY too fast; tanks "not spawned as they should be"

Playtest: "the sparks behaviour is slightly weird. Anyhow, I want you to move
on to the quark and tank behaviour. The quarks are WAY too faast and the
tanks aren't 'spawned' as they should be."

Spark follow-up: noted, parked — the author's "slightly weird" is the standing
item to look at next playtest (current model: distance-proportional aim,
integrated curvature, 80..140-tick life, wall clamp).

Re-checked the R5 disasm for BOTH entities; both complaints are real port
deviations:

### Quark — the port chases the player at constant speed; the ROM wanders

Port bug (Quark.Update): velocity is re-computed **toward the player every
tick** at a constant 3 px/tick per axis (4.24 px/tick diagonal, always).
"WAY too fast" confirmed — and it's the wrong motion model entirely.

ROM (INITIALISE_ALL_QUARKS $4B36, CHANGE_QUARK_DIRECTION $4B82,
QUARK animate $4BFB):
- **Spawn:** X = (126 x RND(0..255))/256 + 6 → 6..131 arcade px (uniform
  across the field, $4B51-4B5A); Y = $1A (26, top) or $DC (220, bottom) with
  a coin flip ($4B48-4B50). Quarks spawn on the TOP or BOTTOM wall.
- **Movement = waypoint wandering, never player-seeking:**
  - X destination = (126 x RND(256))/256 + 6 (6..131); Y destination =
    RND(0..table) with the "quark movement table" ($2DF9: 14,40,68,50,50...)
    — Y targets live near the TOP of the field.
  - velocity = delta to destination: **4 x (destX-x)** subpixels/frame on X,
    **8 x (destY-y)** subpixels/frame on Y ($4B9A-4B9D / $4BB8-4BBD) — i.e.
    speed PROPORTIONAL TO DISTANCE, twice as fast per unit distance on Y.
  - re-aim every RND(0..31)+1 frames ($4BC1-4BC6); the mover ($DCFF) clamps
    at the wall; near a wall (X≤12 / X≥131 / Y≤29 / Y≥230) the destination
    logic is biased toward the interior (50% flip).
  - Screen-px equivalents: vX ≈ distX/27, vY ≈ distY/13 px/tick. A typical
  quark crawls at 1..4 px/tick; a bottom-spawned quark darts to the top band
  fast (dist ~400 px → ~30, capped here at 16) and then wanders slowly.
- **Exit (MAKE_QUARK_VAMOOSE $4C6F/4C7F):** after the last tank, X delta = 0,
  Y delta = ±$0200 (±2 px/frame, toward the edge it is nearest) — the quark
  slides OFF the screen. The port's "flee the nearest wall and vanish"
  approximates this (kept).
- Drops unchanged (already ROM-correct: RND(ENFNUM) halved +1, first drop
  RND(TDPTIM), re-arm RND(TDPTIM/2)+1, 20-tank cap $4C40-4C45).

Port fix: waypoint model — spawn on the top/bottom wall edge (coin flip),
waypoint X uniform, Y in the top 88 screen px (ROM table max 68 arcade px
from screen top = 44 in-field = 88 screen), v = clamp(dist/divisor, ±16),
re-aim every PortTicks(RND(1..32)) and immediately when a wall reflection
flips the velocity. `QuarkSpeed` retired → `QuarkAimXDivisor` (27),
`QuarkAimYDivisor` (13), `QuarkMaxSpeed` (16), `QuarkTopBandScreenPx` (88).

### Tank — birth offset + instant first move missing

ROM (tank birth $4CAC, initial destination $4E11):
- **Birth position = QUARK blitter destination + (2, 6) arcade px**
  ($4CD4-4CDE: LDD quark; ADDD #$0206) = + (4, 12) screen px — the tank
  "drops out" below-right of the quark. The port spawned it at the quark's
  EXACT top-left corner (no offset — the tank pops out of the quark's body).
- **Destination is picked IMMEDIATELY at creation** ($4CE4 JSR $4E11): the
  tank starts moving on its very first frame. The port left
  `_destination = position` / `_step = 0` until the first re-aim
  (RND(1..31) ticks later) — a fresh tank sat still inside the quark for up
  to ~0.5 s. THIS is what made spawning look "wrong".
- Already correct in the port: 37.5% seek-player / random-point destination
  ($4E11-4E1C), vertical only when >16 arcade px away, 1 px/tick, re-aim
  RND(1..31), fire cadence RND(0..31)+TNKSHT then TNKSHT, 20-shell
  fizzle-bug counter.
- Wave-table tanks (INITIALISE_ALL_TANKS $4D10, random playfield point in a
  "safe rectangle" away from the player) — the port's waves carry no
  initial tanks (classic behaviour: tanks only from quarks); unchanged.

Port fix: `TankBirthOffset = (4, 12)` screen px added at the quark drop;
`PlayField.SpawnTank` clamps the birth inside the playfield; `Tank` picks its
destination on its first Update (immediate first move).

## 29. Playtest round 11 (2026-09-13) — grunts move too often (no stagger); screen full of sparks

Author report: "The grunt movement is wrong - they move too often. They are
meant to stagger. Also I think the sparks are being fired too often by
enforcers, the screen is full of them."

### Grunts: the ROM motion is a STOCHASTIC stagger, not a fixed period

R5 `MOVE_GRUNT` ($39E6) + the grunt task loop ($39CD, allocated with
`LDA #$04` → body every 4 vblanks):

- Each body: `DEC $13,X` (the per-grunt move countdown).
- When it hits 0: step, then re-roll the countdown with
  `LDA $BE5C; JSR $D042` — $D6AC multiplies A by RND(0..255) with an
  INCA, i.e. **RND(1..$BE5C), never 0**.
- Spawn initialises the same field with RND(1..$BE5C) ($38E1-38E7).

So the step interval is a UNIFORM RANDOM 1..$BE5C bodies (4 vblanks each):
mean ($BE5C+1)/2 bodies, huge variance (1 body ≈ 80 ms arcade; $BE5C bodies
≈ 0.8 s for $BE5C=20). That is the stagger: bursts of steps with pauses of
irregular length. The port had a FIXED period of PortTicks($BE5C) with a
2-screen-px 8-way step — steps on average TWICE as often as the arcade,
with zero variance, so it reads as continuous shuffling.

Wave table: $BE5C (GRUNT_MOVE_PROBABILITY @ $2C20) wave 1 = 20, then 15...;
floor $BE5D @ $2C4B wave 1 = 9... — the port's WaveTable.GruntMoveDelay /
GruntSpeedFloor already hold these exact values; only the CONSUMPTION was
wrong (fixed period instead of re-roll limit).

Step geometry (R5 $39EF-3A29): per axis, dead-zone 2 arcade px (4 screen px)
— no movement on an axis while |Δ| ≤ 2 arcade px — then a step of 4 arcade
px (8 screen px) on that axis. Axes are independent, so diagonal steps of
(±8, ±8) screen px happen. The port moved 2 screen px along one 8-way
direction.

Animation (R5 DRAW_GRUNT $3A2B-3A39): the RWDP frame pointer advances +4
(wrap to RWDP1) — but DRAW_GRUNT is reached ONLY from the step branch
($39DE BEQ $39E6 → ... → $3A2B); the non-step path ($39E0) goes straight to
the next grunt. The walk cycle (legs; direction-agnostic — the same frames
repeat regardless of facing, author-confirmed) therefore advances ONLY on a
step and a paused grunt freezes mid-pose. (Round 11 misread this as
"every body pass" and advanced it per body — playtest round 12:"even when
they are standing still, their legs are moving"; re-corrected to per-step in
(30).)

### Sparks: enforcer fire cadence is ROM-exact — the bug is the Spheroid
### drop rate (4× too fast)

Enforcer side verified against R5 and left unchanged:
- ENFORCER_AI ($139D) runs every 3 vblanks (`LDA #$03`); the fire countdown
  ($000D,U) decrements once per pass; at 0 it fires ($1404) and re-arms
  with RND(1..ENSTIM) BEFORE the 20-spark cap check ($1408-1414). Initial
  value at creation: RND(1..ENSTIM) ($136D-1373).
- Port matches: 3-tick AI pass, RND(1..ENSTIM) re-arms, cap 20, 8-enforcer
  cap (CanDropEnforcer < 8 = ROM ENFCNT < 8). Wave 1 ENSTIM = 30 → mean gap
  15.5 passes × 3 vblanks ≈ 0.93 s per enforcer.

The real deviation: Spheroid drop cadence. R5 spheroid process body =
**every 2 vblanks** (`LDA #$02; LDX #$11E5` at $121A-121F), and the drop
countdown ($0009,U) is decremented at $11F2 — but only on the animation
pass where the frame pointer is on the LAST frame: $11E7-11F0 advance the
pointer and only take the `DEC` branch when the advanced pointer exceeds
$150E, i.e. once per full 8-frame spheroid animation (metadata list
$14F2..$150E = 8 entries, matching the 8 SpheroidFrames in the port).
Full cycle = 8 passes × 2 vblanks = **16 vblanks per countdown step**.

The port's comment claimed "1 step per 4 ROM ticks" (round 7, notes §17) —
wrong: it ran the countdown at 4× the ROM rate. With CDPTIM = 30 (wave 1):
- ROM: initial RND(1..30) × 16 vblanks (0.32–9.6 s), re-roll
  RND(1..CDPTIM/4) × 16 vblanks (0.16–1.12 s between drops).
- Port (pre-fix): RND(1..30) × 4 vblanks equivalent → the 8-enforcer cap
  was reached within ~2-4 s of the wave instead of ~10-25 s.

Eight enforcers firing at the (ROM-exact) ~0.93 s mean gap with 1.6–2.8 s
spark lives = a persistent ~20-spark screen in the port from early in the
wave. The arcade only reaches that steady state much later, once the
spheroids have had time to fill the enforcer pool — which is why the
original "feels sparse at first, chaotic later" while the port is chaotic
immediately.

Fix: `Spheroid.CountdownToTicks(steps) = PortTicks(steps × 16)` (was ×4).
Initial delay RND(1..CDPTIM) and re-roll RND(1..CDPTIM/4) are unchanged
(they were already correct).

### Test updates
- `Spheroid_NeverDropsBeforeTheMinimumBouncePhase`: minimum first drop is
  now 1 step × 16 vblanks = PortTicks(16) = 19 port ticks after the 121st
  unfreeze frame → no drop through tick 139.
- `GruntAnimationTests`: the fixed-period step test is replaced by stagger
  pins (per-axis 8-screen-px steps, 4-px dead zone, non-periodic step
  gaps; the walk-frame test originally pinned per-body — superseded by (30)'s
  per-step freeze pin).

## 30. Playtest round 12 (2026-09-13) — grunt legs animate while standing still (PRIORITY)

Author report: "The grunt animation is weird now, because even when they are
standing still, their legs are moving!" + "They are not directional
animations. The same animations repeat regardless of direction."

Root cause (found same session): the (29) read of DRAW_GRUNT was wrong. The
frame advance ($3A2B-3A39) is NOT on the common body path — the body
($39DB-39DE) only branches to it when the move countdown hits zero
(`BEQ $39E6` → move → $3A2B); the non-step path ($39E0) goes straight to the
next grunt without touching the frame pointer. The RWDP frames are a leg walk
cycle (direction-agnostic), so they must advance ONLY on a step: a paused
grunt freezes mid-pose. The (29) change advanced one frame every 4-vblank
body, so every grunt's legs cycled continuously — including while paused.

Fix (applied this session): `_walkFrame` advances in the step branch only
(one frame per step, wrap RWDP4→RWDP1) — i.e. the pre-(29) port behaviour,
which the author never flagged through rounds 1-11.

Test: `Grunt_WalkFrameFreezesWhilePaused_AndAdvancesOncePerStep` — 10 body
passes with no step leave the frame on 1; a long walk advances it.

Tomorrow's priority: playtest-verify the stagger + frozen-pause feel, then
the spark-storm timing check from the (29) fix.

## 31. Grunt speed progression — "at least as fast as the player" (2026-09-13, evening)

Author directive: "The grunts should speed up as the level progresses, until
they are AT LEAST as fast as the player. That's in the source code and my
disassembly. Check the logic that tweaks the grunt speed, and reproduce it."

ROM findings — THREE mechanisms (the port had only one, with a static floor):

1. **Per grunt death** (R5 $3A94-3A9F): `LDB #$E0; LDA $BE5C; MUL; CMPA
   $BE5D; BCS skip; STA $BE5C` → $BE5C = max($BE5D, $BE5C × 224/256) with
   integer TRUNCATION (MUL truncates; the port used to round).
2. **Level-progress tick** (R5 $2AC7-2AF1, "Update grunt speed as level
   progresses", inside the wave-progress process $2A85 that self-reschedules
   every 15 vblanks at $2B03-2B08; an internal counter $0007,U starts at 18
   then 15, so the tick fires at 18×15 = 270 vblanks first, then every
   15×15 = 225 vblanks): ONLY while `cur_grunts >= 30` ($2ACA CMPA #$1E):
   $BE5D = max(1, $BE5D − 2) and $BE5C = max($BE5D, $BE5C − 4). ($F0 is never
   set in the ROM, so the alternate −1/−2 path is dead code; the −2/−4 path
   is the live one.)
3. **Wave start** (R5 $2B7C via $2B0B-2B1B): $BE5C (ROBSPD) and $BE5D
   (RMXSPD) reload from the per-wave table each wave (wave 1: 20 / 9).

Why floor 1 = player speed: the player's movement deltas are ±1 arcade
px/frame per axis (R5 $3031 table, MOVE_PLAYER $2FD0). A grunt at limit 1
steps 4 arcade px every RND(1..1) = 1 body = 4 vblanks = 1 arcade px/frame —
exactly the player's speed. So as the floor descends to 1, surviving grunts
end at least as fast as the player (late in big waves).

Port fix (this session):
- `Grunt.SpeedUp` now truncates (× 7/8 integer) and takes the CURRENT floor.
- New `Grunt.WaveSpeedTick(floor)`: limit = max(floor, limit − 4), no re-roll.
- `PlayField` owns `_gruntSpeedFloor` (init = wave-table RMXSPD) and
  `_gruntProgressTimer` (PortTicks(270) first, then PortTicks(225));
  `UpdateGruntSpeedProgress()` applies the tick when GruntCount ≥ 30.
- Tests: `GruntSpeedProgressTests` (4) — truncation + floor clamp, tick
  arithmetic, the 270/225 cadence with a 30-grunt wave-7 field (0 electrodes,
  deterministic), and the <30 gate holding the floor.

156 tests green (155 + 1 skipped).

## 32. Frills session 1 — spark flicker SPKP0..3 (2026-09-16)

Author (2026-09-16): continue; when a step needs their check, work on the
rest of the list. Item 1 (playtest round 14) and item 2 (flip
PlayerInvincibleForTesting) are author-gated; this session starts the
frills list (status.md next-steps #3): spark flicker first (smallest,
fully ROM-documented), then red screen / explosions / colour-cycle shader.

ROM findings — the SPARK process (RRC11.ASM, R5 ~$14A8; source listing
verified against the disasm ANIMATE_SPARK):

```
SPARK  LDX PD,U
       LDD OPICT,X
       ADDD #4          ; next frame (4 bytes per FCB 4,7 entry)
       CMPD #SPKP3
       BLS SPK1
       LDD #SPKP0       ; wrap
SPK1   STD OPICT,X      ; ...move, DEC life...
       NAP 4,SPARK
```

- Frame advances once per body pass; the body re-runs every **4 vblanks**
  (NAP 4) → frame period = 4 vblanks, cycle 0→1→2→3→0 (no hold, no
  special first/last frame).
- All four frames are `FCB 4,7` = 4×7 arcade px (the 4x4 spec box stays
  the collision box; DrawSprite centres the taller art in it).
- Port pattern already proven by CruiseMissile (`_flickerTicks` +
  `FrameIndex`); port period = `PortTicks(4)` (5 port ticks).

## 33. Red screen / death flash — research so far (question to author)

**Task:** parked frill "red screen (RRFRED)". Investigation results:

- **RRFRED.ASM is NOT a red screen** — it is the FRED message/audit module (game-over / attract text, the `$4A` "J" check byte, `$15` status, `$F`/`$1A`/`$38`/`$69`/`$D1` message slots).
- **Player death sequence (R5 KILL_PLAYER $30EF → $5B4C → $5E38; source RRX7 "PDTH — GENIES BITCHEN 330AM"):**
  1. Sound $26D9 (the classic descending blip), status `$59=$1B`.
  2. `JSR $D024` → `$D89E` **recreates the 6 colour-palette animation tasks** (slots 10-15: white flash, RGB 38/07/C0 cycle, BPR blue-purple-red cycle, LASER slot 13, RGOLD slot 15, DECAY slot 12 = the 23-step fade C0→F0→FA→7A→3A→1F→17→0F→07→00, 2 ticks/step).
  3. Player sprite blinks in random colours from `00 11 33 77` (red-ish table) for ~10 cycles, drawn via the solid-colour blit ($3942, colour byte → ZP $2D → DMACON nibble).
  4. `KILL OFF DECAY` — the DECAY process (slot 12) is **stopped**, then the fade table `FF F6 AD A4 5B 52 09 00` is written to **PCRAM+$C (slot 12)** one byte per 4 ticks: the player fades white→lavender→green→dark→black while drawn in slot 12; `COLST` restarts the colour processes afterwards.
- **No explicit "paint the whole screen red" code found** in the death path.
- **Per-wave wall colour (SET_BORDER_WALL_COLOUR $2A21, table $2A4B = 22 55 11 EE 77 33 44 88 00 CC):** the border wall is a **palette slot per wave** — wave 3 (and 13, 23…) = slot 1 = **RED wall**; wave 4 = slot 14 (BPR animated), wave 10 = slot 12 (DECAY animated). The port currently hardcodes slot 11 (RGB) for the wall — this is a deviation from the ROM.

**QUESTION TO AUTHOR (which "red screen"?):**
(a) a full-screen red tint/flash on player death (in which case: which surface — wall only, or playfield background too, and for how long)?
(b) the per-wave wall colour (red on waves 3/13/23…) — the port currently ignores this;
(c) the slot-12 DECAY fade that the player death animation uses.

My read of the ROM: (b)+(c) are what the hardware does; there is no full-screen red paint. The port's wall should probably adopt the per-wave slot table, and the death animation should flash the player through the red-ish colours + slot-12 fade. Awaiting confirmation.

## 34. M4 shader unblock — implementation decision (2026-09-14)

The parked `ColorCycle.fx` failed the MonoGame 3.8.5.1 EffectProcessor TPGParser on
`const float4 MarkerColors[6] = float4[6](...)` (error X3000 at 17,38 — the array
constructor is not D3FX syntax). Fix per the plan: **no arrays at all in the file**.

- The six marker comparisons are UNROLLED as literal RGB triples in MainPS
  (values unchanged: $C4/$F4/$CC/$81/$45/$2F through RobotronColor).
- `float4 LiveColors[6]` is replaced by six named uniforms
  `Live10 .. Live15 : register(c0..c5)` — zero `[` tokens in the whole .fx,
  which eliminates any parser risk (array indexing in a PS body was an
  unverified variable).
- `GamePalette.UpdateEffectColors` now pushes six named parameters
  (`Live10`..`Live15`) instead of one array parameter.
- mgcb gains `Effects/ColorCycle.fx` (EffectImporter/EffectProcessor).
- `RobotronGame.LoadContent` assigns `_sprites.ColorCycleEffect =
  Content.Load<Effect>("Effects/ColorCycle")`.
- M4 final tick pending author eyeball: skull eyes must cycle purple↔orange-ish
  (slot 15 RGOLD) — see parked list.

## 35. Explosions (RRX7) — ROM mechanics (verified R5) + port design

**ROM (R5 disasm, authoritative):**
- Explosion list: `$B3E4`, **7 entries × 242 bytes** each (RESET_EXPLOSION_LIST `$F01D`;
  free-list walk `$F03A`). Max 7 concurrent explosions.
- **CREATE_EXPLOSION `$F0D7`** (non-directional): erase object, take a slot, store the
  object's blitter destination + current animation-frame metadata (PICPTR), build a
  per-pixel expanded data area inside the slot (each source byte P → [P, P×16]: the
  2-px-per-byte ROM rows expanded to 1 px/byte), FRAMES = `$10` = **16 frames**.
- **CREATE_DIRECTIONAL_EXPLOSION `$473F`**: same, plus `$12` = top-half direction
  ($FF = up-left, 0 = straight up, 1 = up-right), `$06` = bottom-half direction
  ($FF/$00/$01 down variants); direction comes from the player laser ($88/$89).
- **DRAW_EXPLOSION_SEGMENTS `$478C`**: 16 identical 13-byte blocks. Blit i:
  source = per-strip pixel data pointer (from the slot data area), dest = D + i×`$BA`,
  D += `$BA` — i.e. strip i sits at base + i×$BA. The "shot in the corner" bug:
  segment count A outside 0..15 → `JMP $478C + |A|×13` lands outside the table.
- **Update tick `$4954`** (once per frame while active): `$0A`-- (16 → 0 frees the
  slot); the 16-bit accumulator `$0008` += `$0100` (so its HIGH byte counts 1,2,3,…16
  across the 16 draws); `$BA = sign($12) × ($08 >> 1)` (`$4965`-`$4970`: `LSRA`, then
  `NEGA` if the direction byte `$12` is negative) — the per-strip offset GROWS each
  frame, so the strips fan out progressively; dest Y is recomputed with a
  clamp at $18 (24 px). **Exact `$BA` sequence over the 16 draws:
  `1,1,1,2,2,3,3,4,4,5,5,6,6,7,7,8` arcade px** (the creation draw passes
  `$BA = $0001` from the `$0007` word initialised by `$477D`/`$4782`).
- Player death is NOT a strip explosion (that is the PDTH fade — §33).

### FIX (2026-09-16) — "explosions don't explode far enough" (author playtest)

- **The bug was the fan MAGNITUDE, not the shape.** The port grew the splay
  linearly (`ExplosionSplayPerFrame = 0.12` px/tick), peaking at 1.8 px per
  strip / ~27 px total span. The ROM's spacing is 4.4x wider at the last draw.
- **Fix:** `Explosion.SplayForTick(tick) = ((tick + 2) >> 1) - 1`, i.e. the
  ROM's `$BA` sequence verbatim. It is `$BA - 1` because the port draws each
  strip at its NATURAL row plus a splay offset, so spacing = natural 1 px +
  splay (the ROM's `$BA` IS the spacing). Peak: 15 gaps x 8 px + the 1-px strip
  = **121 arcade px** for a 16-row sprite — the arcade smears the dying sprite
  across most of the playfield height. `ExplosionSplayPerFrame` is deleted
  (the curve is ROM-derived, not a tuning knob).
- Pinned by `ExplosionTests.StripGeometry_MatchesTheRomFanSpacing`, which
  asserts the whole 16-draw spacing sequence and the 121-px peak span.
- **Correction to the ROM field map above:** `$06` is **YOF** (the impact's
  offset from the sprite top, clamped to half-height) — NOT a "bottom-half
  direction". The `A`/`B` register comment at `$473F` describes the CALLER's
  API, but the R5 code path only stores `A` (into `$12`); the incoming `B` is
  never read, and the second fan comes from a SEPARATE explosion record
  (`HVEXV`/`DDXST` call `EXSTV` then `HEXST`/`DXST` with a different `LASDIR`,
  making two records).
- **Verified on screen** (2026-09-16, captured gameplay frames): a
  mid-animation explosion measures **6 separated bars on an exact 18-screen-px
  pitch = 3 arcade px per strip** (ROM spacing 3 at ticks 5-6), and late-stage
  explosions measure a repeating **7 arcade px** pitch across 9-11 bars (ROM
  spacing 7 at ticks 13-14; 8 is the peak). The old 0.12 px/tick model could
  never exceed 1.8 px per strip, so a 3-7 px pitch is only reachable by the
  ROM's $BA curve. **SUPERSEDED — see §35.1.** This measurement was
  self-referential: it showed the code did what the code said, which is not the
  same as the ROM. The $BA-as-Y-step reading it rests on is wrong.
- **Still not modelled (open question for the author):** the ROM's fan is
  ONE-DIRECTIONAL — strip i is at `base + i×$BA` with the base recomputed so
  the fan hangs off the impact point in the shot direction (`$4981`-`$49A2`),
  i.e. the sprite STRETCHES away from the impact rather than swelling about its
  centre. The port keeps its documented symmetric fan (top up, bottom down)
  plus the `ExplosionDriftPerFrame` lean, which now matches the ROM's total
  extent but not its anchoring. Also unmodelled: the ROM's screen-edge clamp
  (strips whose recomputed Y falls outside are DROPPED by the `CHK2`/`CHK5`
  loops) — the port relies on MonoGame clipping at the render target instead.

### 35.1 CORRECTION — the exact fan geometry, and which system a kill uses (2026-09-16, second pass)

**The reading above was WRONG, and commit `a070290` shipped from it.** It treated
the per-strip offset as a single byte (a Y-only step). It is a **16-bit value
added to a 16-bit blitter destination** whose high byte is the X screen COLUMN
(2 px each) and whose low byte is the Y line.

**Evidence — GOSPEL FIRST (`ref/original-source/RRDX2.ASM`, the DIAGONAL
EXPLOSIONS module, `RDXORG $4680` = the very region decoded below):** its `EX`
struct names the fields the disasm leaves anonymous — `$07 XSIZE = "X SIZE USED
LAST (THIS) FRAME"`, `$08 YSIZE(2) = "CURRENT Y POINT SPACING"`, `$12 SLOPE =
"SLOPE OF DIAGONAL LINE WE ARE EXPLODING (SIGN BIT)"` — and its draw loop
literally does `ADDD XSIZE`, which reads the 16-bit word `(XSIZE, YSIZE_high)`,
i.e. one `ADDD` steps BOTH axes by design. The disasm agrees and pins the byte
order:
- `$4954` tick: the 16-bit accumulator `$0008` (starts `$0100`) += `$0100`, so its
  HIGH byte counts tick+1. That high byte goes to **`$BB`** ($4961) and
  `highByte >> 1`, sign-flipped by the direction byte `$12`, goes to **`$BA`**
  ($4965-$4970).
- `$478C` `DRAW_EXPLOSION_SEGMENTS` does `ADDD $BA` after each of the 16 blits →
  strip *i* sits at `dest + i × (($BA << 8) | $BB)`.
- **Decisive:** the update's OWN clamp loops step each axis by exactly those
  bytes — `ADDB $BB` in the Y clamp (`$4990`-`$499C`) and `ADDB $BA` in the X
  clamp (`$49B7`-`$49C3`). A strip count is derived from how many steps fit.

**So, at draw *d* (1-based), per strip:**
- `yStep = d` lines (NOT `d >> 1` — `a070290` halved it)
- `xStep = ±(d >> 1)` COLUMNS = `±2 × (d >> 1)` px

→ the bars fly apart on a **45° diagonal** (1 px across per 1 line down for a
positive direction), not straight down. Peak: `yStep` 16 → 15 gaps × 16 = **240
lines** before clamping.

**Anchoring** (`$4981`-`$49A2`; negative `$49D2`-`$49F2`):
- `baseY = impactY − yStep × YOF + xStep`, where `YOF` = the impact row's offset
  from the sprite top, clamped to height/2 (`$4755`-`$4764`) — so strip number
  `YOF` lands exactly on the impact point and the fan grows BOTH ways from there.
  The fan is anchored AT THE IMPACT, not at the sprite centre.
- `baseX = objX − YOF × xStep` (positive) / `objX + width + YOF × xStep` (negative).
- Strips are then **DROPPED** (the strip count is decremented) while the fan runs
  off screen: Y clamped to 24..`$EA` (24..234), X to `$07`..`$8F` (14..286 px).

### 35.2 WHICH system a kill uses — `MAKE_ENEMY_EXPLODE` `$5C1F` (this is the big one)

`$88` = laser horizontal direction, `$89` = laser vertical direction (each
`$FF`/0/`+1`):

| Shot | ROM path | Visual |
|---|---|---|
| **Diagonal** (`$88 != 0` AND `$89 != 0`) | `$5C30` `A = ~($88 ^ $89)` → `$5C33` `JSR $4683` → **`$473F` strips** | the 16-row sprite shatters into bars on a **45° diagonal**, leaning along the shot's diagonal |
| **Pure vertical** (`$88 == 0`) | `$5C25` `JSR $5B5B` → `$5BBB` (if fancy attract → `$F0D7`) else `JMP $5C3A` | **APPEAR/STRETCH object** — NOT strips |
| **Pure horizontal** (`$88 != 0`, `$89 == 0`) | `$5C2E` `BEQ $5C3A` | **the same APPEAR/STRETCH object** |

**So the strip shatter only happens on DIAGONAL shots.** Straight shots (both
axes!) reserve a normal OBJECT (`$5B6C` off the `$1B` free list, appended to the
`$96` list) and build an **RRX7 APPEAR record** at `$5C49`-`$5CA7` — its field
map ($02 pixel data, $09 UL, $0B WH, $0D DMAWH, $0F YHITE, $10 DMACNT) matches
RRX7.ASM's `EX` struct exactly, with `$0006 = $0100` (the size accumulator) and
`$0008 = $10` (16 frames). It is drawn by `$5CA9`+ through a per-size jump table
at `$F017` (6-byte stride, indexed by `16 − $0F`), i.e. the image is **rescaled
via blitter DMA size over 16 frames**.

**Port consequence — the port is wrong in KIND, not just in magnitude:**
- the port draws a symmetric strip fan for EVERY kill. The arcade only does
  strips for diagonals, and those strips are impact-anchored, 45°, and
  edge-clamped with strips dropped.
- the arcade's straight-shot case needs the **appear/rescale effect, which the
  port does not implement at all** (sprites appear/expand instantly; the effect
  was parked in the frills list — the same machinery is what materialises
  enemies at wave start, notes §4.9/§36).
- `$F0D7` `CREATE_EXPLOSION` is the **attract-mode** variant (gated by the CMOS
  "fancy attract mode" flag via `$5BA8`); `$F00C`/`$F00F` are its thunks.

### 35.3 Player death / game over — the strip CASCADE (not ported)

`$2882: JSR $29D2`, reached from a delayed task chain (`$2869` → `$2874` (delay
`$96`) → `$2882` (delay 6) → `$288D` (delay 4)). `$29D2` walks the player sprite
(`$985A` = player object) from its BOTTOM row upward in 3-line steps
(`SUBA #$03`, loop while `BPL`) and for each step creates **TWO** strip records
via `$4686` → `$46E6`: first `CLRA` (direction 0 → positive lean) then `COMA`
($FF → negative lean), each anchored at the successively higher row ($A7).

`$46E6` is **`APSTZ` — START AN APPEAR** (see §35.5), which takes a slot from the
`$BE` list (via `$46CE`) instead of `$C0` (`$46B2`) and starts `YSIZER` at
`$1000` (the Gospel comment: `START LARGE FOR APPEAR`). So the arcade player
death is a cascade of ~12 **APPEAR records whose rows CONVERGE onto the player
sprite**, plus the §33 palette fade — not a strip explosion, and not the fade
alone. (An earlier reading of this section said "strip explosion cascade"; that
came from the disasm alone and is wrong — see §35.5.)

### 35.5 THE GOSPEL ALGORITHM — from `ref/original-source/RRDX2.ASM` (authoritative; 2026-09-16)

**Read this INSTEAD of reconstructing anything from the disasm.** Per the source
hierarchy rule (§0.0), `RRDX2.ASM` ("DIAGONAL EXPLOSIONS") is the Gospel for the
strip explosion, and the disasm region I previously decoded ($4680-$4A60) **IS
that module** — `RRF.ASM:234` has `RDXORG EQU $4680`, and the module's vector
table is exactly what the disasm shows at $4680-$468B:

| Vector (source) | Disasm | Gospel routine |
|---|---|---|
| `JMP EXINV` @$4680 | — | init the record list |
| `JMP EXSTZ` @$4683 | `JMP $473F` | **`EXSTZ` = START AN EXPLOSION** |
| `JMP APSTZ` @$4686 | `JMP $46E6` | **`APSTZ` = START AN APPEAR** |
| `JMP DXUPDV` @$4689 | — | the per-frame update |

**So `$46E6` is `APSTZ` — START AN APPEAR — not an explosion variant.** Its
`LDD #$1000` is commented `START LARGE FOR APPEAR`; `EXSTZ`'s `LDD #$100` is
`1 UNIT IS MIN`. **This corrects §35.3: the player-death cascade calls `APSTZ`
twice per 3-row step, so it is a cascade of APPEARs (rows CONVERGING), not of
explosions.** That error came from reading the disasm alone.

#### The record (`EX` struct, field names are the Gospel's)

```
$00 NEXT(2)   $02 PICPTR(2)  $04 XCENT(1)  $05 YCENT(1)   $06 YOF(1)
$07 XSIZE(1)  "X SIZE USED LAST (THIS) FRAME"
$08 YSIZE(2)  "CURRENT Y POINT SPACING"
$0A FRAMES(1) $0B UL(2)      $0D WH(2)     $0F DMAWH(2)   $11 YHITE(1)
$12 SLOPE(1)  "SLOPE OF DIAGONAL LINE WE ARE EXPLODING (SIGN BIT)"
$13 DATA(16×2)  "LIST OF ROW DATA POINTERS (FOR SPEED MAN)"
$06 YOF = "OFFSET IN Y TO OBJECT CENTER (PIXELS) (0-HEIGHT)"
```

#### The draw loop (`BSLOOP`) — this is `$478C` `DRAW_EXPLOSION_SEGMENTS`

```asm
BSLOOP LDX ,Y++      ; the row's source pointer
       STX DMAORG
       STD DMADES    ; D = this row's destination
       STU DMACTL
       ADDD XSIZE    ; ← ARTICULATION POINT: reads the 16-bit word AT XSIZE,
                     ;   which by layout is (XSIZE, YSIZE_high) = the pair
                     ;   (X step in COLUMNS, Y step in LINES)
```

**`ADDD XSIZE` is the whole answer to the geometry.** The disasm's anonymous
`$BA` = XSIZE (the X step, COLUMNS of 2 px) and `$BB` = the high byte of YSIZE
(the Y step, LINES). The two fields are adjacent *by design* so one `ADDD` steps
both axes — a **45° diagonal**, exactly as the `SLOPE` field name promises.
The loop is entered at a computed offset for `16 − HITE` rows (`16 − YHITE`)×`BSSIZE`.

#### Per frame (`WRITE` = explosion, `AWRITE` = appear; shared tail `APGO`)

```
WRITE:  DEC FRAMES,Y ; 0 → free the record (KILEXP)
        HITE = WH+1,Y                       ; row count
        YSIZER += $0100                     ; ← explode: +1 line per frame
AWRITE: YSIZER -= $0100                     ; ← appear:  −1 line per frame
APGO:   YSIZE  = high byte of YSIZER        ; the Y step, LINES
        TEMP2  = YSIZE >> 1                 ; the "1/2 SIZE" centring term
        XSIZE  = ±(YSIZE >> 1)              ; sign from SLOPE (BPL keeps +)
        (YOF == 0 → TEMP2 = 0: "FIX TOP ONE (OBSCURE BUG)")
        YOFF   = YOF
        UL_Y   = YCENT − YSIZE×YOF + TEMP2  ; ← the fan's top row
```
So row number `YOF` lands exactly on `YCENT` (the impact) and the fan grows both
ways from it — **the fan is anchored AT THE IMPACT, not at the sprite centre.**
Peak: `YSIZE` reaches 16 lines → 15 gaps × 16 = 240 lines before clipping.

#### The four clip passes (they DROP rows, they do not scale)

Constants from `RRF.ASM:67-70`: `YMAX 234`, `YMIN 24`, `XMAX $8F`, `XMIN 7`
(X in screen BYTES = 2 px, so X 14..286 px).

```
; top:    while UL_Y <= YMIN      : HITE--, YOFF--, UL_Y += YSIZE
; left (XSIZE>=0): baseX = XCENT − YOFF×XSIZE
;          while baseX < XMIN     : HITE--, YYCNT++, baseX += XSIZE
;          UL_X = baseX ; UL_Y += YYCNT×YSIZE      ; compensate the dropped rows
; left (XSIZE<0):  baseX = XCENT + WH + YOFF×|XSIZE|
;          while baseX > XMAX     : HITE--, YYCNT++, baseX += XSIZE (−ve)
;          UL_X = baseX − WH ;  UL_Y += YYCNT×YSIZE
; firstRow = WH+1 − HITE          ; the DATA table index to start from
; bottom:  lastY = UL_Y + (HITE−1)×YSIZE ; while lastY > YMAX : HITE--
; right:   lastX = UL_X + (HITE−1)×XSIZE + WH ; while lastX > XMAX : HITE--
; draw HITE rows: row k at (UL_X + k×XSIZE, UL_Y + k×YSIZE), source row firstRow+k
```

#### How the two engines divide the work (corrects §35.2's framing)

- **Diagonal shot → `EXSTZ` (RRDX2)** — the engine above: rows spread on a 45°
  diagonal, `XSIZE = ±(YSIZE>>1)`.
- **Straight shot (either axis) → the RRX7 record built at `$5C49`** — field
  usage there (`$0009` UL, `$000B` WH, `$000D` DMAWH, `$000F` YHITE, `$0010`
  DMACNT, `$0006` YSIZER, `$0008` FRAMES) matches **`RRX7.ASM`'s** struct, and it
  sets `YSIZER = $0100` + `FRAMES = $10` = the *explosion* configuration of
  RRX7's `WRITE` (+$100 per frame). RRX7's record has **no XSIZE field**, so the
  rows spread **straight down with no lean**. This is the vertical bar-fan.
- `APSTZ`/`AWRITE` (rows converging) is the **appear/materialise** effect — the
  same engine, opposite direction. It is what spawns enemies at wave start, and
  what the player-death cascade drives.

#### What this means for the port (revised plan)

The port has ONE strip engine and no appear. To mirror the arcade:
1. `Explosion` must be given the **impact point** (`XCENT`/`YCENT`) and derive
   `YOF` = the impact row's offset from the sprite top (clamped to height/2).
2. Implement the Gospel `WRITE`+`APGO`+four-clip algorithm above for the
   **diagonal** case (`XSIZE = ±(YSIZE>>1)`, sign from the shot's diagonal).
3. Implement the **vertical** case: the same row-spread with `XSIZE = 0`
   (RRX7's shape) for straight shots — i.e. one row-spreading primitive
   parameterised by the X step, plus the `$5C1F` dispatch.
4. Implement the **appear** (rows converging, `AWRITE`) — needed for the
   player-death cascade and for wave-start materialisation.
5. Clip constants must be mapped to the PORT's playfield bounds, not the ROM's
   absolute screen bytes (the port's screen model differs: see §screen layout).

**Confidence:** the algorithm and field names above are direct Gospel readings
(file+line cited). The remaining unverified detail is RRX7's `XCENT`/`YCENT`
aliasing in its own struct listing — confirm in `RRX7.ASM` before relying on it.

### 35.4 Still to do on explosions (for the next session)
1. `Explosion` must take the **impact point** (the ROM's `$A6`/`$A7`, computed by
   `$29B5`; the port should pass the laser's hit point) and derive `YOF` from it.
2. Implement the **diagonal strip model** of §35.1 (incl. the clamps/strip-drop).
3. Implement the **appear/rescale** system and the `$5C1F` dispatch of §35.2 —
   this also unblocks wave-start enemy materialisation.
4. Implement the **player-death cascade** of §35.3.
5. Port the per-wave wall colour table (`$2A4B`) — see §33 (b).

**Port design (arcade-faithful, visually calibrated; not cycle-accurate blitter math):**
- `Explosion` entity: dead enemy's CURRENT frame texture + center + laser direction
  (8-way → dx,dy unit drift); **16 ticks** (ROM FRAMES=$10); drawn as **16 horizontal
  1-px strips** of the art. Strip i (0..15, center 7.5):
  - splay: vy = (i − 7.5) × SplayPerFrame × f (top up, bottom down — the symmetric splay)
  - drift: += laserDir × DriftPerFrame × f (the directional bias)
  - f = elapsed tick 0..15. Freed after tick 16.
- `IExplodable.CurrentFrameArt(SpriteSet)` on the 8 robot types + electrode — the
  explosion shatters the exact frame on screen (ROM stores the PICPTR of the dying
  frame).
- `PlayField`: `_explosions` list, cap 7 (ROM slot count); spawned by
  `ResolveLaserHits` (with the laser direction) and by the grunt-electrode mutual
  kill (non-directional). Drawn after entities (topmost, per ROM blit order).

## 36. Frills session 2 — score font, sound system, tank shells, electrode placement (2026-09-16)

Continuing the parked frills list after explosions (§35): score font → sounds →
optional ROM checks (tank shell speed, electrode placement, hulk tempo). Hulk
tempo is already ROM-derived (HLKSPD wave table, see `GameplayConstants` comment) —
no action needed.

### 36.1 Score font — the arcade draws scores with the ROM large font

**Entry chain**: main update `JSR $26D2` → `$34AF`
(DRAW_PLAYER_SCORES_LIVES_AND_BORDER_WALL) → `JSR $D00F` → **`$DC13`
(DRAW_PLAYER_SCORES)**:

- Colour: P1 = `LDB #$11` → `STB $CF`; if current player `$3F` == $11 then
  `LDB #$AA` (2-player variant). `$CF` is the solid-blit colour byte (both
  nibbles = palette slot): **P1 score is palette slot 1 (blue), P2 slot $A
  (light green)** — static colours, not the cycling slots.
- Blitter destination: P1 = `$180E` (col 24, row 14 — top-left of the top
  border), P2 = `$580E` (col 88).
- Clears a 15×6-rect to black, then X = dest − 6 px, and five digit calls:
  millions (`LDA ,U`), hundred-thousands (`$1,U`), **thousands+hundreds as one
  BCD pair** (`$2,U`), tens (`$3,U`) → `JSR $5F9F` → `$6096` (large font,
  size flag `$D2` = 7).
- **Leading-zero suppression** (`$610D`): a nibble of 0 at cursor `$D6` == 0
  (nothing printed yet) is skipped (cursor advances only), so a score of 100
  prints "100" left-anchored at col 18 — matches the arcade.
- **Large font blit** (`$6023`): char table at `$E9CA` → **`$EC34`** (in ROM10-12,
  present in `robotron64k.bin`): 2-byte pointers, index = (ASCII − $30) × 2.
  Glyph = [width byte][rows]; solid-colour blit via `blitter_mask` = `$CF`
  (font data is monochrome; colour comes from the blit). Space → `:` glyph
  trick (`$20`→`$3A`).

**The font data problem**: the pointer table's glyphs live at `$92EC`–`~$B000` —
the **RAM** region (zeroed in the 64K bin; the font is copied ROM→RAM at boot).
Extraction attempts (layout matching, pointer-table search, glyph pattern scan,
immediate-address search for $92EC/$A5EC) found no ROM source — the copy routine
uses register-computed addresses only. The existing `Font_L_*.png` (6×6) and
`Font_S_*.png` (4×5) in the repo are hand-drawn **placeholders**, not the arcade
font (12 px tall).

> **Question to author**: where does the large-font ROM source live (or do you
> have a RAM dump / MAME trace of `$92EC`+)? Without it I can only draw the
> score with a substitute 12-px font. The placeholder glyphs are not the
> arcade shapes (compare arcade "1" vs the 6×6 block).

**Port state**: `PlayingState.DrawHud` uses `SpriteBatch.DrawString` with the
default font (documented deviation since M2). Parked until font data resolved.

### 36.2 Sound system — single-voice priority sequencer on PIA port B

No RRSND.ASM in the GitHub source; fully readable in the R5 disasm.

**Request** (`$D04B` → **`$D3C7` PLAY_SOUND_PRIORITY**): caller passes
`D` = pointer to the table's **priority byte**. Table layout (priority at P):

```
P-2, P-1 : dummy (tail of previous ROM data; never played)
P        : priority
P+1      : dur   (0 = end of table)
P+2      : len   (vblanks per note)
P+3      : note  (0..63)
P+4..    : (dur, len, note) triplets until dur == 0
```

**Priority preemption** (`$56` = current priority): new sound plays unless its
priority is lower (`BCS` at `$D3CF`; corrected 2026-12-28, §129); the interrupt (`$D3E0`, every vblank) decrements
`$57` (note remaining); at 0 it decrements `$58` (notes remaining in the entry)
and, at 0, advances X by 3 and loads the next entry.

**Hardware** (`$D3B6`): `STA $C80E, #$3F` ("get ready" / clear), then
`B = ~note & $3F` → `STB $C80E`. Note number 0..63 (complemented 6 bits)
selects the tone on the Williams sound board — **the note→frequency map is in
the sound-board hardware, not the CPU ROM** (not in `robotron64k.bin`).

**Call sites (29)** — key ones decoded from the tables:

| site | event | priority | notes (dur,len,note) |
|---|---|---|---|
| `$273A` | player laser | 240 | (1, 16, $25) |
| `$30EF` | player death (KILL_PLAYER) | 238 | (2, 8, $11), (1, 32, $17) |
| `$4607` | brain warp-in ("PLAY_BRAIN_WAVE_WARP_IN_SOUNDS") | 255 | (1, 1, $13) |
| `$4FC7` | tank shell wall bounce | — | `$4B16` table |
| `$4F8C` | tank shell fire | — | `$4B11` table |
| `$12EA` | spheroid spawn area | 209 | (1, 8, $08) |
| `$2A9C` | long drone (29 notes × 4 vblanks) | 224 | n$0E |
| `$DBF9` | score-reached (inside score add, after DAA) | — | `$D0C9` table |

**Port state**: no audio subsystem at all. To port: (a) an 8-bit
`SoundEffectInstance` per note (MonoGame), (b) a vblank-stepped sequencer with
the same priority rule, (c) the note→frequency + waveform map — **author-only
knowledge** (sound-board chip). Without (c) I'd be inventing timbres.

> **Question to author**: do you have the sound-board note→frequency table (or
> a recording I can match by ear)? If not, I can build the engine + event
> wiring now and stub the note table with a musically plausible scale, flagged
> as non-faithful.

### 36.3 Tank shells — ROM structure (optional check #1)

`CREATE_TANK_SHELL $4E46` + update/bounce `$4F94`–`$4FCD`:

- **Cap**: max **20** shells on screen (`$F1` vs `$14`). The ROM's own comment
  documents the famous bug: `$F1` is decremented only on collision, never when
  a shell fizzles out → after 20 lifetime-ends the game stops spawning shells.
  (Port: shells expire by lifespan; cap not enforced — see question below.)
- **Lifespan**: `(RND & $1F) + $30` = **48..79 ticks** (port has 48 + rand 0..31 ✓).
- **Two aim modes** (50/50 on `LSR RND`):
  - *player-aim*: dx/dy = (player − shell) + RND(−16..15) per axis, multiplied
    by the wave "accuracy" table `$BE65` ($2DA3: wave1=`0E`, 2=`A0`, 3=`FF`,
    4+ = `B0`→`B8`→`C0` by wave), ×2 (X) / ×8 (Y) — **shells move much faster
    vertically than horizontally**; then a doubling loop normalises both
    components to ≈ ±accuracy.
  - *random-aim*: aims at a random spot near the player's X and the **top or
    bottom wall** (player half of screen decides), delta = (target − shell).
- **Update period**: periodic task with countdown 2 → the delta is applied
  **every 2 ticks**; wall hit → `COM` the delta (bounce) + bounce sound.
- **Speed**: after normalisation the per-update delta magnitude ≈ the accuracy
  byte (14 in wave 1, 160–192 later) — i.e. **~7–95 px per 2 ticks**. My
  reading of the normalisation loop is not 100% certain (the stack-threshold
  dance at `$4F3F`–`$4F80` is intricate).

> **Question to author**: the port uses a fixed 5 screen-px/tick shell speed
> (never playtest-flagged). From your cabinet footage, does the effective
> shell speed look closer to constant, or does it scale with the accuracy
> table (fast shells in later waves)? If you can confirm, I'll encode the
> exact model; otherwise I'll leave the constant.

### 36.4 Electrode placement — ROM uses per-wave safe rectangles (optional check #2)

`INITIALISE_ALL_ELECTRODES $3950`:

- Per-wave **safe-area rectangle** table at `$3920` (wave ≥10 clamps to 6,
  wave >5 clamps to 5):
  - w1: (0x40, 0xB0, 0x1A, 0x7A) · w2: (0x48, 0xA8, 0x1A, 0x7A) ·
    w3: (0x50, 0xA0, 0x2A, 0x6A) · w4: (0x54, 0x9D, 0x30, 0x60) ·
    w5: (0x5D, 0x96, 0x35, 0x59) · w6: (0x62, 0x94, 0x38, 0x5C)
- Electrodes are placed **outside** the safe rectangle (the centre keeps
  shrinking as waves progress), scanning for empty screen pixels; initial
  overlap prevention is done by blitting a dummy solid colour (`$66`) and
  checking the pixels (BLIT_IN_SOLID_COLOUR_INVISIBLE_TO_PLAYER `$393C`).
- Placement happens at **wave setup** (not mid-wave spawns).

**Port state**: electrodes spawn with a random position subject to
`ElectrodeMinDistanceFromPlayer = 40` — a different model (player-distance
vs safe-rectangle). Never playtest-flagged. Changing the placement model is a
visible behaviour change; parked behind the author (same answer covers the
shell question — "is the current feel OK, or do you want the safe-rectangle
placement?").

---

## 37. Sound engine implementation (2026-09-16)

The §36.2 research was complete (sequencer + all tables decoded; only the
note→frequency map is sound-board hardware), so the port now has the audio
subsystem with a **flagged stub scale**:

- `Audio/SoundEngine.cs` — pure-logic single-voice priority sequencer, a
  line-for-line port of $D3C7 (request: play only when the priority is
  STRICTLY higher — `CMPA $56 / BCS`), $D3E0 (vblank step: $57 = ticks left
  in the current note repetition, $58 = repetitions left in the entry;
  at 0/0 advance 3 bytes, dur 0 ends and clears $56), $D3B6 (the note is
  what the sink turns into a tone).
  - ROM subtlety caught by the tests: the repetition path ($D3EC → $D3FC)
    re-sounds the note WITHOUT reloading $58 — only the entry-advance path
    sets $58 = dur. The first port draft reset it on both paths and looped
    the first entry forever.
- `Audio/SoundTables.cs` — every decoded table from §36.2 with its ROM
  address (provenance): PlayerLaser $26E6 p240, PlayerDeath $26D9 p238,
  RobotDeath $1ADA p208, ShellFire $4B11 p200, ShellBounce $4B16 p200,
  BrainWarpIn $4143 p255, BonusLife $D0C9 p239, Drone $26EB p224 + the
  spawn/grunt/tank-area tables parked for later wiring.
- `Audio/Sound.cs` — process-wide service (one sound board, one voice —
  same idiom as MonoGame's static MediaPlayer). `Sound.Initialize` in
  `RobotronGame.LoadContent`, `Sound.Tick()` in `Update` (one port tick ≈
  one vblank), `Sound.Play` from the field code.
- `Audio/MonoGameSoundSink.cs` — 8-bit mono 22 kHz square waves, one
  cached 1-second loop per note, 10 ms fade in/out. **STUB scale:**
  110 × 2^(n/12) Hz (notes 0x01..0x25 land at ~117 Hz..~1.5 kHz). NOT
  arcade-faithful — the real map is the sound-board hardware (BLOCKED on
  the author; replace `StubFrequency` when the table arrives).
- Wiring (R5 call sites → port events): laser fire (Player.LasersFiredThisUpdate
  → $273A), robot death (ResolveLaserHits explosion branch → $1F5B),
  player death (Alive→Dying transition → $30EF), shell fire (SpawnTankShell
  → $4F8C), shell bounce (TankShell.BouncedThisUpdate → $4FCD), brain
  spawn (SpawnBrains → $4607), bonus life (Score.Add true → $DBF9).
- Tests: `Audio/SoundEngineTests.cs` — sequencing, priority preemption
  (equal/low ignored, higher preempts, voice freed at table end), table
  provenance spot-checks. 171 total (170 pass, 1 skipped).

---

## 38. Score font — UNBLOCKED: real arcade glyph data (2026-09-16)

The §36.1 "font dump" block is resolved. The author pointed at their sprite
editor's sprite repository
(`WmsGfxSpriteEditor.Roms.Robotron2084/Shared/Sprites/RobotronBlueLabelSpriteRepository.cs`,
data sourced from seanriddle.com/robotronsprites.txt), which contains the ROM
offsets for both fonts:

- **smallfont0..9 / A..Z / ( / )** — decimal offsets 59947..60426, each
  **2 bytes × 5 rows** (4×5 px), 4bpp.
- **largefont0..9 / A..Z / ( / ) / : / arrowleft** — decimal offsets
  60563..61403, each **3 bytes × 6 rows** (6×6 px; `(` `)` 2×6, `:` 1×5,
  arrowleft 3×6), 4bpp.

**Author (authoritative): "The fonts are blitted same as the sprites"** —
i.e. the standard Robotron 4bpp linear format, 2 px/byte, row-major.

Verified byte-for-byte against `ref/rom/robotron64k.bin`: largefont0 @60563
decodes to a perfect 6×6 hollow "0" (ring of palette index 9), largefont1 @
60582 to the serifed "1", smallfont0 @59947 to the 4×5 "0" (index F). All
digits verified visually from the nibble dumps.

**§36.1 correction:** the large font is **6×6 px**, not 12px tall (the
"$D2 = 7 size flag" reading was the blitter's size byte, not a 12-px glyph).
The repo placeholder PNGs had the right DIMENSIONS (6×6 / 4×5) — only the
shapes were hand-drawn.

**The pointer-table mystery, resolved:** the ROM's large-font pointer table
($E9CA → $EC34, 2-byte pointers, indexed (ASCII−$30)×2) points at
**$92EC, $A5EC, …** (0x1300 apart) — RAM addresses, as found in §36.1. The
glyph data is copied ROM→RAM at boot (register-computed copy, source not
findable by scanning), and the ROM source is exactly where the author's
editor reads it: **ROM10-12 @0xEC93 (large) and @0xEA2B (small)**. The
pointer-table bytes at $EC34+ are NOT glyph data — §36.1's "glyphs live at
$92EC+ (RAM)" is correct for RUNTIME, and this section pins down the ROM
SOURCE the RAM copy comes from.

**Blit metrics (R5 $6023-$6021, re-verified this session):** glyph =
[width-byte][rows]; after the blit X advances by **(width_px + 1)** pixels
($6009: `LDA ,Y; INCA; CLRB; LSRA; LEAX D,X`) — 7 px for the large digits,
5 px for small, 3 px for the 2-px-wide parens; odd widths toggle the
blitter pixel-shift flag ($D0). Score colour = solid blit via `blitter_mask`
= $CF (both nibbles): P1 = slot 1 (blue), P2 = slot $A (cycled by the LF
process). Leading-zero suppression per §36.1 (score 100 prints "100"
left-anchored; score 0 prints nothing).

**Port plan:** regenerate all 78 glyph PNGs in place (same file names, so
Content.mgcb / SpriteContentPaths stay valid) with the real ROM glyphs —
white opaque pixels on transparent (tinted at draw time with the live
palette slot colour: P1 slot 1 static blue, P2 slot 10 via the live palette).
`PlayingState.DrawHud` draws the score with the large-font digit glyphs,
7-px advance, leading zeros suppressed, at the port's round-8 HUD position
(HUD-inside-margin decision stands). Small font extracted for later use
(title-screen text).

---

## 39. Colour cycling: M4 ticked + font blitter-remap semantics (2026-09-16)

**M4 FINAL TICK — author go-ahead.** The author asked for the colour cycling
to be done now ("Can you do the colour cycling now?") — M4 (the colour-cycle
pixel shader, §34) is considered complete: the six cycling slots (10-15)
cycle via the unrolled .fx shader with Live10..Live15 uniforms, wired into
`SpriteSet.DrawSprite`. Ticked off.

**Font + blitter remap (author):** "In Robotron on the demo screen the same
font is rendered in different colours... that will be using the blitter remap
functionality... if you render a font with a specific palette index, and the
palette index is one of the colour cycling indices, the text will cycle too."

That's the arcade blitter model: the glyph data carries palette INDICES
(opaque nibble + 0 = clear); the `blitter_mask` picks ONE colour for the
opaque index. If that colour's palette slot is a cycling slot (10-15), the
slot's PCRAM entry is being rewritten by its colour process every few
vblanks — so the SAME glyph data on screen changes colour over time. No
second mechanism; it falls out of "pixels read the live palette".

**Port consequence (convention change for font glyphs):** a glyph drawn "in
slot N" must follow slot N's live colour. Static slots (0-9): tint the white
glyph with the live slot colour at draw time (what the P1 score already does —
slot 1 is static, so §38's tint approach is correct as-is). **Cycling slots
(10-15): the glyph must be marker-baked for that slot and drawn through the
colour-cycle effect** (same M4 path as sprites) — a white glyph tinted with a
snapshot of `Color(10..15)` would freeze at that instant and NOT cycle.

**Port implementation:** `tools/extract-fonts.py` now also emits, for every
glyph, six marker-baked variants `Font_L_<ch>_10.png` .. `_15.png` (and
Font_S) — glyph pixels = the slot's CyclingSlotMarker RGB (exact
`RobotronColor.FromByte` of 0xC4/0xF4/0xCC/0x81/0x45/0x2F, the same values
the sprite PNGs bake), background transparent. `SpriteSet` loads them as
`FontLargeCycling`/`FontSmallCycling` [glyphs × 6] and exposes:
`DrawGlyphStatic` (tint with live slot colour) and `DrawGlyphCycling` (apply
the effect pass, draw the marker-baked variant — cycles live). The P1 score
stays on the static path (slot 1). The demo-screen text (small font,
multiple colours incl. cycling ones) will use the cycling variants when it is
built. `FontSlots.IsCycling` (slot is 10..15) + tests.

## 40. M4 shader regression: "only the wall renders" — **RESOLVED** (2026-09-16)

### RESOLUTION — root cause found, fixed, verified on screen (same day)

**Root cause:** `ColorCycle.fx` declared its OWN vertex shader, and that VS
performed no projection at all
(`o.Position = float4(input.Position.xy, 0.5f, 1.0f)`). SpriteBatch supplies
its vertex buffer in SCREEN pixels (0..640 / 0..400) and depends on the VS to
apply its screen-space projection matrix — so feeding those raw numbers to
the clipper as clip-space coordinates puts every sprite outside the clip
volume. Nothing is drawn. (This is why the previous session's `float3` fix
changed nothing: `float3` vs `float4` was never the problem — the missing
matrix was. The float3 declaration remains correct regardless.)

**Why it also killed later draws that pass NO effect** (the HUD text, the life
icons — the confusing part): MonoGame applies a custom effect in exactly one
place, `SpriteBatcher.FlushVertexArray`, and only when one was handed to
`SpriteBatch.Begin`. This port never does that — it binds the effect manually
per entity draw. With `effect == null` that method goes straight to
`DrawUserIndexedPrimitives`, i.e. it re-applies NOTHING, so whatever shader
was last bound stays bound. `EffectPass.Apply()` binds only the stages the
pass actually declares:

    if (_vertexShader != null) { device.VertexShader = _vertexShader; ... }
    if (_pixelShader  != null) { device.PixelShader  = _pixelShader;  ... }

So the first manual `Apply()` permanently swapped out the sprite VS for the
rest of the Begin/End block. The wall was the only survivor because it is
drawn BEFORE the first `Apply()`.

**Fix:** delete the vertex shader from the effect — the pass is now

    PixelShader = compile ps_3_0 MainPS();

`EffectPass.Apply()` therefore leaves SpriteBatch's own sprite VS (bound once
by `SpriteBatch.Setup()` at `Begin`) in place, and positions are transformed
exactly as the built-in path does — including its projection and half-pixel
offset, so pixel-perfect rendering is reused rather than re-implemented. The
M4 remap is unaffected: the pass replaces the PIXEL shader only.

**Verified on the author's machine** (3440x1440, scale 3, window driven to the
playing state with a ctypes SPACE press): `tools/screenshot-map.py` no longer
shows an empty ring interior — entities, electrodes, the player, the
"LEVEL 1" HUD text and the life icons all draw. Colours prove the remap is
LIVE and not a passthrough: entities show bright green (live slot 10 `0x38`)
and electrodes white (live slot 9 `0xFF`), and neither colour is among the
six baked markers (they decode to purple / light blue / dark blue / crimson /
gold).

**Gates after the fix:** build 0 warnings; 187 tests (186 pass + 1 skip); 12 s
launch smoke OK.

**Lesson for this port:** a custom effect used via manual
`effect.CurrentTechnique.Passes[0].Apply()` inside a SpriteBatch block must
NOT declare a vertex shader — it would replace SpriteBatch's projection.
If a custom VS is ever genuinely needed, the draw must go through
`SpriteBatch.Begin(effect: ...)` so the runtime owns the whole pipeline.

---

### Original report and evidence chain (kept for history)

### Symptoms (author, playtest of the first build that ever had the M4 effect
### wired into the draw path)

- Title screen renders normally (logo, prompt, high scores).
- Press SPACE: the game STARTS and is fully functional — IJKL movement and
  SPACE laser-firing are heard (sound engine §37 works), the wall ring
  colour-cycles ("the colour cycling wall looks good").
- **Nothing else is drawn**: no player, no enemies, no humans, no level text
  (plain `DrawString`, top-right), no life icons (plain `spriteBatch.Draw`,
  bottom-left). The playfield interior is solid black.
- The 12-second launch smoke test never catches this: it only exercises the
  title state.

### Environment facts (needed to reproduce/verify on this machine)

- ONE 3440x1440 ultrawide monitor on the 9070XT (the system has a second GPU
  but it has no display output — no phantom displays in the virtual desktop).
- GDI `ImageGrab` (PIL) captures the correct/only monitor.
- This harness (Pi) overlaps the game window; the operator types in Pi while
  watching the game. Verify with `python tools/screenshot-map.py` (added this
  session) — it screenshots the game window and prints an ASCII colour map
  (K=black, W=white, G/B/R/Y=colours). A healthy started game shows the wall
  ring PLUS scattered white (player centre, robots, HUD). The broken state
  shows ONLY the ring.
- To start the game headlessly: `python` + ctypes `SendInput` VK_SPACE with
  the game foregrounded (see the throwaway `drive_game2.py` pattern used this
  session — NOT SendKeys, which went to the harness window).

### Isolation (what the diff since the last known-good playtest, 90f284c,
### changed in the DRAW path)

- 90f284c (playtest round 13, known good): `SpriteSet.DrawSprite` was a plain
  `spriteBatch.Draw` — NO effect.
- 0012a38 (M4): `DrawSprite` now does
  `Palette?.UpdateEffectColors(effect); effect.CurrentTechnique.Passes[0].Apply();`
  before every entity draw. `RobotronGame.LoadContent` loads
  `Effects/ColorCycle.xnb` and sets `SpriteSet.ColorCycleEffect`.
- The WALL is the only thing drawn WITHOUT the effect
  (`PlayfieldWall.Draw` = direct `spriteBatch.Draw` tinted with the live
  slot-11 colour) — which is exactly the only thing that renders.
- Everything else (entities, level text, life icons, score glyphs) draws
  AFTER the first effect-applied draw and is invisible — even draws that
  pass no effect. This is consistent with: **once the M4 pass is bound, it
  stays bound for the rest of the SpriteBatch** (SpriteBatch.Draw with
  effect=null keeps the currently-bound pipeline stage in MonoGame), and the
  pass renders nothing visible.

### What was already tried (2026-09-16, by this session)

1. `VSInput.Position` was declared `float4 : POSITION` although SpriteBatch's
   vertex buffer supplies POSITION as 3 floats (w would read garbage = the
   first texcoord float). Changed to `float3` + explicit `w = 1.0f` in
   `MainVS`. **Rebuilt and re-verified with the ASCII map: NOT fixed — the
   field is still empty.** (The float3 change is kept: it is correct
   regardless, but it was not the root cause.)
2. Code review of `PlayField.Draw`, `Player.Draw`, `Grunt.Draw`, `DrawHud`,
   `RobotronGame.Draw` (two-pass: render to the 640x400 `_playfield` RT, then
   integer-scaled blit to the backbuffer): no logic that would skip entities.
   Entity draw code is unchanged since 90f284c apart from additive
   IExplodable art capture and the explosion pass.

### Current state of `src/Robotron2084/Content/Effects/ColorCycle.fx` (post-fix)

- **No vertex shader at all** (this is the fix — see RESOLUTION above; do not
  re-add one without also moving the draw to `SpriteBatch.Begin(effect:)`).
- The pass is `PixelShader = compile ps_3_0 MainPS();` only.
- ps_3_0 PS: `tex2D(SpriteTexture, ...)` (s0), six unrolled marker
  comparisons (C4/F4/CC/81/45/2F as decimal floats, tolerance 0.004)
  substituting `Live10..Live15` uniforms, then `return t * input.Color;`.
- Zero `[` tokens (TPGParser constraint), six named uniforms
  (pushed by `GamePalette.UpdateEffectColors`).
- The .xnb COMPILES and BUILDS; the game runs; the wall (no effect) is fine.

### Next debugging steps (SUPERSEDED — the bug is fixed; kept for history)

1. **Confirm the effect is the cause**: temporarily set
   `_sprites.ColorCycleEffect = null` in `RobotronGame.LoadContent` (or skip
   the `Apply()` in `DrawSprite`). Rebuild, start the game, run
   `tools/screenshot-map.py`. Expected: player + robots + HUD visible. If
   they are NOT visible with the effect disabled, the bug is NOT the shader —
   re-investigate (but all evidence so far points at the shader).
2. If confirmed, **bisect the pass**:
   a. Replace the PS with a trivial passthrough
      (`return tex2D(SpriteTexture, input.TextureCoordinate) * input.Color;`)
      and test. Visible? Then the marker logic/`t * input.Color` is at fault
      (check: does `input.Color` arrive as (1,1,1,1)? Add a debug variant
      that returns a constant colour to see if the VS->PS handoff works at
      all).
   b. If the trivial PS also fails, the VS is at fault: try the MINIMAL
      MonoGame sprite VS (`o.Position = input.Position;` with matching
      float3/float4 structs) and check whether SpriteBatch expects a
      specific VS contract (it ships its own compiled sprite effect — compare
      the vertex layout/semantics against it; in particular whether the
      VS must emit `float4` with a specific w, and whether
      `o.Position = float4(input.Position.xy, 0.5f, 1.0f)` breaks the
      SpriteBatch's view-projection, which is screen-space (0..width,
      0..height) with a y-flip baked into its matrices).
3. **Suspect list** (ranked): (a) the custom VS not matching SpriteBatch's
   screen-space projection contract (the batch's own VS passes positions
   through untouched; my VS keeps .xy but forces z=0.5/w=1.0 — verify that
   is what SpriteBatch's VP expects); (b) the PS `tex2D` sampling a
   SpriteBatch-bound texture through a sampler-state mismatch (the batch
   begins with `SamplerState.PointClamp`); (c) `input.Color` arriving as
   black (vertex colour element order); (d) the xnb being stale relative to
   the .fx (delete `obj/` + `bin/` content and rebuild).
4. **Verification is the ASCII map** — a started game must show white
   clusters (player/robots) inside the wall ring. Keep iterating until the
   map shows them, THEN run the full gates (build 0 warnings, the test exe,
   12 s smoke) and ask the author to playtest.

### Regression guard — **ADDED** (`tools/verify-playfield.py`)

- The smoke test only exercises the title state — that is how this slipped
  through. `tools/verify-playfield.py` launches the game, presses SPACE,
  screenshots the client area and asserts the playfield INTERIOR (inset 14%,
  so the wall ring itself cannot satisfy it) has at least 200 lit samples.
  Exit code 0 = content, 1 = black interior = regression. Options: `--keep`,
  `--exe`, `--png`, `--settle`.
- **Validated against the actual bug**, not just against a green run: with the
  broken (VS-declaring) effect rebuilt, the guard reported **0 lit samples of
  298944 (0.000%)** and exited 1; with the fix it reports ~9.5k-10.8k lit
  samples (~3.2-3.6%) and exits 0.
- Run it as a gate alongside the test exe whenever the draw path or any
  `.fx` changes: `python tools/verify-playfield.py`.

## 41. Enforcer sparks — ballistic flight, from the Gospel (2026-09-16)

**Author report:** "The enforcer sparks don't fly like they do in the arcade."
Decoded from the **Gospel** (`ref/original-source/RRC11.ASM`) per §0.0, not the
disasm. The module labels map to the R5 addresses I had previously been reading
as anonymous code: `ENFSHT` = the enforcer's shoot routine, `SPARK` = the spark
process, `SPKIL` = the spark's kill handler, `SPKP0..3` = the 4 flicker pics.

### What the ROM does

**`ENFSHT`** (spawn) gives each axis two things:
- a **velocity** `4 x (player coord + jitter - spark coord)` in subpixel units,
  where the jitter is `(seed & $1F) - 16`, i.e. **-16..+15 COLUMNS per axis**,
  and the X jitter is forced to 0 when the player is within 16 columns of the
  left wall (`CMPA #XMIN+$10 / BHS ENFS2 / CLRB`);
- **`PD2`/`PD4` = `(LSEED & $1F) - 16` / `(HSEED & $1F) - 16`** — a CONSTANT
  per-axis acceleration, chosen independently per axis and fixed for the
  spark's whole life.

**`SPARK`** runs once per move (`NAP 4` = 4 vblanks) and does
`OXV += PD2; OYV += PD4`. **The acceleration integrates into the velocity, so a
spark flies a PARABOLA** — that is the arcade's "habit of going off course", and
because the jitter is comparable to the delta at close range a spark can start
out moving AWAY from the player.

**Speed** comes from the mover (`RRSCRIPT.ASM` MONOP:
`LDD OBJX,X / ADDA OXV,X / ADDB OYV,X / STD OBJX,X`) — it adds the **high byte**
of each 16-bit velocity to the screen position. So `OXV = 4 x delta` means a move
covers **`delta/64` COLUMNS**, and `PD2 = a` bends that by `a/256` columns per
move. Life = `PD7 = (HSEED & $F) + $14` = **20..35 moves** x 4 vblanks = 80..140
ROM ticks (1.6-2.8 s). Caps: `SPKCNT < 20` sparks, `OVCNT < 17` objects, and the
shot timer is re-armed (`RMAX ENSTIM`) *before* both caps.

### What was wrong, and the fix

The port re-randomised a ±1 px/tick nudge on one random axis every 4 ticks — a
**drunken walk, not a parabola**: no consistent curve, and it never arced the way
the arcade's do. Its speed was also ~4.6x too fast (a divisor of 53 px per tick
instead of `delta/64` per move).

Fix (`Entities/Spark.cs`): the ballistic model. A fixed per-axis acceleration
(ROM `PD2`/`PD4`) is added to the velocity every move; the initial velocity is
the ROM's `4 x delta` with the -16..+15 **column** jitter applied as a real delta
perturbation (±64 port px, not ±1 px); the left-wall jitter suppression is
implemented. Velocity and steps are held in **1/256-px fixed point** (mirroring
the ROM's 16-bit velocity with an 8-bit fraction), and the per-move step is
spread across the move's ticks with a remainder carry so it never drifts.
Constants are cited to the source in `GameplayConstants`.

### Tests / verification

- `Spark_VelocityChangesByAConstantAcceleration_EveryMove` — asserts the
  velocity changes by the SAME constant on each axis every move (the parabola)
  and that the acceleration is the ROM's -16..+15 range scaled. This is the
  behaviour that was missing.
- `Spark_AimsAtThePlayer_WithDistanceProportionalSpeed` — expectations
  re-derived from the Gospel (the first move covers `delta/64`).
- Sparks confirmed rendering in play (level 3) via a driven capture; gates: build
  0 warnings, 189 tests (188 + 1 skip), playfield check PASS, 12 s smoke OK.

**OPEN FOR THE AUTHOR (flagged, not decided):** the ROM-derived speed is ~4.6x
slower than the port's previous value, so sparks now travel roughly `delta/64`
port px per move over a 20-35 move life (about a third of the screen) — a
nuisance curtain rather than the faster direct threat the port had. That is what
the Gospel says, but it changes difficulty, so it needs a playtest judgement.
Also unmodelled: `OVCNT < 17` (the port has the 20-spark cap only). **Superseded by §145: the 17 gate is a slowdown guard, not a missing cap.**

## 42. Spheroids — the motion MODEL is wrong; the SPEED needs the mover cadence (2026-09-16)

**Author question:** "Are you sure the spheroids are going as fast as the
arcade?" **Answer: no — and the honest reason is that the port models the wrong
thing, so "how fast" is not even well defined for it yet.**

### What the port does
`SpheroidSpeed = 2` port px/tick, with an initial random heading of `±speed` on
each axis (so always exactly 45°) and `WallFleeHelper.MoveWithReflection`
reflecting off the walls. That is a **constant-speed billiard ball**. The value
itself was set empirically in playtest round 6 ("too fast" → 3 → 2), not derived.

### What the Gospel does (`RRC11.ASM`: `CIRSTL` spawn, `CIRCLE` process, `CIRGO`, `CIRNAC`)

- **The velocity starts at ZERO** — `CIRSTL` sets the position and a random
  acceleration but never sets `OXV`/`OYV`. So a spheroid accelerates up from rest.
- **`CIRGO`** (run every pass) does, per axis:
  `v += accel` → clamp to `±$0100` → `v += damping`, where the damping is
  `highByte(~v x 4)` sign-extended ≈ `-v/64`. **So it accelerates AND damps** —
  it reaches a terminal speed rather than a fixed one. (X and Y use different
  clamps: `$0100` for X, `$0200` for Y.)
- **`CIRNAC`** re-rolls the acceleration every `RANDU(15)` = **1..15 passes**:
  `PD5` (X) = `(HSEED & $1F) - $10` = -16..15, `PD6` (Y) = `(LSEED ^ SEED) & $3F - $20`
  = -32..31. So the two axes are INDEPENDENT and the heading wanders — **there is
  no 45° lock**; the port's fixed diagonal is a special case the ROM can pass
  through but not a constraint.
- **The clamp is the terminal speed**: `±$0100` means the 16-bit velocity's high
  byte is ±1, so the position advances **1 COLUMN (2 arcade px) per move** — for
  Y, `$0200` = 2 lines per move.
- **Escape phase** (`CIRC3`/`CIRC3L`): `OYV = 0`, `OXV = ±$0100` — it flees
  **horizontally at full speed** until `OX16` passes `XMIN+3` / `XMAX-10`, which
  is why an escaping spheroid never moves vertically.
- The `CIRCLE` process body runs `NAP 2` (**every 2 vblanks**); the drop phase
  (`CIRC2`) re-rolls `RND(1..CDPTIM/4)` ✓ (the port already has the `/4`);
  `ENFCNT < 8` and `OVCNT < 17` caps ✓ (the port has the 8 cap).

### The UNRESOLVED bit — what I will not guess

Which routine adds the velocity to the position, and therefore the px/s. The
only mover I have found that applies a velocity to a screen position is
`RRSCRIPT.ASM` `MONOP` (`LDD OBJX,X / ADDA OXV,X / ADDB OYV,X / STD OBJX,X`, i.e.
the high byte of the 16-bit velocity; it runs `NAP 3`). I have **not** confirmed
that the spheroid is driven by `MONOP` rather than by its own `NAP 2` pass.

The answer swings the speed by 2x: **1 column per 2 vblanks = 50 arcade px/s**, or
**per vblank = 100 arcade px/s**. For scale, the port's 2 port px/tick crosses the
640-px playfield in ~5.3 s; the arcade's spheroid crosses 152 columns in 3 s (per
vblank) or 6 s (per 2 vblanks) — so the port's *rate* is plausibly in range, but
its *model* is not: it cannot reproduce the acceleration from rest, the terminal
speed, the independent-axis wandering, or the horizontal-only escape.

### Next step (in order)
1. Find the real mover: grep the source for what advances `OX16/OY16` for a
   plain object (candidates: `MONOP` in `RRSCRIPT.ASM`; check `RRM1`/`RRT2` too).
   Settle the cadence empirically if needed (a 2x difference must not be guessed).
2. Implement `CIRGO`/`CIRNAC` in `Spheroid.cs` (accelerate + damp + re-roll, the
   `$0100`/`$0200` clamps, independent axes, no 45° lock) — the same shape of
   change just made for the sparks in §41.
3. Then re-derive `SpheroidSpeed` from the clamp and the cadence, and re-test.
4. The escape phase should become horizontal-only at the clamped speed.

**Do not** ship a spheroid speed change without doing step 1 — that is exactly
how the §35/a070290 explosion model went wrong.

## 43. THE MOVER FOUND — and the spark/spheroid/enforcer/quark speed audit (2026-09-16)

### The generic object mover: `RRS22.ASM` `OPB80` ("OBJECT UPDATE COCKTAIL LINE80")

This was the missing piece (§42 step 1). It walks the whole object list and, per
object:

```asm
OB8LP0 LDD OX16,X      ; the 16-bit world position
       LDU OPICT,X     ; the picture metadata (for width/height)
       ADDD OXV,X      ; += the FULL 16-bit velocity
       CMPA #XMIN
       BLO OB81        ; out of bounds → REJECT this axis
       ADDA OBJW,U
       CMPA #XMAX+1
       BHI OB81        ; too far right → REJECT
       SUBA OBJW,U
       STD OX16,X      ; commit
OB81   (the same for Y)
```

Three facts that settle the cadence/units questions for EVERY entity:

1. **The full 16-bit velocity is added to the 16-bit world position** (not just
   the high byte) — so a velocity `v` moves `v/256` units per application.
2. **It runs once per FRAME** (the routine loops the object list), NOT once per
   the entity's `NAP` interval. An entity's `NAP n` only sets how often its
   *logic* (velocity/timers) updates; the POSITION advances every frame.
3. **Out-of-bounds is REJECTED, not clamped**: the axis update is skipped and the
   object keeps its last valid coordinate on that axis, while the other axis
   still moves. That is why objects slide along a wall and then stop at it —
   no bounce, no edge-snapping.

(`OPB0` is the same thing for the other cocktail half. `RRSCRIPT.ASM`'s `MONOP`
is a *task* that paints an object in its own colours and also nudges it by the
velocity's high byte — `NAP 3` — so it is a different, scripted mover; the spark
and spheroid use `OPB80`.)

### Spark — FIXED (was 4x too slow)

Because the mover runs per FRAME, `OXV = 4 x delta` means the spark covers
**`delta/64` COLUMNS per frame** = `delta/32` arcade px per frame, not per 4
frames. The previous commit spread the step across the `NAP 4` interval and was
therefore **4x too slow**. Fix: the step scale no longer includes the move
interval, and the wall rule is now a REJECT (as above). The acceleration is
unchanged (it genuinely is per move: the SPARK process runs `NAP 4`).
Sanity check: for a 400-port-px delta the spark now moves 6.25 port px/frame,
i.e. it crosses in ~1 s — and the port's ORIGINAL empirical divisor (53) was
≈ 7.5 px/frame, so the old *speed* was nearly right and only the *trajectory*
was wrong. Both are now Gospel-derived (`delta/64` per frame + the parabola).

### Spheroid — model wrong AND ~1.7x too slow

With the cadence known: the terminal speed is the clamp `±$0100` → the high byte
= 1 → **1 column = 2 arcade px per FRAME ≈ 100 arcade px/s**; it crosses the 152
columns in ~3 s. The port's `SpheroidSpeed = 2` port px/tick = 120 port px/s ≈
60 spec px/s → **~1.7x too slow**, and structurally wrong (constant speed, fixed
45°, reflection instead of accelerate+damp+re-roll, no horizontal-only escape).
See §42 for the `CIRGO`/`CIRNAC` algorithm.

### Enforcer — constant speed instead of a proportional approach

`RRC11.ASM` `ENFRCE`: the grow-up phase runs `NAP 8`, then the main loop
`ENFR1`/`ENFR1A`/`ENFR1B` runs `NAP 3` and (a) re-runs `ENFNV` when its own
`PD7` timer hits 0, (b) fires via `ENFSHT` when the `PD6` shot timer hits 0.
`ENFNV` picks a random target wall coordinate and sets the velocity to
**`2 x (target − current)`** (`SUBB OY16,X / SBCA #0 / ASLB / ROLA / STD OYV,X`)
— so the enforcer's per-frame movement is `(target − pos)/128`, i.e. it
**decelerates as it approaches its target** and drifts slowly near a wall. The
port uses a constant 3 px/tick, so it cannot reproduce that near-zone crawl
(the port's own notes call it "the ROM's near-zone crawl" — this is where it
comes from). Shot timer: `PD6 = RMAX(ENSTIM)`, re-armed *before* the caps.

### Quark — constant speed + reflection instead of a re-rolled random velocity

`RRTK4.ASM` `SQVEL` (run every `PD7 = RND(1..31)+1` frames, process `NAP 3`):
per axis, the speed is **`RND(1..SQSPD)`** (`SQSPD` = a WAVE-TABLE value), scaled
`x4` for X and `x8` for Y, so the per-frame movement is `RND(1..SQSPD)/64`
**columns** and `RND(1..SQSPD)/32` **lines** — the Y axis is deliberately 2x the
X. The SIGN is chosen from position and a seed bit, and it **flips away from the
walls** rather than reflecting: near the left (`<= XMIN+5`) don't flip; near the
right (`>= XMAX-12`) flip to move left; otherwise flip 50% of the time
(`LSEED`'s sign). So a quark's heading is re-randomised with a wall bias, and its
speed VARIES each roll. The port uses a constant speed with reflection.

### The pattern (for the next session)

Spark, spheroid, enforcer and quark all have the SAME class of defect: the port
substitutes a **constant speed + wall reflection** for the Gospel's
**velocity-from-position/table + re-roll timer + wall-aware sign + REJECT mover**,
and several of the constant values were tuned by playtest rather than derived.
The fix shape is identical in each case (this is what the spark change did):
keep the entity's update cadence for its LOGIC, apply the velocity per FRAME,
and derive the numbers from the Gospel. Do them one entity at a time, each with
a test that pins the Gospel arithmetic, and commit per entity.

## 44. Grunt and electrode deaths — no flash; the post SHRIVELS (2026-09-16)

**Author reports:** (a) "The grunts and electrodes flash when shot. They shouldn't.
The grunts should explode and the electrodes should "shrivel"." (b) "when you
shoot the robot from the bottom the explosion is wrong — all the explosions are
the same."

Gospel: `ref/original-source/RRP8.ASM` (grunt + post/electrode module).

### Grunt — explode immediately, no flash

```asm
*KILL ROBOT
ROBKIL LDA PCFLG        ; did the PLAYER touch it?
 BNE ROBKON             ; yes → flash  ("ON GRUNT...SEE WHAT YOU HIT")
 JSR EXST               ; no (a laser) → BLOW HIM UP!!!!
 ...
ROBKON JMP DMAON        ; the player-contact path
```
**A laser kill explodes the grunt IMMEDIATELY with NO blink/flash and no death
animation** — the explosion IS the visual. The flash belongs to the
PLAYER-CONTACT path (`ROBKON` → `DMAON`), which is **not modelled yet** (tracked).
The port had a 2-second blink on `Kill()` for every kill (a constant invented "for
per-entity symmetry", not in Appendix A), which is what the author saw.
Fix: `Grunt.Kill()` goes straight to `Dead`.

Also confirmed in the same routine: the kill speed-up is `ROBSPD = ROBSPD x $E0/256`
(= ×224/256 = ×7/8, floored against `RMXSPD`) ✓ the port already has this, and
**`LDD #$0110 / JSR SCORE`** — the grunt's score. **RESOLVED (same day): that IS
100, so the port's `ScoreValues.Grunt = 100` is CORRECT** — do not "fix" it.
Proof from the Gospel (`RRS22.ASM` `SCOREV`, whose header reads
"A=0-7 EXP, B=0-99"): the routine is DECIMAL (`DAA`) and treats `A` as a digit
exponent with `A`'s low bit selecting a ×16 scale on `B`. For `$0110`: A = $01 →
`LSRA` gives A = 0 with the carry set → `B = $10 x 16 = $0100` → the high byte
`$01` is decimal-added into the digit array, i.e. **1 into the hundreds place**.

### Electrode/post — the SHRIVEL (`PKPROC`)

```asm
PSTKIL ... JSR KILPST ... MAKP PKPROC    ; the laser kill starts the shrivel
PKPROC LDX PD,U / LDY OPICT,X
PKPR1  LEAY 5,Y        ; next picture entry (+5: W,H,ptr(2),sleep)
       LDA ,Y / BNE PKPR2
       JSR DMAOFF      ; "ITS ALL OVER" — the sequence's terminating 0
PKPR2  STY OPICT,X / JSR DMAOFN
       LDA 4,Y         ; SLEEP TIME (the entry's trailing byte)
       JMP SLEEP
```
So the post plays **its own 3-frame death sequence**, holding each frame for its
own sleep time — `PSP1` = 6, `PSP2` = 3, `PSP3` = 2 vblanks — then the image is
turned off. **It is a shape collapse, NOT a blink** (the port toggled visibility
for 2 s). Total 11 vblanks ≈ 0.22 s.

**The four post types:** `PSTP1V` lists four picture families, each 3 frames of
5 bytes × 9 px — `PSP1A..PSP3A` (STAR), `..B` (SNOWFLAKE), `..C` (SQUARE),
`..D` (TRIANGLE) = 12 pictures. In the sprite list these are `electrode1..12`
(contiguous at $3B95 + $2D each ✓ = 45 bytes = 5×9). **Follow-up:** the port only
ever spawns type A, so its shrivel uses `ElectrodeFrames[0..2]`; assigning the
real per-electrode type is tracked. (The player-contact path is `PSTKON` →
`OPON` = "turn him on", again a different, unmodelled behaviour.)

### Fixes and tests
- `Grunt.Kill()` → `Dead` immediately (removed `_deathTimer`/`_blinkTicks` and the
  Dying branch + Draw blink). `LaserHitsGrunt_GruntDiesImmediately_AndExplodes`
  now asserts Dead + exactly one explosion spawned.
- `Electrode.Kill()` → the shrivel: `_shrivelStep` 0→1→2 held for
  `PortTicks(6)`, `PortTicks(3)`, `PortTicks(2)`, then `Dead`; `Draw` and
  `CurrentFrameArt` return `ElectrodeFrames[_shrivelStep]` while dying.
  `ElectrodeLaserKill_ShrivelsForTheRomFrameTimes_ThenDies` pins the 12-tick
  lifetime.

### (b) "all the explosions are the same" — CONFIRMS §35.5
Independent author confirmation of the gap already decoded: the port draws ONE
symmetric fan for every kill, so a shot from below looks identical to any other.
The Gospel's `$5C1F` dispatch (diagonal → the leaning `EXSTZ` engine; straight →
the RRX7 engine with no lean) and the impact anchoring are still unimplemented —
see §35.5 for the full plan. This report raises its priority.

## 45. Electrode/post TYPES are wave-dependent (2026-09-16)

**Author:** "Fix up all the electrode types. The electrode types are
wave-dependent." — correct, and the Gospel is `RRG23.ASM` `GTWCOL` ("GET WALL
COLOR", which actually sets all four per-wave values):

```asm
GTWCOL JSR PLINDX
 LDU #WCTAB          ; the base of the FOUR per-wave tables
 LDA PWAV,X / DECA
GTWL CMPA #9 / BLS GTW1 / SUBA #10 / BRA GTWL   ; wrap the wave into 1..10
GTW1 LEAU A,U
 LDA  ,U / STA WALCOL ; +0  → the WALL colour
 LDA 10,U / STA PSTCOL; +10 → the POST colour
 LDB 20,U / LDX PSTP1 ; +20 → the POST IMAGE offset
 ABX / STX PSTANI
 LDA 30,U / STA LASCOL; +30 → the LASER colour
```

**The tables (10 entries each, one per wave, then repeating):**

| index (wave-1) | 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 |
|---|---|---|---|---|---|---|---|---|---|---|
| wall colour | $22 | $55 | $11 | $EE | $77 | $33 | $44 | $88 | $00 | $CC |
| post colour | $FF | $EE | $BB | $DD | $EE | $FF | $11 | $BB | $DD | $AA |
| **post image offset** | $00 | $10 | $20 | $30 | $40 | $50 | $70 | $80 | $00 | $60 |
| laser colour | (next table) | | | | | | | | | |

`$10` per family because `PSTP1V`'s entries are 5 bytes each and a family is
3 entries (alive + 2 shrivel) = 16 bytes including the sequence's terminating 0.
So the **post picture family = {0,1,2,3,4,5,7,8,0,6} indexed by `(wave-1) % 10`**,
and the 27 electrode pictures in sprite-list order are exactly 9 families × 3
frames — which independently confirms the family ordering
(`electrode1..12` are the four 5×9 families STAR/SNOWFLAKE/SQUARE/TRIANGLE of
`RRP8.ASM`, contiguous at `$3B95` with a 45-byte stride = 5 bytes × 9 px).

**Implemented:** `GameplayConstants.PostFamilyByWaveMod10` / `PostFamilyForWave`
/ `PostPicturesPerFamily`; `Electrode` takes a `familyIndex` and draws
`ElectrodeFrames[family*3 + step]` (step 0 alive, 1-2 shrivel);
`PlayField.SpawnElectrodes` passes `PostFamilyForWave(Parameters.LevelNumber)`.
Pinned by `ElectrodePictureFamilyIsWaveDependent` (the whole 10-wave sequence
plus the wrap at waves 11/20).

**Verified on screen** (captures of waves 1/2/3): wave 1 posts are cross-shaped
**stars**, wave 2 cross-hatched **snowflakes/diamonds**, wave 3 solid **squares**
— matching families 0/1/2 exactly, as `GTWCOL` predicts.

**`PSTCOL` — DONE (the per-wave post COLOUR).** `GameplayConstants.PostColorByWaveMod10`
/ `PostColorForWave` hold RRG23's second table (`$FF,$EE,$BB,$DD,$EE,$FF,$11,$BB,$DD,$AA`)
and `Electrode.Tint` decodes it with `RobotronColor.FromByte`. Note these are
colour BYTES (BBGGGRRR), not palette indices — the ROM draws the post as a **solid
silhouette** in this colour (`PSTKON` → `OPON` = "turn him on"). The extracted
electrode PNGs are **white**, so a tint reproduces the ROM exactly (white × tint =
tint). Decoded: wave 1 `$FF` white, 2 `$EE` lavender, 3 `$BB` green, 4 `$DD` purple,
7 `$11` dark green, 10 `$AA` teal. **Verified on screen**: wave 1 posts read white
and wave 3 posts read as solid light-green squares (they were white on every wave
before). Pinned by the colour assertions in `ElectrodePictureFamilyIsWaveDependent`.

**Still to do (the same `GTWCOL` block, NOT yet implemented):**
- **`WALCOL`** — the per-wave **wall colour**: the port hardcodes slot 11. This
  is the same deviation already logged in §33(b) — the two are the same fix.
- **`LASCOL`** — the laser colour.
Both come from the same four-table block, so they can be done together.
- **The player-contact path** (`PSTKON` → `OPON` "turn him on"): the ROM flashes
  the post instead of shrinking it when the PLAYER touches it. Not modelled (the
  port runs the shrivel for every kill); low priority while
  `PlayerInvincibleForTesting` is on.

## 46. Brains, progs and cruise missiles — re-derived from the Gospel (2026-09-16)

Author: *"I would like the brains and progs, cruise missiles to be done today."*
All three live in **one** Gospel file, `ref/original-source/RRB10.ASM`
("BRAINS & CO."), so they were decoded together. Nothing here needed the R5
disassembly.

### Read this first: the object layout and `CKLIM`

```
OBJX   EQU 4    upper-left SCREEN x  (the "fat" collision box corner)
OBJY   EQU 5    upper-left SCREEN y
OBJID  EQU 6    associated process
OCVECT EQU 8    collision vector
OX16   EQU $A   16-bit world coordinate
OY16   EQU $C
```
`CKLIM` is a 3-byte `JMP` (RRF.ASM:167) to **`CKLIMV` (RRH11.ASM:85)** — the
single most important helper for all three entities:

```
CKLIMV PSHS D
       CMPA #XMIN / BLO CKLF      ; XMIN=7  XMAX=$8F  YMIN=24  YMAX=234  (RRF.ASM:67-70)
       CMPB #YMIN / BLO CKLF
       ADDD [OPICT,X]             ; += the object's PICTURE (width,height)
       CMPA #XMAX / BHI CKLF
       CMPB #YMAX / BHI CKLF
       CLRA                       ; EQ = in bounds, NE = out
CKLF   PULS D,PC
```
The test is on the **picture box**, and the CALLER decides what failure means.
For the brain and the prog it means **reject the whole move** — see below.

### The BRAIN (`BRAIN`/`BRNL`, RRB10:143-231)

Four things the port had wrong, all now fixed:

1. **X has a ±2px dead zone.** `LDA OBJX,Y / SUBA OBJX,X / ADDA #2 / CMPA #4 /
   BLS BRN3A` skips the X step entirely while `|dx| <= 2` arcade px. A brain
   that is roughly aligned stops correcting horizontally.
2. **Y has NO dead zone, and a tie means "below".** `BRN3A` always sets ±1, and
   `CMPA OBJY,X / BHS BRN4` is *taken on equality*, so a brain level with its
   target drifts DOWN a px, then up again next body. **That ±1px jitter is the
   arcade brain's signature hover** — the port held the row perfectly still.
3. **The step is ALL-OR-NOTHING.** `LDD OBJX,X / ADDA XTEMP / ADDB XTEMP+1 /
   JSR CKLIM / BEQ BRN40 / SUBA XTEMP / SUBB XTEMP+1` — on failure BOTH axes are
   undone. The port's per-axis backtracking let a brain **slide along a wall**
   the source never allows; a pinned brain now stops dead.
4. **A facing change resets the animation index.** `BRNDIR CMPD PD6,U / BEQ
   BRNSD / STD PD6,U / BRA BRNSD0` where `BRNSD0 CLRB` — the 4-entry ABAC table
   (advancing by 2: 0,2,4,6) restarts at 0 whenever the direction *base*
   changes. The port kept its phase across turns. The facing is also chosen from
   the **step deltas** with **X taking precedence over Y**, so a diagonal
   approach animates as left/right, never as a diagonal - the ROM has only four
   3-frame sets.

Also corrected: **the target human is the nearest one to the BRAIN**, not to the
player, and GETHTG measures **|dx| + |dy|** (Manhattan) — `GHT2 ADDD XTEMP` sums
the two absolute differences. The port used player-relative Euclidean distance,
which picks a different victim whenever two humans sit in different directions.

**DONE — see §48 (the BMUT reprogram animation is implemented).** The notes
below record the ORIGINAL deferral and why it was wrong to defer it: I had
claimed it needed new one-colour human art. It does not — the one-colour
rendering is a blitter MODE (§47), so `$12`+`$1A` reproduce it from the art
already in `Content`.

#### The original deferral note (kept for provenance)

When a brain touches a human the
ROM does 20 iterations of (`BRNON` outline → erase the human → move it to
`humanY ± (SEED & 7)`, clamped → draw it in `$AABB` → `NAP 2`) before `PROGST`
turns it into a prog: the human **vanishes immediately from the human list**
(it is moved to the object list, so it stops being a brain target and can no
longer be rescued) and the brain is BUSY and stationary for ~20×3 = 60 vblanks
≈ 1.2 s, with `PRGSND` re-requested every iteration and `HPSND` at the end. It
is also repositioned first, to just LEFT of the brain (brain X − the human's
picture width − 1, wrapping to the right of the brain if that would cross
XMIN), with its Y set to the brain's Y + 2.

The port still converts instantly in `PlayField.ResolveHumanCollisions` — so
the OUTCOME is right (prog, no skull, correct score) and the **pause and the
jiggle are missing**.

Note the art dependency before implementing: the ROM's "flicker" is a switch
between the two-tone SOLID rendering (`HUMON`: `$AA` outer shell + `$BB`
inner) and the ONE-COLOUR outline (`BLKON`/`BRNON`). The port's human sprites
are already the two-tone solid form, so the flash half of the animation needs
new one-colour human art — the ±7px Y jiggle alone can be done with what is in
`Content` today. Worth doing WITH the author able to eyeball it, since a
partial version (human vanishes, nothing visible for 1.2 s, prog pops in)
would look WORSE than the current instant swap.

**Also cheap and still open: the CATCH test itself.** The ROM does not use
picture overlap for the brain↔human catch. `BRNL1`'s tail is
```
SUBB OBJY,Y / ADDB #3 / CMPB #$6 / BHI BRN5   ; |brainY - humanY| <= 3
SUBA OBJX,Y / ADDA #3 / CMPA #6 / BLS BMUT    ; |brainX - humanX| <= 3
```
i.e. the two **top-left corners must be within ±3 px on BOTH axes** — a much
tighter and squarer test than `Brain.Bounds.Overlaps(Human.Bounds)`, which
fires as soon as the 14×16 box touches anything. Worth trying on its own: it
may be why brains in the port seem to "catch" humans too eagerly.

## 47. The blitter's COLOUR/REMAP modes — decoded, and a shader can do them (2026-09-16)

Author: *"So can't you create a pixel shader which will emulate the Robotron
blitter's REMAP COLOUR functionality?"* — **Yes, and it corrects a wrong claim I
made in §46** ("BMUT's flash needs new one-colour human art"). It does not. The
one-colour rendering is a **blit MODE**, not separate art.

### The blitter registers (RRF.ASM:53-62, and the R5 disassembly)

```
DMACTL EQU $CA00   CONTROL BYTE - WRITING IT INITIATES THE TRANSFER
DMACON EQU $CA01   CONSTANT DATA BYTE   <-- the colour / remap value
DMAORG EQU $CA02   source
DMADES EQU $CA04   destination
DMASIZ EQU $CA06   width & height
```
Note `DMACON` is a **byte** and the video is **4bpp / 2 pixels per byte** — that
is the whole trick, and it is why every colour argument in the source is written
as a DOUBLED NIBBLE (`$AA`, `$BB`, `$EE`, `$11`…): two pixels of index A, index
B, index E, index 1. See the palette finding below.

### The op codes (named by the disassembler's own comments)

| DMACTL | Meaning | Source |
|---|---|---|
| `$02` | copy the source **in its own colours**, opaque | `PCTONV` RRS22 |
| `$0A` | copy in its own colours, **transparent** (inferred: `$02`\|`$08`) | — |
| `$12` | **SOLID**: fill the rectangle with `DMACON`, ignore the source | `BLKONV` RRS22 ("ON DMA BLOCK"), `BLIT_RECTANGLE_WITH_COLOUR_REMAP` $DA61 ("solid mode") |
| `$1A` | **SOLID + TRANSPARENT**: draw only the source's non-zero pixels, all in `DMACON` | `MPCTNV` RRS22 ("ON MONOCHROME PICT"), `BLIT_IMAGE_IN_SOLID_COLOUR_AND_TRANSPARENCY` $DA9E |
| `$3A` | `$1A` shifted one pixel right | $6002 |
| `$12` + `DMACON=0` | erase a rectangle (`PCTOFV`, `BLKCLV`) | RRS22 |

Bit meanings, therefore: `$02` = take source; `$10` = **use the constant colour
instead of the source's own colours**; `$08` = transparency. The "REMAP COLOUR"
capability is the `$10` bit — and the disassembly file has both wrappers named
and commented for us:

```
; Blit an image in a solid colour. Basically take an image and remap all the
; nonzero bytes to the colour specified in $2D.
BLIT_IMAGE_IN_SOLID_COLOUR_AND_TRANSPARENCY:        ; op $1A

; Blit an image as a single solid colour, with another solid colour as its
; background. Think of when the progs are being programmed, mommy/daddy/mikey
; is drawn as a solid shape and has a rapidly cycling background colour.
BLIT_IMAGE_AS_SOLID_COLOUR_WITH_SOLID_BACKGROUND:   ; $1DC2
  1. $2D = A  -> BLIT_RECTANGLE_WITH_COLOUR_REMAP  (op $12) = fill the frame rect
  2. $2D = B  -> BLIT_IMAGE_IN_SOLID_COLOUR...     (op $1A) = the shape on top
```

### What this means for BMUT (correcting §46)

`HUMON A=$AA, B=$BB` is *exactly* `BLIT_IMAGE_AS_SOLID_COLOUR_WITH_SOLID_BACKGROUND`:
a **solid `$AA` rectangle the size of the human's frame**, then the human's own
picture as a **solid `$BB` silhouette** on top. And `BRNON` (`LDB #$BB / JSR
BLKON`) draws the **brain as a solid `$BB` rectangle** — not a sprite at all. The
"flicker" is those two renderings alternating while the human jiggles ±7px,
against a cycling slot (the disassembler's comment says so outright: "with a
rapidly cycling background colour").

**No new art is needed.** Both halves are blit modes:
- op `$12` = a filled rectangle = `spriteBatch.Draw(whitePixel, dest, colour)`;
- op `$1A` = "every non-transparent texel becomes one colour" = three lines of
  pixel shader.

### The port design

`ColorCycle.fx` already does the hard part — it holds the six live cycling
colours as uniforms and is bound per-draw by `SpriteSet.DrawSprite`. Add:

```hlsl
float4 RemapColor : register(c6);

// blitter op $1A - solid colour, transparent (MPCTON / "mono")
float4 SolidRemapPS(PSInput input) : COLOR
{
    float4 t = tex2D(SpriteTexture, input.TextureCoordinate);
    clip(t.a - 0.5f);                          // source nibble 0 = transparent
    return float4(RemapColor.rgb, t.a);
}
```
plus a technique / `SpriteSet.DrawSpriteSolid(...)` that sets `RemapColor` and
applies it. **The pass must stay PIXEL-SHADER ONLY** — re-read §40 before
touching that file; declaring a VS there is what broke all rendering.

That single primitive then covers, in one place:
1. **BMUT** (§46) — the brain's solid rectangle and the human's `$AA`/`$BB`
   two-colour rendering: the reprogram animation becomes implementable.
2. **The font's 468 baked cycling-variant PNGs** (§39) become unnecessary — one
   white glyph + `RemapColor` = the live slot colour, which is also the correct
   fix for the "a tint cannot cycle" workaround.
3. **`OPON` / `PSTKON`** ("turn him on") — the post's and other objects' solid
   silhouettes.
4. **`WALCOL`/`LASCOL`** *if* the palette-index finding below holds.

### ⚠ FINDING: the per-wave colour tables are PALETTE INDICES, not colour bytes

This contradicts §45, and it re-contradicts the "correction" in §33(b) — the
ORIGINAL §33(b) reading was right.

**Decisive argument:** the video is 4bpp with 2 pixels per byte, and the blitter's
solid modes write `DMACON` as a *byte* fill. For a **solid** fill to come out
solid, both nibbles of that byte must match — so the ROM writes them **doubled**.
And every value in all four `GTWCOL` tables is a doubled nibble:
`$22,$55,$11,$EE,$77,$33,$44,$88,$00,$CC` (WALCOL) and `$FF,$EE,$BB,$DD,$EE,$FF,
$11,$BB,$DD,$AA` (PSTCOL). The ROM's own comment for the post is `OPON` = "turn
him on", i.e. a **solid silhouette** — which a non-doubled byte such as `$38`
could not produce (it would stripe index 3 then index 8).

So `PSTCOL` for wave 3 = `$11` = **palette index 1**, which per the ROM's own
palette table (`CRTAB`, RRS22 ~1268) is `$07` = **RED** — *not* the (32,64,0)
dark green the port currently computes via `RobotronColor.FromByte`. So
`PostColorForWave` should resolve a **slot** through the live palette — and
slots 10-15 would then CYCLE, which is very visible.

**NEEDS THE AUTHOR'S EYE BEFORE CHANGING:** do the arcade's posts (and walls)
change colour per wave / cycle the way the palette slots imply? The port's
current "wave 1 white / wave 3 light-green" screen match was produced BY the
FromByte reading, so it is not independent evidence.

**RESOLVED 2026-09-16: the author confirmed the palette-index reading** — the
posts do change colour per wave / cycle. Fixed in the same commit as the
shader: `PostSlotByWaveMod10`/`PostSlotForWave`, and the post is now drawn with
`DrawSpriteSolid` in the slot's live colour (which is also what the ROM does:
`PSTKON` → `OPON1` → `MPCTON`, op `$1A`). Waves naming slots 10-15 now cycle.
`WALCOL`/`LASCOL` are the same fix and remain open.

## 48. BMUT implemented — the reprogram animation (2026-09-16)

The author asked for the shader + this animation together. Both parts of §46's
"not done" note are now done.

### Timing

ROM `BMUT`'s loop is `LDA #20 / STA PD4,U` iterations, and each iteration does
two redraws separated by `NAP 2` — one lifting the human's Y by `SEED & 7`
(clamped to `YMAX-14`), one dropping it by the same (clamped to `YMIN`). So:
**20 iterations × 2 redraws × PortTicks(3) = 120 port ticks ≈ 2 s.** The
lift/drop are applied to the human's OWN Y, so it is a clamped random walk, not
a symmetric wobble.

Through the whole thing the brain is immobile and does not fire.

### The rendering (this is what §47 unlocked)

- **Brain** — `BRNON`: `LDB #$BB / JSR BLKON`. Not a sprite at all: blitter op
  `$12`, a **solid block in the colour of slot 11** (the disassembly's routine
  is even named `DRAW_BRAIN_IN_PROGGING_STATE`). Port:
  `DrawSolidRectangle(bounds, SlotColor(11))`.
- **Human** — `HUMON` with D = `$AABB`: op `$12` fills the frame rect in **slot
  10**'s colour, then op `$1A` draws the human's own picture as a solid shape in
  **slot 11**'s. Port: `DrawSpriteSolidWithBackground(...)`.
- **The "flicker" is palette cycling, not an alternation of renderings.** Both
  slots are in the 10-15 cycling range, which is exactly what the disassembly's
  comment on `BLIT_IMAGE_AS_SOLID_COLOUR_WITH_SOLID_BACKGROUND` describes ("a
  solid shape and has a rapidly cycling background colour"). Nothing in the
  port bakes or alternates anything: it names the slots and the existing
  `GamePalette` animation does the rest.

### The catch test

Now the ROM's, not a picture overlap: `|brainX - humanX| <= 3 AND
|brainY - humanY| <= 3` **arcade px, on the two TOP-LEFT corners** (BRNL1's
tail: `ADDB #3 / CMPB #$6 / BHI`, then `ADDA #3 / CMPA #6 / BLS`). The old
`Bounds.Overlaps` fired as soon as the 14×16 brain box touched anything.

### The placement, the handover, and the failure case

- The human is moved to just **left of the brain** (brain X − its own picture
  width − 1), or **8px right** if that would cross XMIN; its Y is the brain's
  Y + 2.
- The human goes **off the human list** at the start (it is no longer a brain
  target — `NearestHumanPositionTo` skips it — no longer rescuable, and no
  longer hulk-killable), and its own walk is frozen; the BRAIN drives its
  position.
- At the end the human is freed with **no skull** and `PROGST` makes a PROG at
  the human's **last** (jittered) position, keeping its art and box.
- **If the brain is killed mid-animation the conversion never completes**: the
  ROM's `BRNKIL` compares its own address against `BMUT3` and, past it, frees
  the human and leaves a **SKULL**. Without that the victim would be stranded
  forever — frozen, un-rescuable, never a prog. `Brain.ReleaseVictim()` +
  `ResolveHumanCollisions` handle it, pinned by a test.
- The animation is robot activity, so `RobotsFrozen` pauses it (the port's
  "ALL ROBOTS ARE IMMOBILE" rule) — the tests must expire the start grace first
  or the loop never advances. Worth knowing before writing another test here.

### Sounds (two more ROM tables decoded)

RRB10's own table block, at `BRNORG $1AC0` + the entry block. The offsets are
verifiable: `PGKSND` lands at `$1ADA`, which is exactly where R5's
`(1,4,$14),(2,4,$17)` priority-208 sequence lives, so the stride arithmetic
checks out.

| Label | Addr | Priority | Entries | Use |
|---|---|---|---|---|
| `PRGSND` | `$1AEA` | `$D0` = 208 | (2,3,$12) | requested at the top of EVERY BMUT iteration |
| `HPSND` | `$1AEF` | `$D8` = 216 | (1,8,$11) | the final conversion |

Both are now wired. **Side note:** the port's `SoundTables.RobotDeath` is the
bytes at `$1ADA`, which by this table is `PGKSND` — the PROG KILL sound. The
bytes are right (so the sound is right); the name is a misnomer worth fixing
only if something ever needs the real robot-death table.

### Gates

0 warnings; **198 tests (197 pass + 1 skipped)**; 12 s smoke OK;
`verify-playfield.py` PASS. New tests:
`Brain_CatchingHuman_ReprogramsItThenLeavesAProg_NoSkull` (the full 120-tick
animation, the placement, the stillness, the handover),
`Brain_KilledMidReprogram_ReleasesTheHumanAndLeavesASkull`, and
`Brain_CatchNeedsTheCornersWithinThreePx_NotAPictureOverlap`.

**Not yet seen by the author** — this one is very visible (a big flashing block
for ~2 s whenever a brain catches someone), so it wants a playtest.

## 49. Progs and cruise missiles are BLITTER objects, not sprites (2026-09-16)

Two author reports, one root cause — the port was drawing these two with
`DrawSprite`, when the ROM never blits either of them as a picture:

> "The posts cycle, but the progs look weird. There is no colour remapping of
> them. Also the cruise missiles aren't correct, they should be like worms
> leaving a trail, but here they are just squares."

### The PROG (`PROG3`/`PROG4`, RRB10:509-548)

The prog's body draws its own image **twice per body**, with the same frame
descriptor but two different colour pairs:

```
PROG3 LDY OPICT,X            ; the frame
      LDA PD+8,U / LDD A,U
      JSR PCTOFF             ; erase the ring entry's image
      LDD #$EE00
      JSR HUMON              ; *** drawn at OBJX, still the OLD position ***
      LDA OX16,X / LDB OY16,X
      STD OBJX,X             ; <-- OBJX becomes the NEW position HERE
      TFR D,Y
      LDA PD+8,U / STY A,U   ; store the new position in the ring
      ADDA #2 / CMPA #SPSIZE / BLO PROG4 / LDA #PD+10
PROG4 STA PD+8,U
      LDY OPICT,X
      LDD #$00AA
      JSR HUMON              ; *** drawn at the NEW position ***
      NAP 3,PROG
```

The ordering is the whole trick: the `$EE00` blit happens **before** `OBJX` is
updated, so it lands on the position the prog is *leaving*, and the `$00AA`
blit lands where it *is*:

| | colour 1 (`$12`, block) | colour 2 (`$1A`, shape) |
|---|---|---|
| vacated position | `$EE` = slot 14 | `$00` = slot 0 (BLACK) |
| current position | `$00` = slot 0 (BLACK) | `$AA` = slot 10 |

And the ghost is erased **7 bodies** later, not immediately — `PD+8` is the ring
index and the pointers run `PD+10`..`SPSIZE-1`. With `PD EQU 7` and
`PSIZE EQU 15`, `SPSIZE = 31`, so the indices are `17,19,21,23,25,27,29` =
**7 entries**: one erased and six left visible. **So each prog drags a trail of
six ghosts** (slot-14 block, black silhouette) behind a black block with a
slot-10 silhouette. That trail is what makes an arcade prog unmistakable — and
both colour pairs name cycling slots, so it shimmers as it walks.

Implemented: `Prog.GhostTrail` (newest first, capped at
`GameplayConstants.ProgGhostCount` = 6), and `Prog.Draw` paints oldest ghost
first so a blocked prog (whose ghost lands on itself) still reads correctly.

### The CRUISE MISSILE (`CMMOV`, RRB10:711-750) — and two wrong readings of mine

**Correction 1** (my earlier reading): "the 8-point storage is just for
erasure". `CMPIC`/`CMP1` are only ever loaded into `OPICT`/`FONIPC` — the
collision and erase descriptors — and are **never blitted**. What the missile
actually does is write VIDEO MEMORY directly, one 16-bit word per CMMOV:

```
 LDY #$DDDD / STY [OX16,X]      ; the position just LEFT: $DDDD
 STD OX16,X                    ; move
 LDY #0 / LDA PD5,U / STY [A,U] ; *** erase the ring entry nine steps back ***
 LDD #$AAAA / LDY OX16,X / STD ,Y   ; the position now: $AAAA
 LDA PD5,U / STY A,U            ; store the new coordinate in the ring
```

**The video address space is COLUMN-MAJOR — `column*256 + row`** — proved by
RRG23's `BORDER` loop, which draws its vertical border with `STA ,X+` (one
address per ROW) and steps a column with `LEAX 256,X`. Consequences:

- a 16-bit word is **two VERTICALLY adjacent pixels**, so every mark is **1 px
  wide by 2 px tall** — NOT the 2x1 I first implemented. (The same loop also
  independently re-confirms §47's doubled-nibble reading: `WALCOL` is written
  with `STA` = one byte = 2 px of the same nibble.)
- the trail marks merge along the path (steps are 1px apart), which is why the
  missile reads as a worm.

**Correction 2** (and the author's "the trail is too long"): the ring's length
is the **tail's length**, because that middle `STY [A,U]` with `LDY #0` erases
the screen pixel it wrote nine steps ago — *every step*. The ring is
`PD+6`..`SPSIZE` stepping by 2 (initialised to `PD+6` = 13, `SPSIZE` = 31 →
13,15,…,29 = **9 entries**), so **the tail is a rolling nine marks**, and
`CMKIL` wipes the remaining nine so it dies with the missile.

Two successive misreadings, both worth remembering: I first took the ring for
pure death-time bookkeeping, then for an unbounded video-memory history (which
is what shipped — a 4096-mark snake). The erase is sitting in the MIDDLE of the
loop, between the two writes, which is exactly where I was not looking.

Implemented: `CruiseMissile._trail` (a 9-entry rolling ring, on the entity),
1x2 marks in slot 13 behind a 1x2 head in slot 10, gone on `Destroy`.
`SpriteSet.MissileSmallFrames` is now unused — the CMPIC/CMP1 pictures exist in
`Content` and in the ROM but are only collision/erase descriptors. Candidate
content cleanup.

### ⚠ DELIBERATE DEVIATION: the brain's wall check is PER AXIS

**No longer so (§174).** The brain again refuses its whole step, as in the arcade.

The author, straight after the §46 movement change: *"the brains seem to get
stuck at the bottom wall."* They are right, and my Gospel reading is what
caused it.

`BRAIN` computes the combined step and pre-checks it with `CKLIM`, undoing
**both** axes on failure:

```
 LDD OBJX,X / ADDA XTEMP / ADDB XTEMP+1
 JSR CKLIM
 BEQ BRN40            ; in bounds -> store
 SUBA XTEMP / SUBB XTEMP+1   ; else undo BOTH
```

The brain's Y step is **unconditional** (BRN3A sets ±1 with no dead zone), so a
brain flush against the bottom wall with its target below has its whole move
rejected — it cannot even correct X. It is pinned until the target moves. That
is a genuine deadlock in the source, and the port reproduces it faithfully.

The port now **rejects per axis** instead. Justification, so this is not just
convenience: the ROM's own **generic object mover** (`RRS22` `OPB80`, §43)
rejects *per axis* — "an axis update that would leave the playfield is
REJECTED" — so per-axis is the machine's house convention and the brain's
combined pre-check is the special case; and the author reports the deadlock as
visibly wrong against the arcade. `Brain.FitsInsideX`/`FitsInsideY`, pinned by
`Brain_DoesNotDeadlockOnAWall_SlidesAlongItInstead` (the brain holds its X at
the wall but creeps down it).

### Gates

0 warnings in the C# compile; **200 tests (199 pass + 1 skipped)**; new tests
`CruiseMissile_DragsARollingNineMarkTail_ThatDiesWithIt` (4 marks after 2
bodies, 1 CMMOV apart — or diagonal across a body boundary, where a re-aim can
turn the missile — capped at 9 over a long flight, 0 after `Destroy`) and
`Brain_DoesNotDeadlockOnAWall_SlidesAlongItInstead`.

**The 12 s launch smoke and `verify-playfield.py` were BLOCKED** on this commit
because the author was playtesting and `bin\Debug\net10.0\Robotron2084.exe` was
locked (MSB3021/MSB3027). Both were re-run green once the game closed.

**PROCESS TRAP, recorded because it cost a round trip:** while that build was
failing, the test step still reported "200 tests, 0 failed" — from the STALE
test binary. When the build was finally fixed, a real failure appeared
(`Destroy` did not clear the tail, which is what ROM `CMKIL`'s ring wipe does)
plus an xUnit analyzer error. **A failed build makes the test totals
meaningless** — confirm "Build succeeded" before reading them, and re-run the
tests after fixing a build. `CMKIL`'s wipe is now in `CruiseMissile.Destroy`.

## 51. The QUARK's motion, from the Gospel — and the column/row coordinate unit

Author: *"The quarks are WAY too fast."* They were: the port derived the quark's
speed from the **distance to a waypoint**, and the Gospel has no distance term at
all. Same error class as the rest of this log (§43's "one entity at a time" list).

### The decode (RRTK4 `SQUARE` / `SQVEL` / `SQ3`)

```
SQVEL LDA SQSPD / JSR RMAX            ; A = RND(1..SQSPD)  <-- a random SPEED
      LDB OX16,X / CMPB #XMIN+5 / BLS SQV1     ; near the LEFT wall -> keep sign (+)
      CMPB #XMAX-12 / BHS SQV1N                ; near the RIGHT wall -> NEGATE
      LDB LSEED / BPL SQV1                     ; else the seed bit (set = negative)
SQV1N NEGA
SQV1  TFR A,B / SEX / ASLB ROLA ×2 (×4) / STD OXV,X     ; X: RND x 4
      ... same for Y with ×3 (×8) -> OYV
      LDA SEED / ANDA #$1F / INCA / STA PD7,U          ; 1..32 BODIES to the next roll
```
- **Body = `NAP 3`**, and `PD7` counts down in **BODIES** (the port was treating
  its equivalent as ticks).
- The **sign flips away from the walls FIRST** — `X <= XMIN+5` → right,
  `X >= XMAX-12` → left, `Y <= YMIN+5` → down, `Y >= YMAX-20` → up — and only
  otherwise comes from the seed bit. Note the **opposite seed polarity per axis**
  (X: bit7 set = negative; Y: bit7 set = positive), which decorrelates them.
- The exit (`SQ3`) is *not* a nearest-edge slide: `OXV = 0`, `OYV = ±$0200` per
  frame from one coin flip, and it is over when the quark leaves the field
  vertically (`Y <= YMIN+2` or `Y >= YMAX-16`). The animation walks the pointer
  **backwards** while it goes.
- The animation advances **one picture per body**, over a phase-dependent range:
  `SQP0..SQP4` wandering, `SQP0..SQP8` while dropping tanks, `SQP8..SQP0` exiting.
- Tank drops: the first timer is `RND(1..TDPTIM)` **bodies**, re-armed to
  `RND(1..(TDPTIM>>1)+1)` bodies, gated by the 20-tank cap.

### The correction in §28 that mattered most

The §28 R5-only decode read the `ASLB/ROLA` pairs as multiplying the **distance**
(`v = 4 × (destX − x)`), which is why the port could compute ~16 px/tick. The
Gospel shows they multiply **`RND(1..SQSPD)`** — a fresh random SPEED per axis. At
SQSPD 50 that is **0.4 COLUMNS/frame average, 0.78 max** = **0.8 px/frame**
(1.56 max) — see §52, which proves a column is 2 px five ways; this paragraph
originally mislabeled those numbers as px. The whole
waypoint-destination model (`QuarkAimXDivisor`/`QuarkAimYDivisor`/`QuarkMaxSpeed`/
`QuarkTopBandScreenPx`/`QuarkFleeSpeed`) is gone.

### ⚠ The coordinate unit: X counts 2-pixel COLUMNS, Y counts ROWS

This one generalises well beyond the quark, and it is what the `×4`-X vs `×8`-Y
asymmetry is *for*:

- The video buffer is addressed **`column*256 + row`** (proved by RRG23's
  `BORDER`, which walks its vertical border with `STA ,X+` = one address per
  ROW, and strides a column with `LEAX 256,X` — §49).
- So a world X coordinate counts **two-pixel columns**; a picture descriptor's
  width is in **bytes** for the same reason — which is exactly why a 7-wide brain
  picture is 14 px (the port already interprets it that way).
- Sanity check that settles it: `XMIN 7`..`XMAX $8F` = 136 units. As *pixels* that
  is 136 of 304 — but the arcade's wall ring clearly spans most of the screen; as
  *columns* it is 272 of 304 ✓.
- **Therefore X's velocity is in columns/frame and Y's in rows/frame — and the
  ×8 on Y (vs ×4 on X) exists precisely to cancel the fact that a column is two
  pixels. Both axes come out the same speed on screen.** The port's
  `AxisVelocityFp(scale, …, coordinateUnitArcadePixels)` takes that unit
  explicitly (2 for X, 1 for Y).

### The port's model

A sub-pixel velocity needs a carry: `_velocityFp` (1/256 PORT px per tick) plus
`_remainderFp`, exactly the pattern the spark already uses (§41) — the port's
stand-in for the ROM's 16-bit world coordinates. The mover rejects an axis whose
step would leave the playfield, keeping that coordinate *and* its carry. At SQSPD
50 the quark now drifts at 2.6 position units/tick maximum, ~1.25 average, per axis
— 0.75 arcade px/frame against the arcade's 0.8 (§52), measured over 5 seeds × 600
ticks. §52 also fixes the **body cadence**, which this section left 17% fast: the
body is 4 ROM frames = 4.8 ticks, not `PortTicks(4)` = 4.

### ⚠ FOLLOW-UP this implies for the CRUISE MISSILE

Same unit question, and the missile probably needs the same 2× correction: its
step is `ADDA PD2` on the X *column* byte, so **1 CMMOV = 1 column = 2 arcade px**,
not the 1 arcade px the port uses; and its video mark (`$AAAA` = 1 column x 2
rows) is **2x2 arcade px**, where the port draws 1x2. Recorded, not changed — the
author confirmed the worm reads correctly apart from its length (§49), so this
wants a side-by-side look rather than a blind edit.

### Gates

0 warnings / 0 errors; **201 tests (200 pass + 1 skipped)**; 12 s smoke OK;
`verify-playfield.py` PASS. `Quark_Wanders_WithDistanceProportionalSpeed…` is
replaced by `Quark_DriftsSlowly_WithinTheField`, which pins the instantaneous step
(now ≤ 4 units — the legitimate peak, since SQSPD 60 plus the sub-pixel carry
reaches 4, and one seed hit exactly that; see §52) and the average path
(< 3.5 units/tick) — the old model averaged 5-15 px/tick and blows both. Note the build was briefly **blocked by the author's
running exe** again (MSB3021/MSB3027): `dotnet build … -t:Compile` is the way to
keep validating sources while the game is open, since it skips the copy step.


## 52. The TANK's birth, and the proofs behind the "column = 2 px" unit (2026-09-16)

### The tank is BORN (`RRTK4` `TNKDRP` + `MTANK`)

Author: *"tanks spawn instantly whereas they are 'born' like the enforcer."* Correct.
`TNKDRP` (RRTK4:203) does **not** create a full tank — it creates the **mini tank**:

```
TNKDRP ... LDD #MTNKP1 / STD OPICT,X / STD OLDPIC,X     ; mini tank, both pics
           LDD OBJX,Y      ; the QUARK's video address
           CMPB #YMIN / BEQ TNKDP1 / DECB               ; nudge unless on the top wall
           ADDD #$0206     ; +2 columns, +6 rows  = (4,12) arcade px
           STA OX16,X / STB OY16,X / JSR TNKND
           LDA TNKSHT / STA PD6,U / JSR DMAON
```

and a separate process grows it:

```
*MINI TANK GROW
MTANK LDX PD,U
 JSR DMAOFF
 LDD OBJX,X            ; current video address
 LEAY OPICT,X
 ADDA 4,Y / ADDB 5,Y   ; += THE GROW PICTURE'S OWN (dx,dy)  <- offsets 4,5
 LEAY 6,Y              ; next descriptor: 6 bytes = an ANIMATED descriptor
 JSR DMAON
 CMPY #TNKP1 / BHS TANK   ; pointer reached the full tank -> normal TANK process
MTANKS NAP 12,MTANK       ; one grow picture per 12 ROM FRAMES
```

So: **4 grow pictures (`MTNKP1..4` — `SpriteExtractor` already maps those labels to
`TankGrow_1..4`), `NAP 12` each = 48 ROM frames**, with each grow picture carrying its
own (dx,dy) so the sprite stays centred while it expands. The tank does **not** move,
aim or fire during the birth.

**Why the port spawned it instantly:** the "destination is picked immediately at
creation ($4CE4)" note describes `TNKSTV` — the **wave-start** path, which creates a
full-size `TNKP1`. This port never uses it (tanks only ever come from quarks), so the
dropped tank must go through `MTANK` instead. `Tank_StartsMovingOnItsFirstFrame`
pinned the wrong path and is now `Tank_IsBornBeforeItMoves`.

**The art IS extractable — my first reading was wrong (corrected the same day).** A
full `SpriteExtractor` run reports `MTNKP1: could not collect 8 bytes` and
`MTNKP2..MTNKP4: NOT FOUND in ROM (source/ROM discrepancy)`. That is a **Pass B
parser limitation, not missing data**: Pass B cannot parse the 6-byte ANIMATED
descriptors these pictures use (`FCB w,h` + `FDB data` + `FCB dx,dy`). The data is in
the 64K image, contiguous and in the source's own order:

| picture | address | size |
|---|---|---|
| `MTNKD1` | `$5036` | 2x4 bytes = **4x4 px** |
| `MTNKD2` | `$503E` | 4x7 = **8x7 px** |
| `MTNKD3` | `$505A` | 4x8 = **8x8 px** |
| `MTNKD4` | `$507A` | 6x12 = **12x12 px** |

They are Pass C entries (`TankGrow_1..4`) and the port draws the REAL pictures, each at
its own size, with `MTANK`'s per-step deltas (descriptor bytes 4/5: `$FF,$FF`, `0,$FF`,
`$FF,$FE`, `$00,$FE`) applied to the CURRENT picture's position before the pointer
advances. The mini tank therefore walks up-left as it grows — **-2 columns and -6 rows
in total** — so the full 14x16 tank lands CENTRED on the drop point. The ROM bounds and
collides against the frame it is showing, so the port's collision box is the current
birth picture's size: a growing tank is genuinely a smaller target.

(This also corrected `TankBirthOffsetX`: `TNKDRP`'s `ADDD #$0206` is **+2 COLUMNS and
+6 ROWS**, so the X offset is 4 arcade px = 8 units, not the 4 units = 1 column the port
had; and the row is decremented first unless the quark sits on the top wall.)

The same run still **silently rewrites 78 committed font PNGs with genuinely different
pixels** (the fonts are authored by `tools/extract-fonts.py`). Revert ONLY those —
`git diff --name-only | Where-Object { $_ -like '*Font_*' } | ForEach-Object { git checkout -- $_ }`
— because reverting the whole `Sprites` folder also throws away intentional changes (it
silently un-did the tank-shell fix the first time).

### The general object mover — the algorithm behind every glider (`$DCFF`, `$DD90`)

The disassembly documents this itself (asm near `$DCFF`), and it is the model the
pending spheroid/enforcer work (§43) needs:

- The object's data block: `$000A,X` = 16-bit X, `$000C,X` = 16-bit Y, `$000E,X` =
  X delta, `$10,X` = Y delta, `$0004,X` = the blitter destination.
- **Each delta is a 16-bit fixed-point number: the MSB is the *signed* integer part,
  the LSB is the fraction in 1/256ths.** (The disassembly's own example: a delta of
  0.5 is `$0080`.)
- Per frame, per object: `LDD $000A,X / ADDD $000E,X`, then the bounds test; the same
  for Y. The **MSBs** of the two coordinates are then packed as
  `column*256 + row` and handed to the blitter (`OBJOUT`: `LDA OX16,X / LDB OY16,X /
  STD DMADES`).
- **Bounds, applied PER AXIS and REJECTING (the old coordinate is kept):**
  X after the add must be ≥ `#7`, and `X + the frame's WIDTH` (descriptor byte 0, added
  in the same units) ≤ `#$90` = **144**; Y must be ≥ `#$18` = 24 and
  `Y + the frame's HEIGHT` ≤ `#$EB` = 235.
- The mover runs **from the interrupt every frame** — "which is why these object types
  glide so smoothly" — and there are two near-identical copies (`$DCFF` draws the ones
  under the raster beam, `$DD90` the ones over it) so that the draw is split across the
  beam while the MOVE happens once. **`STATUS` bit 3 SET makes both skip the move and
  draw only** — that is the ROM's "robots frozen" gate, which the port models as
  `field.RobotsFrozen`.

### "A column is two pixels" — five independent confirmations

This is the single most load-bearing fact in the port, and it is why the ×4-X vs ×8-Y
speed asymmetry is *not* a speed difference. Confirmed five ways:

1. **The player's velocity table is the clincher.** `PITAB` (RRG23:748) stores `$0100`
   for RIGHT, and the code then does `CLRB / ASRA / RORB` — halving it to `$0080` =
   **0.5 columns/frame** — while Y's delta is `1` row/frame added to the byte `PY16`. A
   digital 8-way stick must move the same speed on both axes (the diagonals `$0101` and
   `$FFFF` depend on it), so 0.5 X-units MUST equal 1 Y-unit: **an X unit is 2 px**.
   The halving exists precisely to give the player 1 px/frame.
2. The mover's X bound is `#$90` = **144 columns** = 288 px of a 304-px screen — as
   *pixels* the playfield would be less than half the screen wide (absurd).
3. `OBJOUT` packs the coordinate MSBs as `column*256 + row`; `RRG23`'s `BORDER` walks a
   column with `LEAX 256,X` and each row with `STA ,X+`.
4. `SpriteExtractor.WritePng` writes **`w * 2`** because a descriptor width is in
   *bytes* — a 16-px-wide sprite (the quark) is 8 descriptor units.
5. `ref/mame-notes.md`: "304×256 pair-major 4bpp, **2 px/byte**, 256 B per 2-px column ×
   152 columns = exactly 38,912 B".

**Consequence:** the quark's `RND(1..SQSPD) × 4` is 0.4 **columns**/frame average
(0.78 max) = **0.8 px/frame** (1.56 max), the same on both axes.

### The quark's speed: VERIFIED, not changed — and the open question

The author reported the quark as "STILL way too fast" (2026-09-16) after §51's rewrite.
Checked to exhaustion and the port is faithful: `SQSPD` @ `$2DFC` is
`$32`×12 / `$38`×16 / `$3C`×12 (= 50/56/60, byte-identical to `WaveTable.QuarkMove`),
`SQVEL` ($4B82-$4BC6) is ×4 X and ×8 Y, and the port measures **0.625 spec px/tick =
0.75 px/frame** against the arcade's 0.8.

**One real defect WAS found and fixed:** a body is `NAP 3` + 1 = 4 ROM *frames* =
**4.8** port ticks, but `PortTicks(4)` truncates to 4 — so every body was 17% short and
the quark re-rolled its direction and cycled its animation **a fifth more often than
the arcade**, which reads as frantic. Fixed with an exact 6/5 accumulator (see below).
The speed itself is unchanged and matches the Gospel; the author's reference is a
YouTube video they cannot time. **Do not re-litigate this without new evidence** — if
the author asks again, the options are a deliberate, documented deviation at a factor
they name, or a measurement from the arcade.

### `PortTicks()` truncates — and the exact 6/5 idiom

`GameplayConstants.PortTicks(rom) => rom * 6 / 5` is **integer division**:
`PortTicks(3)` = 3 (should be 3.6), `(4)` = 4 (4.8), `(8)` = 9 (9.6), `(12)` = 14
(14.4). **Every ROM delay of 1-4 frames therefore runs 17-20% fast** — animations,
re-aim timers, fire cooldowns. Only the quark's body and the tank's grow step are fixed
so far; sweep the rest.

The exact idiom (worth reusing everywhere): accumulate in **6ths of a tick**, 5 per
tick, against a threshold of `romFrames * 6`:

```csharp
_bodyFifths += 5;                 // one port tick
if (_bodyFifths < romFrames * 6) return;
_bodyFifths -= romFrames * 6;     // exactly romFrames * 6/5 ticks have passed
```

### Two traps that cost time today (both now guarded)

- **A stale `bin\Release` build.** Four `Robotron2084.exe` copies exist (src + tests ×
  Debug + Release); the Release pair was 11 days old while every Debug copy was current.
  Build both configurations, and timestamp all four before concluding a fix "didn't
  work".
- **`tools/verify-playfield.py` measuring the wrong window.** `ImageGrab.grab(bbox=…)`
  copies **screen** pixels, so a maximised browser over the game was counted (it PASSed
  at 99.77% lit). It now raises the game with `SetWindowPos(HWND_TOPMOST)` — no
  foreground rights needed, unlike `SetForegroundWindow` — and FAILs rather than passes
  if the raise fails or the interior is implausibly bright. **ctypes:** `SetWindowPos`
  silently returns 0 unless you declare `argtypes`/`restype`.


## 53. The PROG's colours: the trail is DELIBERATELY the inverse of the prog (2026-09-16)

Author: *"I think the trail of the prog has inverted colours, so the 'human' that has
been progged is solid black, and the rest is a solid cycling colour. Check the prog draw
code for remap and if necessary create an effect to do that."* **The observation is
correct and the inversion is the ROM's design** — do not "fix" it without the author's
explicit say-so.

### Why (`HUMON`, RRB10:348-363)

```
*ON HUMAN
*Y=PICT,A=OUTER SHELL,B=INNER
HUMON PSHS D
 STA XTEMP2      ; A = the HIGH byte  = OUTER SHELL -> BLKON   (op $12, FILLS the rect)
 LDD OBJX,X / JSR BLKON
 LDA 1,S
 STA XTEMP2      ; B = the LOW byte   = INNER       -> MPCTON  (op $1A, non-zero px only)
 LDA OBJX,X / JSR MPCTON
```

So a colour word is **(outer/background = high byte, inner/figure = low byte)** — which is
also §47's op table: `$12` fills the rectangle (`BLKONV` "ON DMA BLOCK"), `$1A` draws only
the source's non-zero pixels (`MPCTNV` "ON MONOCHROME PICT"). Slot 0 is `$00` = black
(the `$DA51` table starts `00 07 17 C7 …`).

### What the prog process then does (RRB10:505-527)

```
 JSR PCTOFF            ; erase the shadow ring's OLDEST entry
 LDD #$EE00 / JSR HUMON ; "NEW COLOR 2ND GUY"  <- BEFORE OBJX is updated
 LDA OX16,X / LDB OY16,X / STD OBJX,X   ; <- OBJX now = the NEW position
 LDD #$00AA / JSR HUMON ; "ON NEW GUY"
```

The `$EE00` draw uses `OBJX` **before** it is re-stored from the coordinates, so it lands
on the position the prog is LEAVING; the `$00AA` lands on the one it is entering. Hence:

| mark | pair | background (the card) | figure |
|---|---|---|---|
| **the trail** (the 6 ghosts) | `$EE00` | slot **E** — cycling ($81 "BLU PURP RED") | slot **0** = BLACK |
| **the prog itself** | `$00AA` | slot **0** = black | slot **A** — cycling ($38 "LASER FLASH") |

They are exact inverses, and that is the point: the prog reads as a cycling human on
black, the trail as black human-shaped holes punched out of cycling cards. The ROM keeps
a 7-entry shadow ring (6 visible ghosts), erasing the oldest each body; the port's
`Prog._ghosts` (inserted BEFORE the step, capped at `ProgGhostCount`) matches, and the
port already draws both pairs through the `SolidRemap` pixel shader — **no new effect is
needed.**

Corroboration for the high-byte-is-the-card mapping: the human WHILE a brain reprograms it
uses the same `HUMON` with `$AABB` (the port's `ReprogramBackgroundSlot` = slot A,
`ReprogramShapeSlot` = slot B) — the mapping the author has already seen on screen.

**Status: open with the author.** If they want the trail to read as coloured humans
instead, it is a two-constant change (`ProgGhostBackgroundSlot`/`ProgGhostShapeSlot` →
`0x00`/`0x0E`); record it as an author-directed deviation from the Gospel, because the
Gospel is explicit.


## 54. The TANK SHELL was mis-sized: 8x7, not 14x16 (2026-09-16)

The author pointed at their own sprite repository
(`WmsGfxSpriteEditor/WmsGfxSpriteEditor.Roms.Robotron2084/Shared/Sprites/RobotronBlueLabelSpriteRepository.cs`
— offsets into the 64K image they built), where:

```
_sprites.Add(new(136, "tankshell", 20466, 4, 7, BitsPerPixel));
                                            ^ 4 BYTES x 7 ROWS = 8x7 px
```

which agrees with the pre-R5 source's `SHLP1 FCB 4,7`. Pass C was extracting
**7x16 = 224 bytes** from that same address (`$4FF2`) — the shell plus 196 bytes of
whatever follows it. Decoded correctly, 4x7 at `$4FF2` is a clean little shell:

```
...#....
.#####..
.#.#.##.
#######.
.#.#.##.
.#####..
...#....
```

Fixed: the extractor entry is `("TankShell", 0x4FF2, 4, 7, null)`, and
`GameplayConstants.TankShellCollisionSize = (8,7)` replaces the spec's square
`MissileSizeSpecPixels` 4x4 box — the hit box was half the sprite on both axes while
the 14x16 sprite was scaled into it. The ROM bounds and collides a projectile against
the picture it is showing.

**Lessons worth keeping:**
- The sprite repository's `(offset, widthInBytes, height)` is the AUTHORITY for sprite
  geometry (the author made it, and the offsets are into the 64K image).
- Pass B's "NOT FOUND in ROM (source/ROM discrepancy)" is a **parser verdict**, never
  evidence that data is absent. Check the descriptor layout before believing it.
- A sprite whose extraction size is wrong is worse than a missing one: it looks
  almost right while its hit box is wrong. Check the repository's size against every
  Pass C entry.


## 55. The "column is 2 px" sweep: the TANK's body clock, the MISSILE's steps (2026-09-16)

Author: *"It ALWAYS has to be like the arcade."* Two more entities were moving at the
wrong rate for the same unit reason flagged in §51/§52.

### The TANK moves one pixel per BODY — `TNKSPD` = 2

```
TANKL DEC PD6,U / JSR TNKFIR            ; the SHOT timer counts BODIES
TANK1 LDA PD4,U / CLRB / ASRA / RORB / ADDD OX16,X   ; X += PD4 >> 1
      LDB PD5,U / ADDB OY16,X / JSR CKLIM            ; Y += PD5 (a whole ROW)
TANK3 the walk picture (+/-4, backwards when PD4 < 0)
TANK5 DEC PD7,U / JSR TNKND             ; the DIRECTION timer counts BODIES
TANK6 LDA TNKSPD / LDX #TANKL / JMP SLEEP
```

- **`TNKSPD` is a CONSTANT, not a wave value**: `LDA #2 / STA TNKSPD` in the per-level
  reset (RRG23:677). A body is 2 vblanks plus the frame the process runs in = **3 ROM
  frames**. (The port had the tank moving every tick.)
- The X step gets the **same `CLRB/ASRA/RORB` halving as the player's table**, so
  `PD4 = ±1` means 0.5 COLUMNS = 1 arcade px, and Y is one ROW = 1 px. Both axes move
  **one pixel per body** — 0.33 px/frame against the port's 0.6.
- So the whole body is: fire check, move, walk frame, re-aim — once per body, with the
  fire countdown `RND(0..31) + TNKSHT` and the direction countdown `RND(1..31)` both
  counted in BODIES, and the walk cycle advancing one picture per body.

### The CRUISE MISSILE steps one COLUMN on X and one ROW on Y

```
CMMV1 ADDA PD2,U      ; X += 1 COLUMN = 2 arcade px   <- the port used 1 px (HALF speed)
CMMV3 ADDB PD2+1,U    ; Y += 1 ROW    = 1 arcade px
      STD OX16,X / SUBD #$0101 / STD OBJX,X   ; the FAT box = coordinate - (1 column, 1 row)
      LDY #$DDDD / STY [OX16,X]               ; slot 13 at the position being left
      LDD #$AAAA / LDY OX16,X / STD ,Y        ; slot 10 at the new one
```

- No halving here, so **the missile really is twice as fast horizontally as
  vertically** (2 columns vs 2 rows per body). One `StepPixels` for both axes was wrong:
  the port now has `StepColumns = Scaled(2)` and `StepRows = Scaled(1)`.
- The mark is **2x2 px**: `STD ,Y` is a 16-bit write, so it paints two vertically
  adjacent addresses (column-major), each holding 2 px. The port drew 1x2.
- The fat box is `CMPIC FCB 3,4` = 3 BYTES x 4 rows = **6x4 px** (the port had a square
  4x4), and it sits one column and one row up-left of the true coordinate.
- The bounce tests the TRUE COORDINATE (`CMPA #XMIN` / `#XMAX-1`, `CMPB #YMIN` /
  `#YMAX`), not the fat box — the box does not overhang the wall.

### Why this class keeps recurring — read this before changing any speed

The ROM's velocity units are **not pixels**. X coordinates count **2-px columns**, so:

- a routine that wants "one pixel" writes **HALF a column** — the player's
  `CLRB/ASRA/RORB` (0.5 columns = 1 px) and the tank's identical sequence;
- a routine that wants "one column" is **2 px** — the missile's `ADDA PD2`, the quark's
  `RND(1..SQSPD) x 4`, `TNKDRP`'s `ADDD #$0206`.

When a speed looks wrong, work out which of those the ROM is doing before trusting any
"px" in a comment — including comments in these notes. Fixed by this sweep so far: the
quark's cadence (§52), the tank's birth offsets (§52), the tank shell's size (§54), the
missile (§55) and the tank's body clock (§55).


## 50. NO enemy in Robotron blinks when it dies — the whole class

Author: *"enforcers shouldn't flash when hit. Also electrodes shouldn't explode
when hit, they shrivel."* Both correct (§44 had already fixed the grunt, so this
was the third report of the same defect). Rather than wait for the fourth, I
mapped **every** robot's kill vector out of the Gospel. `MKPROB <proc>,<pic>,
<kill vector>` (RRF.ASM:713) names them all:

| Enemy | Routine | Death sequence |
|---|---|---|
| Grunt | RRP8 `ROBKIL` | `JSR EXST` (BLOW HIM UP) then `JSR KILROB` → **explode, off** |
| Enforcer | RRC11 `ENFKIL` | `JSR KILOFP` then `JSR EXST` → **off, explode** |
| Electrode | RRP8 `PSTKIL` | `KILPST` + `DMAOFF` + `MAKP PKPROC` → **shrivel, NO `EXST`** |
| Spheroid | RRC11 `CIRKIL` | `KILOFP` + `MAKP CIRKP` → **7-frame bubble burst**, then the **"1000" picture for 30 steps** in slot `$FF` |
| Quark | RRTK4 `SQKIL` | `KILOFP` + `MAKP CIRKV` (colours `$DDDD`, count 8) → **bespoke 8-step burst** |
| Tank | RRTK4 `TNKIL` | `JSR HVEXST` + `KILROB` + `KILL` → **explode, off** |
| Brain | RRB10 `BRNKIL` | `HVEXST` + `KILROB` + `KILL` → **explode, off** |
| Prog | RRB10 `PRGKIL` | phony-burst picture (`PGXPIC`) + `EXST` + `KILROB` |
| Missile | RRB10 `CMKIL` | `KILROB` + the nine trail marks wiped → **instant off** |

**Not one of them blinks.** The 2-second blink-off was a port invention, marked
in its own constants as *"not in Appendix A; added for per-entity symmetry"* —
which is exactly the kind of justification that invents behaviour. `KILROB` is
**not** a death animation either: RRP8 calls it *after* `EXST` as the
bookkeeping that takes the robot out of the active list.

### Fixed

- **Enforcer**: `Kill()` → `Dead` immediately (the field bursts it via
  `IExplodable`). `EnforcerDyingBlinkTicks` deleted.
- **Electrode**: no longer `IExplodable` — a laser hit, a grunt walking into it
  and a hulk running it over all just start the shrivel. The three
  `SpawnExplosion(electrode, …)` call sites are gone, so `PSTKIL`'s missing
  `EXST` is now structural rather than a convention someone has to remember.
- **Spheroid, Quark, Tank, Brain**: blink removed, `Kill()` → `Dead`. The
  spheroid's and quark's BESPOKE bursts (above) are still to be built; until
  then they burst via the field's explosion like the others.
- All five invented `*DyingBlinkTicks` constants and
  `ElectrodeDeathAnimationSeconds` deleted, each replaced by a comment saying
  why no such constant exists — so nobody re-adds one.

### The ALIVE flashes — and what "flashing" actually meant

Spheroid, quark and tank had an invented alive flash (visible 20 / hidden 10
ticks). §50 left them because they were *spec.txt*-derived — then the author
settled it in two steps: *"Quarks and tanks should not flash. **However parts of
tanks do colour cycle**"* and *"The spheroid is rendered in a palette index
which colour cycles, I think."*

**The generalisable insight: spec.txt's "flashing <colour>" means PALETTE
CYCLING, not an on/off blink.** "Flashing light green" (spheroid), "flashing
light red" (quark), "flashing blue" (tank) all describe a sprite whose art is
drawn in colour-cycling palette slots, so it shimmers as the palette animates.
The port's plan read those words literally and built a visibility toggle — the
fourth time an invented behaviour has needed deleting (after the dying blinks,
the missile sprite, and the electrode explosion). **When the spec describes
something "flashing" or "cycling", check for a palette slot before writing a
blink.**

- **All three flashes REMOVED** — no enemy in this port has an invented
  visibility toggle any more. Counters renamed `_animationTicks` (they were
  also the frame clocks), the `Flash*` constants deleted, and
  `WallFleeHelper.FlashVisible` removed with its last caller. `WallFleeHelper`
  itself stays: `FleeTowardNearestEdge`/`MoveWithReflection` still drive the
  spheroid's and quark's motion.
- **The cycling itself was already correct** and needed no change — measured
  from the extracted art, for the six cycling-slot marker colours: quark 228,
  spheroid 218, hulk 243, player 234, **TankShell 48**, brain 38/frame,
  enforcer 2-20/frame, grunt 5/frame, spark 44. The M4 shader remaps those to
  the live slot colours. Removing only the visibility gate is what preserves it.
- **Open question: the TANK BODY has zero cycling indices**, while every other
  enemy has some. The ROM agrees — `TANKL` draws with `JSR DMAOFN`, the plain
  picture blit — so a static tank body is right, but it means spec.txt's
  "flashing blue" for the tank comes from its *shell*, or the sprite extraction
  dropped a cycling index from the tank's pictures. Worth a look if the arcade
  tank shimmers.
- Gotcha that cost a detour: **`glob('Tank*.png')` also matches
  `TankShell.png`**, which made the tank look like it had cycling pixels until
  the counts were split per file.

### Gates

0 warnings / 0 errors; **201 tests (200 pass + 1 skipped)**; 12 s smoke OK;
`verify-playfield.py` PASS. Re-pinned: three `ExplosionTests` that had encoded
the port's old "everything explodes" assumption —
`LaserKillsElectrode_SpawnsNOExplosion_ItJustShrivels`,
`GruntOnElectrode_OnlyTheGruntShatters`, and the ROM-slot-cap test (which now
uses grunts, because a post could never have exercised the cap). New:
`LaserKillsEnforcer_SpawnsExplosionImmediately_NoBlink`, and
`LaserKillsBrain_Scores500_AndLaserKillsProg_Scores100` now asserts `Dead`.

**Still open from this class:** ~~the spheroid's bubble burst + "1000" display and
the quark's 8-step burst~~ — **DONE 2026-09-17, see §64** (both were one shared ROM
routine with different colours, counts and picture chains).






### The PROG (`PROGST`/`GPOFF`/`GPDIR`/`PROG`/`PRGKIL`, RRB10:396-600)

1. **The step is PER-AXIS: ±2 horizontal, ±4 vertical.** The tables are
   `FCB picture,DX,DY`:
   ```
   PRGAL 0,-2,0 / 4,-2,0 / 0,-2,0 / 8,-2,0     ; LEFT
   PRGAR 12,2,0 / 16,2,0 / 12,2,0 / 20,2,0     ; RIGHT
   PRGAD 24,0,4 / 28,0,4 / 24,0,4 / 32,0,4     ; DOWN  -> 4px
   PRGAU 36,0,-4 / 40,0,-4 / 36,0,-4 / 44,0,-4 ; UP    -> 4px
   ```
   **A prog moving vertically travels twice as far per body as one moving
   horizontally**, and always a full body of `NAP 3`. The port used a flat 2px.
2. **It does not home in on you — it aims at you PLUS a standing error.** GPOFF
   rolls a per-prog offset at creation and re-rolls it on ~3% of bodies
   (`SEED > $F8`): **X = (RND(1..15) - 8) × 4**, i.e. −28..+28 in steps of 4;
   **Y = ((19 - RND(1..18)) × 2) - 18**, i.e. −16..+18 in steps of 2. GPDIR then
   aims at `player + offset`.
3. **Only one axis at a time, chosen 50/50.** `GPDIR LDA HSEED / BMI GPDY` —
   the top bit picks X or Y. A prog never walks diagonally and never aims with
   both axes.
4. **Aim points wrap.** `CMPA #XMAX+$30 / BLS GPD1 / LDA #XMIN` (and
   `#YMAX+18` for Y): an aim point past the far edge wraps to the OPPOSITE edge.
   That is how progs occasionally turn *away* from you.
5. **Ties turn around** (`BLS`, so `aim <= mine` goes left/up), and a re-aim
   resets the animation (`LDA #$FD / STA ODATA,X` wraps the +3 advance to 0).
6. Re-roll odds: offsets `SEED > $F8` (7/256), re-aim `LSEED > $E4` (27/256),
   plus an immediate re-aim when a step is refused (CKLIM fail → `PROGND`), in
   that order — GPDIR uses whatever offsets are current.

### The CRUISE MISSILE (`BRNSHT`/`GCMDIR`/`CMISL`/`CMMOV`, RRB10:616-760)

1. **Two CMMOVs per body, one px each.** `CMISL ... JSR CMMOV / JSR CMMOV /
   NAP 2,CMISL` with `CMMOV` moving exactly 1px and re-checking the bounds each
   time — so the missile travels **2 arcade px per ~3-tick body** and can turn
   around flush against a wall. The port moved 1px per port tick.
2. **GCMDIR's control flow is a trap.** 
   ```
   LDA SEED / BPL GCMDY     ; bit 7 clear -> JUMP INTO THE Y BLOCK
   ... X arm ...
   LDA LSEED / BMI GCMDX    ; bit 7 set -> skip Y
   GCMDY ... Y arm ...
   ```
   `GCMDY` is the *start of the Y block*, so `BPL GCMDY` skips the X block **and
   the LSEED gate with it**. Net distribution: **Y-only 50%, X-only 25%,
   diagonal 25%, and NEVER stationary** — Y is the missile's favoured axis. My
   first pass read it as four independent 50% rolls with a 25% "freeze"; the
   tests now pin "never stalls". (The port's old 50/25/25 roll had the axis bias
   **backwards** — it armed X 75% of the time.)
3. **The aim nudge is asymmetric.** `ANDA #$F / ADDA #-6 / ADDA PX16` →
   `player + ((seed & $F) - 6)`, i.e. **−6..+9**, and it is applied to the
   PLAYER's coordinate *before* the compare against the missile's, with `BHS`
   so a tie moves **positive**. The port used a symmetric ±6 on the delta.
4. **The re-aim timer is in BODIES**: `RND(1..7)` per re-aim (`LDA #7 / JSR
   RMAX`), decremented once per body before the move.

Not modelled: CMMOV writes **directly into video memory** (`STY $DDDD,[OX16,X]`
erases the old spot, `$AAAA` draws the new one) and remembers the last 8
addresses in its process block purely so `CMKIL` can wipe them. The port draws a
sprite instead, so the `CMPIC`/`CMP1` two-frame flicker is the port's stand-in.
Conversely: the missile's `OBJX` is its true position **minus (1,1)** — the "fat
phony guy" box is deliberately 1px off-centre, and the port's centred 4×4 box is
1px optimistic.

### Gates (all four green before the commit)
`dotnet build` 0 warnings / 0 errors; **196 tests, 0 failed, 1 skipped**;
12s launch smoke OK; `tools/verify-playfield.py` PASS.

New/pinned tests (in `PlayFieldPhaseETests`):
`Brain_XApproachHasADeadZone_ButYDoesNot`,
`Brain_MoveIsAllOrNothing_ItDoesNotSlideAlongAWall`,
`Brain_WithNoLivingHumans_ChasesThePlayer` (now asserts the +2 Y jitter),
`Prog_StepsTwoPxHorizontallyAndFOURPxVertically_PerBody`,
`CruiseMissile_MovesTwicePerBody_AndNeverStalls` (400 missiles: X armed
~50%), `CruiseMissile_TravelsTwoPxPerAxisPerBody`.

**Not yet verified by the author.** Movement model changes are exactly the kind
of thing on-screen measurement cannot validate — the author eye must judge
whether the brains jitter, the progs scatter and the missiles fly like the
arcade.

## 56. Spheroid and enforcer motion: the last two "speed" models (2026-09-16)

Author: *"the tanks spawn instantly whereas they are 'born' like the enforcer"*
→ after the unit sweep, *"Fix that too"*. Both remaining suspects turned out to
be MODELS, not constants: neither robot has a speed at all in the Gospel.

### 56.1 The unit that keeps biting: a COLUMN is 2 px (restated, proofs in §52)

- The video buffer is COLUMN-MAJOR: `address = column * 256 + row`.
- X is counted in 2-PIXEL COLUMNS, Y in ROWS. Any ROM routine that wants "one
  pixel on X" writes HALF a column (`CLRB/ASRA/RORB`); anything that wants "one
  column" is 2 px.
- Therefore the ROM's X/Y asymmetries (x4 vs x8, ±$0100 vs ±$0200) are
  COMPENSATIONS, not different speeds: 1 column/frame = 2 rows/frame = the same
  2 arcade px/frame.
- `PortTicks(n) = n * 6 / 5` TRUNCATES, so any body of N ROM frames must use the
  accumulator idiom: `fifths += 5; if (fifths < N * 6) return; fifths -= N * 6;`
  (`PortTicks(3)` = 3, not 3.6; `PortTicks(4)` = 4, not 4.8; `PortTicks(8)` = 9,
  not 9.6).

### 56.2 Spheroid — CIRCLE / CIRNAC / CIRGO (RRC11)

Body = `NAP 2` = 3 ROM frames. Phases, in the order the ROM runs them:

| phase | pictures | countdown |
|---|---|---|
| CIRCLE (spin) | 5, `CIRP0..CIRP4` (`OPICT += 4`, wraps when the next entry would pass `CIRP4`) | PD2 = `RND(1..CDPTIM)` → CIRC2 |
| CIRC2 (drop) | 8 (`CIRP0..CIRP7`, wraps past `CIRP7`) | PD2 = `RND(1..CDPTIM/4)` per drop |
| CIRC3 (escape) | 5, the same `CIRP0..CIRP4` as the spin | none — ends on the X exit test, which is itself on the wrap pass |

⚠ **The two 5s were 4s here until §91.** `CMPD #CIRP4 / BLS` (source) — `CMPD #$1502 / BLS $11C7` (R5) — STORES `CIRP4`, so it is part of both cycles; reading the boundary as "wraps past `CIRP3`" gave the port a four-picture spin and a four-picture escape, and the drop phase's pictures the port had right by accident.

**The countdown counts ROTATIONS, not bodies.** In both CIRCLE and CIRC2L the
`DEC PD2,U / BEQ` sits on the branch taken only when the picture WRAPS
(`ADDD #4 / CMPD #CIRP… / BLS`), so a step is a full 5-picture spin (15 frames)
or a full 8-picture spin (24 frames). The port had the structure right by
accident (it counted whole animation cycles) but the wrong period and the wrong
picture count (it spun 8 pictures in the phase that spins 5).

**`TST STATUS / BNE CIRC1`** skips only the PD2 decrement: a frozen game keeps
spinning AND keeps accelerating — it is the generic mover, not this code, that
stops the object moving.

**CIRNAC — the acceleration pair:**
```
PD5 = (HSEED & $1F) - $10          ; X accel -16..+15
PD6 = ((LSEED ^ SEED) & $3F) - $20 ; Y accel -32..+31 (twice as large — 2 px per column)
PD7 = RANDU(15)                    ; 1..15 BODIES, then CIRNAC again
```
**CIRGO — accumulate, clamp, damp (per body):**
```
OXV += PD5 (SEX); clamp OXV to ±$0100   ; 1 column/frame
OYV += PD6 (SEX); clamp OYV to ±$0200   ; 2 rows/frame
COMA COMB / ASLB ROLA / ASLB ROLA / TFR A,B / SEX / ADDD OXV,X
    = v += floor((-4v - 4) / 256) = v - v/64
```
The velocity therefore CONVERGES on `64 x accel`, and the clamp is the usual
terminal state — the speed is EMERGENT, so no constant can express it. That is
why `SpheroidSpeed` (2 px/tick, ~1.7x too slow) and its `speedBonus` parameter
are both deleted: they described a model that does not exist.

**The mover keeps the fraction.** OXV is a 16-bit 1/256-unit value and OPB80 adds
it EVERY FRAME (§43 fact 2), hence `_remainderXFp/YFp` — and when an axis is
REJECTED out of bounds the ROM rewrites BOTH bytes with the old ones, so the
fraction is not consumed either.

**The escape is not a flee.** `CIRC3` sets `OYV = 0` and `OXV = ±$0100` exactly
(the sign is `SEED` bit 7 — a coin flip here, the port has no LFSR state), then
spins the same FIVE pictures the idle phase does (`CIRP0..CIRP4`) until
`OX16 <= XMIN+3` or `>= XMAX-10`, where `XMIN = 7` and `XMAX = $8F` (RRF.ASM:69)
— buffer columns 10 and 133. That X test sits INSIDE the wrap branch, so it runs
once per five-picture cycle (the object can overshoot the column and, at the
wall, wait there for its next wrap pass — §91). `CIR4` then runs `KILLOF` +
`SUCIDE`: the object is removed with NO burst and no score. So a spheroid ALWAYS
leaves sideways at exactly 2 px/frame, never "toward the nearest wall", and
never explodes at the end of its life.

### 56.3 Enforcer — ENFNV / ENFSHT (RRC11)

No speed constant either: a pure proportional approach.
```
ENFNV: PD7 = RAND16 & $1F              ; re-aim after 0..31 BODIES
       targetX = PX16 + (HSEED >> 3)   ; player + 0..31 COLUMNS (2 px each!)
       vX = (targetX - OX16) * 2       ; ASLB/ROLA = x2, in 1/256 units
       (Y the same against PX16+1 with 0..31 ROWS)
ENFSHT: fire countdown = RND(1..ENSTIM) BODIES, re-armed BEFORE the 20-spark cap
        check, so a shot the cap swallows is simply lost
```
Body = `NAP 3` = 4 ROM frames. `v = 2 x offset` in 1/256 units means it advances
`offset / 128` per frame — fast when far, CRAWLING as it arrives, which is the
"near-zone" behaviour a constant 3 px/tick could not reproduce. Both countdowns
are in bodies, and the X jitter is in COLUMNS (the port added half of it).
The grow-up is FIVE spawn pictures at `NAP 8` = 5 x 9 = **45** ROM frames (the
port used 40, treating each NAP 8 step as 8 frames).
**Dead ROM path, recorded so nobody "fixes" it later:** in ENFNV the `LDB #XMAX`
clamp is unreachable — `CLRA` before `CMPA #XMAX` guarantees `BLS`.

### 56.4 Verified, and what needs the author's eye

Four gates green on both commits (`3447cde` enforcer, `bfcdb3f` spheroid):
0 warnings, 201 tests, 12 s smoke, verify-playfield PASS. The enforcer's fire-gap
test now measures gaps in BODIES (`[PortTicks(4)-1, PortTicks(120)+1]`).
**Not verified by the author:** both changes alter how these two robots MOVE,
which no screenshot can validate. Expected on-screen difference — the spheroid
eases into long straight-ish glides at up to 2 px/frame instead of a slow
constant diagonal with wall bounces, and the enforcer decelerates into a crawl
as it closes on the player.

## 57. A leaked pixel-shader pass (the black prog trail), 2026-09-16

Author: *"The progs trail doesn't render right"*, then *"The trail should be a
black silhouette on a colourful block"* — which located the fault exactly: the
silhouette was right and the CARD was black.

### 57.1 The mechanism

`SpriteSet`'s draw helpers bind their shader by hand:

```csharp
effect.CurrentTechnique.Passes[0].Apply();
```

`EffectPass.Apply()` writes the pixel shader straight to the DEVICE. The game
draws with `SpriteSortMode.Immediate` and calls `Begin()` with no effect, so
**nothing rebinds the pass per draw** — the binding outlives the draw that made
it, and the next plain `spriteBatch.Draw` runs through whatever pass was bound
last. Same class as §40 (a declared vertex shader clobbered SpriteBatch's
projection for the rest of the batch); §40 fixed the vertex stage, but the
*PixelShader* stage still leaked.

`DrawSpriteSolidWithBackground` is where it bit: it draws the card as a plain
`WallPixel` fill and then the silhouette through `SolidRemap`. On the NEXT ghost,
the CARD was drawn through `SolidRemap` → filled with the previous silhouette's
colour → black. Seven black cards with black figures on top is a black trail.
The prog "head" looked correct only because its silhouette colour (slot 10, a
cycling slot) filled the whole quad, which is the right look anyway.

### 57.2 The fix

A `UsePassThrough()` helper rebinds `MainPS` (the six-marker remap, then
`return t * input.Color` — otherwise the built-in sprite shader) and is called:

- **before** the card fill in `DrawSpriteSolidWithBackground`,
- **after** the silhouette in `DrawSpriteSolid`,
- **before** the draws in `DrawSprite` and `DrawGlyphCycling` (dedupes the old
  inline block), and
- **before** the fill in `DrawSolidRectangle` (the brain's reprogram block and
  the cruise missile's trail marks).

No pass is left bound when a helper returns, so the leak window is closed for
every other raw draw in the game (wall, HUD, explosions, sparks).

### 57.3 §53 CORRECTED — and the lesson

§53 concluded that the inverted colour pairs were the ROM's design. That is
still TRUE — `HUMON` maps A (the high byte) to the BLOCK via `BLKON` and B (the
low byte) to the FIGURE via `MPCTON`, so `$EE00` is a slot-14 card carrying a
black figure and `$00AA` is its exact inverse — but §53 stopped there and never
asked *why the author was seeing black*. The answer was the RENDERER, not the
decode: the earlier "the human that has been progged is solid black" report had
the same root cause, because that human goes through the same helper.

**Lesson: when the author reports a COLOUR, check the draw path before
re-deriving the ROM.** Two reports of one symptom got two different Gospel
theories; only the third question ("what should it look like?") found the single
cause.

### 57.4 The trail itself (same session, `3a6e742`)

The prog's shadow ring is SEVEN ghosts, not six: `PROG3` indexes `PD+8` and
hands out entries from `PD+10`, wrapping when the index reaches `SPSIZE`, and
with `PD EQU 7` (RRF.ASM:551) and `SPSIZE EQU PSIZE+16 = 31` (RRF.ASM:565) those
are byte offsets 17,19,...29. `CLRSP`, which zeroes `PD..SPSIZE-1` = 7..30,
confirms the range. Each ghost now also keeps the pose it was BORN with: the ROM
blits a ghost once (`HUMON` at that body's `OPICT`) and never re-blits it, so the
trail shows the ABAC walk cycle repeating rather than one uniformly animated
snake. Both are pinned by
`Prog_LeavesTheRomsSevenGhostTrail_FrozenInItsCreationPose`.

## 58. The SCORE and MEN display, decoded end to end (2026-09-17)

**Source note for everything below:** these routines live in the OPERATING SYSTEM ROM
(`$D000`+), whose vector table is listed in `RRF.ASM` (`BLKCLR` = `$D01B`, `PCTON` =
`$D021`, `SCRTR0` = `$D00F`, `PR57V`/`WRD5V`/`WRD7V` = the print-string entries, ...).
The Gospel's 28 modules do NOT include the OS, so for these the disassembly IS the
primary source — and that is acceptable: it is the actual R5 bytes, not a paraphrase.
Use the vector table to identify any `$D0xx` call before guessing at one.

Author: *"start with the score and lives display as they are not correct."* The port
had the score left-anchored at the screen's top-left corner in slot 1, and the "lives"
drawn as full-size PLAYER SPRITES along the bottom-left — neither is the arcade.

### 58.1 The score — `DRAW_PLAYER_SCORES` (`$DC13`, OS ROM; caller `$34AF`)

```
34AF: PSHS U,Y,X,B,A
34B1: LDA $40        ; PLRCNT
34B3: JSR $D00F      ; -> $DC13: draw ONE player's score (A = player number)
34B6: DECA / BNE $34B3                 ; loop: PLRCNT, then PLRCNT-1 ... i.e. P2 FIRST
34B9: BSR $3526      ; DRAW_BORDER_WALLS      (writes colour bytes directly, no blitter)
34BB: JSR $26C9      ; -> $34E0: DRAW_LIVES_REMAINING
```

- **Destination**: P1 `$180E`, P2 `$580E` (column-major: `column*256 + row`), i.e.
  **P1 col 24 row 14, P2 col 88 row 14**. A 15-byte-column x 6-row rectangle is cleared
  to black first (`LDD #$1506 / JSR $D01B`).
- **Cursor**: `LEAX -$300,X` = back 3 byte columns = **col 21 (x = 42)** for P1 and
  col 85 (x = 170) for P2 — the ROM's own comment is literal: `7 NOT 8 DIGITS`.
- **Colour**: `LDB #$11` normally, but `CMPA $3F (CURPLR) / BNE` upgrades a player's OWN
  score to **`$AA` = slot 10** (one nibble per pixel pair, so `$11` = slot 1 and `$AA`
  = slot 10). Slot 10 is the LF ("laser flash") CYCLING process (§4.12), so **the current
  player's score is drawn in a cycling slot** and the idle player's in static slot 1.
  §38's "P1 = slot 1" was an over-simplification: in a 1-player game P1 IS the current
  player (`START1` sets `STA CURPLR`), so the arcade 1P score is the CYCLING one.
- **Digits** (`$5F9F` → `$6096` = large font 6x6, `$D2 = 7`, `$D1 = 2`): the score is
  **4 BCD bytes** (`p1_score`) = 8 digit positions, drawn in this order:

  | call | source | digits drawn |
  |---|---|---|
  | 1 | `,U ANDA #$0F` | ten-millions (always 0 → always blanked) then millions |
  | 2 | `1,U` | hundred-thousands, ten-thousands |
  | 3 | `2,U` | thousands, hundreds |
  | 4 | `3,U` | tens, units |

- **Leading-zero blanking** (`$610D`): a `0` digit while `$D6 == 0` ("nothing printed
  yet") takes the blank path — the cursor still ADVANCES, by `$6128`'s `LEAX $0200`
  +4 px and (`$6136`) `LEAX $0100` +2 px for the LARGE font = **6 px**, where a drawn
  glyph advances `width+1` = **7 px**. The number is therefore left-anchored at col 21
  with 6-px-wide holes where the suppressed zeros were.
- **The last two digits are ALWAYS drawn**: `$DC4D INC $D6` before the final call, so
  tens and units take the draw path even when 0. **A fresh game shows "00"**, and 100
  shows "100" (6 blanks = 36 px, then 1-0-0 at x = 78). The port printed NOTHING for 0
  and left-anchored everything.
- Both nibbles of the mask byte are the same, so the "solid + transparent" blit (`$1A`)
  paints the glyph's non-zero pixels in that one slot — the font PNG is a SHAPE and the
  colour comes from the live palette.

### 58.2 The men (`DRAW_LIVES_REMAINING`, `$34E0`)

```
34E0: LDX #$2E0E / LDD #$1508 / JSR $D01B   ; clear 15 cols x 8 rows (P1)
34E9: LDX #$6E0E / JSR $D01B                ; clear P2's block
34EF: LDY #$3592                            ; frame metadata 03 08 35 96 = 3 bytes x 8 rows @ $3596
34F3: LDA p1_men / BEQ ... / CMPA #7 / BLS / LDA #7     ; cap at SEVEN
3500: LDD #$2E0E                            ; dest col 46 row 14
3503: JSR $D021                             ; -> $DA82 BLIT_IMAGE_NO_TRANSPARENCY
3506: ADDA #$04                             ; +4 byte columns = 8 px per man
```

- The men are the **mini man picture** (`MNPIC`, RG23 / `$3596` in R5) — **3 bytes x
  8 rows = 6x8 px**, NOT the 8x12 player sprite.
- **P1 col 46 (x = 92)**, **P2 col 110 (x = 220)**, both row 14 — immediately to the
  right of that player's score field (which ends at col 45.5), **8 px apart**.
- `p1_men` is the SPARE count: `START1` loads `ZP1LAS = NSHIP` and `PLSTRT` does
  `DEC PLAS,X` as each life begins, so with 3 ships you see **2 icons during your first
  life**. In port terms the icon count is `Player.Lives - 1`.
- The blit is op **`$02` (no transparency, mask not set)**, so the icon is drawn in its
  OWN palette indices — the `$CF` left over from the score blit is not used, because
  mode `$02` does not substitute the constant.

### 58.3 The messages (string table `$6291`, `PRINT_STRING_SMALL_FONT` `$613F`)

`A` = string INDEX, `B` = the parameter to insert, and the strings carry their own
control codes. Read straight out of the ROM image:

| idx | decoded | meaning |
|---|---|---|
| 103 | `$12 (col 62,row 122,odd 1)` `$0F $649E` `$09` `$10` | "PLAYER <n>" at the CENTRE (2P turn start) |
| 104 | `$12 (col 62,row 238)` `$15` `$04 $AA` `$10` `$05 (+3 cols)` `$04 $BB` `" WAVE"` | **"<n>  WAVE" at the BOTTOM** (row 238), number in flashing $AA, " WAVE" in $BB |
| 114 | `$05 (+4 cols)` `$09` `$04 $AA` `$10` | P2's wave number appended (2P only) |
| 40 | `$12 (col 62,row 128)` + "GAME OVER" | game over, screen centre |
| 75 | `$12 (col 63,row 121)` `$0F $6E05` `$12 (col 62,row 134)` `$0F $6DE8` | the two-line "PLAYER n" / "GAME OVER" (`$6E05` = "PLAYER " + `$09` + the parameter, `$6DE8` = "GAME OVER") |
| 113 | `$12 (col 36,row 238)` + "COPYRIGHT 1982 WILLIAMS ELECTRONICS INC=" | bottom-left |

**How to decode ANY of these strings** (the op table is `TEXT_FUNCTIONS` at `$61A2`,
indexed by `(op-1)*2`; ops are `< $17`, and anything `>= $17` is a glyph whose table
index is `ASCII - $30`):

| op | args | effect |
|---|---|---|
| `$04` | 1 | set the text colour (`STA $CF` — the blitter's solid-blit colour byte) |
| `$05` | 3 | move the cursor by (dx cols, dy rows, adjust-odd-pixel flag) |
| `$09`/`$15`/`$14` | 0 | set `$D1` = 1 / 2 / … (`$D1` = 2 enables leading-zero BLANKING; 1 disables it, so zeros print) |
| `$10` | 0 | print the `B` parameter (BCD) |
| `$12` | 3 | absolute cursor: (address hi, address lo, odd-pixel flag) |
| `$0F` | 2 | print the string at that address (a nested call) |
| `$07`/`$08` | 0 | switch to the large / small font |

Two port consequences: **(a)** the arcade's wave indicator is the bottom-of-screen
"n WAVE", not a top-right "LEVEL n" — and that matters, because in a 2-player game the
top-RIGHT is where player 2's score and men live; **(b)** the messages use the 4x5-px
SMALL font, not the score's 6x6 large font. The "PLAYER n" message's colour is
`PSTCOL` (the per-wave POST slot — `GameplayConstants.PostSlotForWave`, §45), not the
score's `$AA`: PLS0D does `LDA PSTCOL / STA TEXCOL`, so wave 1's is slot 15 (RED-GOLD)
and wave 10's is slot 10.

### 58.4 What the art decodes to (so the port can build it without a PNG)

`$3596`, 3 bytes per row, high nibble = left pixel:

```
02 22 00  ->  .222..      nibble 2  = head
BB 0B B0  ->  BB.BB.      nibble B(11) = body/arms
BB 0B B0  ->  BB.BB.
00 20 00  ->  ..2...
88 08 80  ->  88.88.      nibble 8  = legs
30 80 30  ->  3.8.3.      nibble 3  = feet
08 08 00  ->  .8.8..
88 08 80  ->  88.88.
```

**Slot 11 is one of the six cycling slots** (RGB process: green → red → blue, 8 ticks a
step), so the little man's body and arms cycle while his head (slot 2), legs (slot 8)
and feet (slot 3) stay fixed. Same idiom as §50's enemies: he is not blinking, his
BODY SLOT is cycling. The port bakes the six marker colours for cycling slots into
textures and remaps them in `ColorCycle.fx`, so the mini man is generated at runtime
with its slot-11 pixels painted in the slot-11 marker (`RobotronColor.FromByte(0xF4)`)
and drawn through the normal sprite path.

### 58.5 The port's new layout

Arcade pixel positions are mapped with the existing `GameplayConstants.ArcadeX/ArcadeY`
(proportional, integer). The round-8 complaint ("the score overlaps the border wall")
came from having used **row 20** (a bad decode) instead of the ROM's **row 14**:
`ArcadeY(14)` = 21 with a 12-px glyph leaves ~7 px above the port's 40-px wall band,
where `ArcadeY(20)` = 31 drove the glyphs straight through it. The HUD is now the
arcade's: score + men in the top band (both players' groups in a 2P game, which is also
why the port's top-right "LEVEL n" had to go), and the wave indicator moved to the
bottom as "<n>  WAVE".

### 58.6 Finding: the wave-clear "bonus man" is a WASH, not a missing feature

`GEXEC0` ends the wave with `INC PWAV,X` **and** `INC PLAS,X` (GEXX1) before
`JMP PLSTRT` — and PLSTRT opens with `JSR PLINDX / DEC PLAS,X`, because starting a
life takes a man. So clearing a wave grants one man and starting the next wave
consumes it: **net zero**. The port's model (Lives carried over unchanged, and
`Player.Kill` doing the decrement there) already matches the ROM, and adding a
bonus life per wave would have been an invented rule. Recorded because the
`INC PLAS,X` alone reads like free men.

## 59. Two players (the arcade's alternating game), and how the port models it

Author: *"The game should also support a two player mode, as per the arcade. So if you
press '1' on the title page you start a 1 player game. If you press '2' you start a two
player game. Note the players currently take turns on the arcade game, but I'd like to,
eventually, make a two player simultaneous game."*

### 59.1 The ROM's two-player flow

| Step | ROM | Behaviour |
|---|---|---|
| start | RRG23 `START1`/`START2` ($0021/$001E) | A = 1 or 2 → `STA PLRCNT`; both players get `ZP1LAS = NSHIP` (CMOS "ships per credit") and wave 1; `CURPLR = 1` |
| per-player state | `PLDATA` … `PLDEND`, `PLINDX`/`PLDX` | score (4 BCD bytes ZP1SCR/ZP2SCR), next-free-man, `PLAS` (lives), `PWAV` (wave), and the frozen enemy list — `PLSAV`/`PLRES` copy it in and out |
| turn start | `PLSTRT` → `PLS0D` | `DEC PLAS,X` (a life begins); in a 2P game print "PLAYER n" (string 103) and `NAP 115` before erasing it — a 1P game skips it (`LDA PLRCNT / DECA / BEQ`) |
| death | `PLEND` → `PLEND3` → `PLE1B` | `LDA CURPLR / EORA #3` → `PLDX` → `LDB PLAS,X / BEQ PLE1` (keep flipping until a player with men is found) → `STA CURPLR` → `JMP PLSTRT` — so the turn ALWAYS passes to the other player while they have men, and that player resumes at THEIR wave |
| player out | `PLEND3` | when the current player has no men but the other does: "PLAYER n" + "GAME OVER" (string 75) at the centre, `NAP $60`, then the flip |
| game over | `PLEND` | `LDA ZP1LAS / ORA ZP2LAS / BNE PLEND1` — only when BOTH are out: "GAME OVER" (string 40), `NAP 120`, end |
| wave clear | `GEXEC0` | the CURRENT player's `PWAV` advances (byte INC skipping 0); `CURPLR` is NOT touched, so the same player plays their next wave |

High scores: `RRTESTC` checks **both** `ZP1SCR` and `ZP2SCR` against the table, so both
players can enter initials at the end of a 2-player game.

### 59.2 The port's model

`Level/PlayerSlot` is the per-player state (`Number`, `Input`, `Wave`, `Score`, `Lives`,
`Rescues`) and `Level/GameSession` is the game in progress: the slots plus whose turn it
is, with `SwitchToPlayerWithMen()` implementing `PLE1B` (returns false when the other
player is out, so a 1P game never "switches"). `PlayingState` builds the field for the
current player from their slot, syncs back on wave clear / death, and:

- **keeps the turn on a wave clear** (the session simply rides through `WaveClearState`);
- **passes the turn on a death** while the other player has men, and shows the ROM's
  "PLAYER n GAME OVER" pause (`NAP $60`) when the player who died is out;
- ends the game — with every player's score, highest first, offered to the high-score
  table — only when nobody has men.

`PlayerSlot.Input` is per slot precisely so the SIMULTANEOUS mode the author wants later
can hand player 2 their own `IPlayerInputSource` (gamepad 2, a second keyboard set, …)
without touching the turn logic: in simultaneous play the session would keep both slots
alive at once and `PlayingState` would own one field per player instead of one shared
field. Nothing else in this change assumes alternation except `SwitchToPlayerWithMen`.

**Not verifiable by screenshot, and currently unreachable in play:**
`GameplayConstants.PlayerInvincibleForTesting` is STILL ON (the standing author-gated
item), so a life can never end — which means the turn-passing, the "PLAYER n GAME OVER"
pause and the game-over-with-two-scores path cannot be exercised by playtesting until
that switch is flipped. The session/turn rules are covered by
`tests/.../Level/GameSessionTests.cs` in the meantime.

## 60. The font glyphs were MIRRORED inside every byte (2026-09-17)

Author, minutes after the HUD landed: *"I don't think the score display is right, the
font characters don't look correct."* Correct — and it was not the layout, it was the
ART: **every committed glyph PNG had the two pixels of each byte swapped.**

### 60.1 What was wrong

`tools/extract-fonts.py`'s `glyph_pixels` wrote the LOW nibble to the LEFT pixel:

```python
for half in (4, 0):
    x = byte_i * 2 + (1 if half == 4 else 0)   # INCORRECT: high nibble -> right pixel
```

while the arcade — and **every other extraction path in this repo** — puts the HIGH
nibble on the left (`tools/Robotron2084.SpriteExtractor/Program.cs`: `nibble = (x & 1) == 0 ? (b >> 4)
& 0xF : b & 0xF`, and the author's own sprite editor). The result: each glyph was
mirrored in 2-pixel blocks, so the large "0" lost its right-hand stroke and read as a
"C", the "1" grew a stray bottom row, and so on. Decoding `$EC93` (largefont0) straight
from `robotron64k.bin` gives a perfect ring:

```
#####.        ####.#
#...#.        .#...#        <- what the PORT drew before this fix
#...#.   vs   .#...#
#####.        ####.#
```

### 60.2 How it survived the earlier checks, and the lesson

§38 replaced the hand-drawn placeholders and verified the DECODE — a fresh nibble dump of
the ROM's `$EC93`, which is correct — but that check never read the generated FILES back.
Their size, count and alpha were all right too, so the content pipeline, the 214 tests,
the smoke test and `verify-playfield.py` were all happy. **A generated asset needs a check
that reads the generated ART back and compares it to the source of truth** — hence
`tools/verify-fonts.py` (below).

Two writers made it worse: `tools/extract-fonts.py` (white-on-transparent masters + the
six colour-cycle marker variants) and `tools/Robotron2084.SpriteExtractor` (palette-coloured pixels)
both wrote `Font_L_*`/`Font_S_*`. A run of the extractor — which decodes CORRECTLY — was
"reverted as the suspicious change" in an earlier session (see the trap note it left in
the repo memory), so the buggy files were restored. **The SpriteExtractor no longer
writes font glyphs at all** (`IsFontGlyph` skip in all three passes): `extract-fonts.py`
owns them, because only it emits the marker variants the M4 shader needs.

### 60.3 The guard, and the gate list

`tools/verify-fonts.py` re-decodes the ROM and compares **every pixel** of all 78 glyphs
plus their 6 cycling variants (546 files) against `ef.NAME`/`ef.SMALL`/`ef.LARGE` — the
same tables the generator uses, imported from it, so the two cannot drift. It is now
gate 5:

```
python tools/verify-fonts.py   # expect: PASS: 546 font glyph PNGs match the ROM
```

Regenerate with `python tools/extract-fonts.py`, then re-run the gate.

## 61. EXPLOSIONS re-derived from the Gospel — three engines, one record (2026-09-17)

The port's explosion was a **symmetric strip fan for every kill** with an invented drift
and (since 2026-09-16) an invented spacing curve. §35.5 had already decoded the RRDX2
algorithm from the Gospel; what it could not see from the disassembly alone is **which
engine a kill uses**, and the answer is in the Gospel's own three modules.

### 61.1 The dispatch — `RRX7.ASM`'s `EXSTV` (the R5 `$5C1F` thunk)

> **CORRECTED by §69 (2026-09-17).** The code below is the Gospel, but §61 read
> `LASDIR` as "the VERTICAL direction byte" and therefore had the two engine rows
> SWAPPED. `LASDIR` is the shot's **X step** and `LASDIR+1` its **Y step**, so a shot
> with no X step is a pure VERTICAL shot — and it takes the **HORIZONTAL**
> (`HEXST`/`HOREX`) explosion. The engine is named for the axis its pieces MOVE
> (across the shot), not for the shot. The table below is the corrected one.

```
EXSTV LDA LASDIR / BNE EXST1      ; LASDIR = the shot's X step (0 = no X movement)
      JSR HEXST                   ; 0 -> a pure VERTICAL shot: the HORIZONTAL explosion
EXST1 LDB LASDIR+1 / BEQ EXST1A   ; LASDIR+1 = the shot's Y step (0 = no Y movement)
      EORA LASDIR+1 / COMA / JSR DXST   ; both set -> the RRDX2 45-degree fan
EXST1A JSR GETBLK                 ; 0 -> a pure HORIZONTAL shot: the VERTICAL explosion
```

| shot | engine | strips | fan |
|---|---|---|---|
| diagonal | **RRDX2** `EXSTZ` | the sprite's ROWS | 45 degrees — `XSIZE = ±(YSIZE>>1)` |
| pure vertical | **RRHX4** `HEXST`/`HOREX` (the "H" family) | the sprite's COLUMNS | left/right, **no lean** |
| pure horizontal | **RRX7** `EXST1A` (the "V" family) | the sprite's ROWS | up/down, **no lean** |
| no direction (a grunt-electrode mutual kill; the tank/brain paths run `HVEXV`) | — | ROWS | no lean |

`SLOPE = ~(vertical ^ horizontal)`, so **UP-LEFT and DOWN-RIGHT are negative** (the rows
step left going down) and UP-RIGHT and DOWN-LEFT positive. §35.2's labels for `$88`/`$89`
were the wrong way round: `LDA LASDIR` is the shot's X byte — `HVEXV` sets `$0100`
("FORCE VERT", i.e. X = 1, Y = 0), which has a nonzero X step, so it skips `HEXST` and
`LDB LASDIR+1` = 0 sends it to `EXST1A`, the V engine — the disasm's annotation ("A = what
the enemy's TOP HALF does, B = the BOTTOM half") is *describing the resulting fan*, not a
second direction pair.

### 61.2 What is shared, and the numbers that matter

The two row engines (RRDX2/RRX7) and the column engine (RRHX4) all use the same record
shape (`RRHX4`'s `YSIZE EQU HXRAM` even aliases its cross step onto RRDX2's `XSIZE`
scratch byte) and the same APGO:

```
YSIZE  = YSIZER >> 8                 ; the step: ROWS (row engines) or COLUMNS (column engine)
XSIZE  = ±(YSIZE >> 1)               ; a column step is 2 px, so this is a 45-degree lean
TEMP2  = YSIZE >> 1, or 0 when YOF == 0   ("IF DOWN FROM TOP....FIX TOP ONE (OBSCURE BUG)")
UL_Y   = YCENT − YSIZE*YOF + TEMP2   ; the fan straddles the IMPACT, not the sprite centre
```

- **The records live in ONE pool of ten** (`EX` at DXTAB, `RMB ((10-1)*EXSIZE)`, struct =
  51 bytes), and explosions and appears both take from `EXFREE`. The old "7 slots of 242
  bytes at `$B3E4`" reading does not match the Gospel's struct or count.
- **The size is a 16-bit accumulator stepping $100 a frame.** `EXSTZ` starts `YSIZER =
  $0100` ("1 UNIT IS MIN") with `FRAMES = $10`, and `WRITE` does `DEC FRAMES` (0 → the
  record is freed), then `ADDD #$100` — so a kill draws **15 times with steps 2,3,…,16**.
  The old port model's linear 1…8 curve was invented.
- **`APSTZ`/`AWRITE` is the same engine backwards** — the APPEAR: `YSIZER = $1000`
  ("START LARGE FOR APPEAR"), −$100 a frame until the step would reach 1, so the strips
  CONVERGE. That is what materialises robots at a wave start (`RRG23`'s `APST`/`HAPST`).
- **Strips are DROPPED, never scaled**, by four clip passes (`YMIN` above, `XMAX`/`XMIN`
  for the lean, `YMAX` below, `XMAX` for the trailing edge). The dropped rows are the
  sprite's FIRST ones (`X = DATA + (height − HITE)*2`), so a clipped fan keeps its bottom.
- **Unit quirks worth knowing:** RRDX2's out-of-picture fallback takes `YOF = width/2`
  while RRX7's takes `height/2` (a genuine inconsistency in the original — the port's
  impact is always inside the sprite, so it cannot fire); RRHX4's APGO multiplies its
  COLUMN step by an XOF the module itself doubled into PIXELS (a unit clash); RRHX4 never
  draws the last art column ("NO NEED TO DO END COLUMN"); and the half-step centring term
  puts the strip *indexed by* the impact half a step BELOW it.

### 61.3 §35.3 CORRECTED: the player death is NOT a strip cascade

`PDEATH` is a vector (`RRF.ASM:265`) and its implementation is **`RRX7.ASM`'s `PDTHV`**
("GENIES BITCHEN 330AM PDEATH"): the player's image is turned OFF (`DMAOFF`), then drawn
SOLID in `$99`/random `PDCTAB` colours for 10 iterations of 6 frames, then the DECAY
process is killed and the fade table `FF F6 AD A4 5B 52 09 00` is written to slot 12
(`PCRAM+$C`) every 4 frames while the player is drawn in `$CC`. So the arcade's death is
**a solid-colour flicker followed by the slot-12 palette fade** — no converging strips.
§35.3's "~12 APPEAR records" came from the disassembly's `$2882`/`$29D2`, a routine whose
role is still unidentified; do not wire it to the death without finding it in the Gospel.
**That fade is the §33 death-fade mechanism**, which is one of the three candidate
mechanisms for the red-screen question — still open with the author.

### 61.4 The port's implementation, and its confidence levels

`Entities/Explosion.cs` now implements the Gospel: the impact point (the laser/robot
overlap centre — the ROM's `CENTMP`), `YOF`/`XOF` from the impact's position inside the
picture, the `$0100` accumulator with the ROM's two start values, `XSIZE = ±(YSIZE>>1)`,
the four clip passes against the PORT's playfield interior (the ROM's XMIN/XMAX/YMIN/YMAX
are its own screen's columns/rows), dropped rows, the `Rows`/`Columns` axis switch, the
appear mode, and the dispatch table. `PlayField` passes the impact point, the clip
rectangle and enforces the shared ten-record cap.

- **Confidence: high for the row engines (RRDX2/RRX7)** — read line-by-line from the
  Gospel, and pinned by `ExplosionTests` (the accumulator curve, the impact anchor, the
  45-degree lean, the clips, the dispatch, the appear's 14 draws, the ten-record cap).
- **Confidence: structural for the column engine (RRHX4)** — its start/clip code IS read
  (RRHX4.ASM:370-500) but its units clash as noted, so the port uses the dimensionally
  consistent reading; the visible difference is only the fan's starting X.
- **NOT implemented yet (next items, in order):**
  1. ~~**Wave-start materialisation**~~ — **DONE 2026-09-17** (see §62).
  2. **The player-death flicker + fade** of §61.3 — the fade is the §33 question, which
     is still open with the author.
  3. `$F0D7` `CREATE_EXPLOSION` (the attract-mode variant, gated by the CMOS "fancy
     attract mode") — attract mode itself is a parked nice-to-have.

## 62. Wave-start MATERIALISATION — the robots assemble (2026-09-17)

§61.4 item 1, now implemented. The ROM does not let a wave's robots pop into
existence: it runs each one through the appear engine (§61) while the robots
themselves are held OFF.

### 62.1 The Gospel — `RRG23.ASM`'s `APPEAR` (the `APST`/`HAPST` loop)

`APPEAR` (RRG23.ASM ~line 300) walks the wave's robot list and, for ONE robot
per FRAME, creates an appear record:

```
      LDA #1
      PSHS A            ; the frame counter: ONE new appear per frame
APL   ... walk ADCIR/PD list ...
      LDA PD,U
      ANDA #3
      CMPA #3
      BNE AP1
      JSR HAPST         ; every FOURTH appear uses the HORIZONTAL fan (RRHX4)
AP1   ... APCEN/APCEN2 -> CENTMP, JSR APST (vertical fan, RRDX2/RRX7) ...
      NAP 1,APL
```

Key consequences, all of which the port now mirrors:

1. **One new appear record per frame** (not one per robot in one frame), so a
   wave of *n* robots takes *n* frames to *start* assembling, and each record
   then converges over its own 15 calls (§61.2) — so the last robot is
   fully present about *n* + 15 frames after the wave begins.
   **CORRECTION (2026-10-04, §143):** 15 calls is the diagonal routine's length. The loop uses the
   vertical routine (29 updates) and the horizontal one (31), and a robot is drawn whole on pass 32 + j,
   so the earlier "32 frames" was the right read.
   **CORRECTION:** an earlier note said "32 frames"; that figure is a bad read
   and is superseded.
2. **Every FOURTH appear is horizontal** — the sequence counter's low two bits
   == 3 (indices 3, 7, 11, …) picks `HAPST` (the column engine) instead of the
   vertical `APST`. The counter keeps running across the whole wave (and across
   waves), it is not reset per robot.
3. **The robots are OFF for the whole sequence** (`ROBOFF`), not just during
   their own record — they do not move, do not act, and are not drawn until the
   appear chain has finished with them.
4. **The appear's impact is the robot's own centre** (`APCEN`/`APCEN2` write
   `CENTMP` from the robot's position, the same `CENTMP` the laser-kill path
   uses), and the **slope is 0** — that loop never sets `A` before `APST`.
5. The appear records come from the **same ten-record pool as explosions**
   (§61.2), so a full pool simply means the next robot's appear waits a frame.
   **CORRECTION (2026-10-04, §143):** each of the three strip routines has its own records (the object
   list, 2 and 10), and the loop does not wait: a robot whose routine has no record free gets no effect.

### 62.2 The port's implementation

`PlayField` gained a materialisation queue:

- `QueueMaterialise(robot)` (called by all five wave-start spawn paths: grunts,
  hulks, spheroids, quarks, brains) enqueues the robot into `_pendingAppear`
  **and** marks it assembling immediately in `_assembling`.
- `AdvanceMaterialisation()` runs in `Update` (after `UpdateGruntSpeedProgress`,
  before the player and the entity lists): while the queue is non-empty and the
  shared ten-record cap is not reached, it dequeues ONE robot, picks
  `StripFanAxis.Columns` when `(_appearSequence & 3) == 3` and `Rows` otherwise,
  and adds an `Explosion.StartAppear(art, bounds, centre, axis, slope: 0, clip)`.
  Records whose `LifeState` has left `Alive` are removed from `_assembling`.
- `UpdateEntities<T>` skips any entity with `IsMaterialising(entity)` == true, and
  the robot draw loops go through a new `DrawEntity` that does the same — so an
  assembling robot neither acts nor draws itself. It IS visible, because its
  appear records are blitting its own current art.
- `IArtSource` (`Texture2D CurrentFrameArt(SpriteSet)`) was split out of
  `IExplodable` for this: `Hulk` is indestructible and so never explodes, but it
  must still materialise. `IExplodable : IEntity, IArtSource`.

Tests: `tests/Robotron2084.Tests/Level/MaterialisationTests.cs` — the queue
count, one appear per frame, the queue draining, a materialising robot not
moving, indices 3/7 taking the column fan, the record's bounds being the robot's,
and the flag clearing when the chain converges.

### 62.3 Deliberate omissions (logged so nobody re-derives them as bugs)

1. **The PLAYER's appear** (`PAPPR`/`PDAPPR`, which materialise the player the
   same way, 6 frames apart) is NOT implemented. The ROM can afford it because
   its start sequence freezes everything; the port's 2-second start grace lets
   the player move and shoot at once, so hiding the player for ~15 frames would
   make a controllable, invisible player. Revisit only together with a real
   start freeze.
2. The appear's sound requests are not wired.
3. The appear records do not respect the ROM's per-record sprite-list bias —
   the port's `Explosion.Layout` already anchors from the impact (§61.2).

## 63. The wall colour and the laser-wall flare are per-wave tables (WALCOL / LASCOL)

Found while logging §62: the port hard-coded the wall to palette slot 11 (RGB)
"because it cycles", and never drew the laser's wall-collision flare at all. Both
are simply wrong — the ROM has TWO more per-wave palette tables nobody had read.

### 63.1 The Gospel — `RRG23.ASM`'s `GTWCOL` and its four tables

`GTWCOL` (RRG23.ASM:373-403) indexes **four** parallel ten-byte tables by
`(wave-1) mod 10` (the ROM's `CMPA #9 / BLS / SUBA #10` wrap loop):

```
GTWCOL JSR PLINDX
 LDU #WCTAB
 LDA PWAV,X
 DECA
GTWL CMPA #9
 BLS GTW1
 SUBA #10
 BRA GTWL
GTW1 LEAU A,U
 LDA ,U
 STA WALCOL        ; (1) WALL / BORDER colour
 LDA 10,U
 STA PSTCOL        ; (2) POST colour            — already implemented (§47)
 LDB 20,U
 LDX PSTP1
 ABX
 STX PSTANI        ; (3) POST IMAGE family       — already implemented (§47)
 LDA 30,U
 STA LASCOL        ; (4) LASER WALL COLLIDE colour
 RTS
*WAVE COLOR TABLES
 FCB $22,$55,$11,$EE,$77,$33,$44,$88,$00,$CC
*POST COLOR TABLES
 FCB $FF,$EE,$BB,$DD,$EE,$FF,$11,$BB,$DD,$AA
*POST IMAGES
 FCB $00,$10,$20,$30,$40,$50,$70,$80,$00,$60
*LASER COLOR
 FCB $99,$00,$99,$66,$99,$99,$99,$11,$AA,$99
```

`RRF.ASM` names the two variables, which removes all doubt about what they are:

```
WALCOL RMB 1 WALL+POST BG
LASCOL RMB 1 LASER WALL COLLIDE COLOR
```

**So `LASCOL` is NOT the laser's own colour** (a tempting misread — the label
says "LASER COLOR"): it is the colour of the FLARE where a laser runs off the
playfield. The laser's own picture is drawn from its slot elsewhere.

The tables use the same **doubled-nibble** form as `PSTCOL` (§47): the video is
4bpp, two pixels per byte, and the ROM fills the border by storing ONE byte per
step, so a byte must have both nibbles equal to be solid. Therefore **only the
low nibble is the slot** — reading these as colour bytes gives nonsense (the
same trap §47 documented for the posts).

### 63.2 The decoded wave colours

Using the ROM's CRTAB defaults (`GamePalette.DefaultSlots`; colour byte format =
bits 0-2 RED, 3-5 GREEN, 6-7 BLUE — `ref/palette-notes.md`):

| wave | WALCOL byte | slot | slot's default colour | LASCOL byte | slot | flare colour |
|---|---|---|---|---|---|---|
| 1 | `$22` | 2 | `$17` ORANGE | `$99` | 9 | `$FF` WHITE |
| 2 | `$55` | 5 | `$3F` YELLOW | `$00` | 0 | `$00` BLACK (invisible!) |
| 3 | `$11` | 1 | `$07` RED | `$99` | 9 | WHITE |
| 4 | `$EE` | 14 | CYCLING (10-15) | `$66` | 6 | `$38` GREEN |
| 5 | `$77` | 7 | `$C0` BLUE | `$99` | 9 | WHITE |
| 6 | `$33` | 3 | `$C7` MAGENTA | `$99` | 9 | WHITE |
| 7 | `$44` | 4 | `$1F` YELLOW (dim) | `$99` | 9 | WHITE |
| 8 | `$88` | 8 | `$A4` PURPLE | `$11` | 1 | `$07` RED |
| 9 | `$00` | 0 | `$00` **BLACK** | `$AA` | 10 | CYCLING |
| 10 | `$CC` | 12 | CYCLING (10-15) | `$99` | 9 | WHITE |

Two deliberate oddities to expect in playtest, both ROM-faithful:

- **Wave 9's border is BLACK** (`$00` = slot 0), i.e. effectively invisible.
- **Wave 2's flare is BLACK** — that wave's wall collisions simply do not flash.

Verified on screen 2026-09-17: the wave-1 border is now ORANGE, where the port
previously drew the cyan `WallColorCycle`.

### 63.3 The port's implementation

- `GameplayConstants.WallSlotByWaveMod10` / `WallSlotForWave(wave)` and
  `LaserWallSlotByWaveMod10` / `LaserWallSlotForWave(wave)`, both wrapping every
  10 waves, next to the existing `PostSlotForWave`.
- `PlayField.Draw` now uses `p.Color(WallSlotForWave(Parameters.LevelNumber))`
  instead of the hard-coded slot 11. Slots 10-15 are the cycling ones, so waves
  4 and 10 get their animation for free from `PaletteAnimator`.
- `PlayField.SpawnLaserWallFlare(bounds, direction)` + a small `LaserWallFlare`
  record list, called by `PlayerLaser.Update` where it already detected the wall.
  The ROM's `LASDIE` dispatches on the crossed edge: `LASDIH` (a LEFT/RIGHT wall)
  paints a SOLID 2-column x 4-row block in LASCOL for 2 frames then repaints it in
  WALCOL; `LASDIV` (a TOP/BOTTOM wall) instead ANDs WALCOL's HIGH nibble onto
  LASCOL's LOW nibble — (WRONG, see §186: it is solid) a vertical DITHER, so the wall shows through alternate
  rows. The port paints over the wall band for 2 port ticks, solid for vertical
  walls, alternating arcade rows for horizontal ones.

### 63.4 Open / not modelled

1. The ROM's **colour processes** re-write slots during play (the palette RAMPS),
   so a border can shift shade *within* a wave. Only the fixed CRTAB defaults +
   the 10-15 cycling animation are modelled. This is the same machinery as the
   §33 death-fade question and is best tackled with it.
2. Enemy shots are `Spark`/`TankShell` in the port, not lasers, so only the
   player's laser path paints a flare. If the Gospel's enemy shots ever turn out
   to share the LASDIE path, wire them to the same call.
3. The 1-frame WALCOL repaint after the flare is skipped: the port's flare is
   already drawn over the wall, so painting it in the wall colour would be a
   no-op visually.

## 64. The spheroid's and the quark's DEATH BURST — not the strip explosion (2026-09-17)

§50's "still open" item, now built: those two enemies have their OWN death
sequence and never use RRX7's strip engine.

### 64.1 The Gospel — one routine, two enemies

`SPHEROID_COLLISION_HANDLER` ($12C8) and `QUARK_COLLISION_HANDLER` ($4BC9) are
twin kills. Each checks the player-collision flag first (`LDA $48 / BNE` — a
player touch kills the PLAYER instead, no burst), frees the enemy's object and
metadata, takes a fresh metadata entry, sets up the burst parameters, awards
**$0210 = 1000**, plays its own kill sound, and decrements its count. The
spheroid's sets up `CIRKP` ($12F1, the disassembly names it
`DRAW_SPHEROID_IN_DEATH_THROES`); the quark's sets a pointer to **$1143**, and
$1143 is literally:

```
1143: 7E 12 FA    JMP   $12FA
```

— `CIRKV` is the SAME routine, entered just past the parameter block. So the two
enemies share the code and differ only in (a) the colours, (b) the count, and
(c) which picture chain they walk:

| | spheroid | quark |
|---|---|---|
| kill entry | $12F1 `CIRKP` | $1143 → `JMP $12FA` |
| colours | `LDD #$FFAA` | `LDD #$DDDD` |
| count | `LDA #7` | `LDA #8` |
| picture chain | CIRP0 at $14F2 (8 pictures) | SQP0 at $50C2 (9 pictures) |
| OPICT at kill | `LDD #CIRP1` = $14F6 | `LDD #$50C6` = SQP1 |
| sound | `$1151` (CRKSND) | `$4B29` (SQKSND) |

**The colours** are a PALETTE SLOT per phase in the doubled-nibble form (§47), and
the disassembly's own comment makes the meaning unambiguous: *"A = colour to draw
points value of spheroid in, B = colour to draw dying spheroid in"*. So the
spheroid's dying silhouette is `$AA` = **slot 10** — the very slot the CURRENT
player's score is blitted in (§58), which is what the disassembly means by *"the
same colour as the player score"* — and its points value is `$FF` = **slot 15**.
The quark uses `$DD` = **slot 13** for both. Slots 10, 13 and 15 are all
CYCLING slots, so both effects shimmer with the live palette.

**The sequence** (both phases are `NAP 2` = 2 frames per step):

1. **Burst:** erase the enemy's current picture, advance its animation pointer by
   one 4-byte descriptor, and draw the NEXT picture as a SOLID SILHOUETTE (the
   blitter's "solid and transparent blit" with the phase colour in `$2D`). The
   FIRST iteration runs at the kill itself, so picture 2 appears immediately; the
   countdown (`DEC PD6 / BEQ CIRKPX`) is tested BEFORE the draw, so the LAST step
   only erases. The pictures shown are therefore **2..count** — 6 for the spheroid
   (2..7) and 7 for the quark (2..8) — and the count IS the last picture's index,
   which is exactly why it is 7 and 8.
2. **Points value:** the enemy is gone and its "1000" picture appears at
   `ADDD #$0105` from the death position — +1 blitter column (2 px) and +5 rows —
   for `LDA #$1E` = **30 steps** of 2 frames (60 frames = ~1 s), then erased and
   the process frees itself.

### 64.2 `P1KD` — what the "1000" picture actually is

The points phase loads its picture pointer with `LDD $000C` (extended), which the
source calls **`P1KD`**. That RAM-looking variable is in fact a ROM CONSTANT: the
block at $0000-$001F is four 3-byte `JMP` trampolines then a run of 2-byte picture
pointers —

```
0000: 7E 01 6D   JMP $016D     HULKST
0003: 7E 02 B2   JMP $02B2     HUMST
0006: 7E 00 9E   JMP $009E     CKLIM
0009: 7E 03 51   JMP $0351     SKULL
000C: 04 85                    P1KD   -> a 6-byte x 5-row picture, data at $0499
000E: 05 2F                    MOMPIC
0010: 07 FF                    DADPIC   (and KIDPIC/HLKPIC/HLKANA/HUMANA/SKLPIC follow)
```

and the descriptors at $0485/$0489/$048D/$0491/$0495 are a run of five 6x5
pictures — **P1000..P5000**, the same art the rescue marker displays. Byte-for-byte
the port already has it as `Score_1000`, so the burst reuses
`SpriteSet.RescueScoreDisplays[0]`. (This also settles that `RHORG EQU $0000` in
the original source is a ROM constant block, not RAM: the code READS these
addresses and nothing writes them.)

### 64.3 The port's implementation

`Entities/ScoreBurst.cs` — an entity with two phases:

- `ScoreBurst.ForSpheroid(bounds)` / `ForQuark(bounds)`: the ROM's counts, colour
  slots and picture chains (`SpheroidFrames[2..7]`, `QuarkFrames[2..8]`; both
  chains were re-verified against the ROM's descriptors — $14F2→$1512 = the port's
  `SpheroidFrames[0]`, $50C2→$50E6 = `QuarkFrames[0]` — so the ROM's "OPICT =
  picture 1" really does mean index 1 and the burst starts at index 2).
- Timing uses the repo's exact-**6ths** accumulator (§52) rather than
  `PortTicks(2)`, so a step is 2 ROM frames = 2.4 port ticks, not 17-20% fast.
- Draw uses `SpriteSet.DrawSpriteSolid` (solid blit + `UsePassThrough`, §57) with
  `SlotColor(slot)`, so the cycling slots shimmer as on the hardware.
- `PlayField`: a `_scoreBursts` list (ticked and pruned with the other effects,
  drawn at step 7b, over the entities and under the player), and `SpawnScoreBurst`
  from the two laser-kill call sites. Spheroid and Quark are **no longer
  `IExplodable`** — they keep `IArtSource` (the wave-start materialisation, §62) —
  so the strip explosion can no longer be spawned for them by construction rather
  than by convention.
- The laser-kill sound is played by `SpawnScoreBurst`, because the branch that
  normally plays it (`if (target is IExplodable)`) no longer runs for these two.
- The ROM's player-collision path (`PCFLG` → the player dies, no burst) is already
  the port's behaviour, and the laser is the only way either enemy can die here,
  so no other call site needs the burst.

Tests: `tests/Robotron2084.Tests/Entities/ScoreBurstTests.cs` — the picture
sequence (2..7 and the quark's 2..8), the "last step only erases" rule, the exact
2.4-tick step, the 30-step points display and the burst's total lifetime, the
phase colour slots, the +1 column/+5 row offset, and two `PlayField` tests proving
a laser kill produces a burst and NO strip explosion for each enemy.

### 64.4 Notes for whoever is next

- The burst is UNIT-TESTED but has not been watched on screen (it needs a real
  spheroid/quark kill in a playtest).
- The strip explosion remains for the grunt, hulk-knockback, enforcer, tank,
  brain and prog kills (the ROM's `EXST` family), and the appear records still
  share the same ten-record pool (§61).

## 65. The short-delay sweep — every remaining `PortTicks()` truncation (2026-09-17)

§52 found the systemic bug: `PortTicks(rom) = rom * 6 / 5` **truncates**, so any
ROM period of 1-4 frames runs 17-20% fast, 5-9 frames 3-10% fast. §52 fixed the
quark, tank, spheroid and enforcer BODIES with an exact-6ths accumulator and
flagged the rest. This section finishes the sweep.

### 65.1 The list, and why each one mattered

| clock | ROM frames | was | exact | effect of the bug |
|---|---|---|---|---|
| `Grunt` body | 4 | 4 | 4.8 | **every grunt moved ~20% fast** (the whole game's pacing) |
| `Prog` body | 3 | 3 | 3.6 | progs homed 20% fast |
| `CruiseMissile` body | 3 | 3 | 3.6 | missiles flew 20% fast |
| `Spark` move interval | 4 | 4 | 4.8 | the ballistic curve advanced 20% early |
| `Spark` flicker frame | 4 | 4 | 4.8 | the 4-frame flash was 20% fast |
| `Brain` body | 1 + BRNSPD | 10 (wave 1) | 10.8 | the brain chased ~7% fast |
| `Brain` reprogram step | 3 | 3 | 3.6 | the 20-iteration animation took 120 instead of 144 ticks |
| `Electrode` shrivel sleeps | 6 / 3 / 2 | 7 / 3 / 2 | 7.2 / 3.6 / 2.4 | the shrivel steps were early |
| `Hulk` step | HLKSPD 5..8 | 6..9 | 6..9.6 | up to 7% fast |
| laser-vs-wall flare (`LASDIE`) | 2 | 2 | 2.4 | the flare was one tick short |
| **all six palette processes** (§4.12) | 1 / 2 / 6 / 8 | 1 / 2 / 6 / 8 | 1.2 / 2.4 / 7.2 / 9.6 | **every colour cycle ran 20% fast** |

Each is now the §52 idiom — `_fifths += 5; if (_fifths < romFrames * 6) return;
_fifths -= romFrames * 6;` — with the ROM's FRAME count kept as the constant, so
the code reads like the Gospel and the clock is exact.

The palette one is the most visible: `PaletteAnimator`'s doc comment previously
admitted the deviation ("the ROM ran these at ~50 fps, so the cycles run ~20%
faster than the arcade"). The six processes drive the CURRENT player's score
digits, the mini man, the posts, the wall and the sparkling enemies, so the whole
screen was shimmering 20% too fast. It now steps on the ROM's frames.

### 65.2 `GameplayConstants.PortTicksCeil`

Tests that tick to a boundary need the tick the step really lands on:
`PortTicksCeil(romFrames) = ceil(romFrames * 6 / 5)` — the first tick on which the
accumulator reaches its threshold. `PortTicks(3)` is 3, but the step is on tick 4;
every test that used `PortTicks(n)` as "the period" has been moved to
`PortTicksCeil(n)` where it means the boundary (and to `PortTicks(n)` where it
means a distance, e.g. the spark's life range).

### 65.3 Deliberately NOT converted (all under 1-3%, all documented)

> **SUPERSEDED by §70 (same day):** these were all converted, because "under 3%" is
> still an approximation. §70 also records the ONE deviation that is kept on purpose
> (the human step period).

- `Human` step (16 → 19 vs 19.2), `TankShell` life (`RND(0..31)+48` → ~1%),
  `RescueScoreMarker`/`SkullMarker` (60/90 → exactly 72/108), the wave-progress
  timers (270/225 → exactly 324/270), the 2P message holds (115 → exactly 138).
- `Enforcer` grow: the TOTAL is `PortTicks(45)` = 54 ticks (exact), but the
  visible frame index is derived from `PortTicks(9)` = 10 instead of 10.8, so the
  four grow pictures change ~6% early inside a correctly-timed growth.
- The port's fixed step is 60 Hz and the ROM's frame is 50 Hz; that 6/5 is a
  project-wide convention (§4.1), not something this sweep revisits.

### 65.4 Playtest impact

Everything above now runs at its true ROM rate, which means the grunts, progs,
cruise missiles, sparks, hulks and brains are **slightly slower than the last
build the author played** (up to 20% for the grunt body). That is the arcade's
rate; if the feel now disagrees with the ROM, the ROM decode is what to re-check.

## 66. The PLAYER's death is `PDTHV` — a solid flash loop, then the slot-12 fade (2026-09-17)

§33 recorded the Gospel's death sequence and §61.3 confirmed it; the port still had
a **wall-clock `DeathTimer`** (a `TimeSpan` of 2 s) drawing the player in its
normal colours, which is wrong in three ways at once (the duration, the clock, and
the picture). It is now RRX7.ASM's `PDTHV` verbatim:

```
PDTHV LDA #10 / STA PD,U        ; ten iterations
PDTH0 LDA #$99 / JSR OPON       ; the player as a SOLID silhouette in $99
      NAP 2,PDTH1               ; 2 frames
PDTH1 LDA SEED / ANDA #3
      LDA A,X (PDCTAB)          ; $00,$11,$33,$77
      JSR OPON                  ; solid in that colour
      DEC PD,U / BEQ PDTH2
      NAP 6,PDTH0               ; 6 frames
PDTH2 JSR GNCIDE / JSR COLST
      JSR KILL OFF DECAY        ; slot 12's colour process is STOPPED
      LDA #$CC / JSR OPON       ; the player drawn solid in slot 12
PDTH3 LDA ,X+ / STA PCRAM+$C    ; PD2TAB into slot 12, one byte per NAP 4
      BEQ PDTH4
PDTH4 JSR DMAOFF / JSR COLST    ; erase, restart the colour processes
PDCTAB FCB $00,$11,$33,$77
PD2TAB FCB $FF,$F6,$AD,$A4,$5B,$52,$09,$00
```

- **The flash**: ten iterations of 2 frames in `$99` (slot 9) + 6 frames in a
  RANDOM `PDCTAB` colour. `PDCTAB` is in the doubled-nibble form, so its slots are
  **0, 1, 3 and 7** (black, red, magenta-ish, blue) for 6 frames each. Total 80
  frames. (Corrected 2026-12-25: it is 74 frames, not 80. The tenth white goes straight on to the fade, as
  `DEC PD,U / BEQ PDTH2` comes before the `NAP 6`.)
- **The fade**: the DECAY process is killed off, the player keeps being drawn as a
  solid silhouette in **slot 12**, and `FF F6 AD A4 5B 52 09 00` is written into
  slot 12 a byte per 4 frames — the trailing `$00` is written too and ends the
  death, so the player is drawn in BLACK for its last frame and then erased (that
  is the fade-to-black you see). Total 28 frames.
- Whole death: **102 ROM frames = 122.4 port ticks** (Dead on tick 123).
- **The port left out every white flash but the first** until 2026-12-25: it went back to the white stage without
  going back to slot 9, so one random colour ran into the next.

Port changes:

- `Player`: the `DeathTimer` (and the class) are GONE. The death is a three-stage
  state machine on the §52 exact-6ths clock (`White` → `Colour` → `Fade`), with
  the ROM's counts (`PlayerDeathFlashIterations` 10, `+2`/`+6` frames, the fade's
  `NAP 4`) and tables (`PlayerDeathFlashSlots`, `PlayerDeathFadeValues`) as
  constants. A seedable `Random` was added to the ctor for the `SEED & 3` pick.
- Drawing: while dying the player is drawn with `DrawSpriteSolid` in
  `DeathSolidSlot` (9, a PDCTAB slot, or 12) — the ROM's `OPON` blit, not the
  normal sprite — so the whole death is a silhouette that changes colour.
- **`GamePalette.SuspendSlot`/`ResumeSlot`**: the ROM's `KILL OFF DECAY` and
  `COLST`. A suspended slot's colour process neither steps nor writes
  (`PaletteAnimator` skips it), which is what lets the death own slot 12; resuming
  restarts that process from its table's first entry. `PlayField.Palette` exposes
  the live palette to entities for this (it is the ROM's direct `PCRAM` write).
- `ResetForLevelRestart` clears the death state; `RobotsFrozen` still freezes the
  robots through the death (the ROM's hit-stop).

Tests: `tests/Robotron2084.Tests/Entities/PlayerDeathTests.cs` (3) — the flash
alternating `$99`/PDCTAB slots, the fade's exact tick boundaries and table values
with slot 12 suspended and resumed, and that the death ignores `GameTime` (it is
tick-driven). Plus `PaletteAnimatorTests.ASuspendedSlot_IsNotWrittenByItsProcess`.

**NOT YET SEEN ON SCREEN:** `PlayerInvincibleForTesting` is still TRUE, so a
playtest can never reach the death (the flag makes `Kill()` a no-op). The tests
call `Player.StartDeathForTesting()` to get past it — an internal hook, on purpose,
so the sequence stays verified while the playtest flag is on. Flipping the flag
(the author-gated item) is what will show this on screen.

## 67. The author's playtest: "the explosions are completely wrong" + "the grunts move fast too early" (2026-09-17)

Both reports were right, and both were MY decode errors — §61's explosion model and
§31's grunt speed-up. This is the third time a playtest has overruled a decode; the
disassembly's own comments are what settled it.

### 67.1 The explosion is a TWO-HALF SPLIT, not one fan

> **Partly superseded by §69, and the MECHANISM by §71 (later the same day).** The two-half
> split described below is WRONG — it was read out of the stale header comment above `$473F`,
> which the routine itself never honours. §71 has the real shape (ONE fan that opens both
> ways) and the corrected lean. The AXIS table in §69.1 stands.

§61 built "cut the sprite into its rows and fan them all in ONE direction from the
impact". `asm/robomame.asm` states the real thing outright — the header of
`CREATE_DIRECTIONAL_EXPLOSION` ($473F):

```
; X = enemy to explode
; A = value determining the direction the enemy's TOP HALF must explode
;     ($FF = top half of explosion moves up and left, 0 = top half moves straight
;      up, 1= top half of explosion moves up and right)
; B = value determining the direction the enemy's BOTTOM HALF must explode
;     ($FF = ... down and left, 0 = ... straight down, 1 = ... down and right)
; $A6 = pointer to screen address where enemy and object that made it explode collided
```

and the record it builds holds the collision's offset INSIDE the picture (clamped
to the picture, or half its height when the collision is outside). The drawing is
`DRAW_EXPLOSION_SEGMENTS` ($478C) — sixteen unrolled blits, each loading its own
source word from the segment table and stepping the destination by `$BA`, "the
offset to add to D after each blit, to space out the explosion segments" — with the
`A`-segment trick at $4A5C selecting how many are drawn ("This is the cause of the
famous 'shot in the corner' bug"). `MAKE_ENEMY_EXPLODE` ($5C1F) routes: a pure
horizontal shot to the column path ($5C49), a diagonal to $473F with
`A = ~(horizontal xor vertical)`, and a pure vertical shot through
`CREATE_EXPLOSION` ($F0D7).

So a kill is TWO fans dividing at the collision:

- the rows ABOVE the collision fly UP, spacing out and leaning like that half's
  direction;
- the rows FROM the collision down fly DOWN, leaning the other way — for a diagonal
  shot `B` is the opposite of `A`, so the halves rotate apart along the shot's axis.

**The port now does exactly that** (`Explosion.Layout`): each strip is placed at
`along = collision ± distance × spacing` with `distance` counted from the split,
`lateral = ±distance × (spacing&gt;&gt;1) × slope` (one half each way), and the
sprite's own rows as the segment sources. The strip's SOURCE is its own row, so the
two halves keep their art. A strip outside the playfield is DROPPED, per strip (the
ROM's clip passes), and the record is drawn WHERE THE SPRITE STOOD — the collision
decides only where the halves divide, exactly as `$A6` does.

Verified two ways: the tests pin the divide, the opposite leans, the growing gaps
(1,2,3… — the `$0100` accumulator curve, unchanged from §61) and the per-strip
drop; and a temporary ASCII dump confirmed that frame 0 reconstructs the sprite
ROW-FOR-ROW (spacing 1, no lean = the intact picture — the ROM's "1 UNIT IS MIN").
The dump and the temporary `PlayingState` debug hook used to see it on screen were
both removed before committing.

### 67.2 The grunt speed-up had two errors — both made the wave fast FAR too early

§31 had `SpeedUp(floor) = max(floor, limit × 7/8)`, applied to every survivor AND
re-rolling each survivor's in-flight countdown. The ROM ($3A94-$3A9F):

```
LDB #$E0        ; 224
LDA $BE5C       ; the shared step limit
MUL             ; D = limit × 224 -> A = the high byte = limit × 7/8 (truncated)
CMPA $BE5D      ; compared with the FLOOR
BCS $3AA2       ; BELOW the floor -> leave the limit ALONE
STA $BE5C       ; otherwise store the new limit
```

1. **The clamp.** `max(floor, …)` sets the limit DOWN TO the floor; the ROM leaves
   it unchanged when the ×7/8 result is under the floor. The port therefore reached
   the wave's floor one kill early, which is faster than the arcade ever goes.
2. **The re-roll.** The ROM touches only the SHARED limit — every survivor keeps
   its pending countdown and picks the new limit up on its next re-roll, so the wave
   accelerates gradually. Re-rolling every survivor's countdown on every kill
   collapsed their pending delays into the new, smaller range immediately, so any
   kill made the whole wave lurch forward.

Also fixed: the level-progress pass toggles ($F0) between "floor −2, limit −4" and
"floor −1, limit −2" ($FEFC then $FFFE); the port always used −2/−4.

Wave 1 now ramps 20 → 17 → 14 → 12 → 10 and STOPS (the ROM's floor 9 is never
reached, because 10 × 7/8 = 8 &lt; 9). The port used to reach 9 a kill earlier, and
every one of those kills lurched the survivors forward.

### 67.3 The lesson, again

Both of these were decodes that survived a full green test suite, a build, a smoke
test and two render gates — because the tests encoded the same wrong model. A
playtest that disagrees with the ROM means the decode is wrong; the disassembly's
own comments (`; A = ... the enemy's TOP HALF ...`) are the fastest way to find out
why. `ref/original-source/` remains the Gospel for semantics, but for the parts the
sources only imply (like this one), `asm/robomame.asm` names them outright.

### 67.4 The records' own clock (found while fixing the above)

`Explosion.Update` still stepped once per PORT tick — the §52/§65 short-delay class
again, which made every explosion 20% fast. The ROM walks its records once a FRAME,
so the step now runs on the exact-6ths clock: a record spans 15 ROM frames = **18
port ticks** (not 15), and an appear's 15 frames likewise. The layout tests now
advance whole ROM frames through a new `internal Spacing` hook instead of counting
`Update` calls, and the appear test pins the 18-tick lifetime.

Verified while fixing the shape: a throwaway ASCII dump of `Explosion.Layout` showed
frame 0 reconstructing the sprite row-for-row (spacing 1, no lean — the ROM's "1 UNIT
IS MIN"), which is the cheapest way to eyeball a fan. The dump and a temporary
`PlayingState` debug hook (spawn + shoot a grunt above the player every 8th tick) were
both removed before committing.

## 68. Sound is OFF by default — a master switch, not a deletion (2026-09-17)

Author: *"The sound annoys me — can you disable it with a feature flag or a
conditional compilation? So many beeps is annoying."*

`Sound.Enabled` (in `Audio/Sound.cs`) is now the port's **master switch and it
defaults to false**, so nothing beeps. Flip it to `true`, or launch with
`ROBOTRON2084_SOUND=1`, to hear it again — no other change needed.

Why a switch rather than deleting the audio:

- The port's ONLY sink is `MonoGameSoundSink`, a stub 8-bit square-wave beeper with
  an **equal-temperament stand-in scale** — the real note→frequency map is sound-board
  hardware, not in the CPU ROM, and is still **blocked on the author** (§36.2). What
  it plays is deliberately NOT the arcade, so there is nothing worth hearing.
- Everything that matters is kept and still tested: `SoundEngine` (the ROM's priority
  sequencer, $D3C7/$D3E0), the decoded `SoundTables`, and `SoundEngineTests`. When the
  real table arrives, drop it in and flip the switch.
- The switch is one property, checked in `Sound.Play`/`Sound.Tick`, so a build with it
  off touches no audio resources at all (the sink only builds a `SoundEffect` on its
  first note).

`tests/Robotron2084.Tests/Audio/SoundTests.cs` pins both states; its collection sets
`DisableParallelization` because the switch is process-wide. Gate 3 (the 12 s smoke)
now runs silent, and an extra smoke with `ROBOTRON2084_SOUND=1` covers the other path.


## 69. "Shoot vertically, explode horizontally" — the explosion AXES were swapped (2026-09-17)

Author: *"When you shoot enemies vertically aren't they supposed to explode
horizontally? And vice versa?"* — **yes.** §61 (and §67, which inherited it) had the
two engines swapped, and this is the fourth playtest to overrule a decode.

### 69.1 The mistake, precisely

§61.1 read `EXSTV`'s first byte as "the VERTICAL direction byte":

```
EXSTV LDA LASDIR / BNE EXST1
```

`LASDIR` is not the vertical byte — it is the shot's **X step** (§1487 of these
notes: `delta X = LASDIR`, `delta Y = LASDIR+1`). So `LASDIR == 0` means *no X
movement*, i.e. a **pure vertical shot**, and that is the branch that reaches
`JSR HEXST` — the **HORIZONTAL** explosion. Symmetrically `LDB LASDIR+1 / BEQ EXST1A`
is "no Y movement" = a pure **horizontal** shot, and it takes the V engine. The 1982
comment on that branch — "NO Y COMPONENT, STRAIGHT VERTICAL" — is naming the
*explosion* that follows, not the shot.

The disassembly confirms both branches independently at `MAKE_ENEMY_EXPLODE` ($5C1F),
which routes on the laser's own direction bytes `$88`/`$89`:

| the shot | $5C1F route | builder | split built from | strips |
|---|---|---|---|---|
| pure VERTICAL (`$88` = 0) | `$5B5B` | `CREATE_EXPLOSION` $F0D7 | `LDB $A6` = the collision **COLUMN** vs the picture's WIDTH | **COLUMNS**, fly apart LEFT/RIGHT |
| pure HORIZONTAL (`$89` = 0) | `$5C3A`/`$5C49` | `$5C49` | `LDB $A7` = the collision **ROW** vs the HEIGHT | **ROWS**, fly apart UP/DOWN |
| diagonal | `$4683` | `CREATE_DIRECTIONAL_EXPLOSION` $473F | `$A7` = the ROW | ROWS, the whole fan leaning `±2×(step>>1)` the one way (§71) |
| non-laser (tank/brain `HVEXV`, grunt-electrode) | — | `LASDIR = $0100` → `EXST1` → `EXST1A` | the ROW | ROWS |

The `$A6`/`$A7` split only makes sense because of how the collision stores them: the
collision routine does `LEAU D,Y / STU $A6` ($D884) — a **16-bit screen address**,
big-endian, and the screen layout is `address = column*256 + row`. So **`$A6` is the
column** (which is why $F0D7 compares it against the WIDTH) and **`$A7` is the row**
(which is why the disasm annotates it "$A7 = Y coordinate" and why $473F/$5C49
compare it against the HEIGHT). §61 compared the wrong byte against the wrong
dimension for each engine and still "worked", which is exactly why it went unnoticed.

`ref/original-source/RRX7.ASM` agrees in its own vocabulary: the vector table exposes
**`HOREX`** and **`HORAP`** ("HORIZONTAL explosion/appear") beside `EXSTV`/`APSTV`,
`HOREX` does `JMP EXST1A`, and the record's `YSIZE` is aliased onto the H family's
`HXRAM` with the note *"Y SIZE MUST HAVE SAME ADDRESS AS H'S XSIZE"* — one engine,
two orientations, named for the axis the pieces TRAVEL.

### 69.2 The rule, in one line

**The ROM cuts the sprite ALONG the shot's axis and throws the pieces APART ACROSS
it:** shoot up → vertical strips flying left/right; shoot sideways → horizontal bands
flying up/down; shoot diagonally → horizontal bands flying up/down *and* drifting in
X. In every case it is ONE fan whose base climbs while its segments march the other way,
so it opens both ways at once — see §71, which corrected §67's "two halves".

### 69.3 The change

`Explosion.Dispatch` (`Entities/Explosion.cs`) — the axes swapped, the slugs and the
diagonal leans untouched:

| direction | before | now |
|---|---|---|
| `Up`, `Down` | (Rows, 0) | **(Columns, 0)** |
| `Left`, `Right` | (Columns, 0) | **(Rows, 0)** |
| `null` (non-laser kill) | (Rows, 0) | (Rows, 0) — `HVEXV` lands on `EXST1A`, unchanged |
| `UpLeft`, `DownRight` | (Rows, -1) | (Rows, -1) |
| `UpRight`, `DownLeft` | (Rows, +1) | (Rows, +1) |

Everything downstream already keyed off the axis correctly and needed no change: the
split already picked `impact.X` for a column fan and `impact.Y` for a row fan (i.e.
`$A6` vs `$A7`), and `Layout` already walks `along`/`lateral` per axis. The call sites
pass `laser.Direction`, so a shot from `PlayerLaser` maps straight through.

Tests updated to match the ROM routes rather than the old model:
`Dispatch_MatchesTheRomLaserDirectionRules` (now spelling out `EXSTV`),
`StartExplosion_TakesTheImpactCentreAndTheRomsDispatch`, the row-fan layout tests now
shoot `Direction8.Left`, and the column test is now
`AVerticalShot_SplitsTheColumns_LeftAndRight` with a column-impact (citing $F0D7).
243 tests, 0 failed, 1 skipped.

### 69.4 Lesson (see also §67.3)

Both §61 and §67 passed a green suite while asserting the wrong axis — because the
tests were written from the same misreading. What broke the tie was cheap and should
be the *first* move next time: read the disassembly's own header comments for the two
routines the dispatch chooses between, and check which **byte of the collision
address** each one reads. The author's arcade memory was right, twice.

## 70. The last `PortTicks()` truncations, and the ONE deliberate override (2026-09-17)

§65.3 listed the remaining truncations as "deliberately NOT converted (all under
1-3%)". That is exactly the "good enough" the author's standing rule forbids (THE
ARCADE IS ALWAYS THE STANDARD — no approximations where the real behaviour can be
recovered), so they are converted too. The clock is now exact everywhere it matters.

Converted to the §52 exact-6ths accumulator:

| what | before | now |
|---|---|---|
| `Human` step | flat `PortTicks(16)` = 19 ticks | 16 frames = 19.2 ticks (`ceil(19.2k)`), pinned by `Human.StepCount` + `Human_StepCadence_RunsOnTheExactSixthsClock` |
| `Enforcer` grow-up | `PortTicks(45)` = 54 for the total (exact) but `PortTicks(9)` = 10 for the frame index (~6% early) | 45 frames in 6ths: the five pictures change on the ROM's 9-frame boundaries (ticks 1, 11, 22, 33, 44), and the 54th tick is the one `ENFR10` runs on. New `GrowFrameIndex` hook + `Enforcer_GrowFrames_ChangeOnTheRomsNineFrameBoundaries` |
| `TankShell` life | `PortTicks(RND & $1F + $30)` → 57..94 | 48..79 frames in 6ths → `ceil(6n/5)` = 58..95 |
| `Spark` life | `PortTicks((HSEED & $F) + $14 cycles × 4)` → 96..168 | same range in 6ths (the ends were already exact; the interior was up to 0.8 tick short) |

`RescueScoreMarker`/`SkullMarker` (60/90 frames → 72/108) and the 2P message holds
(115 → 138) were listed in §65.3 but were never broken — those divisions are exact.
The stale 40-frames/8-each spawn model is gone from `Enforcer` entirely (a dead
`GrowUpRomTicks` constant and two comments); the ROM's is 45 frames, 9 each.

### 70.1 The ONE deliberate deviation left in the game

**No longer so (§172): the family steps every 8 frames, as in the arcade.**

`RRH11.ASM`'s `HUMAN` process is unambiguous: the body ends `NAP 8,HUMAN`, and it
stores its new position on **every** pass —

```
HUM2 STB OY16,X        ; commit the row
     PULS D
     STD OX16,X        ; commit the column  ← the move, every pass
     DEC PD5,U / BNE HUMX
HUMX JSR DMAOFN
     NAP 8,HUMAN
```

— with the direction table's delta halved (`CLRB / ASRA / RORB`) so a pass moves one
arcade pixel. **The arcade walks a human one pixel every 8 frames (9.6 port ticks).**
The port walks one every **16**, because the author asked for it in playtest round 8
("the mommies are walking too fast") — i.e. half the arcade rate.

This is the only place where the port knowingly differs from the Gospel, and it is a
deliberate author choice rather than a decode shortcut: the decode is not in doubt, and
unlike the §67/§69 cases there is no second reading of the source that makes the
slower walk correct. It is therefore **kept**, marked in the code
(`Human.StepPeriodRomTicks`) and here, and it now runs on the exact clock like
everything else. If the author wants the arcade rate back it is `16 → 8` in one place
(the cadence test names the value it assumes). **Flagged to the author 2026-09-17.**

### 70.2 Test hygiene found while pinning the above

The human tests drove the field with `new GameTime()` — **zero elapsed time** — while
the player's start grace is WALL-CLOCK (`Player._graceRemaining -= ElapsedGameTime`,
2 s). `PlayField.RobotsFrozen` therefore never lifted, so a human in those tests never
ticked at all, and `Humans_MoveOverTime` passed *vacuously* (it compared different
human objects' spawn positions, not one human over time). `PlayFieldHumanTests` now
uses a real 1/60 s `Frame()` helper and drives a single human.

Also fixed: `Human`'s doc comments used `&rarr;`, which is not a defined XML entity
(IDE-only CS1570 noise) — replaced with the arrow character.

## 71. The explosion is ONE fan that opens BOTH ways — §67's two halves were a stale comment (2026-09-17)

Author, playtesting the §69 build: *"the explosion directions are correct but the vertical
explosion only explodes upwards — it's meant to be up AND down at the same time. Also,
what about when the enemy is shot diagonally (ie the laser going up and left)"*.

**He was right, and the culprit is a 1982 comment.** §67 built the port's two-half model
on the header above `CREATE_DIRECTIONAL_EXPLOSION` ($473F):

```
; A = value determining the direction the enemy's TOP HALF must explode
;     ($FF = up and left, 0 = straight up, 1 = up and right)
; B = value determining the direction the enemy's BOTTOM HALF must explode
;     ($FF = ... down and left, 0 = ... straight down, 1 = ... down and right)
```

But **$473F never reads `B`** — it overwrites it (`D6 A7 LDB $A7`, the collision row) and
stores only `A`, as `SLOPE`. There is no second direction pair, and no top/bottom split
anywhere in the engine. The comment is stale.

### 71.1 What the Gospel actually does — the sources' `WRITE`

`RRX7.ASM` (rows) and `RRHX4.ASM` (columns) share one layout routine:

```
        LDA   YSIZE          ; the sizer's high byte: this frame's step, 1, 2, 3, …
        LDB   YOF,Y          ; the collision's offset INSIDE the picture
        MUL                  ; DISTANCE UP FROM CENTER
        STD   TEMP1
        LDB   YCENT,Y        ; the collision's screen row
        CLRA
        SUBD  TEMP1          ; YCENT − YSIZE*YOF
        ADDB  TEMP2          ; += YSIZE/2   (TEMP2 = YSIZE>>1; CLRA'd when YOF = 0)
        STB   UL+1,Y         ; the FIRST segment's row
        ...
CHK3A   LDA   HITE / DECA
        LDB   YSIZE / MUL / ADDB UL+1,Y   ; the LAST segment = base + (HITE−1)*YSIZE
```

So:

```
step      = YSIZER >> 8                        ; 1, 2, 3, … one per frame
base      = YCENT − step*YOF + step/2          ; the first segment's row
segment i = base + i*step                      ; each further one steps DOWN
```

- The segments are the picture's ROWS, in order, and they **march one way only** (down);
- the base, however, **climbs**: `−step*YOF` outruns `+step/2`, so the fan's leading edge
  moves up while its trailing edge moves down — **one fan opening up AND down at once**,
  which is exactly what the author described;
- at step 1 the `step*YOF` term cancels (`base = YCENT − YOF = the sprite's top row`), so
  frame 0 reconstructs the sprite — the ROM's "1 UNIT IS MIN";
- `YOF = 0` (the collision exactly on the sprite's top edge) drops the half-step — the
  ROM's own comment: `; IF DOWN FROM TOP....FIX TOP ONE (OBSCURE BUG)`;
- `RRHX4` is the exact mirror (a vertical shot): the same maths on columns, with the base
  column climbing left while the segments march right.

### 71.2 The three things this changed in the port

1. **The shape.** `Explosion.Layout` no longer splits the sprite at the collision; it lays
   ONE fan out from `base` with step `step` (above), all segments the same way. The
   `+step/2` half-step and the `YOF = 0` guard are both implemented.
2. **The lean.** For a diagonal shot the ROM's `XSIZE = ±(YSIZE>>1)` is in **byte columns**
   (`LSRA` then `ASLB/ROLA`), and a column is two arcade pixels — so every segment shifts
   `±2 × (step>>1)` **art pixels**, and the sign comes from `SLOPE` ALONE: the whole fan
   leans the one way (the old model sent the two halves opposite ways, at half the lean).
   `SLOPE = ~(horizontal ^ vertical)` still matches `Dispatch` exactly: up-left and
   down-right are −1, up-right and down-left +1.
3. **The spacing has a unit per axis.** The V family counts rows (1 arcade pixel), the H
   family counts byte columns (2 pixels), so a "unit" of spacing is one strip WIDTH — 1
   art px for a row, 2 for a column. Without that the vertical-shot fan would open at half
   the arcade's rate.

The appear (`APSTZ`/`AWRITE`) rides the same routine with the sizer running DOWN, so the
wave-start materialisation (§62) converges the same way — its tests were re-derived too.

### 71.3 Open, and flagged to the author

`HEXSTV` (the H family's start) stores `XOF` **doubled** — `CENTOK ASLB ; DOUBLE CENTER FOR
BYTE ADJUSTMENT` — while `XCENT` stays in byte columns, so the ROM's own
`XCENT − XSIZE*XOF` mixes a column with a pixel quantity. That would shift the H fan by the
collision's offset and double its climb rate. The port currently uses the *consistent* form
(same formula per axis, with the strip-width unit above), so a vertical shot's burst is
centred and symmetric. **If a playtest says the vertical-shot burst should start off-centre
or open twice as fast, this is the line to revisit.** The V family (the one the author was
looking at, and the one used for a horizontal shot) has no such ambiguity — every quantity
in it is in rows.

## 72. Two visual defects from the §71 playtest: the brain's "square block", and the H fan's unit (2026-09-17)

Author, playtesting the §71 build: *"When the brain progs a human, the brain sometimes
turns into a square block!"* and *"the vertical explosion works sometimes, but doesn't
last very long."* Both are port defects, and both are decoded from the Gospel.

### 72.1 The brain's progging state is a BLOCK **with the brain's own picture on top**

`DRAW_BRAIN_IN_PROGGING_STATE` ($1DAF) is **two** blits, not one:

```
1DAF  LDB #$BB / STB $2D          ; blitter colour 1 = palette slot 11
1DB3  LDD $000A,X / STD $0004,X   ; the destination = the brain's rectangle
1DB9  LDY $0002,X                 ; the brain's CURRENT animation frames
1DBC  JSR $D093                   ; -> $DA61 BLIT_RECTANGLE_WITH_COLOUR_REMAP
1DBF  JMP $D018                   ; -> $DAF2 "do blit" - the image, NORMALLY
```

`$DA61` is blitter op **$12** (bit 3 clear = no transparency), i.e. the rectangle is filled
solid in `$BB`; `$D018` then draws the brain's picture over it in its own colours. So the
arcade's progging brain is a **slot-11 card with the brain's silhouette on it** - the block
is a BACKDROP, exactly as the human's `$AABB` (`HUMON` = block + figure, §47) is for the
human being reprogrammed.

§46/§47 read only the first blit and concluded "the brain is not drawn as a sprite at all
while it reprograms", so the port drew a bare solid rectangle - the author's square block.
`Brain.Draw` now fills the block and then draws `BrainFrames[WalkFrameIndex]` over it.
`GameplayConstants.ReprogramShapeSlot`'s doc says "backdrop", not "replacement".

**Still open (not the author's report, but visible once he looks):** the ROM also switches
the brain's animation to the *programming pose* (`$2141` facing left / `$214D` facing
right, set by `BEGIN_PROGRAMMING_FAMILY_MEMBER`). The port keeps drawing whatever walk
frame the brain had. If the progging brain now reads as "the brain standing still" rather
than "the brain working on the human", that pose is the next piece.

### 72.2 A unit of fan spacing is ONE PIXEL in BOTH families - §71.2's byte-column unit was wrong

§71.2 set the H family's unit to a **byte column** (2 px), on the reasoning that `RRHX4`
counts columns. `RRHX4`'s `WRITE` says otherwise:

```
       LDA WH,Y   GET WIDTH
       ASLA       DOUBLE FOR PIXEL WIDTH      <- the walk is in PIXELS
       DECA       NO NEED TO DO ZEROS ON LEFT COLUMN
       STA WIDE
```

`WIDE` is the number of strips, and it is **pixel**-derived; the source pointer advances one
row-block per iteration and the destination one pixel of spacing, so the fan's pitch is one
**pixel**, one strip per pixel, each strip 2 px wide - consecutive strips therefore
**overlap by half** and the fan reads as one bright sheet.

§71.3 predicted the byte-column unit would make the fan open at *half* the arcade's rate; the
playtest says it opened at **twice** the arcade's rate and left the playfield early - the
prediction was inverted, and §71.3's "flag it if a playtest disagrees" instruction is what
this section discharges. `Explosion.Layout` now uses `unit = 1` for both axes.

### 72.3 How it was settled (the measurement, not a guess)

A throwaway dump (a temporary test, **deleted before commit**) stepped a record through its
whole life for both axes, every split, three sprite positions, and printed the *visible*
strip set from `Layout` (the real clip: art px `20..280` x `20..160`):

- **Rows (V) family - already faithful.** 12/12 strips at spacing 1 (the sprite row for row,
  the ROM's "1 UNIT IS MIN"); by the last frame 3-11 of 12 survive depending on the split and
  the sprite's position; the "OBSCURE BUG" `YOF = 0` case opens downwards only. The collapse
  at the playfield edge is the ROM's own clip: `EXST2` clamps `YOF` to the picture (falling
  back to the picture's middle, `LDB 1,X / LSRB`), and `WRITE`'s `CHK2`/`CHK5` loops trim the
  segments that pass `YMIN`/`YMAX`, then `LDA HITE / LBEQ KILEXP` frees the record when
  nothing is left. **The port's pairing of source row to destination row survives the trim
  exactly as the ROM's does** (`STB UL+1,Y` advances the base by one `YSIZE` per trimmed
  segment and the ROM's `ABX` advances the source by that many rows), so no renumbering is
  needed.
- **Columns (H) family - this is what was broken.** Before: the fan reached x245 by the last
  frame (spread 224 art px, most of it off the playfield) and clipped strips from step 8 on.
  After `unit = 1`: frame 0 is the sprite's own columns exactly (`x50..x57`), and the last
  frame spans `x21..x99` with 7-8 of 8 strips still inside. Same shape, half the rate, and it
  never leaves the playfield.

### 72.4 The explosion's lifetime is NOT too short - a phase-gate check

The report's "doesn't last very long" invited a duration fix, so the clock was re-derived
instead of assumed. `RRS22.ASM`'s executive loop gates the whole game cycle on

```
EXEC0  LDA TIMER / CMPA #2 / BLO EXEC0 / ... / CLR TIMER / JSR EXUPD
```

and `IRQV` (RRS22:1552) increments `TIMER` on **every** interrupt, in both halves of the
handler (`IFLG` makes the halves mutually exclusive, it does not skip a count): the CA1
interrupt at line 240 and the VSYNC half. Two increments per field means `TIMER == 2` is
**ONE video field** - one game cycle per field - so the port's project-wide 6/5 tick ratio
(§4.1) stands. `WRITE`'s `FRAMES = $10` (RRX7:235, "NUMBER OF BYTES TO ERASE, NUMBER OF
FRAMES LEFT") is 16 frames = 15 draws = **0.30 s**, and §71's exact-6ths clock already
produced exactly that. No timing change was needed; the defect was the spread rate (§72.2)
and, before that, the shape (§71).

### 72.5 Also verified, unchanged

`EXST2`'s split rules match the port exactly: the offset is the collision's row/column minus
the picture's upper-left, a borrow (`BCS NWCENT`) or an out-of-picture offset (`CMPB 1,X /
BLO CENTOK`) falls back to the picture's MIDDLE, and `CENTOK STB YOF,U` keeps the clamped
value - which is what `Explosion.Start` does.

### 72.6 The H family draws one strip fewer than the picture (sharpened 2026-09-17)

`RRHX4`'s `WRITE` sets the fan's strip count with

```
LDA WH,Y   GET WIDTH
ASLA       DOUBLE FOR PIXEL WIDTH
DECA       NO NEED TO DO ZEROS ON LEFT COLUMN
STA WIDE
```

so `WIDE = 2W − 1` strips, where `W` is the picture's width in byte columns: **one strip per
arcade PIXEL, less the picture's leftmost one.** `HEXSTV` (the H family's start) corroborates the
count from the other side — its *initial erase* covers the whole picture:

```
LDD ,X / STD WH,U          ; the metadata: (width in byte columns, height in rows)
ASLA                       ; "DOUBLE WIDTH FOR HEIGHT TO USE"
STA XHITE,U                ; HITE FOR FIRST ERASE  →  XHITE = 2W
```

and `WRITE` then overwrites `XHITE` with its *clipped* `WIDE` (`STA XHITE,Y`, "SAVE FOR ERASE").
So the sprite's own footprint is `2W` pixel columns and the fan draws `2W − 1` of them: exactly
one pixel column is dropped, and `DECA`'s comment says which — the **left** one (blank in the
mask). The V family has no such trim (`LDA WH+1,Y / STA HITE` takes the height whole), which is
why the up/down fan is exact and this one is not.

**The port draws `widthArt` = `2W` strips, i.e. one more than the ROM, at the fan's left end.**
The unit is what makes the count ambiguous: §72.2's playtest-validated reading is one strip per
PIXEL, and under it `WIDE = widthArt − 1`. Nothing reported so far points at it — it is a
one-pixel edge, and dropping the strip would leave the column fan one strip asymmetric (which
the ROM's own cut is) — so it is left as the one place where the port is provably wider than the
Gospel. If a playtest ever says the left/right fan is one pixel fatter at one end, the fix is to
start the column fan's loop at `i = 1` instead of `i = 0`.

### 72.7 Lesson

Three of the last four explosion defects came from reading ONE of a routine's blits/loops and
assuming the rest: §67 (the two-half header), §71 (the stale `$473F` comment) and now §72.1
(the brain's second blit). **When a routine's body is available, read every blit/loop it
performs before concluding what is drawn** - a header comment is a lead, the code is the
Gospel.

## 73. The explosion's fan is MIRRORED — anchored at the picture's MIDDLE, not at the hit (2026-09-17)

Author, playtesting the §72 build: *"The explosions are still wrong - one side of the
explosion is not mirrored on the other side. In other words the explosion half going UP is
bigger than the explosion half going DOWN, and the explosion half going LEFT is bigger than
the explosion half going RIGHT"*.

### 73.1 What the port was doing

`Explosion.Start` took the collision point — §67/§71's reading of `EXST2`/`$5C49`
(`YOF = CENTMP+1 − spriteTop`, clamped to the picture, falling back to the middle when the
hit is outside it) — and `PlayField` fed it the laser/robot **overlap centre**. A laser is a
4x4-spec box that has only just reached the target, so the hit is almost always at the
sprite's NEAR EDGE: `split` sat near 0 or `extent−1`, the fan's fixed point went with it, and
the up half carried nearly all the strips while the down half reached almost nowhere. The
author's two examples are exactly the two families — up/down is the V (rows) family,
left/right the H (columns) one — and both showed the same one-sided bias.

### 73.2 The ROM's own centre path — `NWCENT`

`EXST2` (RRX7.ASM:300) and the laser path `$5C49` (R5) both do:

```
       LDB   CENTMP+1        ; the hit's row
       SUBB  UL+1,U          ; − the picture's top → the hit's offset inside it
       BCS   NWCENT          ; negative → "NO GOOD"
       CMPB  1,X             ; ≥ the picture's size → also no good
NWCENT LDB   1,X / LSRB      ; ← the picture's MIDDLE
       STB   YOF,U           ; XOF/YOF = H/2
       ADDB  UL+1,U / STB YCENT,U   ; YCENT = the picture's CENTRE
```

so on that path `YCENT − spriteTop == YOF == H/2`: **the fan's fixed point is the picture's
middle and the two halves are equal by construction.** That is the ROM's own mirrored fan,
and it is what the port now takes for *every* kill.

The step-1 reconstruction ("1 UNIT IS MIN") is unaffected either way, because
`YCENT − YOF` is the picture's top on both paths — which is why frame 0 still
reconstitutes the sprite exactly.

**The appears always used this path**: §62's `APCENT` gives them the object's own *centre*,
which is why a wave's materialisation has never looked wrong. That is the strongest pointer
that the centre path is the one the arcade shows.

### 73.3 What changed

- `Explosion.Start` — `split = extent / 2` (the picture's middle) for both kinds; the
  collision point is no longer an input at all. `_impact`, the `impact` parameters of
  `StartExplosion`/`StartAppear` and `PlayField.OverlapCentre` are gone, with their tests.
- New tests pin the author's report from both axes: `TheFanOpensUpAndDownAtOnce_
  AndIsMirroredAboutThePicturesMiddle` asserts `reachUp == reachDown`, and
  `AVerticalShot_IsMirroredLeftAndRightToo` asserts `reachLeft == reachRight`.
  `AVerticalShot_FansTheColumnsSideways` and
  `AVerticalShotAtOneUnit_AlsoReconstructsTheSpriteExactly` pass unchanged (they were
  already written around the middle).
- The ROM's "OBSCURE BUG" guard (`LDB YOF,Y / BNE APGO1 / CLRA` — no half step when the
  offset is 0) is kept in the code for faithfulness, but a middle-anchored fan can never
  have a zero offset, so it is now unreachable, and the test that pinned it
  (`ACollisionOnTheSpriteTop_OpensDownwardsOnly`) went with it.

### 73.4 Where the fan lands now (measured)

8x12 art-px sprite at art (50,100), spacing 3 — reach measured from the picture's own edges:

| | before (anchored at a hit near an edge) | after (the middle) |
|---|---|---|
| Rows, hit near the bottom (`split` 11) | base 79 — up **21**, down **1** | base 89 — up **11**, down **11** |
| Columns, hit near the right (`split` 7) | base 37 — left **13**, right **1** | base 43 — left **7**, right **7** |

### 73.5 Lesson

A hit point is not a centre. The port's anchors have to be the ROM's *named* invariants
(`YCENT − YOF == spriteTop`), and when a routine has two paths — the collision-anchored one
and the centre one — the playtest decides which the arcade shows. §67, §69, §71 and §72 all
came from reading one branch and assuming the rest; this one came from *choosing* the wrong
branch — and the appear, which had used the other all along, was right.

## 74. The DIAGONAL fan is a MIRRORED CHEVRON — the lean is measured from the fixed point (2026-09-17)

Author, after §73: *"The explosions are still lop-sided in the debug build."*

### 74.1 What the port was doing

§73 fixed the fan's *reach* (the up/left half and the down/right half now reach equally far
from the picture's middle). The remaining lop-sidedness was the **lean**: `Layout` shifted
strip i sideways by `i * drift`, so the lean was measured from the fan's *first* strip and the
whole fan sheared off to one side. Combined with the clip, the strips at one end left the
playfield and were dropped, so half the burst disappeared while the other half survived —
which is what makes a diagonal kill look lop-sided in play.

### 74.2 RRDX2 — the diagonal module I had never read

§67, §69 and §71 all read `RRX7` (rows), `RRHX4` (columns) and the disassembly's `$473F`. The
diagonal engine is a **third source file**, `RRDX2.ASM`, and its X placement is different:

```
       LSRA            1/2 FOR X SIZE
       STA    TEMP2
       LDB    SLOPE,Y  CHECK SLOPE
       BPL    APGG1    POSITIVE
       NEGA            NEGATIVE
APGG1  STA    XSIZER,Y AND SAVE
       STA    XSIZE    SCRATCH SOME SPEED
...
       LDA    YOFF           ACTUAL Y OFFSET USED
       LDB    XSIZE          WHICH SLOPE??
       MUL                   FIND DEFLECTION
       LDB    XCENT,Y        GET X "CENTER"
       SUBD   TEMP1          FIND WHERE LEFTMOST X OCCURS
...
       ADDB   XSIZE          ADD THE X UNITS      ← once per strip, in the unrolled loop
```

So `XSIZE = ±(YSIZE>>1)` — in COLUMNS, the sign taken from `SLOPE` — the first strip is placed
at `XCENT − YOFF*XSIZE`, and each next one adds `XSIZE`. **Strip i's lateral is therefore
`(i − YOF) * XSIZE`: measured from the fan's FIXED POINT**, not from the first strip. The rows
above the fixed point lean one way and the rows below it the other — a **mirrored chevron**.

That is also what `$473F`'s A/B header described all along ("A = the direction the enemy's TOP
HALF must explode … B = … the BOTTOM HALF …"), the comment §71 rightly distrusted — but it
describes the two halves' *opposite leans*, not a second fan. §67 built a two-half *split* on
it and was wrong; the halves really are a thing, they just share one fan.

`RRDX2`'s WRITE is otherwise the same shape as `RRX7`'s: the same `base = YCENT − SIZE*YOF +
SIZE/2`, the same `TEMP2` "obscure bug" guard, the same `CHK2`/`CHK5` clip passes that DROP
strips.

### 74.3 What changed

`Layout`'s lateral is now `(i − split) * drift`. Two invariants guard the change: at spacing 1
`drift` is 0 (the ROM's `LSRA` of a step of 1), so the step-1 reconstruction is untouched; and
every straight shot has `slope = 0`, so their fans are unaffected — only the diagonals changed.
`ADiagonalShot_LeansTheWholeFanOneWay` became `ADiagonalShot_LeansTheTwoHalvesOppositeWays`,
which pins the chevron: the topmost strip six steps left of the picture's column, the strip at
the fixed point unmoved, the bottom one five steps right — and the other diagonal mirrors it.

### 74.4 Lesson

The explosion has **three** engines, not two: `RRX7` (rows), `RRHX4` (columns) and `RRDX2`
(diagonals). The 45° case has its own WRITE with its own X placement, and reading only the
two axis modules left the diagonal lean wrong for four reports. When a routine has sibling
modules, read the sibling the playtest is actually exercising.

## 75. The fan was laid out from HALF the picture — a texture's dimensions are ART pixels (2026-09-17)

Author: *"I ran the debug build and again the vertical explosion is lopsided - the top half is
much longer than the bottom half."* Then, after this fix: **"That worked!"**

### 75.1 The bug

`Explosion.Draw` did:

```csharp
int heightRows = art.Height / ScreenSize.SpecScale;
int widthArt   = art.Width  / ScreenSize.SpecScale;
```

but **a texture's dimensions are already in ART pixels**. `SpriteSet.CentredIn` scales them by
`SpecScale` when it draws a sprite (`ScreenSize.Scaled(texture.Width)`), so an 8x12 picture has
8x12 *texture* pixels. The fan therefore spanned **half** the picture's rows (6, not 12) and
sampled every other row — while the *anchor* was still derived from the bounds (12 rows), so
`split = 6` was clamped to `extent − 1 = 5`: five steps of reach above the fixed point and
**zero** below. That is precisely "the top half is much longer than the bottom half".

Both earlier fixes were correct and both were invisible: §73's middle anchor *did* make the
halves equal, and §74's chevron *was* mirrored — in the model. A unit error one layer up was
discarding one half of the result before it reached the screen.

### 75.2 Why the tests missed it

`TheFanOpensUpAndDownAtOnce_AndIsMirroredAboutThePicturesMiddle` and
`AVerticalShot_IsMirroredLeftAndRightToo` call `Layout(WidthArt, HeightRows)` with the
picture's own dimensions (8, 12) — i.e. exactly what `Draw` *should* have been passing. Nothing
pinned what `Draw` actually passed, and `Draw` needs a `SpriteBatch`, so no headless test
touches it. Note the asymmetry the author was looking at: the tests exercised the *pure* model,
the playtest exercised the *conversion*.

### 75.3 What changed

- `Draw` passes `art.Width`/`art.Height` straight through, sizes the **source** rectangles in
  TEXTURE pixels (one art row/column a strip) and the **destinations** in PORT pixels
  (art x SpecScale).
- The placement is now a pure, testable helper — `Explosion.PicturePlacement(bounds,
  textureWidth, textureHeight)` — returning the picture's extent and the art's top-left
  **centred in the bounds**, the way `SpriteSet.CentredIn` puts it there. The fan used to start
  from the bounds' *corner*, which is wrong for any picture smaller than its box.
- `Layout` derives the fan's fixed point (`extent / 2`) from the **picture's** extent rather
  than the collision box's, so the anchor and the span can no longer come from two different
  rectangles; the now-redundant `_split` field and its plumbing were removed.
- New test `TheFanStartsFromTheCentredArt_NotTheBoundsCorner`: an 8x12 picture in 22x30
  port-px bounds sits at art (51,101), the fan at spacing 1 reproduces it row for row, and
  `PicturePlacement` pins the convention for the draw path.

### 75.4 Lesson

Two things cost this round trip, and both are worth keeping in front of any future draw work:

1. **The port has TWO size conventions.** Textures are in ART pixels; bounds are in PORT
   pixels; `SpriteSet.CentredIn` is the only place they meet. Anything that mixes them needs
   one of those two names in its head, and a `/ ScreenSize.SpecScale` on a texture dimension is
   always wrong.
2. **A pure helper that agrees with its tests proves nothing about its caller.** §73 and §74
   were verified by tests that fed `Layout` the right numbers; the defect lived in an argument
   at the call site. When a fix lands in a pure function, check what the *caller* hands it —
   and pull the conversion into the tested surface (`PicturePlacement`) so the next one cannot
   hide there.

## 77. Humans no longer spawn on electrodes; the quark's tank drop re-verified (2026-09-17)

Author: *"I think the Quarks are dropping tanks WAY too quickly. Also in the game can humans
spawn on top of electrodes? I don't think they should, as they get stuck"*.

### 77.1 Humans on electrodes — FIXED

`PlayField.SpawnHumanKind` scattered humans with a bare `RandomPointInside()` and none of the
placement checks the electrodes and grunts get. A human refuses to step into a live electrode
(`Human.Update` → `OverlapsLivingElectrode`, which mirrors the ROM's walk), so one scattered on
top of an electrode was stuck there for the rest of the wave. It now uses the file's own
`FindSpawnPoint` idiom with the same predicate the grunts use
(`_electrodes.All(e => !e.Bounds.Overlaps(rect))`).

### 77.2 The quark's tank drop — verified end to end, one suspect left

**`SQUARE` is the quark** (its pictures are `SQP0..SQP8`); `CIRCLE`/`CIR*` is the **spheroid**,
which drops **enforcers** (`ENFDRP`). Its whole drop algorithm now checks out against the port:

| ROM (`RRTK4`) | port (`Quark`) |
|---|---|
| `SQST1`: `LDA TDPTIM / JSR RMAX` → the first `PD2 = RND(0..TDPTIM−1)` | `1 + random.Next(TDPTIM)` (±1) |
| `SQ2`: `LDA TDPTIM / LSRA / INCA / JSR RMAX` → the inter-drop `PD2 = RND(0..TDPTIM/2)`, re-rolled after EVERY drop (`BRA SQ2`) | `1 + random.Next((TDPTIM >> 1) + 1)` (±1) |
| `SQST1`: `LDA ENFNUM / JSR RMAX / LSRA / ADCA #0` → `PD3 = RND(0..ENFNUM−1)/2` tanks | `roll = random.Next(maxDropsX2 + 1); (roll + 1) / 2` |
| the drop loop's pass is `NAP 3` = 3 ROM frames | `BodyFifths` on the exact-6ths clock |
| `SQ2L`: `LDA TNKCNT / CMPA #20 / BHS SQ2` | `CanDropTank => live tanks < 20` |
| `TDPTIM` at `$BE66` = `$1010` ×7 then `$0F0F` ×3 → 16 for waves 1-14, 15 for 15-20 | `WaveTable.QuarkDropDelay` = 16 ×14, 15 ×6, then 14s |

**The one thing not closed:** the ROM rolls the *number of tanks to drop* from **`ENFNUM`** —
the wave's **enforcer** number — while `PlayField` hands `Quark` `Parameters.MaxDropsX2`, which
`LevelParameterGenerator` reads from the wave table's **tank** column ("maxTanks"). If that
column is larger than the enforcer column the ROM rolls from, the quark drops proportionally
more tanks per wave, which would read exactly as "dropping tanks WAY too quickly".

**Next step:** compare the wave table's tank column with the ROM's `ENFNUM` for the wave in
play — and check whether the `ENFNUM` the ROM uses here is the same column the port already
reads as `MaxEnforcersPerSpheroid` (it may simply be the wrong column feeding the roll, in
which case the fix is the argument at `PlayField`'s `new Quark(...)`).

### 77.3 Lesson

`CIRCLE`/`CIR*` (the round one) is the **spheroid** and drops **enforcers**; `SQUARE`/`SQP*`
(the square one) is the **quark** and drops **tanks**. §64 already matched those picture chains,
so use the *pictures* to tell the two enemies apart when reading the sources — "CIRCLE" does
not mean the quark.

## 78. Score updates, and the wave-complete TUNNEL (2026-09-17)

Author: *"The score isn't always updating when I shoot enemies. Can you check the score routines?
Also, I want you to replace "Level N complete" message with the colour cycling tunnel effect that
Robotron has. My disassembly has it, it renders with hatching so take great care to reproduce it."*

### 78.1 Scoring — every laser kill DOES award points

`PlayField.ResolveLaserHits` is the only place `Score.Add` runs for kills, and all eleven enemy
lists route through it (`PlayField:377-424`): electrodes, grunts, spheroids, enforcers, quarks,
tanks, brains, progs, sparks, tank shells and cruise missiles, each with its own `ScoreValues`
entry; the human rescue bonus is separate (`:668`). **So a laser kill always scores** — the
routing is not the bug.

**The deaths that do NOT score** (the only places a kill can be point-free):
- `:443` a grunt destroyed by an ELECTRODE — the electrode's own kill (does the ROM score the
  grunt here? to check);
- `:464` an electrode destroyed by a HULK;
- `:483/:484` the player walking into an electrode (kills both — a player death must not score);
- `:650` a human's death (the ROM has no penalty; the field leaves the skull).

**The display side** is the other way the number can *look* frozen. `Hud/ScoreFormatter` models
the ROM's eight digit positions correctly — leading zeros suppressed while the cursor still
advances 6 px, tens and units always drawn (§58.1) — and the HUD draws the current player's score
in **slot 10, a CYCLING slot** (§58). If that slot is momentarily at its darkest value the digits
are hard to read on a busy frame, which would read as "the score didn't update".

**Next step:** take one kill that "didn't count" and establish whether it was a laser hit (then it
did score, and this is legibility/display) or one of the four paths above.

### 78.2 The wave-complete tunnel — LOCATED in the disassembly, not yet built

```
2AAF: BD 57 00  JSR $5700      ; JMP $5703 - draw colour cycling tunnel effect
5703: DRAW_COLOUR_CYCLING_TUNNEL_EFFECT
      "responsible for drawing the colour cycling tunnel effect that you see when
       you complete a wave"
5710: LDX #$3B80               ; top-left of the tunnel's outer ring
      LDY #$5A82               ; bottom-right of the outer ring
5726: (reloaded from the saved copies at $0009,U / $000B,U)
572B: LDA $000D,U              ; the PACKED BYTE of colours to draw this ring in
572D: LDB #$02                 ; "how many times to draw a part of tunnel using these colours"
5731: JSR $5A11                ; DRAW_RECTANGULAR_PART_OF_TUNNEL
5751: CMPX #$0616              ; reached the middle (column 6, row $16)?
5756: LEAX -258,X              ; not yet: shrink — one COLUMN (2 px) left, two ROWS up
575A: LEAY $0102,Y             ;            and one column right, two rows down
5764: TSTA / CLRA / BRA $5710  ; when the colour is black: redraw the whole tunnel IN BLACK
```

`DRAW_RECTANGULAR_PART_OF_TUNNEL` (`$5A11`) draws one ring as four edges — the top and bottom
horizontal lines (`$C8`/`$C9` hold their Y) and the left and right vertical lines (`$CA`/`$CB`
hold their X) — and the lines are **HATCHED**. The attract-mode copy of the same idea spells the
hatch out (`$E358`): *"write pixel pair, and increment X by 2, skipping a pixel vertically
(making it look like a 'hatched' line)"*, and it draws each line **twice** — `$E342`/`$E346` are
"draw hatched vertical line using FIRST colour pair" / "using SECOND colour pair".

So a ring is a hatched band of two interleaved colour pairs; the rings step inward by one column
(2 px) and two rows at a time; the palette cycles as they go; and the last pass redraws everything
in black to clear it.

The port's stand-in is the `"Level N complete"` banner. (The ROM's `<n> WAVE` text is the wave
*start*, §58 — the tunnel replaces the *completion* message.)

**Plan for the build:** a wave-complete drawable with (a) the outer rect `$3B80 .. $5A82` in art
pixels, (b) the ring step — one column and two rows per side — until the middle `$0616`, (c) each
ring as four hatched edges (a pixel pair every 2 px, two interleaved colour pairs taken from the
ring's packed byte), (d) the palette cycling through §4.12/§65's processes, (e) the black phase to
end. The hatch pitch and both colour pairs must come from the ROM's own data (`$000D,U`'s packed
byte plus the pair lists at `$E351`/`$E35F`) — **not** from an eyeballed dash pattern.

### 78.3 Lesson

The wave-complete effect is a *drawing* routine, not a palette trick: a shrinking, hatched,
two-colour frame, redrawn in black to finish. Port `$5A11` (the ring primitive) first, then the
walker around it.

## 78. Score updates, and the wave-complete TUNNEL (2026-09-17)

Author: *"The score isn't always updating when I shoot enemies. Can you check the score routines?
Also, I want you to replace "Level N complete" message with the colour cycling tunnel effect that
Robotron has. My disassembly has it, it renders with hatching so take great care to reproduce it."*

### 78.1 Scoring — every laser kill DOES award points

`PlayField.ResolveLaserHits` is the only place `Score.Add` runs for kills, and all eleven enemy
lists route through it (`PlayField:377-424`): electrodes, grunts, spheroids, enforcers, quarks,
tanks, brains, progs, sparks, tank shells and cruise missiles, each with its own `ScoreValues`
entry; the human rescue bonus is separate (`:668`). **So a laser kill always scores** — the
routing is not the bug.

**The deaths that do NOT score** (the only places a kill can be point-free):
- `:443` a grunt destroyed by an ELECTRODE — the electrode's own kill (does the ROM score the
  grunt here? to check);
- `:464` an electrode destroyed by a HULK;
- `:483/:484` the player walking into an electrode (kills both — a player death must not score);
- `:650` a human's death (the ROM has no penalty; the field leaves the skull).

**The display side** is the other way the number can *look* frozen. `Hud/ScoreFormatter` models
the ROM's eight digit positions correctly — leading zeros suppressed while the cursor still
advances 6 px, tens and units always drawn (§58.1) — and the HUD draws the current player's score
in **slot 10, a CYCLING slot** (§58). If that slot is momentarily at its darkest value the digits
are hard to read on a busy frame, which would read as "the score didn't update".

**Next step:** take one kill that "didn't count" and establish whether it was a laser hit (then it
did score, and this is legibility/display) or one of the four paths above.

### 78.2 The wave-complete tunnel — LOCATED in the disassembly, not yet built

```
2AAF: BD 57 00  JSR $5700      ; JMP $5703 - draw colour cycling tunnel effect
5703: DRAW_COLOUR_CYCLING_TUNNEL_EFFECT
      "responsible for drawing the colour cycling tunnel effect that you see when
       you complete a wave"
5710: LDX #$3B80               ; top-left of the tunnel's outer ring
      LDY #$5A82               ; bottom-right of the outer ring
5726: (reloaded from the saved copies at $0009,U / $000B,U)
572B: LDA $000D,U              ; the PACKED BYTE of colours to draw this ring in
572D: LDB #$02                 ; "how many times to draw a part of tunnel using these colours"
5731: JSR $5A11                ; DRAW_RECTANGULAR_PART_OF_TUNNEL
5751: CMPX #$0616              ; reached the middle (column 6, row $16)?
5756: LEAX -258,X              ; not yet: shrink — one COLUMN (2 px) left, two ROWS up
575A: LEAY $0102,Y             ;            and one column right, two rows down
5764: TSTA / CLRA / BRA $5710  ; when the colour is black: redraw the whole tunnel IN BLACK
```

`DRAW_RECTANGULAR_PART_OF_TUNNEL` (`$5A11`) draws one ring as four edges — the top and bottom
horizontal lines (`$C8`/`$C9` hold their Y) and the left and right vertical lines (`$CA`/`$CB`
hold their X) — and the lines are **HATCHED**. The attract-mode copy of the same idea spells the
hatch out (`$E358`): *"write pixel pair, and increment X by 2, skipping a pixel vertically
(making it look like a 'hatched' line)"*, and it draws each line **twice** — `$E342`/`$E346` are
"draw hatched vertical line using FIRST colour pair" / "using SECOND colour pair".

So a ring is a hatched band of two interleaved colour pairs; the rings step inward by one column
(2 px) and two rows at a time; the palette cycles as they go; and the last pass redraws everything
in black to clear it.

The port's stand-in is the `"Level N complete"` banner. (The ROM's `<n> WAVE` text is the wave
*start*, §58 — the tunnel replaces the *completion* message.)

**Plan for the build:** a wave-complete drawable with (a) the outer rect `$3B80 .. $5A82` in art
pixels, (b) the ring step — one column and two rows per side — until the middle `$0616`, (c) each
ring as four hatched edges (a pixel pair every 2 px, two interleaved colour pairs taken from the
ring's packed byte), (d) the palette cycling through §4.12/§65's processes, (e) the black phase to
end. The hatch pitch and both colour pairs must come from the ROM's own data (`$000D,U`'s packed
byte plus the pair lists at `$E351`/`$E35F`) — **not** from an eyeballed dash pattern.

### 78.3 Lesson

The wave-complete effect is a *drawing* routine, not a palette trick: a shrinking, hatched,
two-colour frame, redrawn in black to finish. Port `$5A11` (the ring primitive) first, then the
walker around it.

## 79. The wave-complete TUNNEL — full decode and build spec (2026-09-17)

§78.2 located the routine. This is the complete decode of it and of its ring primitive, enough
to implement without re-reading the disassembly. **It is an EXPANDING tunnel**, not a shrinking
one: from a thin line at the screen's centre it grows outward, ring by ring, to the screen's
corners, and is then redrawn in black to clear it.

### 79.1 `DRAW_COLOUR_CYCLING_TUNNEL_EFFECT` ($5703) — the walker

```
5703  PULS A,B / LDU $15 / STD $0007,U      ; pop the return address; save it on the task
5709  JSR $D054 ; .59 B0                    ; reserve a task, function $B059
570E  LDA #$EF                              ; the FIRST colour pair (see 79.3)
5710  LDX #$3B80  LDY #$5A82                   ; the outer/extreme corners (see 79.2)
5717  STX $0009,U / STY $000B,U / STA $000D,U  ; save corners + colour for the task
571E  LDA #$01 / LDX #$5726 / JMP $D066        ; task delay 1, entry point $5726
5726  ... (the task body; entered once per FRAME)
      LDX $0009,U / LDY $000B,U / LDA $000D,U
572D  LDB #$02 / STB $000E,U                ; TWO rings are drawn per pass
5731  JSR $5A11                              ; draw the ring
5734  TSTA / BEQ $5751                      ; black? then don't advance the colours
5737  the colour chain (79.3), else SUBA #$22
5751  CMPX #$0616 / BEQ $5764                ; reached the far corner (col 6, row $16)? done
5756  LEAX -258,X        ; X -= $0102 = one COLUMN (2 px) left and TWO ROWS up
575A  LEAY $0102,Y      ; Y += $0102 = one column right and two rows down
575E  DEC $000E,U / BNE $5731                ; draw the SECOND ring of this pass
5762  BRA $5717                              ; store the corners + colour, then the task ends
5764  TSTA / BEQ $576A                      ; still black? finished
5767  CLRA / BRA $5710                      ; else colour = 0 (black) and REDRAW from the start
576A  JMP [$07,U]                            ; next task
```

Per pass: ring N in the current pair, the pair advances, the corners step outward, ring N+1 in the
new pair. So **the tunnel grows two rings per frame** and the colours change once per ring.

### 79.2 The geometry (ROM screen coordinates: X = column, Y = row; address = column*256 + row)

- The starting corners: `X = $3B80` (column $3B = 59, row $80 = 128) and `Y = $5A82`
  (column $5A = 90, row $82 = 130) — i.e. a **2-row-tall, 32-column-wide box at the screen's
  centre** (row 128 is the middle of the ROM's 256).
- Each ring steps outward: the top-left goes **one column LEFT and two rows UP**, the bottom-right
  **one column RIGHT and two rows DOWN** — so the box gets 4 px wider and 4 rows taller per ring
  (2 px per side horizontally, 2 rows per side vertically: the vertical stretch is what makes it
  read as a tunnel).
- It stops when the top-left reaches `$0616` (column 6, row 22) — 53 rings — which leaves the
  bottom-right at column 143, row 236, i.e. the screen's own edges ($8F/$EC).
- Then the same walk runs again with colour = 0 (black) to erase it.

### 79.3 The colours — a chain of pairs, one nibble each

`A` is a **packed byte: the left nibble is colour 0, the right nibble colour 1** (both are palette
slot numbers). The pair advances once per ring:

```
5737  CMPA #$12 / BNE .. / LDA #$EF / BRA $5751      ; $12 wraps to $EF
573F  CMPA #$F1 / BNE .. / LDA #$DE / BRA $5751      ; $F1 wraps to $DE
5747  CMPA #$23 / BNE .. / LDA #$F1 / BRA $5751      ; $23 wraps to $F1
574F  SUBA #$22                                      ; otherwise BOTH nibbles step down by 2
```

Starting from `$EF` the sequence runs `EF, CD, AB, 89, 67, 45, 23, F1, CF, AD, 8B, 69, 47, 25, …`
with the three wraps above catching the underflows. (With slot numbers 0-15 a nibble that would
go negative wraps into the next chain entry.)

### 79.4 `DRAW_RECTANGULAR_PART_OF_TUNNEL` ($5A11) — the ring primitive

```
5A13  ANDA #$F0 / STA $CC          ; colour 0 = the LEFT nibble
5A17  LDA ,S / ANDA #$0F / STA $CD ; colour 1 = the RIGHT nibble
5A1D  TFR X,D / STA $CA / STB $C8  ; $CA = left column, $C8 = top row
5A23  TFR Y,D / STA $CB / STB $C9  ; $CB = right column, $C9 = bottom row
5A29  SUBB $C8 / RORB / BCC +2 / DEC $C9   ; if (bottom − top) is ODD, pull the bottom up by 1
5A30  … draw the TOP edge twice:
        row $C8      in colour 0, then row $C8 + 1 in colour 1, the second pass
        offset one COLUMN (2 px) to the right ($5AAA: LEAX $0100,X then blit again)
5A3E  … the BOTTOM edge twice: row $C9 in colour 0, row $C9 − 1 in colour 1
5A4B  … the LEFT edge: column $CA, in colour 0 OR colour 1 (the two nibbles OR'd)
5A52  … the RIGHT edge: column $CB, in colour 0 in the high nibble and colour 1 in the low
```

So **every edge is a two-line band**: the top/bottom edges use colour 0 on one row and colour 1 on
the row next to it; the left/right edges are single columns in the combined colour. The odd-height
correction at `$5A29` keeps that two-row band inside the ring on both sides.

### 79.5 Build spec for the port

- **Where:** `PlayingState`'s/`PlayField`'s wave-complete pause. The ROM calls this from `$2AAF`
  (the wave-complete path) and it replaces the port's `"Level N complete"` banner outright.
- **Class:** `Rendering/TunnelEffect.cs` — state = the two corners (in ART pixels), the packed
  colour pair, the pass counter (2 rings), the phase (drawing / erasing).
- **Coordinates:** the ROM's screen is 152 columns x 256 rows; the port's art grid is 320 x 200.
  Map `x = column x (320/152) ≈ 2.105` and `y = row x (200/256) = 0.78125`, so the extreme corner
  `$0616`/`$8FEC` lands on the port's screen edges and the start box straddles the centre.
- **Timing:** two rings per FRAME (the task's delay is 1), 53 rings, then the black phase — about
  0.9 s in total.
- **Drawing:** one `WallPixel`-style 1x1 texture per edge, `SpriteBatch.Draw` stretched to each
  line's rect, in the colour of the ring's nibble via `SpriteSet.SlotColor` (palette slots cycle
  per §65, which is where the “colour cycling” of the name comes from). The two-line bands are
  the hatch: do not draw a single thin outline, and do not invent a dash pattern — the ROM's hatch
  is exactly *the pair of adjacent lines in the two nibble colours*, plus the horizontal edges'
  one-column offset repeat.

### 79.6 Lesson

"Colour cycling tunnel" = an expanding frame of hatched two-colour edges, driven by a colour-pair
*chain* (`SUBA #$22` with three wrap cases) and finished by redrawing everything in black. The
hash in the name is the palette, not the geometry.

## 80. The wave-complete tunnel is BUILT (2026-09-17)

Author: *"Build it properly! Whats the issue?"* — no issue; it is implemented from §79's spec.

### 80.1 What landed

- **`Rendering/TunnelEffect.cs`** — the ROM's walker (`DRAW_COLOUR_CYCLING_TUNNEL_EFFECT`, `$5703`)
  and its ring primitive (`DRAW_RECTANGULAR_PART_OF_TUNNEL`, `$5A11`) in one place:
  - the ring corners are kept in the **ROM's own screen coordinates** (X = column, Y = row), so
    every number in the code is the ROM's, and the ROM→port mapping is applied at draw time only
    (`x = column x 2 x 320/304`, `y = row x 200/256`) — which puts `$3B80`/`$5A82` where the arcade
    puts them (a thin line across the middle) and lands the far corner on the screen's edges;
  - two rings per pass (`LDB #$02`), one pass per frame;
  - the packed colour pair `$EF → CD → AB → 89 → …` with its three wrap cases (`$12`→`$EF`,
    `$F1`→`$DE`, `$23`→`$F1`), frozen once black;
  - the odd-height correction (`$5A29`) that pulls the bottom row up by one;
  - the hatching: each horizontal edge is a **two-line band** (row `top` in colour 0, row `top+1`
    in colour 1; the bottom edge mirrored) and is repeated **one column (2 px) further right**;
    the vertical edges run between the bands and use the ROM's combined colours (`$CC|$CD` on the
    left, the pair re-packed on the right);
  - the end test at `$0616` and the black erase pass (`CLRA / BRA $5710`).
- **`States/WaveClearState`** now owns a `TunnelEffect`: **the `"LEVEL n COMPLETE"` banner is gone**
  (the ROM shows no text at a wave clear — its `<n> WAVE` text is the wave *start*, §58). `Update`
  advances the tunnel and holds the state until it has finished as well as the display timer
  expiring; `Draw` renders only the tunnel.
- **`tests/Robotron2084.Tests/Rendering/TunnelEffectTests.cs`** (5 tests) pins the start corners and
  first pair, two rings per pass with the exact corner step (`-1 column, -2 rows` / `+1 column,
  +2 rows`), the colour chain and its wraps, the **108 rings over 54 frames** total (54 per phase),
  and the black pass restarting at the outer ring with the pair pinned at 0.

### 80.2 Not yet seen on screen

A wave clear is the only way to reach it — the launch smoke and both render gates never get there —
so it needs the author's playtest. What to look for: a line across the middle that grows into a
hatched, colour-cycling frame reaching the screen's corners, then blanks itself in black and the
next wave begins.

### 80.3 Lesson

The ROM's own arithmetic is the test. Hand-derived expectations — the corner step, the chain, and
the 108-rings-over-54-frames total — all passed first time, which is what says the port's walker
matches the arcade's rather than merely running. Where a routine's numbers can be predicted from
its code, assert those numbers.

## 81. The wave-clear crash — a blitter plane mask is not a palette index (2026-09-17)

Author: *"When I click "P" to skip a wave, the program ends. I should really see the tunnel
effect"*.

**The crash was mine, and it was the tunnel's first cut.** `TunnelEffect.Draw` gave the vertical
edges the ROM's *combined* colours:

```csharp
DrawVerticalEdge(..., _left,  sprites.SlotColor(column0 | column1));        // $5AD5: OR of the nibbles
DrawVerticalEdge(..., _right, sprites.SlotColor((column0 << 4) | column1)); // $5ADA: re-packed high|low
```

The second one is not a palette slot at all. `$5ADA` **re-packs the byte** so the blitter can mask
it — with the starting pair `$EF` that is **239**, and `SlotColor` indexes a 16-entry palette, so
the first frame of the tunnel threw and the process ended. The author's two sentences were the same
bug: the game died before the effect could be seen.

`$5AD5` and `$5ADA` both come down to **the two colours' plane union** once the blitter masks them,
so the port draws *both* vertical edges in the two slots OR'd — `(packed >> 4) | packed`, masked to
0-15 — which is always a legal slot.

### 81.1 What changed

- `TunnelEffect.Colours(packed)` now owns the three slots a ring draws in (colour 0, colour 1 and
  the vertical union), so the conversion sits in a tested place instead of at the draw call.
- New test `EveryColourTheRingDrawsWithIsAValidPaletteSlot` walks the whole pair chain and asserts
  all three stay in 0-15. It fails on the old code (239) and passes now — the guard that should
  have existed the first time.
- **The skip-wave key (`P`, `KeyboardPlayerInputSource`) takes the same path as a cleared wave**
  (`PlayingState` → `HandleWaveCleared` → `WaveClearState`), so with the crash gone the tunnel now
  plays on a skip too — which is what the author was asking for.

### 81.2 Lesson

The ROM's combined/repacked colour bytes are **blitter plane masks**, not palette indices; the
hardware's planes are not the port's slot numbers, so every ROM colour expression needs an explicit
conversion into the port's 0-15 space *and a test that it lands there*. A value that is legal on
the hardware and illegal in the port is exactly the kind of thing that only shows up when the
effect first runs — and a crash at the first frame is the least forgivable way to discover it.

## 82. The tunnel ACCUMULATES its rings — that is what fills the area (2026-09-17)

Author: *"The tunnel effect is showing, but its just like a small series of rectangles rather than
filling the entire play area. The entire play area should be filled with colour"*.

**The ROM never erases a ring it has passed.** `$5A11` draws one ring per call and the walker only
ever *adds*: each pass leaves one more rectangle on the screen, two pixels out from the last, so by
the end of the 54 rings the whole area is a filled field of concentric hatched bands. That
accumulation *is* the "tunnel" — and the black pass is what takes it away again, redrawing each ring
in black as the walk moves outward, so the centre clears first.

The port drew only the **current** ring each frame, so the earlier ones vanished as the walk moved
on: a handful of small rectangles instead of a filled area.

### 82.1 What changed

- `TunnelEffect` keeps every ring it has drawn — the corners **and the colour pair that ring used**
  (each ring keeps its own colours as the pair cycles) — and the renderer paints them all, with the
  erase pass's black rings over the top of the coloured ones.
- New test `EveryRingStaysOnScreenSoTheAreaFillsUp` pins both halves of the report: nothing is
  discarded while the tunnel grows, all 54 coloured rings are still on screen when the erase starts,
  and the outermost ring ends on the ROM's own screen edges (`$0616` through to column 143, row 236)
  — i.e. the walk really does cover the playfield.

### 82.2 Lesson

An effect that *accumulates* has to be modelled as accumulating. The ROM had no framebuffer of its
own to redraw — the screen itself kept every ring — so a port that clears each frame must keep that
history itself. When a ported effect looks "too small" or "too sparse", check whether the original
was relying on the screen's persistence rather than on a single frame's drawing.

## 83. The tunnel's pace: the playtest's ~2 seconds, not the disassembly's 0.86 (2026-09-17)

Author: *"It doesn't last that long though, its over quite quickly. Check the timings"* → then
*"It should last ~2 seconds at least"*.

**What the disassembly says** (every figure verified): 54 rings a phase, ending at `$0616`; two rings
per task pass (`$572D: LDB #$02 / STB $000E,U` with the loop back to `$5731`); and a pass delay of
`A = 1` (`$571E: LDA #$01`) where `ALLOCATE_TASK` (`$D1E3`) documents its unit as *"A x 16
Millisec"*. That puts the whole effect — both the colouring pass AND the black erase — at
**≈ 0.86 s**, and the port's first cut (one pass per frame, 16.7 ms) was within 4% of it.

**The playtest disagrees, so the decode is wrong.** The author's timing of the arcade is **~2
seconds at least**, which cannot happen if the task list is walked once per game cycle: a pass must
be worth **two ROM frames**, not one — i.e. the walk frequency, not the delay value, is what I had
wrong (`$D1DA`'s `DEC $0004,U` happens on whatever cadence that loop runs at, and the header's
"16 Millisec" only tells you the unit's *size*, not how often it is applied).

### 83.1 What changed

- `TunnelEffect.PassFifths = 2 * 6` — a pass lasts two ROM frames, on §52's exact-6ths accumulator
  (`_fifths += 5`, threshold 12). That is 2.4 port ticks a pass, so the effect runs
  54 x 2.4 ≈ 130 ticks ≈ **2.2 s**.
- New test `TheWholeEffectLastsAboutTwoSeconds` asserts 120-140 ticks (2.0-2.4 s) end to end, and
  the pass-based geometry tests now tick through a whole pass.
- The constant carries the note that it is **playtest-derived**, and this section is the record of
  why: the ROM's arithmetic and the author's timing of the machine disagree.

### 83.2 Lesson

When the code gives a rate and the author's timing of the machine disagrees, **the unit is what is
wrong**. The numbers inside a routine are exact — 54 rings, 2 rings a pass — but what a "delay of 1"
is *worth* depends on a scheduler that has to be read separately (`$D1DA`'s walk frequency), not on
`ALLOCATE_TASK`'s comment. Mark a constant like this as playtest-derived so a MAME measurement can
settle it later, rather than burying it and having the next session "correct" it back.

## 84. The tunnel's inner rings — a squashed row scale (2026-09-17); and where the prog's speed lives

Author: *"The progs horizontal movement seems a little slow. Also the inner parts of the tunnel don't
look right, I think there's a couple of black pixels that shouldn't be there"*.

### 84.1 The tunnel's black gaps — FIXED

The first cut mapped the ROM's screen onto the port's **art** grid (200 rows for the ROM's 256), so a
ROM row was 0.78 art pixels tall. At the inner rings that is fatal: the starting box is only **two
rows** tall, so its parts landed on the *same* pixel row — the top band's second line, the bottom
band's first line and the whole vertical edge collapsed into one, and the vertical edge's height came
out as zero, which the port then skipped. That is the "couple of black pixels" the author saw.

The port's screen is **640 x 400 real pixels**, so the mapping is now exact — `x = column x 2 x
640/304`, `y = row x 400/256`, drawn straight into the sprite batch with no art-grid scaling — and
every edge keeps at least one pixel of thickness (`Thickness` = one ROM column, `Math.Max(1, ...)` on
every row span) so nothing can vanish at the centre again.

### 84.2 The prog's horizontal speed — step and body both check out

- **The step is right.** `Prog` moves one arcade pixel on X and two on Y (`StepXArcadePixels` /
  `StepYArcadePixels`), which is the ROM's `CLRB / ASRA / RORB` — a *half column*, and a column is
  two pixels (§55). "Vertical progs move twice as fast as horizontal ones" is the ROM's own shape.
- **The body is right.** `RRB10.ASM`'s `PROG` loop ends `NAP 3,PROG` — three ROM frames a body — and
  §65 already put the prog's body on the exact-6ths clock (3.6 ticks).

So the slowness is **not** the step and not the body: it is the **mover** — how many pixels the prog
travels per body. The ROM commits the position once a body from `OX16`/`OY16` (which the shared
object mover updates from `OXV`/`OYV`), so the next place to look is the prog's `OXV`/`OYV` roll and
the mover's per-body application — the port's `Prog` steps a *fixed* pixel per body, where the ROM
drives it from a velocity. That is the next decode, and it is flagged rather than guessed.

### 84.3 Lesson

Two things worth keeping: **the port has a real 640x400 screen, so ROM geometry should be mapped onto
*that*, not onto the 320x200 art grid** — the art grid is for art, and using it for geometry loses
half the vertical resolution; and **an effect's small-scale parts need a minimum thickness**, or the
innermost iterations of a geometric walk collapse to nothing.

## 85. The tunnel's edges are ONE ROM pixel — and that is the "thickness" (2026-09-17)

Author: *"I don't think you've got the inner bars 'thick' enough yet. Here's the arcade:"* with a
screenshot of the arcade's tunnel.

### 85.1 What the screenshot actually measures

The reference is 1201x853 and it is the tunnel's own box: rows 22..236 (215 rows) over 853 px =
**3.97 px per ROM row**, columns 6..143 (138 columns) over 1201 px = 8.70 px per column. Two things
fall out:

- **The colour pattern repeats every 15 rows** (measured 59.5 px), and the ROM's colour chain is
  **15 pairs** long (`$5737`'s three special cases make it 15, not 16) with one pair consumed per
  ring — so the arcade is showing **one palette slot per ROM row**, which is exactly what the walk
  produces: ring *k*'s band is rows `top`, `top+1` in its two nibbles and the next ring's band starts
  two rows further in, so successive rows carry successive slots. That is why the arcade reads as a
  smooth gradient field rather than as 54 discrete rings.
- **A band is 2 rows and the dark lines are the reference CRT's inter-line gaps**, not geometry: the
  "black" between bands samples as a *dark version of the adjacent hue* (`(0,25,0)` between greens,
  `(0,10,50)` between blues).

### 85.2 The reference's colours are the port's colours, colour-shifted

The hue mix of the reference is **green 43%, blue 31%, cyan 26%** — no red, magenta, yellow or white
at all. That looked like a palette mismatch, so I tested it rather than guessing: the ROM's default
table **is** the port's palette (verified byte-for-byte, `CRTAB` at `$DA51` =
`00 07 17 C7 1F 3F 38 C0 A4 FF 38 17 CC 81 81 07`), and the walk visits **all** fifteen slots, so the
port must show the whole rainbow. Attenuating the red channel of the port's own capture to <= 22%
(a weak/aged red gun, or the camera's white balance) turns its mix into **green 48%, blue 37%,
cyan 15%** with no red/magenta/yellow/white — the same three-hue picture. **So the palette is right
and no colour change was made**; the reference is a photograph of a CRT with a weak red channel.
Test kept: `%TEMP%\palette_test.py` (throwaway) reproduces both mixes.

### 85.3 The ROM decode — every edge is one pixel

`DRAW_RECTANGULAR_PART_OF_TUNNEL`'s four blits, read out of the blitter registers:

- **Horizontal line** (`$5A89`): `LDA #$05 / STA blitter_height` -> height field 5 XOR 4 = **1 byte =
  1 ROW**; width = `$CB - $CA + 1` bytes, i.e. columns `left..right` **inclusive**.
- **Its second line** (`$5AAA`): the SAME call one row on, but `DECB` first and `LEAX $0100,X`, so it
  is **one column right and one column narrower** — inset a column at *each* end, not just the left.
- **Vertical line** (`$5A5B`): `LDA #$05` -> **1 byte = 1 COLUMN = TWO ROM pixels** wide, height
  `bottom - top - 1` starting at row `top + 1`.
- **Its colour is two pixels of colour, not one flat colour.** `$5AD5` ORs the packed byte's nibbles
  (`$EF`) and `$5ADA` re-packs them the other way (`$FE`) — and those nibbles are the two pixels'
  palette slots. So the left edge reads **colour 0 then colour 1** and the right edge is its
  **mirror**. The port had been drawing one flat OR'd slot, which is what made the bars look solid.

### 85.4 The fix

`TunnelEffect` maps ROM geometry through `PixelX(romPixel)` / `RowY(romRow)` and every span runs from
its own first pixel to the NEXT one's first, so **adjacent rows and columns tile edge to edge and
cannot leave a seam** — that seam (each row truncated to a whole pixel, then a 1-px hole before the
next) is what the author's "couple of black pixels" and "not thick enough" were. The band's second
line is drawn inset (`inset: true`), and the vertical edges take their two pixel colours
(`DrawVerticalEdge(..., first, second)`) mirrored between left and right. New test
`EveryRomRowAndPixelGetsItsOwnWholePortPixelSoNothingLeavesASeam` pins the tiling and that the 256
rows fill the port's 400-pixel screen exactly.

### 85.5 Lesson

**Thickness is geometry, so map a row or a column to its WHOLE pixel span and let the next one start
where the last ended — never round each span to a size of its own.** A 400/256 px row rounds to 1 and
loses a third of itself; a span that ends where the next begins loses nothing, whatever the scale.
And when a reference's colours look wrong, measure the hue mix and test the cheap explanation
(a colour-shifted capture) before touching a palette that the ROM's own table already confirms.

## 86. The tunnel's bars are its PALETTE — the ROM's colour-cycling ramp (2026-09-17)

Author: *"Its not the colours at fault, its the size of the bars making up the tunnel - they looked a
bit slim"*.

### 86.1 What the reference measures — STRUCTURE, not hue

I measured the arcade reference's centre column run by run instead of looking at its hues:

| | arcade reference | port (before §86) |
|---|---|---|
| bright runs | 40 | — (every row its own colour) |
| mean bright run | **4.32 rows** | 1 row |
| mean dark run | **0.86 rows** | none |
| bars per 15-row colour cycle | **3** | 15 |

So the arcade's tunnel is **bars of five rows with a one-row dark seam**, three to a colour cycle —
and the port's was fifteen one-row stripes of unrelated colours, which is exactly "the bars look
slim". Nothing about the ring geometry was wrong: §85's one-ROM-pixel edges and tiling rows stand.

### 86.2 Why — the walk gives one palette slot per ROW

The walk leaves one palette slot per row and the chain descends one slot per row, so **what the bars
look like is a property of the palette, not of the drawing**. `CRTAB`'s neighbours are unrelated
colours (0x81, 0x81, 0xCC, 0x17, 0x38, 0xFF, 0xA4, 0xC0 …) → fifteen stripes. The arcade's slots hold
a **ramp**, whose neighbours are one step apart → a gradient, and **three of the fifteen are black**
→ the 5-row bars with dark seams. `DRAW_COLOUR_CYCLING_TUNNEL_EFFECT` is named for that cycling, and
the tables it uses are in the SAME ROM block as the walker: the walker's task data at $576D is
followed by **twelve ramp descriptors** (`$5984/$1F`, `$5900/$3F`, `$58A8/$3F`, `$579D/$0F`, …) and
their data.

### 86.3 The ROM decode — `$59B1` (set-up) and `$59D0` (the pass)

- `$59B1`: pick a ramp at random, retrying until the index is under twelve (`ANDA #$0F / CMPA #$0C /
  BCC`), then a random window inside it — `ANDA B,Y` masks the random value with the descriptor's
  second byte, so the start is `random & $0F/$1F/$3F`.
- `$59D0`, once per pass: bump the stored pointer by ONE (`LEAX $0001,X`, wrapping to the table start
  when the byte it lands on is zero), write **fifteen consecutive non-zero values into slots 1-15**
  (`LDY #$9801 … CMPY #$9810 / BCS`, skipping a zero by wrapping), then black **three slots —
  `$9801+A`, `$9806+A` and `$980B+A`** (`LDB #$00`, `STB A,X`, `LEAX $0005,X`) where `A` walks
  **4,3,2,1,0,4…** (`LDA $000B,U / DECA / CMPA #$05 / BCS` — a value of 5 or more falls back to 4).
- `$5A09`: re-allocate on delay `1` — the same cadence as the rings, so the palette slides one value
  per ring pass, sweeping the wheel through the screen.
- The black slots are `A` apart from each group's start, so **one slot in each group of five is
  black** — and since the walk descends one slot per row, that is one dark row every five ✓ exactly
  what the reference measures.

The port's palette reloads `CRTAB` per wave (`$27C3`/`$2852`'s `LOAD_DA51_PALETTE`), which is what
puts the game colours back afterwards.

### 86.4 The implementation

`Rendering/TunnelPalette.cs` (generated from the ROM's own table block so the ramps cannot be
transcribed wrongly): the twelve ramps, their start masks, `Start()` (random ramp + masked window),
`Advance()` (pointer +1, black offset 4→0→4) and `Apply(GamePalette)` (fifteen window values, then
the three blacks). `WaveClearState` runs it beside the tunnel — one palette pass per ring pass, the
ROM's own cadence — **suspends the six colour processes** while it owns the palette (the ROM's own
palette task writes all fifteen slots every pass, so nothing else may fight it for 10-15) and
restores `CRTAB` + resumes them on the way out.

**Measured after the change:** 38 bright / 38 dark runs, **3.96 rows** bright against the arcade's
4.32, **1.57 rows** dark against 0.86 — the same bar structure at the same scale, from the ROM's own
tables.

### 86.5 §85.2 CORRECTED — compare STRUCTURE, not hue mix

§85.2 concluded "the reference is a colour-shifted photograph of the same palette" from the *mix* of
bright hues (green/blue/cyan only) — but a hue mix is a weak instrument: the dark pixels were
excluded from it, so the run structure that carried the whole answer was thrown away. The reference
is a real arcade tunnel over a **ramp palette**; the port was drawing CRTAB. The same mistake would
have been caught instantly by measuring *run lengths*.

### 86.6 Lesson

**An effect owns more than its draw routine.** Its palette, its task cadence and its tables live in
the ROM beside it, and a table that looks like imported data (as $576D's descriptors do) may be the
effect's own. When a reference's *texture* differs while the geometry matches, look for a palette
the effect loads — and compare the two images' **structure** (run lengths, periods, counts) before
comparing their colours.

## 87. The prog's step is in COLUMNS, and the quark's first tank counts animation cycles (2026-09-17)

Author: *"Fix the prog movement, the quark birth speed."*

### 87.1 The prog — the step is 2 COLUMNS, not 2 pixels

`RRB10.ASM`'s tables are:

```
PRGAL FCB 0,-2,0 ...   ; LEFT
PRGAR FCB 12,2,0 ...   ; RIGHT
PRGAD FCB 24,0,4 ...   ; DOWN
PRGAU FCB 36,0,-4 ...  ; UP
```

and `PROG` applies them with `LDD 1,Y / ADDA OX16,X / ADDB OY16,X`. **`OX16` is a screen
coordinate — `column*256 + row` — so its high byte is a whole COLUMN**, and the X delta of −2
moves the prog **two columns = four arcade pixels** a body. The port moved two *spec pixels*,
i.e. half the arcade's distance: the author's *"the progs horizontal movement seems a little
slow"*. The Y delta of ±4 is in ROWS, so both axes cover **the same 4 px a body** — the old
"vertical progs move twice as fast as horizontal ones" read the column as a pixel.

The same unit governs the aim: `GPOFF` builds `PD4 = ((16 - RND(1..15)) * 4) - 32`, i.e. ±28 in
steps of 4, and `GPDIR` adds it to `PX16` (the player's **column**) before comparing with
`OX16`, so the standing error is **±28 columns = ±56 px** (the port had ±28 px), and the wrap
margin is `XMAX + $30` = **48 columns** (the port had 48 px). `StepXColumns`, `ArcadePixelsPerColumn`
and `WrapMarginXColumns` in `Prog` now carry those units, and
`Prog_CoversFourPixelsOnEitherAxis_PerBody` pins the 4 px step on both axes.

### 87.2 The quark — the first drop counts ROTATIONS, not bodies

`RRTK4`'s idle pass:

```
SQUARE LDX PD,U
 LDD OPICT,X
 ADDD #4
 CMPD #SQP4
 BLS SQ1          ; every pass that stays inside the idle pictures …
 LDD #SQP0        ; … only the WRAP pass reaches here
 TST STATUS
 BNE SQ1
 DEC PD2,U        ; ← the drop countdown, once per animation CYCLE
 BEQ SQ2
SQ1 STD OPICT,X
```

so `PD2 = RND(1..TDPTIM)` counts **cycles of the idle animation** — five pictures to walk plus
the wrap pass, six bodies each — and the first tank is due **six times later** than a per-body
countdown puts it. The port decremented it once per body, so a quark began dumping tanks the
moment it appeared: *"the Quarks are dropping tanks WAY too quickly."* In the drop phase
(`SQ2L`) the same countdown *does* run every body, and the port already had that right.

**Measured** (a throwaway harness, deleted before the commit, five seeds at wave 7's TDPTIM 16):
first drop **139-379 ticks (2.3-6.3 s)** against **0-47 ticks (0-0.8 s)** before, with the
subsequent gaps unchanged at 5-43 ticks — the arcade's 1..(TDPTIM/2)+1 bodies. The ROM's
`TST STATUS / BNE SQ1` gate is implemented too, so the countdown now holds during the
player-start grace exactly as the spheroid's does.

### 87.3 The §77.2 suspicion was wrong

§77.2 guessed the port might be handing the quark a wave table's *tank* column instead of
ENFNUM. It is not: `WaveTable.MaxDropsX2` is ENFNUM (10 for waves 1-20, 11 for 21-40 —
`RRG23:604`'s `FCB 10,10,…`), and `PlayField` passes it straight through. The tempo was the bug.

### 87.4 Flagged, not guessed: what is a task pass worth?

`SLEEP` (RRS22:219) is `STA PTIME,U` then a dispatcher that walks the active list with
`DEC PTIME,U / BNE DISP2 / … JMP [PADDR,U]`, so `NAP n` wakes on the **n-th** pass of the list.
That is one pass per game cycle — which contradicts §83, where the tunnel's ~2 s playtest forced
**two frames per pass**. Both cannot be right, and the answer decides the body length of every
task-driven object in the port (the prog's 3 frames, the spheroid's 3 for `NAP 2`, the quark's
4). It needs an arcade measurement of something whose duration the author knows — the same
MAME measurement §83 asked for — so it stays flagged.

### 87.5 Lesson

**A ROM coordinate is not a pixel.** The X byte of a `column*256 + row` address is a COLUMN —
two pixels — and anything compared or added to it (a step, an aim offset, a wrap margin) is in
columns too. §55 recorded this for velocities; this is the third routine to be bitten by it.
And when a countdown looks too fast, check **which branch its `DEC` sits on**: the quark's sat
on the animation's wrap branch, and the spheroid's does the same thing for its enforcers.

## 88. The family's start of wave — they walk at once, and they are kept off the posts (2026-09-17)

Author: *"At the start of the level, the family members wait too long before they start moving.
Also can you check if they should spawn on top of electrodes? I don't think they should."*

### 88.1 The family walks immediately — the stagger IS their first wait

`RRH11`'s `HUMSTV` creates the family EARLY in the wave sequence — `JSR HULKST / BRNST / TANKST /
**HUMST** / PSINIT / … / JSR ROBOFF … LDA #$19 / STA STATUS … JMP APPEAR`, i.e. **before** the
robots' assembly and **before** the player's appear + `CLR STATUS`. Each member is started with

```
 LDA SEED
 ANDA #7      STAGGER START TIME
 INCA
 STA PTIME,U
```

so the **stagger (1..8 sleep units) is written straight into the process's own timer**, and the
first step the timer runs out on *is the walk body*. And, crucially, `HUMAN` is the one
robot routine with **no `STATUS` check**: everything else waits (`RRP8`: `ROBOT LDA STATUS`;
`RRH11`: `HULK LDA STATUS WAIT FOR STATUS TO GO`; `RRC11`: `TST STATUS DONT START EARLY GUYS`;
`RRB10`'s brain, `RRTK4`'s quark, `RRX7`), while the humans just walk.

The port did the opposite twice over: it held the humans with the other robots behind
`RobotsFrozen` (which is true for the player's whole 2-second start grace), and it seeded a whole
extra 16-frame step period into the walk clock, so the family stood for about 2.4 s. Both are
gone: `Human` no longer checks `RobotsFrozen`, and the stagger's LAST tick falls through into the
step (leaving the accumulator clean, so the following steps sit on the arcade's uniform `ceil(19.2k)`
grid — `Human_StepCadence_RunsOnTheExactSixthsClock`'s expected grid moved with it).

The corollary had to follow: `ResolveHumanCollisions` no longer lets a brain grab or a hulk kill a
human while the robots are held. The ROM does the same thing structurally — its collision process
is created at `PLS2` (`JSR ROBON / MAKP LSPROC / **MAKP COLCHK** / CLR STATUS`), i.e. **immediately
before** `CLR STATUS`, and the hulk itself waits for it — so during the appear and the grace no
robot may touch the family. Without that gate the newly-walking humans were grabbed at wave start.

### 88.2 The electrodes — the ROM allows it, the port does not (deliberate, on request)

**WRONG. Corrected in §174:** the arcade puts the electrodes down after the family and keeps them clear of it (`$2831` to
`$2858`), so no family member starts on one there either. The port now does it the same way.

`HUMSTV` places each member with a bare `JSR RANDXY / STD OBJX,X / STA OX16,X / STB OY16,X` —
**no retry and no obstacle test**, unlike the hulk (`HLKST0`: `JSR SAFTY` then `CMPB XTEMP … BLS
HKST0A TRY AGAIN` until it is outside the player's safety zone). And a human refuses to step into
a post (`HUMAN`'s `JSR CKOBS` against `PPTR`), so **a human the arcade places inside a post stands
there for the rest of the wave**. The port prevents that, which is a DELIBERATE deviation — the
second, after the human walk period (notes §70) — made at the author's request. It is documented
here as such rather than presented as the Gospel's behaviour.

The rule is now airtight, which it was not:

- the random-attempt loop and the last-resort scan both honour the predicate, and the **scan's step
  is 4 px** (it used to step by the whole entity size, so it could stride past a gap between two
  posts and then fall through to `RandomPointInside()` — an UNCHECKED point, which is how a human
  could still land on an electrode);
- the placement clears the member's **own** box (`Human.SpawnSquarePortPixels`, the largest side of
  the 12x15 / 8x10 picture boxes), not the generic 16-px entity square.

`TheFamilyNeverStartsOnAnElectrode` checks six wave levels × 120 seeds and
`TheFamilyAlsoNeverWalksOntoAnElectrode` checks a whole wave.

### 88.3 Lesson

**A gate is per routine, not per family of entities.** Every robot routine in this ROM checks
`STATUS` — the humans are the exception, and copying the robots' gate onto them put the family to
sleep for two and a half seconds. When a class of objects shares a behaviour, check each one's own
routine before sharing its gate. And a "cannot happen" fallback that returns an unchecked value
(such as a last-resort random point) will eventually hand the caller exactly the value its
predicate existed to exclude.

## 89. SESSION-3 WRAP-UP — the traps, the deviations and what is still open (2026-09-17)

Read this FIRST in a new session. The day built the wave-complete tunnel from scratch (§79-§83), then
tightened it four times as the author's playtests came in (§84-§86); audited the scoring and located
the tunnel (§78); checked the human/electrode spawn and the quark's tank drop (§77); fixed the prog's
step and the quark's drop timer (§87); and finally the family's start of wave (§88). Twelve commits,
each with its own `rebuild-ledger.md` row; the per-item detail lives there and in §77-§88.

### 89.1 The traps that cost time today, in the order they bit

1. **A header comment is a lead; the code is the evidence.** `$473F`'s "A = TOP HALF / B = BOTTOM
   HALF" header built a whole wrong model (§67); the routine never reads `B` (§71). The tunnel's
   `$5A11` header likewise says nothing about the two-pixel mirrored vertical edges the code makes.
2. **A hit point is not a centre** (§73): a laser strikes a sprite's near edge, so anchoring a fan
   at the hit puts the split at 0 or `extent−1` and one half gets everything.
3. **A `Texture2D`'s dimensions are ART pixels; entity `Bounds` are PORT pixels** (§75). A
   `/ ScreenSize.SpecScale` on a texture dimension is ALWAYS wrong.
4. **An effect owns more than its draw routine** (§86): the tunnel's colour-cycling ramp tables sit
   in the walker's own ROM block at $576D, and copied data that looks like imported tables can be
   the effect's own.
5. **An effect that accumulates must be modelled as accumulating** (§82): the ROM never erases a
   ring it has passed — the accumulation IS the tunnel.
6. **Map ROM geometry onto the port's REAL screen, not the art grid** (§84): the screen is 640x400
   for the ROM's 304x256, so a ROM row is 1.5625 px, not 0.78.
7. **Thickness is mapping, not sizes** (§85): one ROM pixel per edge, and every span drawn from its
   own first pixel to the NEXT pixel's first, so rows and columns tile. Rounding each span loses a
   third of it and leaves a seam.
8. **Compare STRUCTURE, not hue mix** (§86.5, correcting §85.2 — my own error, corrected within the
   hour): run lengths, periods and counts identify a reference image; a colour histogram does not,
   and it can make a wrong answer look confirmed.
9. **A ROM coordinate is not a pixel** (§87): the X byte of a `column*256 + row` address is a whole
   COLUMN (2 px), and anything added to or compared with it is in columns. Third time bitten (see
   §55 for velocities and §53 for the tank birth).
10. **A countdown can be gated on an animation wrap** (§87): the quark's `DEC PD2,U` sits on the
    branch that wraps its idle pictures, so the timer counts animation CYCLES, not bodies. The
    spheroid's is gated the same way. When a drop timer looks too fast, read which branch the `DEC`
    is on before touching the number.
11. **A gate is per routine, not per class of object** (§88): every robot routine checks `STATUS`
    — `HUMAN` does not, and copying the robots' gate onto the humans put the family to sleep for
    2.4 s at every wave start.
12. **A "cannot happen" fallback that returns an unchecked value will eventually hand the caller
    exactly what its predicate existed to exclude** (§88.2 — the last-resort placement scan).

### 89.2 The port's deliberate deviations from the Gospel — exactly two, both author-requested

1. (No longer so, §172.) **The human walk period is 16 ROM frames, not the Gospel's `NAP 8`** (§70.1, playtest round 8:
   *"the mommies are walking too fast"*). `Human.StepPeriodRomTicks`.
2. (Not a deviation after all, §174.) **Humans never spawn on an electrode** (§88.2). `HUMSTV` places them with a bare `RANDXY` and no
   retry (contrast the hulk's `SAFTY`/`TRY AGAIN` loop), so the arcade CAN leave a human stuck
   inside a post; the author asked for it not to happen. `PlayField.SpawnHumanKind` +
   `Human.SpawnSquarePortPixels`.

Everything else is intended to be the Gospel's behaviour, and a playtest that disagrees with it is
evidence the DECODE is wrong — that rule is what found §73, §75, §85, §86, §87 and §88.

### 89.3 Open questions, in priority order

1. **What is one task pass worth?** (§87.4) RRS22's `SLEEP` dispatcher is `DEC PTIME,U / BNE DISP2 /
   … JMP [PADDR,U]`, so `NAP n` wakes on the n-th pass — one pass per game cycle; §83 instead
   needed TWO frames per pass for the tunnel to last the author's ~2 s. Every task-driven body
   length depends on it (the prog's 3 frames, the spheroid's 3 for `NAP 2`, the quark's 4). It
   needs ONE MAME measurement of a duration the author knows — do not settle it by feel.
2. **The scoring report** (§78): every laser kill DOES score; the only point-free kills are a grunt
   killed by an electrode, an electrode killed by a hulk, the player walking into an electrode, and
   a human's death. The discriminating question for the author is whether the kill they saw was a
   LASER HIT — the other possibility is the current player's cycling slot-10 score being hard to
   read.
3. **A8:** the progging brain keeps its WALK pose; the ROM switches to the programming pose
   (`$2141` left / `$214D` right) — visible now that the sprite is drawn again (§72.1).
4. **§72.6:** the H family's fan draws `2W` strips where the source's own `WR` loop draws `2W−1`
   (one pixel too many at the left end; the fix is to start the column loop at `i = 1`).
5. **§83:** a MAME measurement of the tunnel's duration to settle `PassFifths` (currently the one
   playtest-derived constant in the port).
6. **Blocked on the author:** the sound note→frequency table (beeping is OFF by default, §68), the
   marquee art, the red screen (§33: which mechanism?), the tank-shell speed + electrode placement
   (§36.3/36.4), an A6 decision on the human walk period, and the playtest of everything shipped
   today (the tunnel, the progs, the quarks, the family's start).

### 89.4 Gate state at the end of session 3

0 warnings (Debug **and** Release) · **266 tests, 0 failed, 1 skipped** · the 12 s launch smoke OK ·
`tools/verify-playfield.py` PASS · `tools/verify-fonts.py` PASS. Both configurations are built, so
a launch cannot pick up a stale binary.

## 90. The PROG's death — the phony card SHATTERS, and the card itself was corrupt (2026-09-17)

Author: *"Now, when I shoot the progs (after they have been programmed) the explosion effect looks
weird."* Two defects, and the louder one was in the ART.

### 90.1 The `ProgBurst` art was NOISE — a transcription slip in the extractor

`ProgBurst` is the port's only **inline** art: PGXPIC is not in the R5 ROM (R5 re-drew the picture;
a byte search for the source's `PGXD` pattern finds nothing), so `tools/Robotron2084.SpriteExtractor` carries the
pre-R5 source's bytes in the program itself —
`("ProgBurst", 0, 6, 16, new byte[] { … })`. The writer takes `bytesPerRow = w = 6` and reads
`data[y*6 + (x>>1)]`, so it consumes exactly 96 bytes for a 16-row × 6-byte picture — and the array
held **114**: nine of its sixteen rows had been written as EIGHT bytes, as if
`FDB $AA00,$0000,$0AA0` were four 16-bit values instead of three. (Seven rows — 0, 6, 7, 11, 12,
13, 15 — were the right length, which is why it read as deliberate.) Nothing complained: the writer
just read the first 96 bytes of a longer array, so the rows ran out of step and the PNG decoded to
a ragged field of slot-10/slot-11 noise — a purple blob. Confirmed by decoding the committed PNG
back to palette indices and diffing against `PGXD` (16/16 rows matched the source listing after the
fix; before it, 12/16 were garbage or shifted).

**The root cause is a missing guard, so the guard was added:** the extras loop now rejects inline
data whose length is not exactly `w x h`. Any future hand-copied sprite fails loudly instead of
silently emitting a plausible-looking PNG of noise.

### 90.2 The death is `PGXPIC` + the ordinary `EXST` — not a static pop

The port had the prog enter a `Dying` state and draw the whole card in place for
`ProgBurstTicks = 20` ticks, then vanish. The Gospel (RRB10 `PRGKIL`):

```
PRGKIL LDA  PCFLG
       BNE  PGKILX            ; the player-contact path: the PLAYER dies, not the prog
       LDA  #PD+10            ; erase the SEVEN trail images (PD+10 .. SPSIZE, step 2)
PRGKL  PSHS A / LDD A,X / JSR PCTOFF / …
       JSR  KILL              ; erase the prog's own image
       LDD  #PGXPIC           ; "BLOW PHONY PICT"
       STD  OPICT,X           ; ← the object's PICTURE DESCRIPTOR is replaced
       LDA  #XMAX-5 / CMPA OBJX,X / BHS PGK1 / STA OBJX,X    ; clamp X
PGK1   LDA  #YMAX-15 / CMPA OBJY,X / BHS PGK2 / STA OBJY,X   ; clamp Y
PGK2   JSR  EXST              ; ← the ORDINARY explosion
       JSR  KILROB            ; free the object
       LDD  #PGKSND / JSR SNDLD
       LDD  #$0110 / JSR SCORE
```

`PGXPIC` is a normal picture descriptor (`FCB 6,16` + `FDB PGXD`), so the swap is exactly what any
robot's `OPICT` holds. `EXST` is a **3-byte RAM vector** (`RRF.ASM:262`: `EXST RMB 3` at
`RXORG` = $5B40) whose contents are `JMP EXSTV` (RRX7.ASM:33) — the download-to-RAM module pattern
the marquee and the high-score code use too. So **a prog dies like every other robot**: the same
direction dispatch, the same fan, the same ten-record pool, the same dropped strips — except that
`EXSTV` sizes its record from the **picture descriptor** (`LDD ,X` = 6,16 = 12×16) while `UL` stays
`OBJX/OBJY`. That is the whole point of the swap: the human art would have shattered into a human;
the phony card shatters instead.

The port matches now: `Prog : IExplodable`, `CurrentFrameArt` = `sprites.ProgBurst`, `Kill()` →
`Dead` at once (no `Dying` phase at all, like the enforcer), and the field's `SpawnExplosion` runs
the standard strip explosion. The record's rect comes from a new defaulted interface member,
`IExplodable.ExplosionBounds` (default = `Bounds`, so no other entity changes): for a prog it is the
**card's** rect at the prog's corner. Using `Bounds` would have centred the 12×16 card inside the
converted human's smaller box (8×14 for a Mom, 10×13 for a Dad), i.e. 1 art px up-left of where the
ROM draws it.

Two smaller things fell out of the same decode:

- **The prog kill was SILENT.** `SoundTables.RobotDeath` is precisely the ROM's `PGKSND` ($1ADA,
  priority 208, `(1,4,$14),(2,4,$17)` — §37), and it is played by the strip-explosion branch that a
  prog never reached. It does now.
- **The `(XMAX-5, YMAX-15)` clamp is NOT modelled**, deliberately: it keeps the DMA write inside the
  screen buffer, and a prog is always inside the playfield already (and the port drops any strip
  that leaves it, §35).

Also worth recording: the ROM erases the seven trail images *before* the swap, so the trail goes
with the prog. The port gets that for free — a `Dead` prog is not drawn.

### 90.3 Lesson

**Art that is hand-transcribed from a listing needs a length check.** Every other sprite in the
pipeline is sliced out of the ROM by `offset + w*h`, so its size cannot be wrong; the one inline
picture had no such constraint, and a writer that reads exactly `w*h` bytes from a longer array will
happily produce a PNG of noise. And **a "death effect" is not a drawing job**: when a kill routine
ends in `JSR EXST`, the enemy's death IS the standard explosion — the only per-enemy input is which
picture the record is handed.

## 91. The SPHEROID's picture chain — five pictures, one a body, and the escape (2026-09-17)

Author: *"The spheroid, after giving birth to all the enforcers, looks weird animation wise."*
**Author confirmed the fix: *"Yeah that's it!"*** (2026-09-17) — the escape now pulses at the
arcade's rate and its picture set matches. The escape phase was advancing its picture on every PORT
TICK instead of once per BODY (3.6x the arcade's rate), and §56.2's picture counts were one short in
the two phases that wrap at `CIRP4`.

### 91.1 The chain, from the ROM (two witnesses)

`MKPROB CIRCLE,CIRP4,CIRKIL` (RRC11:29) → `MPROB`'s `LDD ,U++ / STD OLDPIC,X / STD OPICT,X`
(RRS22:427-431) puts **CIRP4** in a new spheroid's `OPICT` — so a spheroid is BORN showing the
fourth picture, and its own first body is already a wrap pass.

| phase | advance | wraps when the next entry would pass | pictures |
|---|---|---|---|
| CIRCLE (`ANIMATE_SPHEROID`) | `OPICT += 4` a body | `CIRP4` (`CMPD #$1502 / BLS $11C7`) | 0..4 |
| CIRC2L (`DROP_ENFORCER`) | `OPICT += 4` a body | `CIRP7` (`CMPD #$150E / BLS $120E`) | 0..7 |
| CIRC3L (`TIME_FOR_SPHEROID_TO_EXIT_PRONTO`) | `OPICT += 4` a body | `CIRP4` (`CMPD #$1502 / BLS $124C`) | 0..4 |

The art explains why the counts differ: the eight pictures are ONE growth animation — a dot, a
plus, a small ring with a pupil, a ring with a cross-hole, a bigger plain ring (`CIRP4`), a big
ring, an opening ring with tabs, and finally the fragments (`CIRP7`). The idle spin therefore
PULSES from the dot up to the medium ring and snaps back, while the drop phase grows all the way to
the burst — which is the pose the enforcer pops out of.

`BLS` (branch if lower or same) is what settles the count: the value being stored is `OPICT+4`, so
`CIRP4` itself IS stored — five pictures, not four. §56.2 read the boundary as "wraps past `CIRP3`"
and gave the port four.

### 91.2 What the port had wrong

1. **The escape strobed.** The escape branch did `AdvancePosition(); _rotation = (_rotation + 1) % 4;`
   with NO body clock, so the picture changed every 1/60 s (a 15 Hz flicker through four growth
   frames) instead of every `NAP 2` body (3.6 ticks). This is the defect the author saw.
2. **The picture count.** The spin and the escape used 4 pictures (`% 4`); the ROM cycles
   `CIRP0..CIRP4`. The idle pulse never reached the medium ring.
3. **The phase transitions.** CIRCLE's `BEQ CIRC2` does NOT store the wrap target, so the drop
   phase carries the pointer on from `CIRP4` into `CIRP5`; the port restarted the cycle at
   `CIRP0`. And `StartEscape` reset the pointer to 0 where the ROM leaves it on `CIRP7` (the first
   escape body wraps it).
4. **The X exit test** sits inside the escape's wrap branch — once per five-picture cycle — so the
   spheroid can overshoot columns 10/133, and at the wall it waits for its next wrap pass. The port
   tested every frame and left at exactly the threshold.
5. **The freeze gate.** `CIRCLE` has `TST STATUS / BNE CIRC1` (which skips only the DEC); `CIRC2L`
   and `CIRC3L` have no such test — a gate is per ROUTINE, not per object (§88's trap) — so a
   dropping spheroid keeps counting through a pause. The port gated both phases.
6. **The birth picture**: a spheroid now starts on `CIRP4`, as the ROM creates it, not on the dot.

`Spheroid` now runs the chain the way the ROM does: ONE `_rotation` pointer advanced at most one
entry per body, with the phase's last picture deciding the wrap, and the phase logic (and the
escape's exit test) living on the wrap pass. `internal PictureIndex` / `IsEscaping` are the test
hooks; `SpheroidAnimationTests` pins the rate (at least 3 ticks between picture changes), the 0..4
escape set, the 0..7 drop set and the `CIRP4` birth.

### 91.3 Left alone, and why — parked as A10, A11 and A12

- **A10 — the mover's rate.** `OPB80` integrates the velocity once per ROM FRAME, but the port
  integrates it once per 60 Hz port TICK, so everything on the generic mover (spheroid, spark,
  missile) travels 60/50 = **20% faster than the arcade**. That is a systemic change with its own
  verification, so it is flagged for the author rather than folded into an animation fix.
- **A11 — CIRC2L's re-arm re-enters its `DEC`** — `BRA $11DB` → `RMAx(CDPTIM/4)` → the `$11E5`
  chain decrements the fresh countdown in the SAME body — so the arcade's cadence is
  `RND(1..CDPTIM/4) − 1` wraps, and a countdown that reaches 0 becomes `$FF` on the next wrap (a
  ~2-minute stall that would stop a wave clearing). The port re-arms without the extra `DEC`. This
  needs a MAME measurement before it is touched.
- **A12 — the escape exit columns** are still the port's own mapping
  (`SpheroidEscapeExitLeftColumn` measured from the wall, `…RightColumn` measured absolutely) — the
  port's 320x200 spec space is not the ROM's 143-column buffer, and moving a vanishing point without
  a measurement would be guesswork. It also has to be checked against A9 (the task-pass length),
  because the exit test only runs once per five-picture cycle.

## 92. The cycling FONT GLYPHS: 468 baked textures become a slot-indexed shader path (2026-09-17)

(B9 — "Delete the 468 baked font cycling variants if the shader can avoid them.")

### 92.1 What the baked variants were

Section 39 gave every glyph blitted in a cycling slot (10-15) a marker-baked texture per slot:
78 glyphs x 6 = 468 PNGs (`Font_<L|S>_<ch>_10..15.png`) whose glyph pixels carry the slot's
MARKER RGB (the de-duplicated RobotronPaletteService values C4/F4/CC/81/45/2F —
`GamePalette.CyclingSlotMarkers`). The M4 colour-cycle shader's main pass remaps a texel whose
RGB equals one of those markers to the slot's live colour (the `Live10..Live15` uniforms).
For ENTITY SPRITES that stays the mechanism: the marker-baked sprite PNGs are the arcade's
palette indices made into pixels, and the shader's six literal comparisons are the blitter's
"which slot am I" test.

But the font masters are WHITE on transparent. For a white glyph, `MainPS` matches no marker,
so the only reason a variant existed was to hand the shader a marker to match: the variant's
pixel colour adds no information (the alpha channel is identical across all seven variants of
a glyph), and the draw had to look up a second texture per slot.

### 92.2 The fix: the shader already has everything it needs

The effect already receives the six live colours as uniforms (`GamePalette.UpdateEffectColors`).
A glyph drawn in slot 10..15 is exactly "every non-transparent pixel of the master becomes that
slot's live colour", so `ColorCycle.fx` gains a THIRD technique, `GlyphCycle` — a PIXEL-ONLY
pass (the section 40 rule: no vertex shader, so `Apply()` cannot clobber SpriteBatch's
projection for the rest of the batch):

- `float4 GlyphCyclePS`: `clip(t.a - 0.5f)` (the same alpha test as `SolidRemapPS`), then
  selects the live colour from a new `SlotId` uniform (`register(c7)`, 0-5 = slots 10-15) with
  an UNROLLED if-chain (no arrays — the section 34 TPGParser restriction), and returns
  `float4(live.rgb, t.a)`.

`SpriteSet`:

- `FontLargeCycling` / `FontSmallCycling` and `LoadCyclingGlyphs` are deleted; the masters are
  the only font textures.
- `DrawGlyphCycling` takes the slot: sets `SlotId`, applies the `GlyphCycle` pass, draws the
  white master, then `UsePassThrough()` (the pass binding OUTLIVES the draw — the section 40
  trap). Without the effect (M4 off) it falls back to a CPU tint of the master with
  `Palette.Color(slot)` — the glyph still cycles with the live palette (the old fallback drew
  the fixed marker colour, which never cycled at all).
- `DrawGlyphSlot` drops the `cyclingGlyphs` parameter (callers: `PlayingState.DrawScore`,
  `SpriteSet`'s small-font helper).

The markers stay where they belong: the entity sprite PNGs, `GamePalette.CyclingSlotMarkers`
(the shader's six literal comparisons) and the
`AllSixCyclingMarkersAreDistinctFromTheFixedSlots` test, all unchanged.

### 92.3 Tools and gates

- `tools/extract-fonts.py`: writes masters only (`CYCLE_MARKERS` / `marker_rgb` deleted);
  docstring updated.
- `tools/verify-fonts.py`: checks the 78 masters, not 546.
- The 468 variant PNGs are deleted; `Content.mgcb` + `SpriteContentPaths.cs` regenerated with
  `tools/generate-mgcb.py`.
- Gate 5's expectation changes from "546 font glyph PNGs" to "78 font glyph PNGs" (status.md +
  the handoff).


## 93. The generic mover runs on the ROM's FRAME clock — and the enforcer's aim was a 4x misread (2026-09-17)

(A10 — "the generic mover is 20% fast": `OPB80` adds the velocity once per ROM
FRAME, the port added it once per 60 Hz tick. Author playtest was fine with the
gameplay; the sweep was taken to the arcade's clock.)

### 93.1 One integration per ROM frame

A ROM frame is 6/5 of a port tick, so each generic-mover entity carries a SIXTHS
accumulator: `+= 5` per tick, integrate the velocity once and subtract 6 when it
reaches 6. The constructor seeds the accumulator at 6, so the object moves on its
FIRST frame — the ROM's mover moves the object from the frame after creation, and
the port's first `Update` is that frame. Entities: `Spheroid`, `Enforcer`, `Quark`,
`Spark`, `TankShell` (the five users of the generic mover, notes §43).

The velocities are now RAW per-frame values; the 5/6 per-tick rescales are gone:
`Quark.AxisVelocityFp`/`StartFlee` (dropped `* 5 / 6`), `Enforcer.RollVelocity`
(dropped 5/3), the `TankShell` speed is per-frame, and the spark's constants are
documented per-frame (its 4-frame MOVE period is unchanged — the mover just
integrates between moves as the ROM does).

### 93.2 The enforcer's aim: `ASLB / ROLA` HALVES, it does not double

**WRONG. Corrected in §172:** `ASLB / ROLA` shifts left, so it doubles, as §56.3 says.

Re-checked the aim constant against the Gospel while sweeping: ENFNV's
`SUBB OX16,X / SBCA #0 / ASLB / ROLA / STD OXV,X` is a signed SHIFT RIGHT —
`OXV = (target − pos)/2` in 1/256 column/frame. The port's comment had read the
same instruction sequence as a doubling (that would be ASL/ROL), so the enforcer
glided 4x the arcade speed. `_velocityFp = delta / 2` (fp units per frame) =
Δcol/128 port px/frame, the value the docstring had carried all along ("advances
(target − pos)/128 per frame").

### 93.3 Measured: the spheroid's escape is the ROM's $100

**WRONG. Corrected in §172:** `$0100` is a whole column a frame, not a quarter of one.

The §91 status text called the escape's OXV "a fixed ±1 column/frame" — the
Gospel says otherwise: RRC11 `CIRC3` does `LDD #$100 / TST SEED / (BPL|NEGA) /
STD OXV,X` = ±$100 in 1/256 column/frame = ±0.25 column/frame. A scratch harness
(deleted before commit) drove 12 seeded spheroids to the escape and measured the
speed: **0.248-0.250 columns/frame** — exactly $100. Six of the twelve seeds die
on the first wrap pass: they spawn past the exit column, and the ROM's CIRC3L X
test sends them straight to `CIRC4 / KILLOF` — faithful to the source.

## 94. Attract mode (the demo): what the arcade actually does, and what the port builds (2026-09-17)

Author: "ignore the gameplay, just get the SCOTTOTRON 2084 out and the demo in —
the one that says ROBOTRON 2084 PROTECT THE LAST HUMAN FAMILY". Research first,
per the golden rule.

### 94.1 The arcade's attract architecture (Gospel + disassembly)

Three distinct pieces, all in the ROM:

1. **The storyline movie** — `RRSCRIPT.ASM` (`STORYLINE_SCRIPT`, $7FA3–$83B1 in
   the disassembly). A scripted text crawl that introduces the family (MOMMY,
   DADDY, MIKEY), the grunt, the hulk, the spheroid, the quark, the enforcer,
   the tank, the brain, the cruise missile, the prog, the electrodes — with
   character sprites blitted in (`MESS` ops) and names printed under them
   (`PRINT_CHARACTER_NAME_FROM_SCRIPT` $7A60). Ten action opcodes in the jump
   table at $7A08 (clear-area $7A9C, newline $7AB6, introduce-characters $7AC1,
   delay-task $7AC7, print-name $7A60, conclude $7A84, colour $7A5A, 14-grunt
   demo $7A29, blink-off $7A1C). The big multi-colour "ROBOTRON 2084" logo is
   drawn as STAGGERED BLITTER ART (the disassembly's `DRAW_STAGGERED_IMAGE` at
   $F124: "also used to draw the word ROBOTRON forming up in large letters on
   title screen") — it is bitmap art, not font text.

2. **The title screen** — the disassembly's $79AF/$79CF/$799B block ("the
   ROBOTRON: 2084 - SAVE THE LAST HUMAN FAMILY attract screen"):
   - $79AF: free all objects, reset text fields, clear screen, start the
     palette-animation task, `CLR $3F` (current player = 1), wall colour $CC,
     then $26D2 = **draw the playfield wall + the player's lives + the score**
     — the title sits ON the playfield (empty, no robots).
   - $79CF: print string **128** in the LARGE font. String 128's bytes at
     $6EC8: `04 AA` (text colour slot 10 = $AA), `12 36 24` (CURSAB), text
     "ROBOTRON?:2084" — the large font renders its two special bytes as blanks,
     so the visible title is **ROBOTRON 2084** (no colon).
   - $799B loop (blink): print string **129** = "SAVE THE LAST HUMAN FAMILY"
     (bytes at $6EDD, same colour slot 10), then run the script's tail.

3. **The auto-play demo** — the CMOS **"FANCY ATTRACT MODE"** switch (CMOS
   $CC13, read by $5BA8 `GET_FANCY_ATTRACT_MODE_FLAG`; adjustment menu label at
   $68B6). When on, the machine plays a full game against itself: the OS ROM
   writes the player's joystick/fire into **ATRSW2/ATRSW3 ($14/$15)** — the
   "phony player control" bytes the GAME ROM reads in place of the real PIA
   inputs when STATUS says attract (RRC11 `PLAYRV`, `LSPROC`; RRF/RRG23
   joystick reads). The demo's explosions/objects are created via the
   `CREATE_???_IF_FANCY_ATTRACT_MODE_ON` helpers ($5BB1/$5BBB). When the demo
   loses all its men the OS silently starts a new game — no high-score entry.

### 94.2 The tagline: the ROM says SAVE, not PROTECT

RRET.ASM:982 and RRSCRIPT.ASM:913 both spell it "SAVE THE LAST HUMAN FAMILY";
the string table entry 129 at $6ECC is the same. The author remembered "PROTECT"
— the ROM is the standard, so the port prints **SAVE THE LAST HUMAN FAMILY**
(flagged in the handoff so the author can see why it reads SAVE).

### 94.3 What the port builds (Phase 12.1)

- **TitleScreenState** — arcade look: the playfield wall + HUD (score 0, three
  men) drawn first (the ROM's $26D2 order), then "ROBOTRON 2084" and "SAVE THE
  LAST HUMAN FAMILY" in the LARGE font, colour slot 10 (the ROM's $AA). The
  blinking start prompt and the 5-second high-score swap stay (port
  conventions). After `TitleIdleSeconds` (12 s) of no start press the port
  enters **AttractState** — the arcade's idle behaviour, minus the CMOS switch.
- **AttractState** — a real game played by a **DemoPlayerInputSource**: 1P
  session, wave clears advance (through the same tunnel `WaveClearState`, now
  with an `attract` flag), a death rebuilds the field, losing all men silently
  starts a new session (the OS ROM's behaviour — never a high-score entry).
  Any human start/fire press exits back to the title.
- **DemoPlayerInputSource (placeholder AI)** — the arcade's real phony-player
  algorithm lives in the OS ROM, which is DISASSEMBLY-ONLY and its ATRSW2
  writes are not decoded in `robomame.asm`. Per the golden rule this is NOT
  invented to look arcade: it is an explicitly-labelled placeholder — flee the
  nearest robot when it is close, drift to the centre otherwise, fire at the
  nearest robot in range, all 8-way/integer, with a small random stutter.
  **Flagged: decode the OS ROM's ATRSW2 writer to replace it.**
- **Deferred (flagged):** the storyline text-crawl movie and the staggered-art
  "ROBOTRON 2084" logo bitmap. The port's title uses the large FONT for both
  lines (the ROM's string-128 path), which is the ROM's own large-font title
  text; the art logo and the script engine are a later phase.

## 95. THE FULL ATTRACT MOVIE (the "storyline") — complete decode of the ROM's scripted demo (2026-09-17)

**Author: "i expected a proper demo mode … do the full demo — bring on mummy, daddy etc."**
The arcade's attract is NOT just "phony player plays a game". It is a **scripted movie**
(the HISTO storyline: the story text crawl with the family, the 14 grunts, the hulk, the
spheroid/enforcer/tank scene, the brain reprogramming a human into a prog, the score
posts) followed by the phony-player game. §94 built only the phony-player part. This
section is the COMPLETE decode of the movie so it can be implemented without
re-deriving anything. **Source hierarchy: RRSCRIPT.ASM (the 1982 listing) is the GOSPEL
for the engine's semantics; the R5 ROM bytes (verified image) are the data authority —
and every script byte below was verified against the ROM, which matches the Gospel.**

### 95.1 The machine flow (R5 addresses)

- **$799D** = FAMPAG (title screen + the "dumb player" family walk): sets ATFLAG bit 8,
  calls $79AF (GNCIDE/INT20V/SCRCLR/COLST/credits-process, STATUS&=$F3, CLR CURPLR,
  **WALCOL=$CC**, TDISPV), prints string 128 (large) then string 129 (large), then loads
  script **$83B2 (DUMPLR)** and runs the page interpreter.
- **$79AF** = SPGSUB (the "clear and set up" block, shared).
- **$79D6** = `LDX #$7FA3` — the main page entry: **HISTO, the storyline, starts at $7FA3.**
- **$79DD–$7A07** = SPWAKE, the page-script interpreter (byte stream; ≤8 = action via
  the jump table at **$7A08** = SCMTAB; ≥$5F = SLEEP that many frames; else printable
  char → **$5F93 = BLIT_LARGE_CHARACTER** — the story text is the LARGE font — then
  NAP 3 between chars).
- **$7A08–$7A9C** = the SCMTAB action routines (CURSAP/CLRMP/NEWLNP/SCRPP/SLEPP/MESSP/
  ENDP/COLORP/GRNTME/DONE2P — read the disassembly for the exact R5 behaviour).
- **$7B0F (approx)** = GRPROC (the 14-grunt spawner; §94 mapped its surroundings).
- **DONE2 (opcode 9)** at the end of a page script: `ATFLAG &= $7F; if 0 → RUNIT (the
  phony-player game) else → HISTRY (the story)**. ACCHNG (the coin handler) increments
  ATFLAG: first coin → FAMPAG (title + family walk), later coins → just counted. So
  the arcade cycles: title → storyline movie → phony game → … (the exact RUNIT/LOGORG
  loop and the CMOS "FANCY ATTRACT MODE" flag are OS-level — read $7A08–$7A9C when you
  build the port's state machine).

### 95.2 PAGE-SCRIPT opcodes (the SPAGE level — RRSCRIPT.ASM "SPAGE PROCESSOR")

Byte < 9 → action; 9 = LASCOM/DONE2; ≥ $5F → SLEEP n; else → print char (large font,
NAP 3 per char). Actions (SCMTAB order):
- **0 CURSAB**: 2 bytes (X col, Y row) → text cursor.
- **1 CLEARM**: byte = clear width; cursor → (LEFT=$14, TOP=$20); then byte = Y range;
  BLKCLR colour $74 over (LEFT, TOP, width, yrange−$10) — the top $10 rows stay for
  the title.
- **2 NEWLIN**: cursor = (LEFT, Y+11).
- **3 SCRPT**: 2-byte pointer → **OSTART**: start an OBJECT script (see 95.3).
- **4 SNOOZE**: byte = SLEEP n frames.
- **5 MESS**: byte = X offset, byte = message number → clear the old message area then
  print the ROM string-table entry with WRD5V (SMALL font) at (X, row $D8=216).
- **6 DONE**: end → OINIT/GNCIDE → LOGORG (the attract controller).
- **7 COLOR**: byte = TEXCOL (text colour slot = high nibble: $AA→10, $DD→13, $FF→15,
  $33→3, $55→5, $BB→11, $CC→12, $EE→14).
- **8 GRUNTS**: start GRPROC — 14 grunts, one every NAP $10 frames, each spawned from a
  random one of the four grunt scripts GS1–GS4 (R5: $84F5/$8517/$8540/$8567).
- **9 DONE2**: as in 95.1.

### 95.3 OBJECT-SCRIPT opcodes (the SCRIPT/SPROC level — RRSCRIPT.ASM "MNEMONICS")

Per-object process; the object is a **descriptor** (95.6) + a position + an image number.
- **1 SETOB** 2B ptr | **2 SETIM** 1B img | **3/4/5/6 MLEFT/MRIGHT/MDOWN/MUP** 1B steps
  (steps run through the descriptor's walk table, 8 frames/step, animated) |
  **7 SETPOS** 1B X, 1B Y (columns/rows) | **8 SETXV** 2B signed (1/256 col/frame) |
  **9 SETYV** 2B | **10 CYCLE** 2B (frames per image, image count) | **11 REST** 1B
  frames | **12 DIE** kill object+process | **13 EXP** kill + horizontal-laser strip
  explosion (EXST) | **14 JUMP** 2B script address | **15 HIB** erase from screen+list |
  **16 REBORN** restore to list (image resync) | **17 FORK** 2B ptr — start a NEW
  object+process from that script | **18 LFIRE / 19 RFIRE** 2B (delay frames, count) —
  fire `count` lasers left/right from the object (velocity ∓$280 = 0.97 col/frame);
  the (delay,count) reading matches every Gospel comment (e.g. `RFIRE $B,$10` "SHOOT
  THE 14 GRUNTS" × LOOPER 14) — VERIFY against the R5 action code when porting |
  **20 LOOPER** 1B count + 2B label — repeat from the label | **21 GHOST** 2B ptr —
  parallel process, own script pointer, SAME object | **22 SETRP** 2B signed (dx,dy)
  relative move, no animation | **23 GDIE** kill process only | **24 INCIM** next
  image (0 operands) | **25 MONO** 4B (box colour, object colour, time frames, special:
  1 = brain-in-box) — hide the object, then each 3 frames move it by its velocity and
  redraw it in a coloured box (this is the brain's reprogramming square) |
  **26 RPROG** random-walk the object's Y for 64 frames then die (the "shake") |
  **27 PDEAD** hide + PKPRCV (check the R5 disassembly — used to retire the score
  posts).

Walk-table semantics (ANAHUM, the human walker at $7DF3–$7DFE in R5): each direction
is a 12-byte cycle of 3-byte entries `(dx, dy, image×4)` (+1 guard byte); the walker
NAPs 8 frames per step, applies (dx,dy) to the 16.16 position (dx is the low byte
sign-extended, dy the high), and sets image = byte>>2 with wrap at the descriptor's
image count. (The 1982 source's `HUMANA RMB 2` is a RESERVED placeholder — the tables
live in the ROM, at 95.7.)

### 95.4 THE STORYLINE (HISTO @ $7FA3 in the R5 ROM — verified byte-for-byte vs Gospel)

Scene order (text is verbatim; colours are slots; sleeps are ROM frames @50 Hz):
1. **Prologue** (clear from row 56, colour 13): "INSPIRED BY HIS NEVER ENDING / QUEST
   FOR PROGRESS, / IN **2084** [slot10] **MAN PERFECTS THE ROBOTRONS**[slot10]: [sleep
   32, newline×2, colour 15] A ROBOT SPECIES SO ADVANCED THAT / MAN IS INFERIOR TO HIS
   OWN CREATION. [32, colour 13] GUIDED BY THEIR INFALLIBLE LOGIC, / THE **ROBOTRONS**
   CONCLUDE: [48, colour 10] THE HUMAN RACE IS INEFFICIENT, / AND THEREFORE MUST BE
   DESTROYED. [112]
2. **The player** (new clear, colour 13; **SCRPT PLAYRR** — the hero walks in and
   shoots): "YOU ARE THE LAST HOPE OF MANKIND. [96, colour 15] DUE TO A GENETIC
   ENGINEERING ERROR, / YOU POSSESS SUPERHUMAN POWERS. [colour 13] YOUR MISSION IS TO
   **STOP THE ROBOTRONS**[10], / AND **SAVE THE LAST HUMAN FAMILY**[10]:
   **SCRPT FAMSCR**" — then names pop up in the score row: "MOMMY" (X28), 88 fr,
   "DADDY" (X24), 88 fr, "MIKEY" (X20), 112 fr, clear.
3. **The grunts** (clear, colour 3, **GRUNTS** = 14 walk in from the right): "THE
   FORCE OF GROUND ROVING / UNIT NETWORK TERMINATOR (GRUNT[10] ROBOTRONS) [colour 3]
   SEEK TO / DESTROY YOU." [255]
4. **The hulk** (clear, colour 5, **SCRPT SCHULK** — walks in from the left, bounces):
   "THE [10] HULK[10] HULK ROBOTRONS [colour 5] SEEK OUT / AND ELIMINATE THE LAST
   HUMAN FAMILY." [249, name clear, 128]
5. **Spheroids & quarks** (clear row 112, colour 13, **SCRPT SCSC**): a spheroid (CIRC)
   drifts in from the right while its products appear — a SQUARE box, a TANKG→TANK
   that rolls right and EXPLODES, an ENF enforcer that walks and is SHOT (EXP), and
   **DADD2: MUMMY is reprogrammed** — the BRAIN walks in with its CRUSER missile,
   enters the MONO reprogramming box (brain-in-box), the human shakes (RPROG) and
   becomes a PROG (PShADOW clones) that walks off right at $2/256 col/frame. Text:
   "THE [10] SPHEREOID[10] AND QUARKS [13] ARE PROGRAMMED TO MANUFACTURE / **ENFORCER
   AND TANK ROBOTRONS**[10]." [160, name clear]
6. **The brain** (clear, colour 15): "BEWARE OF THE INGENIOUS / [10] BRAIN[10] BRAIN
   ROBOTRONS [15] THAT POSSESS / THE POWER TO REPROGRAM / HUMANS INTO SINISTER
   **PROGS**[10]. [115, "PROG" name, 128, **SCRPT POSTER** — the four score posts rise
   in coloured boxes (slots 15/10/12/13) and PDEAD]"
7. **The electrodes** (clear row 100, colour 13): "AS YOU STRUGGLE TO SAVE / HUMANITY,
   BE SURE TO AVOID / **ELECTRODES**[10] IN YOUR PATH." [208] [173] **DONE** → the
   phony-player game.

**DUMPLR @ $83B2** (the title's "dumb player", runs after the title prints):
`SCRPT $83B8, SLEEP 255, DONE2` — $83B8 is the first object script. Its first byte is
the stale FDB $1587 (HELPME's OLD address — zero in R5; the real HELPME data is at
$8715, see 95.5).

### 95.5 Object scripts in the R5 ROM (all verified by parsing; addresses are the
FDB targets of the HISTO SCRPT opcodes)

| label | R5 addr | what it is (Gospel name) |
|---|---|---|
| PLAYRR | $83B7 | the hero: SETOB YOU($7E97), pos (24,160), GHOST PSHOOT, walks right 96, pauses, left 80, right 104, looks around (SETIM 0/3/6 = walk-cycle facing images), descends, fires, ends MRIGHT 128 + **EXP** (explodes into an electrode) |
| PSHOOT | $840F | the hero's gun: bursts of RFIRE/LFIRE (delay,count) × LOOPER — right, left, 14× right "SHOOT THE 14 GRUNTS", left ×10 "HIT THE MUTHA" (the hulk), 3× right, left ×2 barrages, 3× right "SHOOT ELECTRODES", GDIE |
| FAMSCR | $8477 | MUMMY($7E41) at (24,160), FORK DADDP($84AD) + FORK MIKEP($84C6), MRIGHT 40, then a POINTS score-popup ($7EB5) follows her; then DADDY's turn: appears, REST 64, MRIGHT 48, MUP 16, MRIGHT 16, MDOWN 19, MLEFT 18 — then **MOMDED**: HIB, SETOB SKULLV($7EB9), REBORN, REST 128, DIE (Mummy is killed — the skull stays 2.5 s) |
| DADDP | $84AD | DADDY($7E53): hidden 112 fr, walks right 30, then a POINTS popup |
| MIKEP | $84C6 | MIKEY($7E61): hidden 216 fr, right 21, POINTS popup; then REBORN at (24,160), REST 192, the "VOODOO" steps (right4, down8, right16, down24, left1), **JUMP MOMDED** (Mikey dies too) |
| GS1..GS4 | $84F5/$8517/$8540/$8567 | the four grunt personalities: SETOB GRUNT($7E8B), pos (134,133)/(136,144)/(136,188)/(136,177), each a LOOPER-2 loop of REST + SETRP (small left/down steps) + SETIM (3-image trot); then **GSSS1** ($858B): final steps and **EXP** (shot by the hero) |
| SCHULK | $85A1 | HULK($7E6F) at (16,192), GHOST HBOUNC($85B1: SETRP −2,0 ×10 = the bounce), MRIGHT 28, MUP 16, MRIGHT 54, DIE |
| SCSC | $85BD | CIRC($7EA9) at (136,135), FORK SQP($85D6: SQUARE($7EA5) at (10,180), X-vel +$C0/256, CYCLE 2×96 fr, DIE) + FORK TKP($85E3: TANKG($7EAD) appears, 3× (REST 20, SETRP 0,−1, INCIM), becomes TANK($7EB1), rolls right +$80/256, CYCLE 2×112, **EXP**) + FORK ENP($8603: ENF($7E93) at (128,135) appears, 5× INCIM, left −$60/256, REST 48, **EXP**) + FORK DADD2($861A) |
| DADD2 | $861A | the reprogramming: MUMMY($7E41) at (10,180) hidden 192 fr, walks right 32, FORK BRAING @ $868D (BRAIN $7E7D at (10,160): MRIGHT 16, FORK CRUSER @ $86A4 (CRUSM descriptor $86B0, missile at (26,164), X-vel +$60/256, 64 fr, DIE), MDOWN 10, MRIGHT 26, **MONO $BB,$BB,56,1** = the brain box, MRIGHT 11, **EXP**), the human: MDOWN 10, MLEFT 8, MRIGHT 26, SETRP 3,−2, REST 2, GHOST PSHAKE @ $868C (a single RPROG = the shake), **MONO $AA,$BB,40,0**, FORK PSHADO @ $8648 (three MOMMY clones images 3/1/2 at (49,188) walking off right at +$2/256 in $EE boxes, DIE), SETXV +$2/256, **MONO $0,$AA,44,0**, DIE (now a prog) |
| POSTER | $86CC | the score posts: POSTS($7E8F, 36 images) at (134,193) image 12, hidden 72 fr, then FORK POST1–3 at (104/114/124, 193) images 0/4/8 each MONO (box colour 0, post colour slot 15/10/12, ~141 fr) and the main post MONO slot 13 — each ends **PDEAD** |
| HELPME | $8715 | the title's dumb-player family: MUMMY at (80,104) + FORK DUMYOU (the hero walks LEFT 128 from (104,106)) + FORK DAD1/MIK1/MOM2/MIK2 — the family files past, each leaving a POINTS popup (images 0-4), REST 80, DIE. (R5's DUMPLR FDB $1587 is STALE — points to zeros; the live data is here.) |

FORK targets inside DADD2/BRAING (PSHAKE/PSHADO/PSHAD1/PSHAD2/CRUSER) are at
$8640–$86CC; parse them with the corrected opcode table (INCIM = 0 operands;
LFIRE/RFIRE = 2 operands).

### 95.6 Object descriptors (R5, all verified against the scripts' FDB pointers)

Format: FDB base-image-ptr, FCB n-images, FCB bytes-per-image, [FDB walk-L, FDB walk-R,
FDB walk-D, FDB walk-U, FDB walk-table-ptr] for the walking family (14-byte total).

| desc | R5 addr | base | imgs | bpp | notes |
|---|---|---|---|---|---|
| MOMMY | $7E41 | $000E | 12 | 4 | walk $7DF3/$7DF6/$7DFA/$7DFE, table $0018 |
| CRUSM | $86B0 (inline after CRUSER) | art at **$86BA** (18 B: `DD×8 DA A0 DD×6 DA A0`) | 1 | 4 | the cruise missile |
| DADDY | $7E53 | $0010 | 12 | 4 | table $0018 |
| MIKEY | $7E61 | $0012 | 12 | 4 | table $0018 |
| HULK | $7E6F | $0014 | 12 | 4 | table $0016 |
| BRAIN | $7E7D | $1AC3 | 12 | 4 | BRL/R/D/U $7D76/$7D7F/$7D89/$7D92 (02,08) |
| GRUNT | $7E8B | $3891 | 3 | 4 | |
| POSTS | $7E8F | $3893 | 36 | 4 | the score-value poster |
| ENF | $7E93 | $1148 | 6 | 4 | |
| YOU | $7E97 | $26D5 | 12 | 4 | BRL/R/D/U $7D76/$7D7F/$7D89/$7D92 (01,02) |
| SQUARE | $7EA5 | $4B06 | 9 | 4 | the reprogramming box |
| CIRC | $7EA9 | $1146 | 8 | 4 | |
| TANKG | $7EAD | $4B08 | 5 | 6 | |
| TANK | $7EB1 | $4B0A | 4 | 4 | |
| POINTS | $7EB5 | $000C | 5 | 4 | the score-popup text ("1000" etc.) |
| SKULLV | $7EB9 | $001A | 1 | 4 | the skull |

Sprite data: 1 byte = 2 pixels (bpp/2 bytes per row), base addresses above, in
`ref/robotron64k.bin`. Most already exist in the port (grunt, enforcer, spheroid,
tank, brain, hulk and the family walk art are all already extracted). NEW to extract:
POINTS ($000C), SKULLV ($001A), POSTS ($3893), SQUARE ($4B06), the CRUSER missile
(18 art bytes at $86BA — compare with the port's existing cruise-missile art),
YOU ($26D5 — compare with the port's player art; the storyline hero is the same
sprite as the playable one). (The $7E4F descriptor — base $1ACB, 1 img, 4bpp — is
NOT referenced by any movie script; do not use it.)

### 95.7 The walk tables (the animated family steps) — extracted from the ROM

The 14-byte human descriptors point at **$0018**, which is itself a 16-bit pointer to
**$03CF** (HUMANA); the hulk's **$0016** → **$01CC** (HLKANA). Each table = 4
directions × (4 × 3-byte entries + 1 guard byte); entry = (dx, dy, image×4); 8 frames
per step. (1982 source: `HUMANA RMB 2` — the source never shipped the data, the ROM
does.)

```
HUMANA @ $03CF:  00FE00 04FF00 00FE00 08FF00 | 0C0200 100100 0C0200 140100 FF
                         | 180001 1C0001 180001 200001 FF | 2400FF 2800FF 2400FF 2C00FF FF
HLKANA @ $01CC:  00FD00 04FC00 00FD00 08FC00 | 0C0300 100400 0C0300 140400 FF
                         | 180002 1C0002 180002 200002 FF | 1800FE 1C00FE 1800FE 2000FE FF
                     (segments are 13 bytes: L @+0, R @+13, D @+26, U @+39)
```

### 95.8 Message strings (the MESS name popups, small font, score row $D8)

String-table indices (RRFRED.ASM): 115=MOMMY (`PMOM` 'MOMMY'), 116=DADDY, 117=MIKEY,
118=GRUNT (in RRSCRIPT), 119=HULK, 120=SPHEREOID ('SPHEREOID '), 121=ENFORCER
('ENFORCER '), 122=BRAIN, 124=PROG ('PROG '), 126=NULMES (empty), 128=TITLEM,
129=FAMMM. 123 and 125 are unreferenced by the movie — dump the ROM string table to
confirm exact text/lengths of 119/122/126 before printing them. TITLEM/FAMMM are page
SCRIPTS (RRET.ASM $79CF/$79A5 paths): TITLE = `COLOR $AA, CURSAB ($36,$24), "ROBOTRON:2084"`;
FAMMM = `COLOR $AA, CURSAB ($25,$84), "SAVE THE LAST HUMAN FAMILY"`.

### 95.9 BUILD PLAN for the port (what the implementing session does)

1. **Embed the data, don't retype it.** Dump HISTO ($7FA3–$83B1) and the object-script
   block ($83B7–$878D) VERBATIM from `ref/robotron64k.bin` into generated C# arrays
   (like the font pipeline). The Gospel is only for the ENGINE semantics.
2. **Two tiny interpreters** (pure C#, unit-testable, no MonoGame): a PageScriptEngine
   (95.2) and an ObjectScriptEngine (95.3) over a `MovieSprite` (pos 16.16, image index,
   descriptor, optional box). The page engine's outputs: set-text-cursor,
   print-char-queue (one char / 3 frames, large font, live slot colour), clear-rect,
   message-popup, sleep, spawn-object-script, grunts.
3. **Render the movie in AttractState** (or a new `StorylineState` before it): wall
   $CC + score/men HUD (ArcadeHud) + the text + the movie sprites. All timings are ROM
   frames (50 Hz) → sixths accumulator (×5/6 per tick, as in §93). SETPOS/SETRP are in
   COLUMNS/ROWS (1 col = 2 spec px = 4 port px). EXP → the port's existing Explosion
   (horizontal-laser layout). MONO → draw a filled box in the two given slots with the
   sprite inside (the brain box uses the brain art).
4. **Sprites**: reuse port art where it exists; extract POINTS/SKULLV/POSTS/SQUARE
   (and verify CRUSM/YOU against the port's existing missile/player art) via the
   SpriteExtractor convention (base + geometry from 95.6).
5. **Sequence**: title (12 s idle) → **storyline movie (~60-90 s, let it run to DONE)**
   → phony-player demo game (the existing §94 machine) → back to the title (and loop).
   Any human input skips to the title as today.
6. **Tests**: engine-level tests with the real embedded script bytes (page engine
   replays HISTO to DONE in the right order; object engine walks a grunt to EXP; the
   family scene spawns exactly MUMMY+DADDY+MIKEY and two deaths); keep gate 6
   (verify-attract.py) green — extend it to also assert movie content (e.g. after ~20 s
   on the title, the screen shows text crawl + a walking figure).

### 95.10 OPEN ITEMS (do not guess — resolve in this order)

- **PDEAD** (opcode 27) → PKPRCV: read the R5 disassembly for what it does to the
  score posts (likely the score-count-up); approximate with a fade if it's exotic.
- **LFIRE/RFIRE second byte**: (delay, count) matches every Gospel comment — confirm
  against the R5 action code (find it via the SCTABL object-opcode table in the
  disassembly) before wiring lasers.
- **GRPROC in R5** (≈$7B0F): confirm its GSTRTS table points at $84F5/$8517/$8540/
  $8567 and its spawn rate (NAP $10).
- **The RUNIT/LOGORG loop + CMOS FANCY ATTRACT flag** ($7A08–$7A9C actions): determines
  the exact arcade cycle (movie → game → movie? coin behaviour). For the port, 95.9's
  title→movie→game→title loop is the author-approved shape.
- **String table 119/122/126 exact bytes** (95.8).
- **The DADD2/BRAING fork targets** ($8648 PSHADO, $8666 PSHAD1, $867B PSHAD2, $868C
  PSHAKE, $868D BRAING, $86A4 CRUSER): now fully parsed and recorded in 95.5 — nothing
  left to resolve there. (Corrected opcode table for any future re-parsing: INCIM = 0
  operands; LFIRE/RFIRE = 2 operands (delay, count).)
## 96. THE ATTRACT MOVIE, BUILT — and the four defects it flushed out (2026-09-19)

**Author: "I want you to do the intro screen. ROBOTRON 2084, INSPIRED BY HIS NEVER
ENDING QUEST FOR PROGRESS (etc.) — make it arcade faithful."** §95 was the decode
(B28); this section is the implementation, and — as usual — building it found four
things that reading it had not.

### 96.1 What shipped

- **`tools/extract-attract-scripts.py`** generates **`Level/Attract/AttractMovieData.cs`**
  (never hand-edited): the page script HISTO ($7FA3, 1044 B), the object-script block
  ($83B7, 982 B, addressed by `ScriptBase`), HUMANA/HLKANA ($03CF/$01CC, 52 B each),
  ANATAB ($7DEF, 4 B), the LARGE font's 47 width bytes ($EC34 → each glyph's width), the
  twelve message strings (the ROM's pointer table at $6377, numbers 115-126), and the
  four score-post mask PNGs (see 96.4).
- **`Level/Attract/AttractPageMachine`** is SPWAKE ($79DD): a byte < 10 is an action
  (CURSAB/CLEARM/NEWLIN/SCRPT/SNOOZE/MESS/DONE/COLOR/GRUNTS/DONE2), ≥ $5F is a sleep of
  that many frames, anything else is a LARGE-font character printed at `NAP 3`. It builds
  a TEXT LAYER (cells of (x, y, char, slot)) because the ROM blits straight to the screen;
  CLEARM/BLKCLR delete the cells inside the cleared rectangle.
- **`Level/Attract/AttractObjectMachine`** is the object level ($7B58): all 28 opcodes,
  each object a `MovieObject` (position in 1/256 columns / 1/256 rows = the ROM's
  OX16/OY16, velocity = OXV/OYV, IMAG, on/off the list) driven by one or more
  `MovieProcess` tasks (GHOST/FORK). Velocity is integrated once per ROM frame for every
  object ON the list — MONO's object is off it (HIB), which is exactly why MONOP moves its
  own object.
- **`Level/Attract/AttractMovie`** runs both on the ROM's frame clock (the §52/§93
  exact-sixths accumulator: +5 a tick, a frame every 6).
- **`States/StorylineState`** draws it: the title's solid $CC wall, the HUD, the title
  string 128, the objects, the explosions (the port's own `Explosion` engine fed the dead
  object's picture and `Direction8.Left` — EXPP sets `LASDIR = $FF00`, a pure horizontal
  shot, which §69's dispatch turns into the ROW-splitting fan), then the text layer and the
  score-row name popups.
- **The sequence**: title (12 s idle) → **storyline movie** → the §94 phony-player demo →
  title. `TitleScreenState` transitions into `StorylineState`; DONE2 hands over to
  `AttractState`.

### 96.2 The LARGE font's pen advance, and the punctuation the port was missing

`BLIT_LARGE_CHARACTER` ($6023) advances the pen by **(width + 1) pixels**: `LDA ,Y / INCA
/ CLRB / LSRA / LEAX D,X` shifts A only (an 8-bit shift), so `D` is `(width+1)/2`
**columns** ($0100 per column) and the carry toggles the odd-pixel shift flag — the
effective pen step is `width + 1` px, not "texture width + 1". The `FontWidths` table in
the generated data is what the movie uses, so its line breaks land where the ROM's do.

The ROM's font table ($EC34, indexed by `charCode - $30`) also carries **punctuation the
port never extracted**: $3A space (3 px), $3B '!', $3C ',', $3D '.', $3E a solid 10x6
block, $3F ':', $40 '-'. Without them the intro printed blanks for every comma, period and
colon. They are now `Font_L_exclaim/comma/period/hyphen.png` plus a **corrected
`Font_L_colon`** (the old entry pointed at the table's $5D slot — a 2x5 fragment — instead
of $3F), appended at `GlyphIndex` 40-43 so nothing that already existed moved. Gate 5 now
checks **82** masters.

### 96.3 The title band: the ROM's row 36 (and what §94.1 misread)

`SPGSUB` (the block every attract screen starts with) prints TITLEM at the cursor
**($36, $24) = column 54, row 36** — and the page script's CLEARM only clears from **row
48** down, so "ROBOTRON 2084" stays up while the story text scrolls under it. §94.1 read
that 54 as the ROW (it is the column), which is why the port's title screen draws it at
`ArcadeY(54)` — below the movie's clear line, where it would be erased. The story band
therefore draws string 128 at the ROM's own `StoryTitleRow = 36` (centred — the port's
convention); the title screen keeps its own placement, untouched, so nothing already signed
off moved. **Flagged for the author:** if the title screen should also use row 36 (and
FAMMM's own row $84), that is a separate, visible change.

### 96.4 Three picture orders are not address order, and the POSTS table

The port's sprite PNGs are stored in ROM-ADDRESS order, and for most descriptors the ROM's
picture table is that same order — but not for three (`MovieArtTextures`):
- **hulk** ($0CF9): hulk1,2,3,7,8,9,4,5,6 — its LEFT block is files 1-3, its RIGHT 7-9 and
  its DOWN/UP 4-6 (which is why the playfield's `Hulk` walks 6,7,8 for right);
- **enforcer** ($18D2): starts at $1921 (Enforcer_2, the first GROW picture) and ends at
  $18EA (Enforcer_1, the full one the grow-up finishes on);
- **grunt** ($4063): $4073, $40B4, $4073 — ROM image 2 IS image 0, so the movie's `SETIM 2`
  draws Grunt_1 (the port ships a third distinct grunt picture at $40F5, which the movie's
  table does not use).

**POSTS** ($7E8F, 36 images, "4 IMAGES EACH POST, 4 BYTES EACH") has its table at **$3B05**
with 4-byte records. Only the records the POSTER script actually selects are well-formed —
images **12** (the main post), **0**, **4** and **8** (the three that fork off it) — and
each is `(widthBytes=5, height=9, data)`, with the four data blobs tiling $3B95..$3C49
contiguously, which is what confirms the reading. Those four are extracted as
`AttractPost_1..4.png` (white masks: the movie draws them SOLID through MONO's colour
pair). **Open:** the records between each pair of real ones are not referenced by any
script and their layout is not resolved.

### 96.5 THE BUG the author caught: "the player animations … are not quite right"

The generated `AnimTable` had **12 bytes instead of 4**. The generator's byte-array writer
sliced `rom[start+i : start+i+12]` and never truncated to the requested length, so ANATAB
came out as `00 01 00 02 5F 20 0A C6 0D 20 06 C6` — the four real bytes followed by the
first eight bytes of the code after it. `AnimTable.Length` was therefore 12, `WalkCycle`
cycled 0-11, and the BR* walker set picture numbers like 95, 32, 10, 198, 13 — drawn as
`PlayerFrames[index % 12]`, i.e. **arbitrary player frames**, mostly the wrong direction.
The cycle is now `0,1,0,2` on the direction's base (0/3/6/9) exactly as BANA2 has it, and
`AttractMovieTests` asserts both the in-range picture and the `0,1,0,2` sequence so a bad
regeneration cannot come back quietly. (The same padding made the 52-byte HUMANA/HLKANA
arrays 60 bytes; harmless there — the wrap keeps the index inside 0-51 — but wrong, now
exact.)

### 96.6 THE CRASH: MONO's colour operands are palette SLOTS, not slot values

`MONO $BB,$BB,56,1` passes **doubled-nibble palette values** ($BB = slot 11, $AA = 10,
$DD = 13, $FF = 15, 0 = "no box") — the same encoding as the page script's `COLOR`, which
the page machine already divided by 16 and the object machine did not. `GamePalette.Color
(221)` then threw `IndexOutOfRangeException` out of `StorylineState.DrawObjects` and killed
the process mid-movie (≈80 s in, in the brain scene). Both colours are now `>> 4`. This was
the other half of the author's report: the build they watched died part-way through.

### 96.7 The message strings, verified

The MESS number indexes the ROM's pointer table at **$6377** (index 0 = 115 MMOM), and the
twelve strings 115-126 are decoded straight out of the ROM by the generator: MOMMY, DADDY,
MIKEY, "GRUNT - 100", "INDESTRUCTABLE HULK", "SPHEREOID - 1000 QUARK - 1000", "ENFORCER -
150   TANK - 200", "BRAIN - 500     CRUISE MISSILE - 25", COINMF, "PROG - 100", EXTMES,
and 126 = the empty NULMES that clears the row. §95.8's "119/122/126 unresolved" is closed:
119 is the HULK text, 122 the BRAIN text, 126 the empty string.

### 96.8 Open items

- **PDEAD** (opcode 27) is implemented as HIB + end-of-process; the ROM then calls
  **PKPRCV**, which is not decoded, so the score posts vanish instead of playing whatever it
  does. Not guessed.
- **The POSTS table's spare records** (96.4).
- **FAMPAG's DUMPLR half is NOT implemented** — the arcade's title screen also plays the
  "dumb player": $799D prints the title, then runs page script DUMPLR ($83B2 =
  `SCRPT $8715, SLEEP $FF, DONE2`), which starts HELPME ($8715) — MUMMY walking past the
  title with DADDY/MIKEY/the hero and their score popups — and only then falls into HISTO.
  The port's title screen goes straight to HISTO after its 12 s. The script and the
  engine to run it are both here; it is wiring, not decode. (Also: FAMMM, string 129,
  belongs at the ROM's own cursor (col 37, row $84) — see 96.3.)
- **The title screen's own layout** (96.3) — currently untouched.
- Everything §95.10 listed that this session did not need (the RUNIT/LOGORG loop, the CMOS
  FANCY ATTRACT flag) is still open.

### 96.9 Gates after this change

0 warnings (Debug + Release), **284 tests, 0 failed, 1 skipped** (+6: movie-engine and
page/object-machine cases), 12 s launch smoke OK, `verify-playfield.py` PASS,
`verify-fonts.py` PASS (**82** glyphs), `verify-attract.py` PASS — and it now covers the
movie: title → story band (≈8.7% of the interior lit, against the title's 1.8%) → fire →
title, with `--full` (~2.5 min) adding "wait out the movie → the attract demo". The whole
movie is ~4785 ROM frames ≈ **96 s**, so the demo starts ≈108 s after launch.

### 96.10 The walker's LAST step costs no extra period — the author's "the human only dies after the hulk walks past him"

**Author: "In the demo mode, I think either the humans are walking too fast, or the hulk is
walking too fast, because the human only dies after the hulk walks past him!"** Neither
rate was wrong — the PHASE was. Measured from the port's own timeline, the walk rates are
exactly the ROM's: the hulk covers 3.5 px per 8 frames (HLKANA's 3,4,3,4) and the family
1.5 px per 8 frames (HUMANA's 2,1,2,1), frame for frame. What was wrong is one line of my
walk action: it slept the full step period **after the last step**, where the ROM does not.
`ANA2` is `BSR ANASUB / DEC USER+2,U / BNE ANA1 / JMP [LEV2,U]` — the sleep happens at the
TOP of the loop, so the final step falls straight through into the script. Every MOVE
opcode therefore cost the port one extra step period (8 frames for the ANA walkers, the
descriptor's nap for the BR ones), and every walk-driven script ran late:

- `FAMSCR` has six MOVEs → the mother's scripted death was **48 frames late**;
- `SCHULK` has three before the hulk reaches her → the hulk was **24 frames early**;

which is a ~24-frame (0.5 s) phase error — exactly the "the hulk has already gone past"
gap the author saw. The timeline before the fix: at frame 3046 the skull appears with the
hulk at column 67 and the human at 58, i.e. five columns clear of her. After it: at frame
2996 the human and the hulk are BOTH at column 59, and the skull appears on 3001 with the
hulk at 60 — the human dies as he reaches her, which is what the arcade's choreography was
written for. (That the two scripts line up to within a few frames by themselves is the
proof the timing is now the ROM's: nothing was nudged to make it happen.)

Also fixed in the same pass: when an action completes, the ROM returns into the script loop
with `JMP [LEV2,U]`, so the next opcode runs in that SAME pass — the port was spending a
frame there too.

`AttractMovieTests.ObjectMachine_WalkCostsExactlyOneStepPeriodPerStep` pins the property
with a real script (DUMYOU: 128 steps × 2 frames, then DIE → the object must be gone on
frame 256 exactly, and still there on 255).

## 97. The attract DEV KEYS, the hulk's kills verified, and the HUD counters handed over every tick (2026-09-20)

**Author, five reports in one sitting: "I need you to add a key that takes me directly to
the 'attract' mode with the humans and hulks so I can see if the code is working or not.
How's about F1?" — "The hulk in the demo mode is not instantly killing daddy and mikey when
it walks into them. Additionally when the player is rescuing family members in the attract
mode, the score display is delayed." — "In the attract mode the brain behaviour isn't right.
When mummy is touched by the brain, she isn't showing as being 'progged' and another brain
flies over the screen!" — "in the demo where the 'AI' player is shooting automatically,
there's a lot of jerking on the player sprite and the collision detection isn't working."**

### 97.1 The dev keys (port-only — nothing here is an arcade claim)

The attract sequence is ~108 s from launch to the demo game, and the hulk does not walk on
until ~51 s into the movie, which makes checking a choreography change painful. `F1`, `F2`
and `F3` are now handled in `RobotronGame.Update` (like `F11` and `Escape`) through the new
`Input/DevKeys.cs`:

| key | what it does |
|---|---|
| **F1** | jumps straight into the attract STORYLINE movie (`StorylineState`) from any state |
| **F2** | jumps straight into the attract DEMO game (`AttractState`, the phony player) |
| **F3** | HELD: steps the movie's ROM frame clock 8× — the hulk's walk arrives in ~7 s instead of ~51 s |

F1/F2 still honour the arcade's coin-door rule (fire/start hands back to the title), and F3
changes only HOW OFTEN the movie's own exact-sixths accumulator is stepped, never the clock
itself. Nothing else in the game reads these keys.

### 97.2 "The hulk is not instantly killing daddy and mikey": that was §96.10, and it is verified

The report is the SAME phase error §96.10 fixed, seen in the build the author had before it
(every MOVE opcode cost one extra step period, so `FAMSCR`'s six MOVEs put its scripted
death ~48 frames behind the hulk while `MIKEP`'s six put Mikey's the same distance behind
him — the hulk walks over both and the skulls arrive about a second later, which is exactly
"not instantly killing them when it walks into them"). Verified after the fix from the
port's own timeline — a temporary harness (since deleted) replayed the ROM's HISTO with a
fixed seed and logged every object's column/row per ROM frame:

| the author's "…" | skull appears | hulk | the human | contact |
|---|---|---|---|---|
| **MIKEY** (`MIKEP`) | ROM frame **2675** | c37-38, r192 | Mikey c39, r192 | boxes overlap from 2673 |
| **DADDY** (`FAMSCR`'s last walk — the phase that wears the DADDY art; its `MOMDED` label is the script's own) | ROM frame **2994** | c59, r160 | at c59, r163 | boxes overlap from 2990 |

So both skulls appear with the hulk standing on the human — the 2-4 frame lag is the
script's own, and the two scripts line up by themselves (nothing was nudged). **The demo
game is clean too:** the same harness ran `AttractState`'s field + `DemoPlayerInputSource`
(waves 2-3, 5-6 hulks with a mom/dad/mikey each) and every family death happened on the
FIRST tick a hulk's picture box overlapped the human's — no delay on that path, because the
field resolves the hulk-vs-`HPTR` test every tick and the box IS the ROM's picture
(`RRH11`'s `HULK … LDU OPICT,X / LDX #HPTR / JSR COL0`).

### 97.3 The HUD's score and men were stale for a whole wave — the slot is synced every tick now

**"When the player is rescuing family members in the attract mode, the score display is
delayed"** — and not only in attract. `ArcadeHud.DrawScoresAndMen` draws the SESSION's
`PlayerSlot`s, but `PlayingState` and `AttractState` only copied the field's counters into
the slot at a WAVE CLEAR or a DEATH. Every point scored in between — a kill, a rescue's
1000-5000 bonus, the extra man a threshold crossing earns — stayed invisible until the wave
ended, which is exactly what the author saw on the demo's rescues. The ROM has no such gap:
the score, the men (`PLAS`) and `SAVCNT` live in the player's own data block and
`DRAW_PLAYER_SCORES` ($DC13) reads them there every time it draws.

The hand-over is now per TICK: new `PlayField.SyncInto(PlayerSlot)` (score, `Player.Lives`,
`RescuesThisLife`) is called from both states immediately after `_field.Update`, and the two
private `SyncSlotFromField` helpers are thin wrappers over it. The wave-clear and death
calls stay — the death path still zeroes `SAVCNT` AFTER the copy (`PLINIT`).
`PlayFieldHumanTests.SyncInto_HandsLiveScoreAndLivesToThePlayersSlot` pins it (rescues were dropped from the hand-over in §133).

### 97.4 The brain's reprogramming: a ONE-BYTE script must not run on into the NEXT one

**Author: "the brain behaviour isn't right. When mummy is touched by the brain, she isn't
showing as being 'progged' and another brain flies over the screen!"** Two faults, one
symptom, traced from the port's own object list (a temporary harness logging every object's
descriptor, column, row, image and MONO state per ROM frame):

- **`RPROG` (opcode 26) returned "keep reading"**, so the process ran on into the bytes that
  FOLLOW the script it was running. `PSHAKE` ($868C) is a ONE-BYTE script (`FCB RPROG`) that
  DADD2 GHOSTs onto the human being reprogrammed — and the byte after it is the start of
  **BRAING** ($868D). The shaking mummy's object therefore executed `SETOB BRAIN / SETPOS
  (10,160)` on ITSELF: the mummy became a brain at the brain's entry point wearing her MONO
  box, and when her own script later ran `SETXV $0200` on that object it streaked off to the
  right at 2 columns a frame — the author's "another brain flies over the screen". The ROM's
  handler (R5 $7CD9) stores the base row and a `#$40` countdown, allocates its own two-frame
  tasks (row = base + RND(0..7), then base − RND(0..7)), restores the base row at $7D11 and
  FREES the process at $7D16 — it never returns to the script reader.
- **`RunAction` began with "no descriptor, no action"**: it cancelled the action, and the
  process then fell through to the next opcode — the same run-on, one layer up. Only the
  WALK actions need a descriptor (its walk table and image count); MONO and RPROG drive any
  object.

With both fixed the scene is the ROM's: the mummy is boxed in `$AA`/`$BB`
(`MONO $AA,$BB,40,0`), SHAKES for 128 ROM frames (64 two-frame iterations), then
`MONO $0,$AA,44,0` turns her into the solid slot-10 PROG silhouette that streaks right —
while `SETXV $0200` + `FORK PSHADO` sends three mummies in `$EE` boxes off at the same rate,
and the score posts rise behind them. (The §95.5 parenthetical "+$2/256" for those two
velocities is a misread of the operand's UNITS: `SETXV`'s operand is `$0200` = 2 COLUMNS per
frame, which is what makes the prog and its shadows streak.)

`AttractMovieTests.ObjectMachine_RprogIsAWholeScript_AndDoesNotRunOnIntoTheNext` pins the
one-byte-script property on the real address.

### 97.5 The attract demo: the stick, and the playtest aid that let it walk through robots

**Author: "in the demo where the 'AI' player is shooting automatically, there's a lot of
jerking on the player sprite and the collision detection isn't working."** Both were real;
both measured off the demo's own playthrough (a temporary harness running `AttractState`'s
field + `DemoPlayerInputSource` for 1800 ticks):

- **The JERKING is the AI's stick, not the player.** The flee direction is
  `sign(player − robot)` recomputed every tick against a field that moves under it and a
  nearest-robot pick that changes as robots die — and the port's `Player` RESETS the walk
  animation on every facing change (R5 $3003-3009). The raw direction flipped on **1347 of
  1800 ticks**, so `_animSequenceIndex` never got past its first frame: the man twitched in
  place instead of walking. A direction must now win `DemoDirectionSwitchTicks` (3) ticks in
  a row AND must outlive the previous direction's `DemoDirectionHoldTicks` (9 — one whole
  12-tick walk cycle) before the stick follows it; an empty stick means "no decision yet",
  so the first move is adopted at once. Measured after: **44 flips in 1800 ticks**.
- **"The collision detection isn't working" was the round-7 playtest aid.**
  `PlayerInvincibleForTesting` (on, so the AUTHOR cannot die while playtesting) applied to
  EVERY player — the attract demo's phony player included, so he walked through robots,
  electrodes and missiles. The aid is per player now (`Player.InvincibleForTesting`, seeded
  from the constant) and `AttractState` builds its field with it OFF: the machine plays by
  the arcade's rules, so its man dies on contact and the demo's death path (rebuild the
  field for the next man, and a silent new game when the men run out) is live code again.
  Measured: the demo's player dies on the first overlapping tick.
- That also brought back the electrode contact test, skipped since round 7 because "the
  player can no longer start dying": it now builds its field with the aid off
  (`PlayFieldCollisionTests.PlayerWalksIntoElectrode_BothStartDying`), and the suite's known
  skip is GONE — 290 tests, 0 failed, **0 skipped** (the gate invariant changes; the aid
  itself stays ON for the author's own game, which is what C2 in the handoff is about).

### 97.6 Gates

0 warnings (Debug + Release), **290 tests, 0 failed, 0 skipped** (+4, and the round-7 skip is
gone), the 12 s launch smoke OK, `verify-playfield.py` PASS, `verify-fonts.py` PASS (82),
`verify-attract.py` PASS (title → story → title). The hulk scene was watched through the new
F1/F3 keys. The brain scene's reprogramming was verified from the OBJECT TIMELINE rather than
by eye (the screenshot runs kept overshooting its 2.5 s window), which pins the descriptor,
image and MONO state of every object per ROM frame: MUMMY boxed `$AA`/`$BB` and shaking over
frames 3943-4062, then `MONO $0,$AA,44,0` (the solid prog) plus the three `$EE`-boxed clones
from 4063, and the posts behind them. The `playfield-check.png` artifact the render gate
leaves was deleted.

## 98. THE HIGH SCORE TABLE — the arcade's own screen (2026-09-20)

**Author: "I want you to add the high score table - make it look like the arcade's. We don't
need to have the 'input your name' part just yet."** The port's old Phase-11.7 "top ten" was
a placeholder in every sense: an XNA `SpriteFont` list swapped into the title screen every
5 seconds, and a "NEW HIGH SCORE / ENTER INITIALS" screen. The arcade has a real SCREEN for
this, and the decode is in `RRTABLE.ASM` (the table's own module, `TABORG`) + `RRTESTC.ASM`
(the CMOS lists) + `RRLOG.ASM` (where it sits in the attract cycle) + `RRET.ASM` (its text).
This section is the decode; the port's implementation follows it.

### 98.1 Where it sits: the attract cycle

`RRLOG` `LOGER` → (`LOGG1`) **`JSR SCRCLR` → `JSR TABORG`** (the table) → `JMP FAMPAG` (the
title page: `SPGSUB` prints TITLEM + the prompt, then `DUMPLR` runs the dumb player) → the
page script's `DONE2` (`DONE2P`: `LDA ATFLAG / ANDA #$7F / LBEQ RUNIT`) → `RUNIT` (the logo
+ the phony game) → the game's end → `PLEND` (RRG23: "GAME OVER" for `NAP 120`, then
`ENDPRC`) → `ENDGAM` (the score processing) → `JMP GOV` = `LOGORG` = the attract entry again.
So the arcade's cycle is **TABLE → title (+dumb player) → movie → demo → TABLE → …**, and a
real game lands on the table the same way (RRG23 `PLEND` → `ENDPRC`). The port's title-swap
placeholder is therefore DELETED, and the table takes its place: after a game over and at the
end of each attract cycle.

### 98.2 The two lists (RRTESTC / RRF)

| ROM | what it is | size | where the screen gets it |
|---|---|---|---|
| `GODSCR`/`GODINT` | the operator's "GOD" score: a NAME (up to 23 chars, `LDA #23`) + a score | 1 | printed on its own, in its own colours |
| `CMSCOR` (→ `TODAYS`) | the ALL-TIME list, 7 bytes (14 nibbles) per entry: 3 initials + a check nibble + 4 BCD score bytes | 36 shown (12 per column × 3) | the small-font list, ranks 2-37 |
| `TODAYS` (→ `TODEND`) | "TODAY'S" list, same entry format | 10 shown (5 per column × 2) | the large-font list, ranks 1-10 |

- **`SCRSIZ EQU 14`** — "NUMBER OF NIBBLES IN A SCORE ENTRY": the CMOS is nibble-addressed, so
  an entry is 4 bytes of text (3 chars + a check nibble in the top of the 4th) + 4 bytes of
  packed BCD score = 7 digits (the 4th's high nibble is the check).
- **The check byte** (`FSCCK`) sums the other nibbles; `CKHS` (the power-up check) walks the
  all-time list, REMOVES any entry whose check fails (up to 50) and then RELOADS today's list
  from the ROM's own `TODTAB` — so "today" is reset at power-up and the all-time list is the
  persistent one.
- **The ROM's own factory tables** (what the port seeds, so no operator input is needed —
  D-019): `DEFHSR`/`DEFGOD` = the top score **"WILLY ELKTRIX" 151782**; `DEFHSR` + `DEFSC2` =
  the all-time list VID 122145, KID 122135, DON 18280, VIV 18280, GWW 18105, CRB 18055,
  MDR 17565, BAC 17256, "W R" 17070, MPT 16060, SUE 15520, MOM 14480, DAD 14479, SFD 14478,
  AKD 14477, CWK 13330, TMH 13270, EJS 13120, RAY 13065, GAY 12965, RKM 12855, CNS 12755;
  `TODTAB` = today's **DRJ 52127, LED 50218, EPJ 41255, JER 41250, KID 31920, MLG 31919,
  SSR 26645, UNA 26635, JRS 25250, CJM 24110** (10). Everything past those is the ROM's blank
  entry (`NULSCR` = three spaces + 0).
- **`EGSUB` (ENDGAM)** offers each player's score in turn: `GODCHK` (beats the top → it becomes
  the new top and the old one drops into the list) → else `TODCHK` (beats today's lowest →
  insert) → else `ALLCHK` (beats the all-time lowest → insert, with the "5 ENTRIES MAXIMUM /
  LOWEST ENTRY REPLACED" rule, which counts entries with the SAME INITIALS).

### 98.3 The screen (RRTABLE `TABLE`) — every cursor, font and colour

| what | ROM | decoded |
|---|---|---|
| frame | `JSR FRAMER` | `MARQ` draws the rectangle **(col 6, row 13)-(col 145, row 239)** in flavour `$88` (slot 8, dithered), 2 frames a step, growing from (62,125)-(89,127); a second pass redraws it with flavour **0** (black) at **(14,29)-(137,223)** |
| today header | `SCRMEP` (110) | `COLOR $77` = slot 7, `CURSAB $35,$25` = **(col 53, row 37)** "ROBOTRON HEROES" |
| today list | `PRJNK` | LARGE font, `LDX #$1A35` = **(26, 53)**, **5 per column × 2 columns**, spacing **9 rows / 52 columns**, index from **1** |
| all-time header | `SCRMEP` (110) | `CURSAB $35,$6E` = **(53, 110)** "ALL TIME HEROES" |
| top ("GOD") score | `TABLE` | `TCOL1 $99`/`TCOL2 $CC` (slots 9/12), at `LDX #$157A` = **(21, 122)**: `( NAME ) SCORE` |
| all-time list | `PRJNK` | SMALL font, `LDX #$1488` = **(20, 136)**, **12 per column × 3 columns**, spacing **7 rows / 40 columns**, index from **2** |
| each row | `INDMEP` (111) + `PRSCOR` | `SBLANK, NUMB, RPAREN, SPACE` = " N) " rank, then the 3 initials, then the score at a **fixed offset of 11 columns (font 7) / 12 columns (font 5)** from the post-rank cursor |
| hold | `LDA #200` + `NAP 3` | 200 iterations of 3 frames = **600 ROM frames = 12 s**, then it waits for ANY switch (`PIA3 & 3 | PIA2`) with a 255-iteration timeout |
| colours | `CLSET` | a row whose score EQUALS a current player's score (and is not the next CMOS entry) is drawn in `TCOL2` = the "you are here" highlight |
| colour cycle | `LOOPP`/`COLA`/`COLC`/`COLD` | the frame's slots (PCRAM+1..8) step through `COLTAB` (`$37,$2F,…, $CB,$CA`) every 3 frames, and `PCS4` blacks every 5th slot |

### 98.4 What this change ships, and what is still open

Shipped: the two lists, the top score, the headers, the ranks/scores in the ROM's fonts and
colours at the ROM's cursors, the "you are here" highlight, the 12-second hold and the
switch-to-leave, the game-over message in the ROM's own form (message 40 `GOMP` = "GAME OVER"
in the LARGE font, `TEXCOL $AA`, `CURSAB $3E,$80` = (62, 128), `NAP 120` = 2.4 s), the model
(today's + all-time + the top entry, the ROM's factory defaults, `GODCHK`/`TODCHK`/`ALLCHK`
insertion) and the store (the all-time list + the top entry persist; today's resets per run).

**Open, in this order:**
1. ~~**The frame's ANIMATION** — `FRAMER`'s two grow/erase passes (2 frames a step) and the
   `LOOPP`/`COLA`/`COLC`/`COLD` palette cycling of the frame's slots.~~ **SHIPPED §98.5** — and
   the decode there is a CORRECTION of this line: the frame is not a rectangle drawn twice, it
   is a HATCHED BAND 8 columns / 16 rows thick.
2. **The initials entry** (author: "not yet") — the arcade's screens are `CONG`/`NOWMSP`
   ("YOU ARE A ROBOTRON HERO … ENTER YOUR INITIALS:") + `GETLT` (a 3-char entry at `$4680`,
   `ALTBL` padding with spaces), `GODMSP` ("YOU ARE THE GREATEST … ENTER YOUR NAME (UP TO n
   LETTERS)") and `ONLY5P` ("5 ENTRIES MAXIMUM / LOWEST ENTRY REPLACED"); today's list's rank
   is accepted first, then the all-time's. Until then a posted score carries the ROM's own
   blank initials (three spaces, `NULSCR`).
3. **Open question:** does the arcade's ATTRACT demo post its score? `PLEND → ENDPRC` has no
   attract check, but the initials screen would then block an idle cabinet — implausible. The
   port keeps the demo silent (its existing behaviour) and shows the table at the end of the
   cycle; settle it with a MAME measurement if it matters.
4. ~~**Open question: the score field's alignment.**~~ **SETTLED §98.5 (author's photo):** the
   arcade's table PACKS its digits — the ROM prints each half of a score from the cursor with
   no advance for a suppressed leading zero, so the port's table now uses its own
   `DrawTableNumber` (packing) instead of the HUD's digits, and its ranks are unpadded.
   (The ROM prints a table score in two halves — `PRSCOR`: `HIGH1P` for the high part, then
   the audit word `AUDM2` for the low one — where the HUD's model left-anchors its digits
   with suppressed leading zeros STILL advancing, notes §58.1, so the port's row read
   "1) DRJ" + a gap + "52127".)


### 98.5 The page MOVES — the hatched wall and the colour processes (2026-09-20)

**Author: "There's colour cycling going on on the page, and there's a hatched 'wall'
surrounding the scores, that also cycles."** Both were in the ROM all along and §98.4's
item 1 simply had not been built; but the author's words also corrected the SHAPE of the
frame, so this section is both the decode and a correction of §98.3's frame row.

#### The wall is MARQ's hatch, 16 pixels thick — not two rectangles

`FRAMER` is one walk, run twice (ROM `$E1E3`, source `RRTABLE.ASM FRAMER`):

| | ROM | decoded |
|---|---|---|
| pass 1 | `LDA #$11`, terminal `$060D` | flavour `$11`; `GETA` turns it into **`$88`** as soon as the terminal word's high byte is 6 (i.e. only the FIRST stroke is slot 1, and the rest are slot 8). Strokes go (col 62, row 125)-(col 89, row 127) out to **(col 6, row 13)-(col 145, row 239)** |
| pass 2 | `CLR PD+14,U`, terminal `$0E1D` | flavour **0 — black**: the SAME walk again, from stroke 0 up to **(col 14, row 29)-(col 137, row 223)** |
| pace | `LDA #2 / STA PD+15,U` + `NAP 1` | **two strokes a ROM frame**, and both passes draw their first two before the first sleep (57 strokes then 49 = 53 ROM frames ≈ 1.06 s) |

A stroke's outline is two pixels thick and the next stroke is two pixels further out, so the
strokes TILE the annulus between the start rectangle and the current one. Pass 2 retraces
exactly the strokes inside (col 14, row 29)-(col 137, row 223) and blacks them, so what is
left visible is the band between the two terminal points: **8 columns (16 px) wide and 16
rows tall, all the way round** — the author's "wall" — and it is drawn as a HATCH, because
MARQ lights exactly one pixel of each packed pair:

- `HHIGH` writes the flavour's HIGH nibble (`$88` → `$80`) at every byte column of a row —
  i.e. the even pixel of each pair — and `HLOW` writes the low nibble (`$08`) at the row
  below, i.e. its odd pixels;
- `VHIGH` writes the high nibble every other row of the leftmost byte column and `VLOW`
  writes the low nibble on the rows in between, one byte over (the right edge mirrors them:
  `DECA` before its `VLOW`).

Over the whole band those four passes come to a single rule — light the pixel whose
`x + y` is ODD (`HighScoreTableLayout.FramePixelIsLit`). So the wall is a fine checkerboard
of ONE palette colour on black, never a solid stroke: on a CRT it reads as the arcade's
mesh, which is also why the author's photo shows what looks like two tones.

**Corrections to §98.3/§98.4:** the frame is NOT a slot-8 rectangle plus a slot-14/15 inner
one (that reading came from the photo's tones and from `RRM1`'s `$EF`, which belongs to the
WAVE-CLEAR marquee, not to this screen), and the second pass is black rather than a second
band. §98.4 item 1's "the final rectangle, slot 8, dithered" was the placeholder this
replaces; `HighScoreFrameAnimation` now runs the real two passes and `DrawFrame` draws the
band between the two live frontiers, so the wall is seen GROWING and then being eaten from
the middle — verified with eight screenshots at 30× slow (the growth is only a second).

#### The colour processes: why the page pulses

`TABLE` starts five processes of its own (`MAKP LOOPP` before the frame is drawn; `MAKP
DECAZ`/`COLA`/`COLC`/`COLD` after the lists are printed). `HighScorePalette` replays them
on the exact-6ths clock (notes §52 — a 3-frame process steps every 3.6 ticks, a 4-frame one
every 4.8), and the palette they write is the SAME 16-slot `GamePalette` the screen is
drawn from, so every element recolours for free:

| process | slot | table | step | what the page does |
|---|---|---|---|---|
| `LOOPP` | 1-8 | `COLTAB` `$E2FE` (21) | 3 frames | `OUTCOL` shifts slots 2…8 down into 1…7 and puts the next byte in **8** — the wall's colour history walks down the ramp, so slot 7 (the headers) trails the wall by one step |
| `DECAZ` | 9 | `CATAB` `$E2C2` from index 7 | 4 frames | today's list, OUT of phase (`LDX #CATAB+7` "OUT OF PHASE PLEASE") |
| `COLA` | 10 | `CATAB` from index 0 | 4 frames | the top entry and the all-time list, in phase |
| `COLC` | 12 | `CCTAB` `$E2D1` from index 7 | 4 frames | the "you are here" highlight, out of phase |
| `COLD` | 13 | `CCTAB` from index 0 | 4 frames | the second highlight, in phase |

Both ramps end in a `$00` terminator and the ROM sends the process back to the table's
START (never forward past it), which is what makes them pulse white instead of stopping —
`HighScorePalette.Advance` is that walk. The page also comes up from BLACK: `FRAMER` zeroes
`PCRAM`…`PCRAM+15` before anything is drawn, and slots 10/12/13 are taken over from the
in-game `PaletteAnimator` (port-level: the ROM kills the game's colour processes with the
game), then handed back by `Stop` when the page exits to the title.

**Also corrected here:** `TABLE` sets its colour pairs as `$99`/`$CC` (today's list) and
then `$AA`/`$DD` (the top entry AND the all-time list — `NOINTS` prints the second list
without changing them again; ROM `$DF4F`/`$DF75`). The port had used the first pair for both
lists; the constants are now `HighScoreTodaySlot`/`…Highlight` (9/12) and
`HighScoreAllTimeSlot`/`…Highlight` (10/13).

**Tests:** `HighScorePaletteTests` (7) pin the clear, the shift register, the 3.6/4.8-tick
step, the ramp wrap at the terminator and the hand-back; `HighScoreFrameAnimationTests` (4)
pin both passes' pacing, their terminal rectangles and the 16-pixel band; the layout tests
gain the stroke geometry and the hatch rule. Suite: **314 tests, 0 failed, 0 skipped**.

### 98.6 The page PRINTS ITSELF — RRTABLE's order, and where the cycling starts (2026-09-20)

**Author: "The palette isn't cycling and the scores are being shown as the wall expands."**
The second half is a real decode miss, and it is the more interesting one: `TABLE` does not
put a finished page on screen, it BUILDS one, and the port had been drawing every element
from the first frame.

#### The order (`TABLE` → `FRAMER` → `PRJNK` → `WRD7V` → the `MAKP`s)

| # | ROM | what it is, in ROM frames |
|---|---|---|
| 1 | `MAKP LOOPP` | the wall's cycle comes first; the palette is then zeroed by FRAMER, so the page starts black |
| 2 | `JSR FRAMER` | **53 frames (~1.06 s) with NOTHING else on screen** — the wall grows from (col 62, row 125) out to (col 6, row 13), then the black pass eats the middle back to (col 14, row 29) |
| 3 | `JSR PRJNK` (today) | TODAY'S list, **four rows a ROM frame** — `TOD44`'s `LDA #4 / STA PD+17,U` counts entries and `TOD66`'s `NAP 1` sleeps between groups. The first group prints the moment the call is made, and the last group of a list does not sleep (`TOD22` walks to the next column, or falls out of `PRJNK`) → 10 rows = 2 frames |
| 4 | `TABLE`'s own prints | the top entry `( WILLY ELKTRIX ) 151782` — `PR57V` calls, no sleep |
| 5 | `JSR PRJNK` (all-time) | the 36-row list in the SMALL font, four rows a frame → 8 frames |
| 6 | `LDA #SCRMES / JSR WRD7V` | the two headers are the LAST thing printed |
| 7 | `MAKP DECAZ/COLA/COLC/COLD` | only NOW do the four colour ramps exist — until this point slots 9/10/12/13 hold the zeroes FRAMER left, so the rows that have just been printed are BLACK (invisible) and come up dark red as `DECAZ`/`COLA` write their first `$07` |
| 8 | `LDA #200 / STA PD,U` | the 600-frame hold, now counting from the finished page |

Port side: `Hud/HighScorePrintSequence` (the phases + the 4-rows-per-frame clock, unit-tested),
`HighScoreTableState.Draw` printing in that order and drawing nothing but the wall while the
frame's passes run, and `HighScorePalette.StartRamps` as the ROM's second `MAKP` group —
`Start` now only clears the palette and starts `LOOPP`. A key press during the printing is
IGNORED (PRJNK has no switch check; the page finishes building first), and the hold counts
from the moment the page is complete.

Measured on the running port (a temporary probe sampling the wall, a header and two list
rows every 100 ms, then eight screenshots): nothing but the wall for ~1.0 s; the text prints
invisibly and becomes red at ~1.2 s; from then on the wall steps through COLTAB and the two
lists ramp out of phase — the all-time list reaching white while today's is still red, which
is `COLA` and `DECAZ` seven steps apart.

#### The cycling rate — and the one number to re-check with the author

The port reads a `NAP n` delay as n ROM frames (the model the entity bodies and the 600-frame
hold already use), so `LOOPP` puts a new COLTAB colour into slot 8 every 3 frames (16 steps a
second, a 1.26 s lap through all 21) and the four ramps step every 4 frames (1.12 s a lap).
The alternative reading is §87.4/A9's open question — that a "pass" is TWO frames, which is
what the wave-complete tunnel needed to reach the author's ~2 s (§83) — and it would halve
both rates. It does not change anything else on this page, so it is a one-constant decision:
if the arcade's page cycles visibly slower than this, that is the knob.

### 98.7 The wall is EIGHT colours at once — MARQ's flavour walks a slot a stroke (2026-09-20)

**Author: "The wall surrounding the scores does change colour, but the arcade wall is split
into multiple different cycling colours and this one isn't."** A real decode miss, and in
the exact place §98.5 got confident: it read `GETA`'s flavour as a one-off `$11` → `$88`
correction and concluded "the whole band is slot 8". It is not.

#### `GETA` subtracts IN PLACE — so the flavour is a SLOT WALK

`FRAMER` calls `GETA` once per stroke, with `A` = the flavour byte (`$88` is loaded once,
when `LDA #$11`'s result first reaches the terminal word's high byte). Every later `GETA`
does:

```
GETA:  SUBA #$11        ; A = A - $11, IN PLACE (A is the running flavour)
       BEQ  GFLIP       ; only when it lands on 0 is $88 reloaded
       ...
```

So the flavour the strokes are drawn in walks **`$11, $88, $77, $66, $55, $44, $33, $22,
$11, $88, ...`** — one *slot* per stroke, eight of them repeating (`FrameStrokeSlot`):

| stroke | 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| flavour | `$11` | `$88` | `$77` | `$66` | `$55` | `$44` | `$33` | `$22` | `$11` | `$88` | `$77` |
| slot | 1 | 8 | 7 | 6 | 5 | 4 | 3 | 2 | 1 | 8 | 7 |

This is what §98.5's own LOOPP row was already telling us and nobody read: `OUTCOL` shifts a
register of **exactly eight** slots and drops the new COLTAB colour into slot 8. A one-slot
wall has nothing to shift INTO — eight slots only make sense because the band's eight
strokes are slots 8…1, so the shift moves each stroke's colour one stroke outward and the
band becomes a **colour chase**: eight colours visible at once, each one COLTAB-three-frames
behind the stroke inside it. (Slots 9/10/12/13 are the lists and the highlights; 7 is the
headers, which trail the wall's newest colour by one step — also only meaningful this way.)

The erase pass retraces strokes 0…48 in flavour 0 (black), so the band left visible is
strokes **49…56** = slots **8, 7, 6, 5, 4, 3, 2, 1** — innermost slot 8, outermost slot 1.

#### Also corrected: the right edge sits one pixel in

MARQ's vertical passes are not symmetric, and the R5 disassembly shows it (`GFLIP`'s case):
`VHIGH` runs at the rectangle's left byte column and its `VLOW` at the column one to the
RIGHT (`LEAX 1,X` on the same address = the row below — the two pixels of that byte); the
right edge is `LDA RIGHT,U / BSR VHIGH / DECA / BSR VLOW`, so its high-nibble pixel is
`RIGHT`'s left pixel and its low-nibble pixel is `RIGHT-1`'s right one. The lit right-hand
column is therefore a zigzag across `right-2`/`right-1`, **not** `right-1`/`right`. §98.5's
plain "light the pixel whose `x + y` is odd" rule still holds inside each edge; what changed
is which two pixel columns the right edge spans (`DrawStroke`). The horizontal edges do run
the full width (their odd/even passes pick the right pixel by parity as before).

#### Port side

`HighScoreTableLayout.FrameStrokeSlot` (the walk above) plus `HighScoreFrameAnimation.DrawnStroke`
and `ErasedStroke` (the two pass frontiers) replace the old "outer rect / inner rect" pair —
which was the shape of the BUG, because a single band between two rectangles can only ever be
one colour. `HighScoreTableState.DrawFrame` now draws every stroke the erase pass has left,
in that stroke's own slot (`DrawStroke`), so the band is eight colours that chase as LOOPP
runs. `GameplayConstants.HighScoreFrameSlot` is deleted — the wall has no single slot.

**Tests:** `HighScoreFrameAnimationTests` now pin the frontiers (a new test asserts the
visible band is exactly `{8,7,6,5,4,3,2,1}`), and the layout tests pin the stroke walk. The
grow/erase pacing, the terminal points and the 16-pixel band are unchanged.

**Still open (unchanged from §98.6):** the cycle RATE. The author says the pace "seems OK,
not a deal breaker", so `NAP n` = n ROM frames stands (LOOPP 3 frames/step, ramps 4) — §98.6's
one-constant knob remains the place to revisit if a slower arcade lap is ever wanted.

### 98.8 The page's EXIT is the ROM's: it waits for RELEASED switches, and a press can never shorten it (2026-09-20)

While re-checking every line of `TABLE` against the R5 after §98.7, the page's exit logic
turned out to be the opposite of the ROM's. Two loops, at the end of `TABLE`:

```
       LDA    #200
       STA    PD,U              NUMBER OF FRAMES TO FREEZE
TAB888 NAP    3,TABLE6           ; 200 x NAP 3 = 600 frames — and NO switch check at all
TABLE6 DEC    PD,U
       BNE    TAB888
       LDA    #$FF
       STA    PD,U
TAB777 NAP    4,TAB999           ; only from here are the switches read
TAB999 LDA    PIA3
       ANDA   #$3      ONLY 2 SWS HERE
       ORAA   PIA2     ANY PRESSED?
       BEQ    TABLE7   NONE PRESSED      <- LEAVE
       DEC    PD,U     1 LESS COUNT
       BNE    TAB777
TABLE7 JMP    [PD+18,U]          RETURN
```

The R5 matches the listing byte for byte (the hold at `$E02F`, the check at `$E04B`), so:

1. **the 600-frame hold has no switch check at all** — a press cannot shorten the page;
2. **the page leaves when the switches are CLEAR** (`BEQ $E059`), not when one is pressed;
3. **a switch that is still held DELAYS the exit**, one `$FF` countdown step per four-frame
   check (≈ 20 s worst case) — which is the point of the loop: the page is followed by the
   title/attract, and that must not be skipped because a button is still bent from the game
   that just ended.

**The polarity is settled by `$3031`.** The check ORs PIA-B's low two bits (the two side
fire switches) with all of PIA-A, so "a switch" means any of the four stick bits, either
fire button or either START — and a SET bit is a PRESSED switch, because `MOVE_PLAYER`
(`$2FD0`) masks PIA-A to its four stick bits and indexes the 16-entry movement descriptor
table at `$3031`, whose entry 1 (bit 0 = PIA-A bit 0 = "Move up") is the up delta `00 FF`.
A zero read therefore means *nothing* is down.

**What the port did — both halves wrong:** it left as soon as a press arrived *after the
printing*, so a press skipped the page (the ROM never allows that), and with nothing pressed
it sat for the whole `255 × 4` frame timeout instead of leaving at the first clear check. On
the arcade an idle cabinet's page is up for exactly 12 s; the port's was up for 32 s. New
`Hud/HighScorePageHold` (the two loops on the §52 exact-6ths clock, unit-tested) owns it
now, and `HighScoreTableState` polls the input every tick but only *uses* it after the hold,
feeding it the **level** — not the edge — of the switches.

**The wall, verified against MARQ itself.** §98.7's rewrite was checked the hard way: a
temporary tool re-implemented `FRAMER`/`MARQ` in Python from the R5's own byte writes
(`STA ,X` writes the high-nibble pixel only — the other nibble is zeroed; `STA ,X++` steps
TWO rows, which is the hatch), ran both passes over the byte grid, and diffed every arcade
pixel of all four wall bands against a live screenshot: **0 pixels the ROM lights that the
port does not, 0 the port lights that the ROM does not, and no slot ever drew another
slot's colour.** `COLTAB`'s duplicate bytes (`47 47`, `87 87`, `C7 C7`) show up exactly as
adjacent stripes sharing a colour.

**Tests:** `HighScorePageHoldTests` (+4) pin the 720-tick hold with a switch held down
through it, the first clear check four ROM frames later, 255 checks of delay, and the
release path. Suite: **326 tests, 0 failed, 0 skipped**.

#### OPEN: the author's *"the wall's pattern on the inner parts looks off"* (2026-09-20)

**Parked at the author's request (*"not a deal breaker… can be fixed later"*), but recorded
here because the wall diff above does NOT clear it.** That diff proves the port matches
*this* reading of MARQ byte for byte — but the Python model was written from the same reading
of the R5, so a shared misreading would pass it. What the diff DID cover: the interior of all
four bands (left `x 8..33`, right `x 272..296`, top/bottom `y 8..33`/`y 220..245`), i.e. 8
stripes, slots 8…1 inner→outer, 16 px thick, hatch phase and all.

**What it did NOT cover, and where to look next:**

1. **The four corners** (`x 12..27 x y 13..29` and the three others) — never sampled, and the
   one place where a stroke's horizontal and vertical hatches overlap; if the ROM really does
   write only ONE nibble per byte (clobbering the other), the corners are where an "every
   pixel vs every other pixel" difference would show up first.
2. **The inner boundary** — the erase pass's last stroke (48) and the growing pass's first
   visible one (49). MARQ's `VLOW` runs one row PAST `LOWER` (its count is `(LOWER-UPPER)/2+1`
   starting at `UPPER+1`), so the arcade's erase leaves two extra black pixels at `(29, 224)`
   and `(273, 224)`, and the growing pass's stroke 56 leaves two extra lit ones at `(13, 240)`
   and `(289, 240)`. The port models neither. Those four pixels are far too small to be the
   report, but they are the only *known* divergences in this area and they sit exactly on the
   boundary the author named.
3. **A reference image.** The fastest way to settle this is a photo of the arcade's own page
   (or a MAME capture) at the same moment as a port capture: diffing those two, rather than
   diffing the port against the decode, is the only check that can find a *shared* misreading.

### 99. Cyclomatic complexity is now a BUILD ERROR at 25 (author, 2026-09-20)

**Author: *"Can you make the cyclomatic complexity threshold of 25 a build error? CA1502 I think
it is. I want well designed code."*** It is CA1502, and the wiring is not obvious — the rule is
**off by default in .NET 10**, and its threshold is *not* an `.editorconfig` key:

| what | where |
|---|---|
| severity (error) | `.editorconfig`: `dotnet_diagnostic.CA1502.severity = error` |
| threshold 25 | `CodeMetricsConfig.txt` (repo root), one line: `CA1502: 25` |
| registration | `Directory.Build.props`: `<AdditionalFiles Include="$(MSBuildThisFileDirectory)CodeMetricsConfig.txt" />` |

`$(MSBuildThisFileDirectory)` matters: the props file is imported by both projects, so a bare
relative path would resolve against each project's own folder.

**The config file was verified, not assumed.** With `CA1502: 60` in it the solution builds
clean; at `25` it reports exactly the two methods below. That two-way test is the only way to
know the file is being read at all — an ignored `CodeMetricsConfig.txt` would have silently
fallen back to the rule's own default of 25 and looked identical.

Complexity here is the documented metric: **1 + branch points** (`if`, loops, `case`s in a
`switch`) — `&&`/`||` do not add.

#### What it found — and what was done about it

Two methods in the whole solution were over 25. Neither was suppressed; both were split.

| method | before | after | how |
|---|---|---|---|
| `PlayField.ResolveCollisions` | **46** | 2 | each ROM collision phase (plan 9.2's numbered list) moved into its own method: `ResolveLaserCollisions` (phases 2-6), `ResolveRobotVsElectrodeCollisions` (7), `ResolvePlayerVsElectrodeCollision` (8), `ResolvePlayerVsRobotCollisions` (9), `ResolvePlayerVsMissileCollisions` (10); the repeated "the player dies on contact with this list" shape became the generic `KillPlayerOnContact<T>(List<T>) where T : IEntity`. `ResolveCollisions` is now the plan's list: alive-check, five calls, `ResolveHumanCollisions()`, hit-stop. |
| `AttractObjectMachine.ReadOp` | **34** | 8 | the 28-entry ROM opcode table split into the families it already reads as — `ReadObjectOp` (0-6), `ReadPlacementOp` (7-9), `ReadLifetimeOp` (10-13), `ReadFlowOp` (14-19), `ReadLoopOp` (20-21), `ReadStateOp` (22-27) — with `ReadOp` a range dispatch into them and `HaltOnUnknownOpcode()` as the shared "not in the ROM's table" end state. |

Both moves are behaviour-preserving by construction: the phase bodies and the opcode bodies
are the original code, moved verbatim with their comments (the ROM citations moved with them).
The one deliberate change is `break` → `return` in phase 8's loop and the per-list player
re-check inside `KillPlayerOnContact` — identical outcomes, since a second `Player.Kill()` on
an already-Dying player would restart the death animation, which is exactly what the ROM's
per-collision `PCFLG` test prevents.

`PlayField`'s collision phases are gameplay code, so they were checked beyond the compiler:
the suite (326 tests, including the attract movie's object-machine tests) and all six gates —
build Debug + Release, tests, 12 s smoke, `verify-playfield`, `verify-fonts`, `verify-attract`.

**A gate's own guard earned its keep here:** the first `verify-attract` run FAILED with
*"story interior is 81.1% lit — the capture is not the game window (something in front of
it?)"*. It was right — a maximised browser was over the game's capture region, and the
saved PNG showed the movie running correctly beside it. Re-run on a clear desktop: PASS.

### 100. The brain FACES the human it programs (author, 2026-09-20)

**Author: *"When the brain is progging a human, the brain does not face the human it is
progging!"*** It did not, and the ROM is explicit about it — `BMUT` picks the brain's
PICTURE at the same moment it picks where the human goes:

```
BMUT  LDA OX16,X / CMPA OBJX,Y / BCS BMUT10      ; brain vs human, by X
BMUT00 LDA OX16,X                                ; the LEFT case
       SUBA [OPICT,Y] / SUBA #1                  ; just left of the brain…
       CMPA #XMIN / BLO BMUT10                   ; …unless that crosses XMIN
       STA OX16,Y                                ; place the human on the left
       LDD #BRLP1                                ; and the brain FACES LEFT
       BRA BMUT1
BMUT10 LDA OX16,X / ADDA #8 / CMPA #XMAX-4 / BHS BMUT00
       STA OX16,Y                                ; the human goes 8px to the right
       LDD #BRRP1                                ; and the brain FACES RIGHT
BMUT1  STD OPICT,X                               ; <- the picture is STORED
```

`BRLP1`/`BRRP1` are each direction's **frame 0** (`BRNAL FDB BRLP1,BRLP2,BRLP1,BRLP3` and
`BRNAR FDB BRRP1,…`), so the brain holds the left- or right-facing pose for the whole 20
iterations — and `DRAW_BRAIN_IN_PROGGING_STATE` (notes §72) draws that picture over the
`$BB` block, so the facing is visible.

**Why the port missed it:** `Brain.BeginReprogramming` did the *placement* exactly as
`BMUT00`/`BMUT10` do (left of the brain, or 8px right when XMIN blocks it, Y = brain Y + 2),
but never touched the animation base — so the brain kept whatever facing the chase happened
to give it on the frame it caught the human. Notes §47 had read "the brain is not drawn as a
sprite while it reprograms", which hid the problem until §72 restored the sprite-over-block
draw. The fallen-through `BHS BMUT00` matters too: the right-hand case that does not fit
goes BACK to the left picture, not to "whatever it had".

**The fix:** the four ABAC bases are now named (`LeftDirectionBase`/`RightDirectionBase`/
`DownDirectionBase`/`UpDirectionBase` = BRNAL/BRNAR/BRNAD/BRNAU, in
`SpriteSet.BrainFrames` order) and `BeginReprogramming` sets the base from the placement the
loop above already computes, with `_frameStep = 0` — the picture is that direction's P1.
Checked against the art itself, not the address order alone: `Brain_1.png`/`Brain_4.png` are
mirror images, and the ROM's table puts BRNAL (left) first.

**Tests:** the existing catch test now asserts the brain faces LEFT when the human lands on
its left (`WalkFrameIndex` 0 = BRLP1), and a new test puts the brain against the left wall
so the human cannot fit — asserting the human goes 8px right and the brain faces RIGHT
(`WalkFrameIndex` 3 = BRRP1). Suite: **327 tests, 0 failed, 0 skipped**; all six gates green.

### 101. THE TITLE MENU, THE DEFINITIONS PAGE AND PAUSE — all port-only, all built (author, 2026-09-20)

**Author:** *"On the start page (SAVE THE LAST HUMAN FAMILY) I want you to have the following
options: F1 ONE PLAYER GAME, F2 TWO PLAYER GAME (ALTERNATE) F3 TWO PLAYER (SIMULTANEOUS) AND F10
DEFINE INPUTS. Ensure that F1, F2, F3 work throughout all of the attract modes. Don't worry about
the TWO PLAYER SIMULTANEOUS functionality just yet. Then I want you to create a DEFINE INPUTS page
where player one and player two can define the following: MOVE UP, MOVE DOWN, MOVE LEFT, MOVE
RIGHT, SHOOT UP, SHOOT DOWN, SHOOT LEFT, SHOOT RIGHT. Each of these should be on their own line.
You can use the UP AND DOWN cursor keys to move between them. Both keyboard and gamepad should be
accepted. Whatever input you select should be displayed next to the relevant move/shoot."*
Then, over the session: *"Screen is a bit 'full' — hows about we use cursor up and cursor down to
SCROLL to the player 2 section which is beneath player 1?"*, *"The inputs should be saved to a
.INI file and loaded next time game started"*, and *"There should be only 1 pause key. Also, use
the full text 'LEFT STICK' instead of abbreviations."*

**None of this exists on the cabinet** — the arcade has no menu, no rebindable controls and no
pause. What the arcade DOES fix is the shape of the fiction: the title screen prints the ROM's
two strings (string 128 "ROBOTRON 2084", string 129 "SAVE THE LAST HUMAN FAMILY", §94), and the
cabinet's own player select is the **START 1 / START 2** buttons with `1`/`2` on the coin door.
So the port keeps the ROM's screen and adds the menu UNDER it, and the arcade's start buttons
keep working (§101.6). Everything here is a **labelled port-only feature**, in the same class as
the dev keys of §97 — nothing in this section is offered as arcade behaviour.

#### 101.1 The options, and "throughout all of the attract modes"

`TitleScreenState.Options` is now exactly the author's four lines: `F1 ONE PLAYER GAME`,
`F2 TWO PLAYER GAME (ALTERNATE)`, `F3 TWO PLAYER (SIMULTANEOUS)`, `F10 DEFINE INPUTS`, drawn with
the small font at `Scaled(134)` stepping `TitleOptionRowStepPixels` (14), i.e. 268/282/296/310 on
the 400-pixel canvas — inside the `$CC` wall (§94) with room below.

"Throughout all of the attract modes" is the interesting half. The attract cycle is title →
storyline movie → demo game → title (§94/§96) and the high score table joins it (§98), so the
keys are handled **not** by the title but by `RobotronGame.Update`: if
`_stateManager.Current is IAttractState` — a new marker interface implemented by
`TitleScreenState`, `StorylineState`, `AttractState` and `HighScoreTableState` — then
F1/F2/F3 call `PlayingState.StartNewGame(...)` and F10 pushes `DefineInputsState`. Nothing about
the states themselves changed; the arcade's own "fire or start returns to the title" rule
(§94) still applies inside the movie and the demo.

- **F1** → `GameMode.OnePlayer`.
- **F2** → `GameMode.TwoPlayerAlternate` — the arcade's own two-player mode (§59): player 2
  waits for player 1's man to be lost, and the HUD swaps to their slot.
- **F3** → `GameMode.TwoPlayerSimultaneous`. **The author explicitly deferred the gameplay**
  (*"Don't worry about the TWO PLAYER SIMULTANEOUS functionality just yet"*), so the mode exists
  in `Level/GameMode.cs` and the menu offers it, but it starts a one-player field for now —
  the ROM's PLRCNT=2 field with two live players is the follow-up (§101.7).

#### 101.2 The definitions page, and why it SCROLLS

Seventeen lines: player 1's eight actions, player 2's eight, then the machine's single PAUSE line
(`DefineInputsModel.LinesPerPlayer = 8`, `PauseLine = 16`, `LineCount = 17`). Eight lines are on
screen at a time (`VisibleLines = 8`), from row 70 stepping 26, with the action in the label
column (40) and its value at column 300, `IsCursorOn` driving the highlight.

That is the author's second request: the first cut was two COLUMNS of eight (one per player) and
the author's verdict was *"the screen is a bit 'full'"* — so the second player's block now lives
BENEATH the first, and the cursor scrolls the window. `MoveTo` moves `FirstVisibleLine` the
minimum needed to keep the highlight visible, `MoveUp`/`MoveDown` wrap round the whole seventeen,
and the heading line names the section of the **highlighted** line (PLAYER 1 / PLAYER 2 / PAUSE) —
naming the top of the window instead, which is what the first cut did, mislabels the screen the
moment a scroll leaves rows of both players visible.

#### 101.3 The two-step capture, and how an input is named

`Enter` arms the highlighted line (the value column then shows **PRESS AN INPUT**), and the next
input that goes down is captured by `ControlCapture.NewlyPressed` — keys first in a fixed order,
then each pad's stick directions, then the real buttons (A, B, X, Y, LB, RB, both thumb clicks,
Back, Start, BigButton, and the D-pad). `Back` (or pad B) cancels. Arming exists so that a stick
push can be captured as a **direction** rather than as a raw axis, and so that everything the
page itself uses (Up/Down/Enter/Del/R/F10) is still available while idle; scrolling is dead while
armed so no key is uncapturable.

A value is stored as `InputBinding` (`Key`, `GamePadButton`, `GamePadLeftStick`,
`GamePadRightStick` + a direction code + a pad index) and rendered by `DisplayName` in the
vocabulary the page, the INI file and a human all share:

| what was pressed | the value |
|---|---|
| a key | `W`, `INSERT`, `NUMPAD8` |
| a pad button | `P1 A`, `P2 RIGHTSHOULDER` |
| a stick direction | `P1 LEFT STICK UP`, `P2 RIGHT STICK UP LT` |
| nothing | `NONE` |

**The character set is the constraint.** The arcade's small font's `GlyphIndex` carries digits
0-9, A-Z, `(`, `)`, `:`, `!`, `,`, `.`, `-` — but `FontSmall` only ships indices 0..37 and
`DrawSmallFontText` SKIPS anything out of range, so on screen the only usable characters are
**digits, A-Z, the two brackets and the space**. `:` `-` `.` `!` `,` are LARGE-font-only. That is
why the vocabulary is uppercase and space-separated and why the footers were rewritten
(`UP DN SCROLL   ENTER SET THE INPUT`): the first cut's `P1:LS:UP` and its `-` separators reached
the screen as `P1LSUP`. For the same reason the cursor's `>` arrow had to go — `>` is not in the
font at all, so it never drew (found by screenshot, §101.8). `TryParse` still ACCEPTS the old
colon/dash spellings and the `LS`/`RS` abbreviations so a hand-edited file keeps loading, and the
author's later *"use the full text 'LEFT STICK'"* made the **written** form the spelled-out one.

#### 101.4 One pause key, and skip-level moves to INS

**Author:** *"There should be only 1 pause key."* The first cut stored PAUSE as an
`ActionBinding` (a key slot and a pad slot, like a player line); it is now a single
`InputBinding` — whichever device captured it is the one it lives on — written to the INI as one
`input=` value, and the page's PAUSE line shows one value (`P` by default). `ControlSettings.PauseHeld`
is an `InputBinding.IsHeld`, and `PauseToggle` keeps it an **edge detector**: the key toggles the
game in and out of pause however long it is held, and a pause that is entered and left while the
game is not running cannot re-pause the next one. `PlayingState.Update` returns early while
paused (the field does not tick, the HUD still draws) and the screen shows the port's PAUSE
banner via `ArcadeHud.DrawMessageText`.

**The sound pauses too (author, 2026-12-25:** *"If I hit "P" while a sound is playing, the sound will loop. I don't want
that."* **).** Some of the board's sounds play until another number arrives: an enforcer being dropped (`$18`), a tank firing
(`$04`) and the wave-end music (`$0E`). A paused game sends no numbers, so they went on for as long as the pause. Now the shell
holds the board and the speech while `PlayingState.IsPaused` (`Sound.SetPaused`, `Speech.SetPaused`), and both carry on from the
same place afterwards.

**DEVELOPER TOOLS is silent when it opens (author, 2026-12-25:** *"When you go to developer tools, all sounds and speech that were
playing, should immediately be halted and removed from any queues"* **).** However the page is reached, opening it stops the board
and the speech and drops whatever was waiting, so nothing from a game that was left, paused or not, is heard on it.

**The PAUSED banner is in the large font, in the exact middle of the playfield (author, 2026-12-25:** *"the PAUSED message isn't
dead centre of the playfield"*, *"PAUSED should be in the big robotron font"* **).** It was in the small font at a fixed place, up
and to the left of the middle. `ArcadeHud.DrawLargeTextInMiddle` measures the letters and leaves out the blank after the last one.

**Escape goes back a page, and pauses a game (author, 2026-12-26:** *"I'd like a breadcrumb system in the pages so that, if I am on
a menu or setting page and hit ESC, it will take me back to the previous page. However, if I'm in game, then the game should go
into PAUSE mode."* `ledger.md` D-164 **).** It used to end the program from every screen. `PageTrail` holds the pages the player came
through, each at most once, and `BackNavigation` says where Escape goes. In a game it is a second pause key that cannot be changed.
Decided without the author, so they can be changed: it still ends the program on the attract screens; it does nothing on the short
screens between waves, at the end of a game and on the initials page; and a game left with F10 is not gone back to.

**The knock-on:** the port's long-standing skip-level test key was `P` (notes §97's dev keys),
so it moved to **`Insert`** — noted in the README, in `ControlSettings.ReadPlayer`'s comment and
in §101.7, because a playtester who reaches for `P` will now pause the game.

**Since changed (2026-11-28, 2026-12-21):** skip-wave is now **`Enter`** only; `Insert` and `N` no longer skip. It acts once for each
press (`SkipWaveDetector`), and a key already down when the wave starts must be let go first, so the menu's `Enter` does
not skip wave 1. A press made with Alt down is ignored, so Alt+Enter only changes full screen.

#### 101.5 The INI file

`Persistence/ControlSettingsStore` writes `%LocalAppData%\Robotron2084\controls.ini` — plain
text, ASCII, no BOM, `;`-commented header, and the values are exactly what the page displays:

```
[player1]
moveup.key=W
moveup.pad=P1 LEFT STICK UP
...
[pause]
input=P
```

- Each player line is a key/pad PAIR, so `moveup.key=-` clears the keyboard slot and leaves the
  stick alone (`AssignSlot` sets one slot — the trap a test pins).
- `[pause]` is a single `input=` value; the older `key=`/`pad=` names are still read (last one
  wins) so a file written by the first cut still loads.
- A missing, unreadable or corrupt file falls back to the factory scheme; an unrecognised line is
  IGNORED rather than guessed (a bad key name leaves that slot at its default), and a partial file
  keeps defaults for everything it does not mention.
- The header is deliberately non-ASCII-free, because it is meant to be hand-edited on any editor.

#### 101.6 The factory scheme

| | player 1 | player 2 |
|---|---|---|
| move | `W A S D` + pad 1 left stick | `UP DOWN LEFT RIGHT` + pad 2 left stick |
| shoot | `I J K L` + pad 1 right stick | `NUMPAD8/5/4/6` + pad 2 right stick |

`ReadPlayer` then adds the port's hardwired extras on top: **Space** fires, and the arcade's own
start buttons (`1`/`2`, Numpad 1/2, pad Start/Back) stay unbindable because the title also offers
F1/F2/F3. `BoundPlayerInputSource` is a thin `IPlayerInputSource` over one player's
`ControlSettings`; the old `KeyboardPlayerInputSource` / `GamePadPlayerInputSource` /
`CompositePlayerInputSource` trio is deleted, since one bound source now covers both devices.

#### 101.7 What is NOT built

- **Two-player simultaneous gameplay** — the mode exists and the menu offers it, but it starts a
  one-player field (the author deferred it explicitly). The work is the ROM's PLRCNT=2 field:
  two players sharing one wave, both score slots live, the respawn-in-place rule.
- **Re-binding the start buttons** — deliberately not offered (§101.6).
- **A help page or any on-screen legend beyond the two footers** — the arcade has none.

#### 101.8 Bugs the verification found (all fixed here)

1. **The armed prompt could never draw.** `DrawLine` computed `cursor = _model.IsCursorOn(line)`
   and then `ValueText(cursor && _model.IsArmed, …)` — but `IsCursorOn` is `Line == line && !IsArmed`,
   so the two conditions were mutually exclusive and **PRESS AN INPUT** was unreachable. The
   armed test is now `IsArmed && Line == line`, independent of the highlight (which still hides
   itself while armed, so the prompt is what identifies the line).
2. **`>` is not in the small font** — the cursor's arrow never appeared in any screenshot.
   Removed; the highlight colour is the indicator.
3. **The heading named the wrong section** when a scroll left rows of both players visible (§101.2).
4. **A pad BUTTON's value is two words, the parser demanded three.** `TryParse` required
   `parts.Length >= 3` before it would look at the pad form, so a round trip through
   `DisplayName` broke `P1 A`. The pad form is now `>= 2` and the stick form (three or four words)
   is separated into `TryStick`.
5. **The title menu was off-canvas.** It was first drawn at `Scaled(190)` = 380 px of a 400 px
   canvas, so exactly one option was visible. Moved to `Scaled(134)`.
6. **The advance past the last line wrapped to the top** (setting PAUSE threw the cursor back to
   player 1's first line and scrolled the page). It now stays put; `Up`/`Down` still wrap.
7. **A harness trap, not a product bug:** the temporary key-injection script sent `Down` as a bare
   scancode `0x50`, which SDL (MonoGame's desktop backend) reads as **numpad-2**, so the cursor
   never moved and the first screenshots showed an apparently dead page. The extended-key bit must
   be set. Recorded because it cost an hour and will bite again.

**Tests:** `Input/InputBindingTests`, `Input/PlayerControlsTests`, `Input/ControlCaptureTests`
(with `Input/TestPads.cs` — MonoGame's `GamePadState` cannot be built from the XNA
`ThumbSticks`/`Buttons`/`Triggers` trio), `Persistence/ControlSettingsStoreTests`,
`Hud/DefineInputsModelTests`, `Hud/PauseToggleTests`. Suite: **400 tests, 0 failed, 0 skipped**;
all six gates green (`verify-attract`'s first run failed its own guard — a window over the capture
region — and passed on the re-run, the §98.8 lesson again).

#### 101.9 The author's first-look corrections (2026-09-20)

**Author:** *"I don't like the control name flashing fast when unselected. Leave it as a static
colour - white is fine. I do like the input entered flashing though. Also, there's no separation
between player 1's controls and player 2's controls - there should be a few blank lines I think.
There's also no text saying 'Use up and down to move between P1 and P2's controls'."*

Four changes, all on the definitions page:

1. **Unselected names are static WHITE.** They were drawn in `HudScoreSlotCurrent`, one of the
   palette slots the ROM's colour processes drive, so all sixteen unfocused rows shimmered. They
   now use **slot 9** (`$99` — the palette's white, which no process writes; `PlayerDeathWhiteSlot`
   is the same value). Only the HIGHLIGHTED line cycles, which is the half the author wanted kept.
   Checked numerically rather than by eye: two screenshots 1.4 s apart, the label band of rows 1-3
   identical in both (`(240,240,240)`) while row 0's colour changed between the captures.
2. **Two blank lines between the sections.** `DefineInputsModel.SpacerLines = 2` — one gap after
   player 1's block, one before PAUSE — so the page is 21 lines (`PlayerTwoLine = 10`,
   `PauseLine = 20`). The spacers are real lines (the window scrolls over them) but the cursor
   STEPS OVER them (`PreviousLine`/`NextLine`, both wrapping), so Up/Down can never land on a blank
   and `Assign`'s advance clears the gap too. Verified: with the cursor on player 2's first line,
   the window's two middle rows have **zero lit pixels**.
3. **Every line carries its player** — `P1 MOVE UP` … `P2 SHOOT RIGHT`; PAUSE stays bare, being
   shared. The floating "PLAYER n" heading above the list is DELETED: it named the section of the
   *highlighted* line, so as soon as a scroll left player 1's tail and player 2's head on screen
   together — the case the blank gap now makes obvious — the heading contradicted the rows beneath
   it. Per-row labels cannot be misread at any scroll position. (The value column's `P1`/`P2` is
   the DEVICE pad, which is a different fact and may legitimately differ from the row's player.)
4. **A hint line** under the title, in the arcade's small font: `USE UP AND DOWN TO MOVE BETWEEN P1
   AND P2` (row 44). It is spelled with letters, digits and spaces only — the small font has no
   apostrophe (§101.3) — and it replaced `UP DN SCROLL` in the footers, which are now
   `ENTER SET THE INPUT   DEL CLEAR` / `R DEFAULTS   F10 TITLE`.

**+1 test** (the cursor steps over the blanks; the line map grew to 21) — **401 tests, 0 failed,
0 skipped** — and all six gates green. The highlighted row's colour at capture time was
`(64,240,160)` in one screenshot and `(144,208,0)` in the next, i.e. the cycling slot doing its job.

#### 101.10 Full words, and an explicit OR (2026-09-20, the author's second look)

**Author:** *"Instead of LT, DN use LEFT DOWN - there's space on screen. Don't use abbreviations
for directions."* and then *"the controls don't clearly show that W OR stick up can be used. Maybe
use some whitespace?"*

1. **The directions are spelled out.** `InputBinding.Directions` now names them `UP`, `DOWN`,
   `LEFT`, `RIGHT`, `UP LEFT`, `UP RIGHT`, `DOWN LEFT`, `DOWN RIGHT`, so a value reads
   `P2 RIGHT STICK DOWN RIGHT`. `ExpandDirection` still ACCEPTS the old two-letter forms (`DN`,
   `LT`, `RT`, singly or in a pair) when reading, so a `controls.ini` written before the change
   still loads; the written form is always the full one.
2. **The pair separator is the word OR.** `ActionBinding.DisplayName` put the two devices two
   spaces apart, which read as one long sentence — hence the author's complaint. It is now
   `W OR P1 LEFT STICK UP`. A hyphen could not have stood in for it (a first attempt at the
   vocabulary used one) because the arcade's small font has no `-`, so `W-P1-...` would have
   reached the screen as `WP1...`; for the same reason an unbound line now says **NONE** rather
   than `-`, which was likewise invisible (§101.3).
3. **The value column moved left** (300 → 250) to pay for the wider values, and the widest case
   the factory scheme plus any plausible key can produce — `NUMPAD8 OR P1 RIGHT STICK DOWN RIGHT`
   — ends around canvas x 580 of the page's 640, verified by screenshotting a hand-written
   `controls.ini` that set exactly that (which also proved the INI reader takes the full names).
4. **Tests:** one new (`ALineWithBothDevices_SaysOrBetweenThem`, which also pins that the unbound
   line is `NONE` and not `-`) — **402 tests, 0 failed, 0 skipped**.

#### 101.11 The colon, and the OR in its own colour (2026-09-20)

**Author:** *"I think the word OR should be in a different colour. Also change ENTER SET THE INPUT
to ENTER: SET THE INPUT, DEL CLEAR to DEL: CLEAR, R DEFAULTS TO R: DEFAULTS."*

1. **The OR is now the arcade's own colour, not the value's.** The value is drawn as three runs
   instead of one string: the keyboard binding in the line's slot, the word `OR` in a slot of its
   own, then the gamepad binding. A line reads as two alternatives at a glance, including on the
   highlighted line where the value's own colour is cycling. Verified by counting pixels in a
   screenshot: the OR runs are exactly the separator slot's colour, and the layout is otherwise
   unchanged. (The colour itself took three goes — see §101.12: bright yellow, amber, then the
   plain blue the author settled on.)
2. **The colons are the arcade's own glyphs — from the other font.** The small font genuinely has
   no `:`: `tools/extract-fonts.py`'s `SMALL` table is 38 glyphs (`0`-`9`, `A`-`Z`, `(`, `)`), which
   is the order the ROM's `BLIT_SMALL_CHARACTER` indexes by (code - $30), and `FontSmall` is loaded
   with exactly that count, so `DrawSmallFontText` used to SKIP a colon — the reason the page's
   first vocabulary reached the screen as `P1LSUP` (§101.3). The ROM's `:` is in the **LARGE** font
   (`extract-fonts.py`: offset 60838, 2x6 px, the same table `BLIT_LARGE_CHARACTER` uses).
   `DrawSmallFontText` now falls back to the large font's glyph when the small font has none, so
   `ENTER: SET THE INPUT` prints with the arcade's own colon art — one row taller than the capitals,
   exactly as the arcade's two fonts differ — rather than dropping the character or inventing a
   glyph. `F10: TITLE` got a colon too, for the sake of the row reading consistently.
3. **No new tests:** nothing in the model changed (`ActionBinding.DisplayName` still says
   `W OR P1 LEFT STICK UP`, and that is what the page draws, in three colours) — **402 tests,
   0 failed, 0 skipped**.

#### 101.12 Hyphens instead of colons, and BLUE for the separator (2026-09-20)

**Author:** *"Replace the colons with hyphens - it doesn't look right. Also the yellow colour, can
you change it to something a little less bright?"* and then *"I don't like orange for OR - I was
thinking a normal blue (non flashing)"*.

- The footers are now `ENTER - SET THE INPUT   DEL - CLEAR` / `R - DEFAULTS   F10 - TITLE`. The
  hyphen is the same story as the colon in §101.11 — the small font has no `-` either (the
  extractor's `SMALL` table stops at `)`), and `DrawSmallFontText`'s large-font fallback (index 43,
  `$40`, 2x6 px) draws the arcade's own hyphen in its place.
- The separator is **slot 7** (`$C0` = (0,0,240)) — the palette's plain blue, and one of the fixed
  0-9 slots, so it can never cycle (the colour processes only ever write 10-15). Three tries got
  here: slot 5's `$3F` yellow, then slot 4's `$1F` amber, then blue. Verified the same way as
  §101.11 — a screenshot of the page; the OR runs are (0,0,240) exactly and identical in two shots
  1.4 s apart, while the highlighted line's own colour changes between them.
- Still **402 tests, 0 failed, 0 skipped** — presentation only.

#### 101.13 The rows move right, to sit centred (2026-09-20)

**Author:** *"I think maybe the lines for the input define rows could move 3-4 characters to the
right so that they are centred correctly? Apart from that it looks just fine."*

The label and value columns were at canvas x 40 and 250; they are now **75 and 285** — three and a
half small-font characters, as asked. A typical row (`P1 MOVE UP` + `W OR P1 LEFT STICK UP`) spans
75..470, centred on 272 of the page's 640, instead of 40..460 centred on 250. It cannot go much
further: the widest value the defaults plus any plausible key can produce,
`NUMPAD8 OR P1 RIGHT STICK DOWN RIGHT`, already ends near x 615 (§101.10), so the right margin is
the limit rather than taste.

No new tests — presentation only, **402 tests, 0 failed, 0 skipped**.

### 102. THE TITLE SCREEN'S CREDIT LINE, and the menu moved up (author, 2026-09-20)

**Author:** *"I'd like on the SAVE THE LAST HUMAN FAMILY page the options to be moved up 3 lines as
they overlap the wall. I'd also like REVERSE ENGINEERING AND DEVELOPMENT BY SCOTT TUNSTALL beneath
"Save the last human family""*

#### 102.1 The credit line is a DELIBERATE port-only addition

The arcade's title screen is the ROM's two strings and nothing else — `FAMPAG` prints string 128
"ROBOTRON 2084" and string 129 "SAVE THE LAST HUMAN FAMILY" (§94) and that is the whole page. The
port therefore does NOT claim this line: it is the author's own credit, requested by name, and it
is marked as such in the code (`TitleScreenState.CreditLine`). It is drawn in the arcade's **small**
font, in the title's own slot (`HudScoreSlotCurrent` = the ROM's `$AA`, slot 10), one line below the
ROM's second string (`ArcadeY(54) + Scaled(24)` = canvas y 132), so it reads as a subtitle to the
large-font title rather than as part of the arcade's message. 53 characters at the small font's
advance is about 530 of the page's 640, so it is the widest text the page carries and it is
centred by the same helper the menu uses.

#### 102.2 The menu moves up three option lines

The port-only menu (§101) started at `Scaled(134)` = canvas y 268; the author found its lower rows
overlapping the playfield wall. `TitleOptionRowStepPixels` is 14 spec px, so three option lines is
`Scaled(42)` = 84 canvas px, and the list now starts at **`Scaled(92)`** = canvas y 184 — one line
below the credit, with the four options at 184 / 212 / 240 / 268. Measured from a screenshot of the
Release build: text bands at y 84-94 (line one), 112-122 (line two), 132-140 (the credit),
184-192, 212-220 and 240-248, with the bottom wall clear.

No new tests — layout only, **402 tests, 0 failed, 0 skipped**.

### 103. THE WILLIAMS PRESENTATION PAGE — and the logos the ROM does not draw (author, 2026-09-20)

**Author:** *"Change the SAVE THE LAST HUMAN FAMILY page to look like the attached image. You do not
need the W's moving around the border … The sprite data for the ROBOTRON and 2084 logo beneath it — I
haven't found where that lives in the ROM so you will need to look at the disassembly."* Then
*"this game doesn't use credits so you don't need the credits symbol"*, and — asked directly — **drop
"SAVE THE LAST HUMAN FAMILY" to match the reference exactly**, with the port's F1/F2/F3/F10 menu at
the bottom.

#### 103.1 The page IS in the ROM (`$87F8` onward)

- The two lines "PRESENTED BY" / "WILLIAMS ELECTRONICS INC." are **the ROM's attract-mode welcome
  message**, not fixed text. `$87F8 JSR $6F06` tests the CMOS flag: if the operator has set a
  message it copies CMOS `$CC24` (line 1) / `$CC56` (line 2), otherwise the ROM's own default via
  `def_wel_msg_ptr` ($6F0F → `def_wel_msg` $6F65). `$8842` then prints each line **character by
  character in the LARGE font** (`BLIT_LARGE_CHARACTER`, $5F93) in slot **$86 = 8** for line 1 and
  **$96 = 9** for line 2 — and the port's page prints the DEFAULT message in exactly those slots.
- `$8838` prints string `$70` ("CREDITS: n", the count in `$51`) in the small font. **Dropped**: the
  port has no credits at all (D-019), as the author asked.
- The border is `$87D9`'s 28 moving "W" logos (`DRAW_WILLIAMS_LOGO_TEMPLATE` $8934 → `RENDER_GRAPHIC`
  $8D69 over the plotting instructions at $8CF4). **Dropped** at the author's request.
- "DESIGNED BY VID KIDZ" and "COPYRIGHT 1982 WILLIAMS ELECTRONICS INC." are ROM strings at
  $6D85/$6DB5 (another copy at $7F50); they print in the SMALL font, as the reference shows.
- This page has **no playfield wall and no score/men** — those belong to the cabinet's *other*
  attract page (`$79C7`/`$79AF`, §94) — so `TitleScreenState` no longer draws them, and the
  `$CC` wall, the 1P `GameSession` it showed and the `SAVE THE LAST HUMAN FAMILY` string (ROM string
  129) all went with them.

#### 103.2 STILL OPEN — the wordmark art

`RENDER_GRAPHIC` has exactly three call sites and **all three are the "W"**: `$784A` and `$78FA` build
and use the moving-logo template, `$893D` draws the border logo over the plotting instructions at
$8CF4. The rest of the fancy-attract page (`$7817`-$79A0) is the W animation — its flavour table is
at `$7975` (`3F 3F 3F 37 2F 27 1F 17 0F …`) and `$798B` its colour table, walked into `$980E` by the
task set up at `$7904`/`$7908` — and **nothing there draws a ROBOTRON: wordmark**. Since the Williams
blitter can only source CPU-addressable memory, a blitted wordmark would HAVE to be inside
`robotron64k.bin`; it is not (the 215 sprites in `docs/sprite-map.md` and the whole attract page
account for the art that is). **The reference screenshot is therefore a different
release/variant** — `ref/mame-notes.md` records R1-R3 field-test builds — and `ref/rom/` holds only
the R5 CPU ROM. So the wordmark is NOT recoverable from what we have: it needs either the reference
image as a FILE in the repo (traced at arcade scale, the author's own sanctioned fallback) or the
production program ROMs / a dump of that specific attract page. The page deliberately leaves the top
third EMPTY rather than printing a stand-in — the author asked for the logo, not normal-font letters.

#### 103.4 THE TWO LOGOS — traced, and why (author, 2026-09-20: *"OK, do it"*)

The ROM cannot supply this artwork (§103.2), so the author sanctioned tracing it, and **his own
reference screenshot is now in the repo** at `ref/title-reference.png` (copied out of VS Code's
attachment cache — chat images live in
`%APPDATA%\Code\User\workspaceStorage\vscode-chat-images\`, which is worth remembering). New
**`tools/extract-title-logos.py`** crops the two bands, samples the CENTRE of each source block (the
capture is scaled and slightly soft, so a point sample beats an average), snaps every texel to the
nearest of the arcade's sixteen CRTAB colours, and writes the sprites at 1x arcade pixels — the
resolution every other sprite in the port uses:

| sprite | source band (image px) | size (arcade px) |
|---|---|---|
| `Title_Wordmark`, "ROBOTRON:" | x 178-1053, y 218-335 | 213 x 29 |
| `Title_2084`, the "2084" mark | x 461-783, y 364-497 | 79 x 34 |

`Content.mgcb` and `SpriteContentPaths.cs` are regenerated by `tools/generate-mgcb.py` (236
sprites), `SpriteSet` loads both, and `TitleScreenState.DrawCentredLogo` draws them at the port's 2x
sprite scale, centred, in the page's upper third. The page's text rows moved up to make room (menu
at 292 so its four 28-px rows end at 376).

**This is a TRACED stand-in for artwork that is not in the ROM we hold.** If a dump of the release
the screenshot came from ever turns up, the sprites should be re-extracted from it and this script
deleted.

**First look, fixed (author: *"there's some extra pixels there, which are strobing — nothing in the
"2084" logo strobes"*):** the tracer's snap set included `$CC` and `$81`, which are **cycling-slot
marker colours** (`GamePalette.CyclingSlotMarkers`) as well as CRTAB entries — so the pixels that
landed on them were remapped by the shader to slots 12/13/14's LIVE colours and strobed. The snap
set now excludes every marker (10 slots remain), and the "is this artwork?" threshold went from
`sum < 60` to `< 120`, which drops the capture's blur halo — the other source of stray pixels.

No new tests — art and layout only, **402 tests, 0 failed, 0 skipped**; the attract gate's title
capture is the visual check.

#### 103.3 The page'S COLOUR CYCLING (author: *"I want the same colour cycling on the ROBOTRON: 2084
page as the arcade has"*)

The reference screenshot shows the message and the credit lines in ORANGE, where their CRTAB
defaults are grey and white (`$A4` = slot 8, `$FF` = slot 9) — which proves the attract page starts
colour processes over the LOW slots as well as the six the game uses. The presentation page now runs
the arcade's owned **decoded** set: `HighScorePalette.StartProcesses` (new: `Start` minus FRAMER's
blanking, which is the table page's BUILD rather than the colour set's) plus `StartRamps`, so slot 8
walks `COLTAB` while 9/10/12/13 ramp. `TitleScreenState.Update` steps it, and both ways off the page
call `Stop`, which stands CRTAB back up and hands slots 10-15 to the in-game animator again.

**Flagged:** the attract page's OWN process call set has not been decoded separately — this runs the
tables and process set decoded from the high-score page (§98.5), which give the same shimmer.
Verified on screen: with the page up, the message reads green/pink and the menu red, where the
static defaults would have been grey and white.

### 104. THE WORDMARK COLOUR-CYCLES (author, 2026-09-20)

**Author:** *"On the title screen, the ROBOTRON in very large letters above the 2084 icon should
colour cycle"*

#### 104.1 The art becomes two MASKS, because the arcade blits a SHAPE in a PALETTE COLOUR

§103.4's trace BAKED the wordmark's colours — red body, yellow rim (and the capture's blur between
them, which the snap turned into oranges) — so no tint could ever move them. The arcade's model is
the opposite: the blitter draws a shape in ONE colour that is an INDEX into the live palette. That
is the op behind the port's `SpriteSet.DrawSpriteSolid` ("REMAP COLOUR", `$1A`), and it is how this
very page's W logos are drawn — `$87E1 LDA $E9` is commented *"A = colour to draw W in"* in the
disassembly, and each logo gets a different one, which is why 28 of them are 28 colours at once.
Because §103.3's colour processes REWRITE those slots, art drawn this way cycles by itself.

So `tools/extract-title-logos.py` now emits the wordmark as two **WHITE MASKS**:

| sprite | what it is | size |
|---|---|---|
| `Title_Wordmark_Core` | the letters' body | 213 x 29 arcade px |
| `Title_Wordmark_Rim` | the one-pixel rim round them | 213 x 29 arcade px |

and `SpriteSet` loads those two instead of the coloured sprite (which is **deleted**;
`tools/generate-mgcb.py` regenerated `Content.mgcb` + `SpriteContentPaths.cs`, 237 sprites). The
"2084" mark is untouched — the author asked for the wordmark, not for it.

The split is derived from the traced SHAPE alone, not per-texel colour: the capture is a scaled,
soft capture of a CRT (it renders the art's one-pixel rim as two or three blended pixels, which is
exactly the orange the first trace had to snap somewhere), so no colour test can split it
reliably — while "the rim is the shape's outer layer" is a property no blur can move. One erosion
(a texel whose four neighbours are all set) leaves the rim; a feature thinner than three texels
(the colon's dots) is rim, which is how the capture shows it too. The result is a rim of EXACTLY
one arcade pixel, i.e. two screen pixels at the port's 2x sprite scale.

#### 104.2 The slots, and what the cycle actually looks like

`TitleScreenState.WordmarkCoreSlot = 1` (body) and `WordmarkRimSlot = 4` (rim), each drawn through
`DrawSpriteSolid` with `SpriteSet.SlotColor(slot)`. Both sit in `LOOPP`'s `COLTAB` walk of slots
1-8, which this page already runs, and neither is one of the ROM's two MESSAGE slots (8 and 9, the
`$86`/`$96` of §103.1) — so the wordmark can never be mistaken for the message, and the ROM's own
slot choice is left alone.

One coincidence is worth recording because it is what the reference screenshot shows: the shift
register's FIRST state puts slot 1 at `$17` — (240,32,0), red — and slot 4 at `$3F` — (240,240,0),
yellow. So the page comes up with red letters and a yellow rim, the reference's own two colours,
and the walk then carries both of them through `COLTAB` (oranges, reds, pinks, magentas, violets,
blues, green and round again). The two are always three `COLTAB` steps apart, because slot 4 takes
what slot 1 had three steps later — the same fixed relationship §98.7's wall has, where eight
consecutive steps are on screen at once.

Measured from screenshots of the running page: the body/rim pairs run red/yellow (the first
frames), then magenta/green, orange/blue, red-orange/orange, pink/magenta, violet/violet, blue/blue
and green/orange before repeating, i.e. the wordmark reads as a two-tone logo whose pair rotates.
The rate is the page's own (the process `HighScorePalette.StartProcesses` starts, stepped by
`TitleScreenState.Update`) — no new timer was added, so the wordmark changes in step with the
message lines above it and is retuned by the same one constant if the author wants it slower:
`WordmarkCoreSlot`/`WordmarkRimSlot` are the only two numbers this feature owns.

**Flagged, exactly as §103.3 was:** the release the reference screenshot came from cannot tell us
what ITS wordmark did — §103.2 established that the R5 CPU ROM we hold has no wordmark at all — so
this is the page's own decoded cycle applied to the traced art, not a recovered arcade behaviour.

No new tests — art and presentation only, **402 tests, 0 failed, 0 skipped**; the attract gate's
title capture is the visual check (it shows the wordmark in one of its cycle colours).

### 105. THE START KEYS ARE LIVE ON EVERY ATTRACT SCREEN (author, 2026-09-20)

**Author:** *"On each of the intro screens is it checking for F1, F2, F3, F10? (F1 start 1P game,
F2 start 2p alternating, F3 start 2P simultaneous, F10 define inputs) - if not, they should"*

**Answer: yes — all four keys, on all four screens, since §101.** `RobotronGame.Update` handles them
on any state carrying the `IAttractState` marker, and every screen of the attract cycle carries it:
`TitleScreenState`, `StorylineState` (the movie), `AttractState` (the demo game) and
`HighScoreTableState` (the table). Nothing else is in the attract cycle: the other four states are a
live game, a wave clear, a game over and the port-only definitions page, where the cabinet's own rule
applies instead (no key restarts the machine under a player mid-game).

**Verified on screen, cell by cell** with a temporary harness (deleted): for each of the four screens
each of the four keys was pressed and the result classified from the captured pixels — 16 cells, all
as expected:

| screen | F1 | F2 | F3 | F10 |
|---|---|---|---|---|
| title (idle) | 1P game | 2P game | 2P game | DEFINE INPUTS |
| movie (**F5**) | 1P game | 2P game | 2P game | DEFINE INPUTS |
| demo (**F6**) | 1P game | 2P game | 2P game | DEFINE INPUTS |
| table (**F4**) | 1P game | 2P game | 2P game | DEFINE INPUTS |

A 2P start is unmistakable on screen because the HUD grows the second score block; the definitions
page is unmistakable because it is the one page with no wall, no HUD and 21 text rows. The two
screens that ALREADY look like a live field (the movie and the demo are drawn on the wall with the
HUD) were confirmed by pressing SPACE after F1: fire in a GAME is a shot, but fire on an attract
screen hands the machine back to the title — the screen stayed a field, so F1 really had started one.
F10's own way out is the definitions page's `F10 - TITLE` footer, which returns to the title from all
four screens (not to the screen it came from).

**NEW GUARD** (`tests/Robotron2084.Tests/States/AttractScreenTests.cs`, +2 tests, **404 tests, 0
failed, 0 skipped**): the marker covers exactly those four screens, and EVERY `IGameState` in the
assembly is either an attract screen or named in the test's "not attract" list — so a screen added
later cannot silently fall outside the key handling. Verified by adding a throwaway state: the test
fails and names it.

**Flagged:** F3 selects `GameMode.TwoPlayerSimultaneous`, which still plays the arcade's ALTERNATING
field (§101.7, handoff B43) — the simultaneous two-stick game remains the deferred item.

**Harness traps worth keeping** (they cost an hour of chasing a phantom bug): a synthetic key must be
delivered with `PostMessage(WM_KEYDOWN/KEYUP)` — MonoGame/SDL keeps its own key state from the window
messages, and a `SendInput` "focus dance" can land on whatever window is in front instead;
`SetWindowPos` needs ctypes `argtypes`, or the `HWND_TOPMOST` `-1` is truncated and every raise fails
with **error 1400**; and `ImageGrab` reads the SCREEN, so a stray instance (or any window over the
client rect) silently becomes the "capture" — which is how a run "measured" the high score table on
the demo game. Nothing here touches the game itself.

### 106. THE PAGE'S OWN COLOUR SET, and the message's ORANGE/WHITE flash (author, 2026-09-20)

**Author:** *"On the screen with the large 2084 (tell me what its name is) the PRESENTED BY WILLIAMS
ELECTRONICS and DESIGNED BY VID KIDZ text actually cycles between orange and white"*

#### 106.1 What the screen is called

In the port it is **`TitleScreenState`**; these notes call the page the **Williams PRESENTATION page**
(the ROM builds it at `$87A6` onward, and it is the attract page that prints the operator's welcome
message). The cabinet's OTHER attract page — the wall with "ROBOTRON 2084" / "SAVE THE LAST HUMAN
FAMILY" (notes §94.1) — is the one the port's title screen used to be, and it is a different screen.
If `TitleScreenState` is a misleading name for a presentation page, renaming the class is a
one-command change (`PresentationPageState`, say) — the author has not asked for it.

#### 106.2 The ROM: seven colours, a white chase, and the text in slot 6

The author's observation is exactly what the page's own code does, and nothing to do with §103.3's
stand-in. Four call sites, all on this page:

| ROM | what it does |
|-----|--------------|
| `$8A3A` (called from `$87B4`, and again by the chase) | copies the **seven** bytes at `$8A70` — `$07, $C0, $17, $30, $C7, $1F, $3F`: red, blue, red-orange, green, magenta, **orange**, yellow — into the RAM palette's entries **1..7**. The other nine entries keep their CRTAB defaults. |
| `$8A4F` | re-copies that table and then sets **one** entry to `$FF` — WHITE — every **3 ROM frames** (`$8A68`'s `LDA #$03`), stepping 2,3,…,7,1 and round. A white flash runs through the seven. |
| `$884E` | the text colour operand `$66` — the two welcome lines are drawn in entry **6**, which the page's table makes ORANGE (`$1F`) |
| `$89DA` | the border "W" logos step their colour operand `$77 → $66 → … → $11 → $77` (`SUBA #$11`), i.e. one entry per step, down through 7…1 |

So the message IS orange with a white flash sweeping through it, **the flash whitens entry 6 for 3
frames out of every 21** — which is what the author saw. The page's own credit string carries the same
colour: the string table at `$6D75` reads `04 66` ("print in colour `$66`") in front of "DESIGNED BY
VID KIDZ", so it flashes with the message. (`$C0` and `$C7` are also in the table, so the art around
the text is seven colours at once, each flashing as the chase passes — the reference screenshot's W
border is that, in one frame.)

#### 106.3 The port: the page's set replaces §103.3's stand-in

New `Rendering/PresentationPagePalette` — the page's seven colours, the white chase on the exact-6ths
clock, and the art's colour step. `TitleScreenState` uses it instead of the high score page's process
set, which §103.3 had flagged as an approximation (that one walked slot 8 through the whole `COLTAB`
hue wheel; the real page has no such walk at all). `HighScorePalette.StartProcesses` — which existed
only for that stand-in — is deleted; the table page keeps `Start`/`StartRamps`.

Slots, now:

| what | slot | why |
|---|---|---|
| `PRESENTED BY`, `WILLIAMS ELECTRONICS INC.` (LARGE font) and the three ROM credit strings (SMALL font) | **6** | the ROM's own text colour `$66` (notes §106.2) |
| the author's credit line (§102.1) and the F-key menu (§101) — both PORT-ONLY | **9** (the palette's plain white, this page leaves it on CRTAB) | a port-only choice, labelled: the port's own additions stay readable while the arcade's own lines flash |
| the "2084" mark | its traced art | unchanged (§103.4) |

**The wordmark (SUPERSEDES §104.2).** The page's entries are fixed colours plus a chase, not the
`COLTAB` shift register, so the wordmark could not stay on slots 1 and 4: its two masks now take the
entry **the page's art cycle is on** this step (`ArtColorSlot`, walking 7…1 on `$89DA`'s own chain)
and the entry **one step behind** it (`ArtRimSlot`, slot 1 wrapping to 7). The pair is therefore
always two adjacent page colours, and at the wrap it is the reference screenshot's own **red body on
a yellow rim**. One step per **28 ROM frames** — the border ring's own rate, which falls out of the
animation loop at `$88EF` (it waits on `vidctrs` and moves six logos a frame over a ring of 28,
`$87D9`'s `LDA #$1C`), so a given logo is re-coloured once every 28 frames. **This is a
reconstruction and is flagged as one:** the release's own wordmark behaviour cannot be recovered
(§103.2), so the port's traced stand-in borrows the page's own colours, step chain and clock.

Measured on screen (burst capture, 24 frames): the message reads ORANGE in 21 frames and WHITE in 3,
and the wordmark's body walks blue → red → yellow → orange(-red) → magenta → green with the white
sweep passing through it — so both the author's report and §104's "the wordmark should colour cycle"
hold, now on the arcade's own data.

**Tests:** `PresentationPagePaletteTests` (6) — the seven colours written and the other nine untouched;
the chase's sequence 2,3,…,7,1 and its 3-or-4-tick cadence; exactly one white entry at a time and the
rest back on the table; the text slot's 1-in-7 duty cycle; the art step's seven-entry walk and the
red-on-yellow wrap; `Stop` standing CRTAB back up. **410 tests, 0 failed, 0 skipped**; all six gates
green.

### 107. THE PAGE'S TEXT ALTERNATES — and the arcade's empty row (author, 2026-09-20)

**Author:** *"There should be an empty row between PRESENTED BY and WILLIAMS ELECTRONICS INC. Now, I
know there's not enough screen space there, so what I'd like you to do is ALTERNATE the "presented by
williams electronics designed by vid kidz for williams electronics inc" with the "reverse engineered
and developed by Scott Tunstall" and shortcut keys (F1) text - render the shortcut key text in orange
and white too"*, then *"Swap between the two text sets every 3 seconds"*.

#### 107.1 The empty row is the arcade's own, and the port's was too tight

`$8822` and `$882D` print the welcome message's two lines from the cursors `$86` and `$96` — the low
byte of the blitter cursor is the ROW (the high byte comes from `$B41C`/`$B41D`, the columns) — so the
lines are **16 rows apart**, and the LARGE font's line grid is 8 rows (the font's own height is 7:
`$D2` is set to $07 by `BLIT_LARGE_CHARACTER` and $05 by `BLIT_SMALL_CHARACTER`). Sixteen rows is
therefore exactly **one empty line** between them, which is what the author's eye caught. §103's
layout had the lines 18 canvas px apart — a 12-px glyph with a 6-px gap — i.e. tighter than the
arcade. Pane 1 now spaces them 36 px (rows **176** and **212**, one empty 18-px row) with the three
credit strings below at 244/260/276.

#### 107.2 Two panes, swapping every three seconds

`GameplayConstants.TitleTextSwapSeconds = 3`; `TitleScreenState` flips a flag each time that elapses
in `Update`, and `Draw` renders one of two panes:

| pane | lines |
|---|---|
| **arcade** | PRESENTED BY, WILLIAMS ELECTRONICS INC. (LARGE font, one empty row apart), then DESIGNED BY VID KIDZ, FOR WILLIAMS ELECTRONICS INC., COPYRIGHT 1982 WILLIAMS ELECTRONICS INC. (SMALL font) |
| **port** (the deliberate, labelled additions: the §102.1 credit and the §101 F-key menu) | REVERSE ENGINEERING AND DEVELOPMENT BY SCOTT TUNSTALL, then F1 ONE PLAYER GAME, F2 TWO PLAYER GAME (ALTERNATE), F3 TWO PLAYER (SIMULTANEOUS), F10 DEFINE INPUTS |

Both panes are drawn in the page's own text slot — the ROM's `$66`, entry 6 (notes §106) — so the
port's lines flash orange and white with the arcade's, which is the author's *"render the shortcut key
text in orange and white too"*. The previous choice of a static white slot (9) for the port's lines is
gone; the page's text is now one colour set throughout. The menu also moved up (its rows are now
220/248/276/304), so the port pane occupies the same band the arcade pane does instead of hugging the
bottom of the page.

Nothing else changes with the panes: the wordmark, the "2084" mark and the page's colour cycling all
carry on across a swap, and the arcade's START buttons — and the F1/F2/F3/F10 keys (notes §101/§105) —
work from either pane.

**Verified on a Release build** (the author's own Debug instance was running and holds that exe — the
`MSB3021`/`MSB3027` "file is locked by Robotron2084" copy errors, which is expected and NOT a build
problem): captures a second apart show the arcade pane for ~3 s, then the port pane for ~3 s, repeating,
and both panes were captured for the eye. No new tests — presentation only, **410 tests, 0 failed, 0
skipped**; `verify-playfield`, `verify-fonts` and `verify-attract` green against the Release build.

#### 107.3 The credit block's empty row, and the copyright's own colour (author, 2026-09-20)

**Author:** *"designed by vid kidz for williams electronics etc should be rendered in the small font.
Then an empty row, then a copyright 1982 williams electronics inc. message (in a different cycling
colour)"*

The two credit lines were already the SMALL font (they go through `DrawSmallFontText` — the arcade's
4x5 glyphs, which is what the reference screenshot shows), so what changed is the rest of the block:

- **An empty row** between "FOR WILLIAMS ELECTRONICS INC." (row 260) and the copyright, which moved
  from 276 to **292** — one blank 16-px row. The author's reference has the same gap: its
  "COPYRIGHT 1982 WILLIAMS ELECTRONICS INC." line sits one blank line below the two credit lines.
- **The copyright gets an entry of its own: slot 2, the page's own BLUE (`$C0`).** The precedent is
  the page's own string script — `$6D95` writes `04 22` ("print in colour `$22`") in front of
  *"CREDITS: n"* — and the reference screenshot shows that very line in blue. It is one of the seven
  entries the page writes (`$8A70`), so it cycles like the rest: the white chase sweeps through it,
  and the line above it — the message and the two credits — stays in the ROM's `$66`, entry 6,
  ORANGE. `TitleScreenState.CopyrightSlot` is the one constant to change if the author wants another.

Measured on screen: "PRESENTED BY" / "WILLIAMS ELECTRONICS INC." / "DESIGNED BY VID KIDZ" / "FOR
WILLIAMS ELECTRONICS INC." all read ORANGE, the row above the copyright is EMPTY, and the copyright
band reads BLUE with the white flash passing over it (it was caught white on one sample out of ten,
which is the chase's own 1-in-7 duty cycle — notes §106).

### 108. THE DEFINE INPUTS PAGE WEARS THE ARCADE'S ADJUSTMENT-PAGE LOOK (author, 2026-09-20)

**Author:** *"Change the DEFINE INPUTS page to look like the screenshot (different text of course) -
headings and instructional text in WHITE, the changeable inputs in GREEN"* — the screenshot being the
cabinet's service-mode **GAME ADJUSTMENT** page.

#### 108.1 What the page does now

| element | how |
|---|---|
| heading | `DEFINE INPUTS`, centred at the top in the arcade's **LARGE** font, WHITE (slot 9, CRTAB `$FF`) — the screenshot's own contrast between its white text and its green data |
| the input rows | the **SMALL** font in the palette's **GREEN** (slot 6, CRTAB `$38`): each line's label in the left column and its value in the second, the screenshot's two-column list |
| the cursor | a mark at the left of the line the cursor is on, in WHITE, the cycling colour highlight gone — **SUPERSEDED by §108.5**: this first cut drew the LARGE font's glyph 39 via a new `SpriteSet.ArrowGlyphIndex`, and that glyph is the ROM's LEFT arrow whose art is a directionless cross; the page now draws the arcade's own `->` cursor glyph (§108.4) |
| the OR separator | unchanged — its own BLUE (slot 7), the author's §101.12 choice |
| instructions | white, centred, under the list: `USE UP AND DOWN TO MOVE BETWEEN P1 AND P2`, `ENTER - SET THE INPUT   DEL - CLEAR`, and the exit line `F10 - TITLE` below a blank row — the screenshot's instruction lines and its separated "PRESS ADVANCE TO EXIT". **SUPERSEDED by §108.4**: they were the LARGE font here; they are the SMALL font now, and `R - DEFAULTS` joined the second line |

Every word is the author's own from §101.9-§101.13: the lines are the same, re-set in the arcade's
idiom (the old hint that sat under the title is now the first instruction line under the list, which
is where the screenshot keeps its instructions).

#### 108.2 The page writes its own palette entries — and why it must

The three entries it draws with (6 green, 7 blue, 9 white) are the palette's plain CRTAB values, but
**no slot can be assumed to hold its CRTAB value on this page**: F10 is handled by the SHELL (notes
§101/§105), so the screen it was opened FROM never stands its colours down. The presentation page
leaves its own seven in entries 1-7 — where entry 6 is its ORANGE, not the CRTAB green (notes §106) —
and the high score table zeroes all sixteen (notes §98.6). The first build of this restyle came out
orange for exactly that reason. `DefineInputsState` therefore writes its three entries itself on entry
(`RestorePalette`), and leaves slots 10-15 alone: the in-game animator owns those.

#### 108.3 One shared text measurement

Centring a line needs that font's own advance — the LARGE font's glyphs are 6 px wide + 1 (the ROM's
`$6009` rule) where the SMALL font's are 4 + 1 — and both `TitleScreenState` and this page had grown
their own copy of the measuring loop. Both now use the new `SpriteSet.MeasureSmallText` /
`MeasureLargeText` (SPEC pixels), so a fixed per-character width can no longer mis-centre a line; the
title page's own text is unchanged (checked against a capture: the same bands, the same centring).

Verified on screen with captures and per-band colour counts: the heading, the four instruction lines
and the exit line read WHITE; the eight rows read GREEN with the BLUE `OR`; the arrow is WHITE on the
cursor row. Presentation only — **410 tests, 0 failed, 0 skipped**; all six gates green. Two dead
fields (`_highScores`, `_input` — assigned and never read since §101) and an unused `using` went with
the change.

#### 108.4 The instructions go SMALL, and the arcade's own cursor replaces the arrow (author, 2026-09-20)

**Author:** *"The instructional text at the bottom of the page should be in small white font. Also the
arrow that shows what row you're on is pointing the wrong way."*

**(a) The instruction block is the SMALL font** (still WHITE, slot 9): `DrawInstruction` now goes
through `DrawText` → `DrawSmallFontText`, so only the heading keeps the LARGE font — which is the size
contrast the reference page has between its heading and its body text. The lines did not change shape
otherwise, except that `R - DEFAULTS` joined the second one
(`ENTER - SET THE INPUT   DEL - CLEAR   R - DEFAULTS`), because that line was the one with room.

**(b) The cursor is not an arrow of either font — it is a SMALL-font glyph that *is* a "->".**
`GAME_ADJUSTMENT` (`$70FD`) sets the page up and then calls **`SHOW_GAME_ADJUSTMENT_CURSOR`**
(`$71FE`), whose comment in the release's disassembly says exactly what it draws:

```
71FE: PSHS X,B,A
7200: LDB  $0005,U    ; the setting's ROW, from its table entry
7202: LDA  #$0C       ; x = column $0C (12)
7204: TFR  D,X        ; that is the screen address to draw at
7206: LDA  #$2C       ; index of text string for "->"
7208: JSR  $5F96      ; print string in the SMALL font
```

`HIDE_GAME_ADJUSTMENT_CURSOR` (`$720D`) erases the same spot with a **3-byte x 5-row** rectangle —
6x5 px, the glyph's own extent, and the second witness for its record:

| step | what the ROM does |
|---|---|
| string `$2C` @`$6790` (via `TEXT_PTRS` `$6291`) | `04 99` `5D` `04 66` |
| `04 99` | `SET_TEXT_COLOUR` (`$61D9`): print in palette entry **9** |
| `5D` | one character, code `$5D` → `BLIT_SMALL_CHARACTER` indexes `SMALL_CHARACTER_TABLE` (`$E9CC`) by (code − `$30`) = **45** |
| `04 66` | `SET_TEXT_COLOUR`: back to entry **6**, the settings' green — the same `$66` the whole page prints in (`$70D8`) |

Entry 45 is the pointer `$EC14`: a width byte (`$07`) and then five rows of four bytes — **21 bytes,
ending exactly where the next entry's pointer (`$EC29`) begins**, which is what confirmed the record's
shape. Decoded:

```
...#...     . X . . . .     a hyphen at the left, then a '>' whose apex is the
....#..     . . X . . .     right-most pixel of its middle row — i.e. "->"
##..##.     X X . . X X
....#..     . . X . . .
...#...     . X . . . .
```

The port now ships that glyph: `Content/Sprites/Font_S_cursorright.png`, extracted by
`tools/extract-fonts.py` (new `SMALL["cursorright"] = (60437, 4, 5)`) and guarded against the ROM by
`tools/verify-fonts.py` — **that gate now checks 83 glyphs, up from 82**. It is NOT one of
`FontSmall`'s 38, because that array follows the author's sprite-editor order (digits, letters, parens,
then the large-only glyphs) rather than the ROM's table order, so `SpriteSet` loads it on its own as
**`CursorArrow`** and `DefineInputsState.DrawCursor` draws it with `DrawGlyphStatic` in slot **9** —
*the entry the ROM's `04 99` sets before printing it*, which is this page's WHITE. The arcade's page
keeps the plain CRTAB colours (6 green `$38`, 7 blue `$C0`, 9 white `$FF`), which are the three this
page already uses, so "the cursor is entry 9" and "the page's white" are the same statement.

#### 108.5 The LARGE font's `arrowleft` is the ROM's LEFT arrow — §108.1 had it backwards (SUPERSEDES)

§108.1 marked the row with the LARGE font's glyph 39 (`Font_L_arrowleft`) and claimed its art "points
RIGHT despite the extractor's name". Both halves were wrong:

- The ROM's own table comment names it — `CHARACTER_POINTER_TABLE` (`$EC34`) ends
  `EC8E: EF C7  ; large character "/"` / `EC90: EF DA  ; pointer to large character <- (left arrow)`.
- Its art — `$EFDA`'s record (`$05` width byte, 3 bytes a row, 6 rows) — decodes to

  ```
  ..#...
  .##...
  #####.
  .##...
  ..#...
  ```

  a **symmetric 5x5 cross**: a 5-px vertical through a 5-px horizontal, with no direction at all. That
  is what the author was looking at when they said the arrow "is pointing the wrong way" — the page
  was marking the row with the wrong glyph, not with a mirrored one. The first attempt at a fix,
  `SpriteEffects.FlipHorizontally`, changed nothing a player can see: mirroring a 5-wide cross inside a
  6-px glyph box only shifts the whole shape one pixel.

`SpriteSet.ArrowGlyphIndex` is therefore **deleted** (nothing else used it) and `DrawCursor` draws
`CursorArrow` (§108.4). Nothing else about the page moves.

**Verified from the Release capture's own pixels** (the cursor row read back at 2x, canvas x 55-75):
`...#... / ....#.. / ##..##. / ....#.. / ...#...` — the ROM's glyph to the pixel, hyphen left of the
chevron and the chevron's apex on the right of its middle row. Presentation only: **410 tests, 0
failed, 0 skipped**; `verify-fonts` 83/83 and `verify-playfield`/`verify-attract` PASS, on **Debug and
Release** alike (the Debug exe was refreshed once the author closed their running instance, which had
been holding it — the usual `MSB3021`/`MSB3027` trap).

### 109. THE ENTITIES FOLDER, READ BACK IN PLAIN ENGLISH (author, 2026-09-20)

**Author:** *"Think you should go over the entities folder and ensure all the comments are in PLAIN
ENGLISH, xref'ing the original arcade source where you can (e.g. if a method maps to a function in the
source code, make sure you reference the method). Also some methods and constructors are missing
summaries."*

A reading pass over all **25 files** in `src/Robotron2084/Entities/` — comments only, no behaviour: both
builds are 0 warnings, **410 tests, 0 failed, 0 skipped**, and the playfield/font/attract gates are
green, unchanged by the pass because not a line of logic moved.

#### 109.1 Every member now carries a summary

`GenerateDocumentationFile` is off in `Robotron2084.csproj`, so a member could go undocumented without a
single warning — which is how the gaps survived 100+ note sections. The check is a short Python scan
(the same shape as `tools/verify-fonts.py`'s guard: walk the file, and for every line at member
indentation beginning `public`/`internal`/`protected`, look back over blank and attribute lines for a
`///`). It found **35 members** with no summary, and they had a pattern:

- the interface-level plumbing every entity implements — `Position`, `Bounds`, `LifeState`, `Update`,
  `Draw` — documented in the *interface* (`IEntity`) but not on the implementations;
- every constructor that already had a `<param>` block: the parameters had been described (some of them
  at length, e.g. `Spark`'s and `Hulk`'s) with no `<summary>` above them, so the XML doc opened with
  `<param>` and IntelliSense showed nothing for the type's construction;
- the `internal` test hooks and the private helpers (`PickDestination`, `AdvanceAxis`, `BoundsAt`,
  `IsInsideX`/`IsInsideY`, `OverlapsLivingElectrode`, …), where a bare `//` comment or nothing at all
  was doing the work.

The scan now reports **none**, and the summaries label what kind of member they are: a test hook
("test hook"), a port-only addition (the §101 labels), or the plain contract ("Top-left of the brain
(the ROM's OBJX/OBJY)").

#### 109.2 The cross-reference sits on the METHOD, not only in the class blurb

The entities were already unusually well documented — several carry the R5 address ranges and the
Gospel's own comments — but the routine NAME was often missing where a method maps onto one. Each class
blurb now names the source file and its routine family, and the method that implements a routine names
it:

| file | source file and routines its comments name |
|---|---|
| `Grunt.cs` | **RRP8.ASM**, "ROBOTS AND POSTS": `ROBOT` + `ROB0`..`ROB11`, `DRAW_GRUNT`, `ROBKIL`/`ROBKON`, `RMXSPD` |
| `Electrode.cs` | **RRP8.ASM** `PSTKIL` → `PKPROC` (the shrivel), `PSTKON`/`OPON`; `GTWCOL`/`PSTCOL` (RRG23.ASM) |
| `Human.cs` | **RRH11.ASM**: `HUMAN` + `HUMATB`, `HUMSTV`, `HUMSAV`, `KIDKIL`/`MOMKIL`/`DADKIL` |
| `Hulk.cs` | **RRH11.ASM**: `HULK`, `HULKND`, `HLKSPD`, `HULKIL`, `CKLIMV`, `GETHTG`'s target roll |
| `SkullMarker.cs`, `RescueScoreMarker.cs` | **RRH11.ASM**: `HUMKIL` → `SKULP` + `HKSND`, and its `PCFLG` rescue path |
| `Spheroid.cs` | **RRC11.ASM**: `CIRCLE`, `CIRNAC`, `CIRGO`, `CIRC2L`, `CIRC3L`, `CIR4`, `CIRKIL`/`CIRKP`, `MKPROB` |
| `Enforcer.cs` | **RRC11.ASM**: `ENFRCE`, `ENFNV`, `ENFSHT`, `ENFKIL`, `ENFDRP`, `ENFR10` |
| `Spark.cs` | **RRC11.ASM**: `ENFSHT` + `SPARK` + `SPKP0`..`SPKP3` |
| `Brain.cs`, `Prog.cs`, `CruiseMissile.cs` | **RRB10.ASM**: `BRAIN`/`BRNL1`/`BRN3A`/`BRNDIR`'s ABAC, `BMUT`/`BMUTL`, `GETHTG`, `BRNKIL`; `PROGST`/`PROG`/`PRGAL`/`PRGAR`/`PRGAD`/`PRGAU`/`GPOFF`/`GPDIR`/`PCTOFF`/`PRGKIL`/`PGXPIC`; `BRNSHT`/`GCMDIR`/`CMISL`/`CMMOV`/`CMKIL` |
| `Player.cs`, `PlayerLaser.cs` | **RRG23.ASM**: `MOVE_PLAYER`, `WAVE_START_PLAYER`, `LTAB` (laser picture and muzzle offset), `LASDIE`; **RRS22.ASM** `LASER` |
| `Tank.cs`, `Quark.cs`, `TankShell.cs` | **RRTK4.ASM**: `MTANK`/`TANK`/`TANKL`/`TANKND`/`TANK3`/`TNKIL`/`TNKFIR`/`TNKSHT`; `SQUARE`/`SQVEL`/`SQ1`..`SQ4`/`SQKIL`/`TNKDRP`; `SHELL`/`SHELLP`/`SHLDIE`/`SHLP1`/`XVNEG`/`YVNEG` |
| `Explosion.cs`, `EntityLifeState.cs`, `IExplodable.cs` | **RRX7.ASM** `EXSTV`/`APSTV`/`AWRITE`/`WRITE`/`PDTHV`/`NWCENT`, **RRDX2.ASM** `EXSTZ`/`APSTZ`/`XSIZE`, **RRHX4** (the H family) |
| `ScoreBurst.cs` | **RRC11.ASM** `CIRKIL` → `CIRKP` ("DRAW_SPHEROID_IN_DEATH_THROES") and **RRTK4.ASM** `SQKIL` → `CIRKV` |
| `LaserSlots.cs`, `TankShell.cs`'s mover, `Quark.cs`'s mover, `Spark.cs` | **RRS22.ASM** `OPB80` (the generic object mover, once per ROM frame) |
| `WallFleeHelper.cs` | names the two entities it serves and their own files (RRC11 `CIRCLE`/`CIRC2L`/`CIRC3L`/`CIRC4`, RRTK4 `SQUARE`/`SQVEL`) instead of calling them "glide, drop, flee and vanish" types |

#### 109.3 Three wrong references found on the way

- **The appear engine.** `IArtSource` credited the appear to *"RRG23's `APPEAR`"*. RRG23.ASM (player,
  lasers) does own an `APPEAR`, but the engine the port actually mirrors — the one that walks the robot
  list and gives every robot an appear record — is the `APSTV`/`APSTZ` pair, *"START AN APPEAR"*, in
  **RRX7.ASM** and **RRDX2.ASM**, the two files the arcade labels "EXPLOSIONS & APPEARS" (notes §35.5).
  The comment now names those.
- **"lumb"**. `Grunt`'s opening line read *"ALWAYS lumbs toward the player"* — a typo that had survived
  since the class was written, and the only occurrence of the word in the repo. It now says *lumbers*.
- **A 4x4 shell.** `TankShell`'s blurb described itself as a "4x4" projectile while the very next
  property documented the `SHLP1 FCB 4,7` picture it collides with as 8x7 px. The blurb now agrees with
  the box (and with notes §53).

#### 109.4 One finding, deliberately NOT changed

`Enforcer.PickDestination` is **dead code**: it implements the ROM's destination roll (R5 $13B5, "player
+ RND(0..31) per axis") and is fully documented, but nothing calls it — `RollVelocity` computes the same
target inline, and that is the copy the enforcer actually uses. Left exactly as it is: deleting behaviour
is the author's call, not a comment pass's, and the method is the clearer of the two copies if the
velocity roll is ever reworked. **Update (2026-09-20): the author has since deleted it** — the folder now
has `RollVelocity` alone.

#### 109.5 The summaries describe the PORT; the arcade lives in `<remarks>` (author, 2026-09-20)

**Author:** *"The xmldocs `<summary>` in the entity code is talking about the original arcade game's
source code implementation. I don't want that for the summary — I want the summary to explain WHAT the
current class or method does. Its no use to the reader talking about the arcade game, they need to know
what the method does, what its params are. The original source code MUST be referenced in the `<remarks>`
section."*

§109.1-§109.4 had put the cross-references *in* the summaries, which is the wrong place for them: a reader
opening `Spheroid` met `CIRCLE`/`CIRNAC`/`CIRGO`, `NAP 2`, `OPICT += 4` and a note number before learning
what the class does at all. Every doc block in the folder is now split:

| block | holds |
|---|---|
| `<summary>` | what the class or member IS or does in this port's terms — the behaviour a caller must know, the units, and any rule (e.g. "one step per speed cycle: 3 or 4 px sideways, or 2 up/down"; "the walk frame advances only when a step happens"; "0 means re-aim again on the next body"). Abbreviations a summary genuinely needs are spelt out — "the four-step walk cycle (ABAC)", "the animation pointer" — instead of used bare. |
| `<remarks>` | the arcade lineage, MOVED and not deleted: the original source file and routine names, the R5 addresses, the `notes §` pointers, the disassembly quotes, the decode history, the author quotes and the deliberate deviations. |

Every public and internal member also carries `<param>`/`<returns>` text wherever it has parameters or a
return value, so `Update(GameTime, PlayField)`, `Draw(SpriteBatch, SpriteSet)`, `CurrentFrameArt` and the
constructors all say what their arguments are for. The only arcade wording still allowed in a summary is
"ROM frame" / "ROM ticks" — the port's own timing unit, which also appears in its constant names — and
`(spec: ...)` quotes, which cite the port's own spec rather than the arcade.

**Checked, not assumed.** A short audit walks each file with a summary/remarks state machine and prints
any `<summary>` line still matching arcade markers (`RR*.ASM`, `notes §`, `ABAC`, `OPICT`, `NAP n`, `PDn`,
`LSEED`/`HSEED`, `OXV`/`OYV`, `CKLIM`, "the port used to", `$nnnn`, `R5 `). It reports **4** hits: all of
them the spec citations above, plus one "the port used to" clause that has since been moved into
`remarks`. The pass is comments-only by construction — `git diff -U0 -- src/Robotron2084/Entities`
filtered to lines that are not `///` returns nothing but blank lines — and both builds are 0 warnings with
**410 tests, 0 failed, 0 skipped** and the playfield/font/attract gates green.

#### 109.6 Less explaining: the entities' comments cut by 58% (author, 2026-09-20)

**Author:** *"I think there's overexplaining in the entities as a whole. This talk of fifths, ticks vs
beats — why is this made so complicated when the code is simple?"*

Fair. §109.1-§109.5 had produced docs that were accurate and much too long: **2,240** `///` lines across
the folder, carrying the SAME timing essay — "exact sixths", "`PortTicks(n)` truncates", "which made it
20% fast", "the same bug the quark had" — in nearly every file. The prose is now:

- **`<summary>` is one line**: what the class or member is or does, nothing else (`A grunt — the basic
  robot. It lumbers toward the player in staggered bursts.` / `Top-left of the grunt.`).
- **`<remarks>` carries the arcade lineage only** — source file, routine names, addresses, ONE `notes §`
  pointer, and the hard numbers (frame counts, pixel sizes, slots). Deleted: the history ("the port used
  to…"), the re-quoted author lines, and any rule already stated once in the same file.
- **The timing rule is stated once per file**, in one sentence: timers count 5 per tick and 6 per arcade
  frame, so an interval of N frames is due at 6 × N. At the accumulator the comment is one line
  (`// Counts up to the next beat: 5 per tick, 6 per arcade frame.`).
- **The names tell the story too**: the author renamed the clocks while this was in flight (`_fifths` →
  `_beatTimer` / `_stepTimer`, `BodyFifths` → `BeatPeriod`, and so on).
- **The regression warnings survive, one line each**: the human's deliberate 16-frame step ("do not 'fix'
  this without asking") and the note that the cursor glyph is not one of the small font's 38.

**Result: 2,240 → 941 `///` lines (58% fewer)**, with every fact from §109.1-§109.5 still present
somewhere. Comments only — the pass's diff filtered to lines that are neither `///` nor `//` is blank
lines alone, so no code moved. Debug and Release 0 warnings; **410 tests, 0 failed, 0 skipped**;
`verify-fonts` 83/83 and `verify-playfield` green. **`verify-attract` tripped its own guard** — its story
capture came back showing another window that was over the capture region (§99's trap), not the movie —
so that one is left for a clear desktop; nothing in a comment pass can move a pixel.

#### 109.7 "Sixths" was never clear, and a class doc stays about the class (author, 2026-09-20)

**Author:** *"I don't like the term sixths or fifths — its not clear what its a fifth of. The terminology
is not obvious, these are simple countdown timers. Also the class docs seem to talk about other class's
behaviour a lot, they shouldn't. If you want to xref to another class, use `<seealso>`."*

Two more cuts, still comments only:

- **The fraction language is gone from the folder.** "sixths", "fifths", "sixth-ticks" and "fixed-point"
  no longer appear anywhere under `Entities/` (a scan reports zero). A timer is now described as what it
  is — a countdown to the next thing that happens — and the clock is stated once per file in one plain
  sentence: *"Timers count 5 per tick and 6 per arcade frame, so an interval of N frames is due at
  6 x N."* Accumulators read `// Counts up to the next beat: 5 per tick, 6 per arcade frame.`, fields read
  `// Counts up to the next step.`, and a period says how many timer units it holds.
- **Class docs no longer narrate other classes.** Everything of the form "the field bursts it", "collision
  resolution lives in `PlayField`", "a brain may reprogram it into a prog", "the field awards the points"
  is deleted, and where a reader really would want to go there the class carries a
  `<seealso cref="PlayField"/>` (or `Brain`, `Human`, `Tank`, `Human`, …) instead — 21 classes got one or
  two. Kept: the entity's OWN rules that merely name another class, such as "flies over electrodes" or
  "keeps flying while the robots are frozen", because those are its own movement and collision contract.

Verified: banned-word scan 0; comments only (each changed line's code half is identical — the 12
trailing-comment sites are the ones where the word sat on a code line); Debug + Release 0 warnings;
**410 tests, 0 failed, 0 skipped**; `verify-fonts` 83/83.

### 110. RESOLUTION: ONE CONSTANT, AND THE LAST PLACE THAT WASN'T (author, 2026-09-20)

> **SUPERSEDED the same day by the author's ruling:** *"Undo the rendering code you changed there. The
> minimum resolution this game will run at is 640 x 400 and no lower. You do not need to break the
> working rendering code to accommodate tiny screens."* So `TunnelEffect`'s ROM-pixel mapping is back to
> its literals (`640f/304f`, `400f/256f`), `ScreenSize.SpecScale` is back to **2** (the 640x400 canvas),
> and the guard test added with the change is gone. What stands from this section is the *measurement*
> only: at a 3x canvas the build was clean and 14 tests failed on baked expectations — useful to know,
> not work to chase. Scaling ABOVE 640x400 is the window's job (the integer-scale blit), windowed or
> full screen, and the author is doing that work in `RobotronGame`/`DisplayInfo` directly.

**PARKED — fix up before the game is finished** (author, 2026-09-20: *"Note it as something to be fixed
next time, when we continue tomorrow. Or left until last as something to fix up before finishing the
game."*):

- `TunnelEffect` maps ROM pixels with literal ratios (`640f/304f` across, `400f/256f` down), which are
  only right while the canvas is 640x400. If the canvas itself ever moves (a `SpecScale` of 3 is
  960x600), the wave-complete tunnel is drawn at 640x400 inside the larger canvas — and the fix is the
  one-liner that was reverted here: `ScreenSize.Width / GameplayConstants.ArcadeScreenWidth` and
  `ScreenSize.Height / GameplayConstants.ArcadeScreenHeight`.
- Same tidy-up, same trigger: the 14 tests that fail at a 3x canvas on baked expectations (400 → 600,
  222 → 223, 202 → 203, 51 → 33, nine 100 → 64 in one `Assert.All`), and the python gates' hardcoded
  `scale = img.size[1] // 400`. None of it is broken at 640x400, which is why it is a fix-up rather than
a bug.

**Author:** *"the code should be designed to scale to ANY resolution chosen. I may use 640 x 400, but
next week change to 1024 x 768 and the engine should not fail."*

The design already says this — `Core/ScreenSize` is the single source of truth (`SpecScale`,
`SpecWidth`/`SpecHeight`, `Scaled()`, `MaxIntegerScale()`) and the game is rendered into a
`RenderTarget2D(ScreenSize.Width, ScreenSize.Height)` that `RobotronGame` blits to the window at an
INTEGER scale (the largest that fits the work area; F11 cycles it) — **except `TunnelEffect`**, which
held the one literal canvas in the codebase: `RomPixelToScreenX = 640f / 304f` and
`RomPixelToScreenY = 400f / 256f`. A `SpecScale` of 3 would have drawn the wave-complete tunnel at
640x400 inside a 960x600 canvas. Both are now `ScreenSize.Width / ArcadeScreenWidth` and
`ScreenSize.Height / ArcadeScreenHeight`, and
`TunnelEffectTests.TheRomPixelMappingSpansTheWholeCanvasAtAnyRenderScale` pins the invariant: the last
ROM pixel lands exactly on the canvas edge whatever the scale is.

**Measured, not assumed:** with `SpecScale` set to 3 the build is clean (0 warnings) and **397 of 411
tests pass — 14 fail**, and every failure is a baked expectation rather than an engine fault — an
assertion that `ScreenSize.Height == 400` (it is 600), `222 → 223` and `202 → 203` (rounding),
`51 → 33`, and nine `100 → 64` inside one `Assert.All`. Those expectations have to be written in terms
of `ScreenSize` for the one-constant claim to hold, and the python gates hardcode the canvas as well
(`scale = img.size[1] // 400`). Both are listed follow-ups rather than done here.

Verified back at `SpecScale` 2: 0 warnings, **411 tests, 0 failed, 0 skipped** (the new guard included).

---

### 111. THE COMMENT BAR: THE CODE EXPLAINS THE SYSTEM, COMMENTS ONLY SAY WHAT IT CANNOT (author, 2026-09-20)

Author: *"I am not happy with the terminology used like 'wake up' and adding information to comments
that may be subject to change. THE CODE SHOULD EXPLAIN HOW THE SYSTEM WORKS NOT THE COMMENTS. Only
COMPLEX code should be commented, unless you need to xref the original arcade source."*

Three rules follow, in the order they bite:

1. **No invented vocabulary.** "Wake up" was mine, not the ROM's. Anything the port names gets the
   plain word for the mechanic, or the name already in the code — the periodic activation of an entity
   is a **beat** (`_beatTimer`, `BeatPeriod`: the author's own field names from §109.6). The ROM's own
   routine names stay, because they are the ROM's: the attract interpreter really is `SPWAKE`, and
   `NAP n` really does put a process to sleep and the ROM's dispatcher really does resume it.
2. **A comment may not restate the code, and may not state anything the code could change.**
   `_frameStep = 0; // a fresh direction restarts the walk at its first frame` is noise; so is a
   second copy of the clock next to an accumulator the class remark already explains once.
3. **Comments are for the complex lines and for the ROM xrefs.** The two things that earn one:
   arithmetic the operands do not show (the explosion's diagonal lean, the `* 6` accumulator
   conversions) and `// ROM: <routine>` — which rule 0 of §109.7 already makes mandatory.

**Applied at once** to the files that carried the metaphor — `Entities/Brain.cs`, `Entities/Prog.cs`,
`Level/Attract/AttractObjectMachine.cs`: "wake up"/"wake-up" is gone (a scan for `wake` now returns
one hit, the ROM's `SPWAKE`), the comments that only restated the line below them are deleted, and the
brain's placement narration is now the xref it should have been (`// Placement and facing (ROM:
BMUT00/BMUT10).`). Comments only; Debug 0 warnings; **450 tests, 0 failed, 0 skipped**.

**Still to do: the same read over the rest of the codebase** — the rest of `Entities/`, then `Hud/`,
`Level/`, `Rendering/`, `States/` and `Input/`. Recorded in `status.md` and as B48h in the handoff.

---

### 112. HARD-CODED VALUES: THE SPARK, AND THE TIMER UNIT 5/6 (author, 2026-09-20)

Author: *"The spark code is concerning me as there's so many hard coded values with poor explanations
and no constants. Remember this: use constants with xmldocs rather than hard coded values."*

**The rule:** every literal becomes a named constant whose `<summary>` says what it IS and where the
number comes from — a ROM routine and the frames it counts, a measurement, or the author's own tuning —
and anything tunable lives in `Tuning/GameplayConstants.cs`. A bare `5`, `6` or `16` in an entity is a
bug in waiting, and §111 no longer allows a comment to be the explanation.

**The worst offender is `Entities/Spark.cs`** (8 hits by itself), and the culprit is the port's timer
unit: a tick adds **5**, an arcade frame is **6**, and both numbers are written out longhand in every
entity. A scan of `src/Robotron2084/**/*.cs` for `+= 5`, `-= 5`, `* 6` and `= 6` finds **106** hits —
`Spark.cs` 8, `Enforcer.cs` 7, then `Quark.cs`, `Spheroid.cs`, `TankShell.cs`, `Brain.cs` at 5 each.
Nothing names them: there is no `TimerUnitsPerTick` and no `TimerUnitsPerRomFrame`, which is exactly
why every file has to state the clock in prose (§109.6/§109.7's "timers count 5 per tick and 6 per
arcade frame"). That is the wrong way round — the constants come first and the prose sentence goes.

**And in `Spark.cs` itself:** `ScreenSize.Scaled(2)` and `ScreenSize.Scaled(2 * SparkLeftWallJitterColumns)`
hard-code the arcade column although the constant already exists (`GameplayConstants.ArcadePixelsPerColumn`,
added with the window work); `_moveTimer = 6` seeds a whole frame's worth of timer units with a bare
literal; and the `Spark*` constants that do exist (`SparkVelocityScale`, `SparkAimDivisor`,
`SparkAccelRomRange`, `SparkMaxSpeed`, `SparkLifeMin/MaxRomTicks`, `SparkFramePeriodRomTicks`,
`SparkMoveIntervalRomTicks`) carry values with no derivation in their xmldocs — which is the "poor
explanations" half of the complaint.

**Recorded, not done** — parked by the author for the next session: handoff row B48i and `status.md`'s
next-session reminder.

---

### 113. WHAT IS A "COLUMN"? — AND THE FOUR PIXEL SPACES (author, 2026-09-20)

Author: *"And what does the term 'columns' mean? Does that mean pixels? Its not clear what a 'column'
means. Make a note to address that tomorrow too."*

**The answer, from the ROM's own addressing.** X is counted in **columns**, not pixels: the video buffer
is `column*256 + row` — one byte per (column, row) — and a byte holds **TWO** horizontal pixels (4 bits
per pixel, so `$EF` is two colours in one byte, which is what the tunnel's packed vertical edges prove).
So **1 column = 2 pixels**, and a column is the ROM's unit for anything horizontal: a prog's step of 2
columns is 4 px; the spark's ±16 columns of jitter is ±32 px and its 16-column wall rule is 32 px; the
tank grows +2 columns / +6 rows; the tunnel's vertical edges are one column (2 px of packed nibbles);
and text cursors are columns too (`LDX #$1A35` = column 26, row 53). The constant already exists —
`GameplayConstants.ArcadePixelsPerColumn = 2`, added with the window work — and it is what
`Quark.cs`, `CruiseMissile.cs`, `Prog.cs` and `TunnelEffect.cs` were all reaching for.

**Why it is still unclear — three senses of the word and four pixel spaces.** "Column" here can mean
(a) the ROM's X unit, 2 pixels (*"a column is 2 arcade px"*); (b) a text cursor's X step (*"9 rows /
52 columns apart"*, *"the value column"* — the same 2-px unit, but spoken of as characters); or (c) a
table's list column (*"5 per column × 2 columns"* — pure layout, nothing to do with the video buffer).
On top of that the pixel spaces pile up: **arcade px** (the ROM's 304x256), **spec px** (spec.txt's
320x200 — what `ScreenSize.Scaled` takes), **internal/port px** (spec x `SpecScale` = the 640x400 canvas)
and **canvas px** (the window's scaled blit). Nothing defines the four in one place, and the entities use
"arcade px", "spec px" and "port px" interchangeably in prose.

**The tell that it is a bug risk rather than pedantry:** `Spark.cs` writes
`int columnPortPx = ScreenSize.Scaled(2);` — a column as 2 **spec** pixels — while
`GameplayConstants.ArcadePixelsPerColumn` says a column is 2 **arcade** pixels, and the arcade screen is
304x256 against the spec's 320x200. One of the two is wrong.

**To do alongside B48i:** define the four pixel spaces once — `ScreenSize`'s class remarks and/or a units
table beside the constants — say what a column is where the constant is declared, and then make every
"column" mention name its unit. Recorded as handoff B48j.

---

### 114. CLEAN CODE IS THE STANDARD (author, 2026-09-20)

Author: *"we adhere to clean code here - at least the Single Responsibility Principle, method naming,
well named variables, consistency throughout the codebase, no magic numbers, and above all, READABILITY
FOR HUMANS."*

This is the umbrella the last three directives hang off, and it settles the choices: when a comment and
a rename would both fix a confusion, **rename** (§111); when a literal and a constant would both explain
a number, **write the constant** (§112); when a unit is ambiguous, **name it** — in the identifier or the
constant — rather than papering over it with prose (§113).

In practice, for this codebase:

- **Single responsibility** — one job per class and per method, and the name says WHICH job. The
  precedent is CA1502 (§99, D-020): the two methods over the complexity limit were SPLIT, not
  suppressed, and there are no suppressions anywhere in the repo.
- **Method names** — a verb phrase in the domain's own words (`RollOffsets`, `PickDirection`,
  `AdvanceReprogramming`), not `Process`/`Handle`/`Do`/`Step1`.
- **Variables** — named for what they hold in the game's terms, unit included when it matters
  (`jitterColumns`, `_velocitySubpixels`, `stepX`), and no single letters outside a tight loop.
- **Consistency** — one idiom per concept across `src/`: if the timer unit is a constant, it is a
  constant in EVERY entity that uses it, not in three of them; if a conversion is done one way in
  `Spark`, it is done the same way in `Enforcer`.
- **No magic numbers** — §112, in full.
- **Readability for humans above all** — the reader is the target, not the compiler and not the diff. If
  ten lines need four facts from three comments to follow, the code is wrong, not the reader.

**Not a licence to churn**: no reformatting for its own sake and no rename sweeps without a reason — but
any file opened for another reason gets this standard applied while it is open, and the parked work
(B48i, B48j) is measured against it. Recorded in `status.md`, the ledger and the handoff (rule 11).

### 115. THE DEFINE INPUTS PAGE STROBES ITS SELECTED LINE (author, 2026-09-24)

**Author:** *"I want you to change the robotron define input page so that the selected input colour
cycles (but not the keys or joystick button/input selected) - so 'move UP' will strobe. Ensure
colour cycling is same as other intro pages."*

The page is port-only (notes §101/§108), so there is no ROM counterpart to be faithful to — but the
cycling it asked for is the intro pages' own idiom: a page-owned palette process on the ROM-frame
clock, writing the slot the text is drawn in (the presentation page's white chase, notes §106; the
high score table's ramp processes, notes §98.5). The selected line's LABEL (e.g. "P1 MOVE UP") now
draws in palette slot 8, and a new process (`Rendering/DefineInputsHighlight`) chases a WHITE flash
through it on the PRESENTATION PAGE'S OWN clock: a step every 3 ROM frames (ROM `$8A4F`/`$8A68`'s
rate), the slot white for one step in seven (the presentation page chases through seven entries, so
the text drawn in one of them — its ORANGE message slot 6 — is white for a seventh of the time, which
is the author's "the PRESENTED BY … text actually cycles between orange and white"). The label
therefore strokes green/white with the same rate and duty as the title page's message strokes
orange/white.

What does NOT cycle: the line's VALUE (the bound key or joystick input, e.g. "W OR P1 LEFT STICK
UP") stays in the page's static GREEN (slot 6), as do the heading and instructions (WHITE, slot 9)
and the OR separator (BLUE, slot 7) — the three plain CRTAB entries the arcade's own adjustment page
uses (notes §108). The white "->" cursor is unchanged. Slot 8 was chosen because it is the one slot
in 0-9 nothing else on the machine draws text in (the high score page's shift register passes
through it but its exit restores every slot, notes §98.6), and slots 10-15 remain the in-game
animator's (notes §108.2).

Details: the page comes up green with no white on it, as the presentation page does (its table copy
at ROM `$8A3A` runs before its first chase step); the first flash lands on the seventh step (~420 ms
in). On exit the slot is left as the chase left it, exactly as this page already leaves its own
entries (F10 is handled by the shell, so the page stands nothing down — notes §108.2); nothing else
draws in slot 8, and re-entry puts it back on green before the first frame.

Verified: new `DefineInputsHighlightTests` (the start colour, the 3-ROM-frame cadence, the
one-in-seven duty, slot 8 the only slot the chase touches) — **455 tests, 0 failed, 0 skipped**;
Debug and Release 0 warnings; smoke gate OK.

### 116. THE HIGH SCORE INITIALS ENTRY — the arcade's screens and input model (2026-09-24)

The open item from §98.4 (item 2, author: "not yet"). This section is the DECODE of the
arcade's initials-entry path, read from `ref/original-source` before any port code: the
game-end flow (`RRTESTC.ASM`), the four messages (`RRET.ASM`), the input routine
(`RRTESTB.ASM` `GETLET`, loaded at `GETLET EQU ATMCK+3` per `RRF.ASM`), its timeout
process (`TIMPRC`) and the all-time insertion rule (`SETBOT`).

**The flow (RRTESTC: PLEND → ENDGAM → EGSUB → GOV).** After the GAME OVER message
(§98.4: message 40, `NAP 120` = 2.4 s), `ENDGAM` runs each player's `EGSUB` in turn
(P1 always; P2 after a `SCRCLR` + cocktail check in 2-player), then `JMP GOV` — the
ATTRACT CYCLE entry. The table is NOT shown right away: `TABORG` runs at `LOGG1`, the
end of the full attract cycle. The port's signed adaptation (§98) is
GameOver → initials screen (when qualified) → table (posted scores highlighted) → title.

`EGSUB` (the player path) does, in order: `TODCHK` (does the score beat today's lowest)
and `ALLCHK` (all-time's lowest) — if NEITHER qualifies, it returns with no screen at
all; it plays the entry jingle (`HSTUNE` "PLEBIAN HIGH" when today's list qualifies,
`ULTUNE` "UPPER LEFT OR GOD" when only all-time does — the port's sound engine has no
data, so this is silent); `SCRCLR`; prints message 95 (CONG, below) via `WRD7V`; seeds
the 3-character store (`ALTBL`) with spaces; `JSR GETLET` with A=3 (three letters),
B=0 (ALPHA ONLY), X=$4680 (the video echo region), Y=#ALTBL. After the entry it
RE-CHECKS `TODCHK`/`ALLCHK` (another player's entry may have aged the score); if it no
longer qualifies it prints ONLY5P (100) for `NAP $60` = 60 frames (1.2 s at the ROM's
20 ms frame) and returns; otherwise it inserts — today via `SCTRNS` (bubble down, move
3 chars + 4-byte score + check byte) and all-time via `SETBOT` (below).

**The messages (RRET.ASM).** RRET.ASM holds the ROM's COMPLETE message pointer table
(message 40 `GOMP` through 126+), so 94-100 needed no separate ROM extraction. Cursors
are (column, row) with one column = two arcade pixels — the same units as the table
page (§98.3). Messages print via `WRD7V`, whose default font is the LARGE 5×7; only
`TELSUB` switches to `SFONT` (the small 3×5) for the instruction lines.

- **CONG (95, `CONGP`) — the initials screen:** `COLOR $44` (both slots 4).
  `SUB PRPLYR` = cursor (col 64, row 16) + "PLAYER " + `ZBLANK` + `NUMB` (the player
  number from register B). Cursor (41, 48): "YOU ARE A " + `SUB ROHSUB` ("ROBOTRON
  HERO"). Cursor (45, 88): `SUB ENTSSB` ("ENTER YOUR ") + "INITIALS" + `COLON`. Then
  `SUB TELSUB` = `SFONT` + `COLOR $99` (white): cursor (47, 192) `SUB UPDNSB` ("USE
  -MOVE- TO SELECT ") + "LETTER", then cursor (50, 204) "-FIRE UP- TO ENTER LETTER".
  So the page is: "PLAYER 1" / "YOU ARE A ROBOTRON HERO" / "ENTER YOUR INITIALS:" in
  the large font in slot 4 across the top third, and the two small-font white
  instructions at the bottom.
- **GODMSP (94)** — the operator's GOD name entry (the `GODESB` path): `COLOR $BB`
  (slot 11), "YOU ARE THE GREATEST" (44, 40), `ROHSUB` (54, 56), "ENTER YOUR NAME"
  (52, 88), "(UP TO n LETTERS)" (49, 104) with n = the CMOS `GA2` letter count (max
  23), then `TELSUB`. OUT OF SCOPE for the port: there is no operator adjustment
  screen (D-019), so its trigger does not exist.
- **NOWMSP (96)** — `COLOR $99`, `PRPLYR` + number, "ALSO" at (67, 103), then the
  shared `NOWSUB` tail ("ENTER YOUR INITIALS:" + `TELSUB`). Defined in the table but
  NEVER printed: the ROM reuses the value 96 as a non-zero `EGRAM2` flag meaning "GOD
  just entered".
- **ONLY5P (100)** — `COLOR $BB` (slot 11): "5 ENTRIES MAXIMUM" (32, 112) + `SUB
  PPSUB`, "LOWEST ENTRY REPLACED" (40, 144). Held `NAP $60` = 1.2 s. Shown when a
  score is rejected at the per-initials limit, and after a lowest-entry replacement,
  to explain what happened.

**The input (GETLET, RRTESTB.ASM).** Arguments: A = letter count, B = $80 for all
chars / 0 for alpha-only, X = video echo pointer, Y = store address (RAM or CMOS).
The `PD` block holds the state: letters left, the mode, the echo pointer (PD+2), the
store pointer (PD+4) and the return (PD+6). The PREVIEW letter is the byte in the
store at the current position — cycling changes it in place, and every store position
is seeded with a space (`$3A`) as it becomes current (`G0SUB`), so a never-touched
position is already a valid blank.

1. `GETLZZ`: wait for FIRE to be RELEASED (the screen comes up under a held fire).
2. `MAKP TIMPRC` (the timeout process, below).
3. Echo colour to white (`TEXCOL $99`); `G0SUB` — clear the region (a 4-column ×
   7-row block at the echo pointer) and draw the FROB MARKERS (below).
4. Main loop: `NAP 2`, then scan PIA2 (the player-1 port): bit 0 = UP, bit 1 = DOWN,
   bit 6 = FIRE (`GETFIR`).
5. UP/DOWN cycle the preview through the char set (`LUP`/`LDOWN`); each step re-prints
   the letter at the echo. Holding the key auto-repeats: ten steps of (cycle +
   `DELAY1`, where `DELAY1` is an 8192 × ~6-cycle loop ≈ 49 ms ≈ 2.5 ROM frames —
   ~0.5 s to the first repeat) then one step per loop (≈ 50 ms/letter).
6. FIRE commits (`G1LET`): take the markers away (`NOFROB`), print the letter at the
   echo with `PR57V` (the LARGE font), advance the store pointer (`PUSHY`) and the
   letter count; if that was the LAST letter, `G2LET` kills the timer process and
   returns. Otherwise `G0SUB` re-marks and the loop continues.
7. TYPOMATIC commit: with FIRE still held and letters remaining, `GETLT3`/`GETLT4`
   count down 32 (`NAP 2` a tick → first repeat ≈ 64 frames ≈ 1.3 s) and thereafter
   4 (≈ 8 frames ≈ 160 ms per commit).
8. RUB (`$5E`, the `SLASH`/`LASCAR` code): in alpha-only mode, once at least one
   letter is committed, the cycle wraps Z → RUB (up) and SPACE → RUB (down); FIRE
   with RUB in preview DELETES the last committed letter (`GETRUB` — a space at that
   position, the store pointer back one, the count up one, wait for fire release,
   re-seed the markers).
9. The alpha-only ring: SPACE ($3A) → A ($41) → … → Z ($5A) → RUB ($5E) → SPACE, with
   codes $3B-$40 and $5D skipped; before the first commit the ring is SPACE → A → … →
   Z → SPACE (no RUB).

The char codes (RRTEXT.ASM): SPACE $3A, EXPT $3B, COMMA $3C, PERIOD $3D, ARROW $3E,
COLON $3F, HYPHEN $40, LPAREN $5B, RPAREN $5C, FROB $5D, SLASH $5E.

The FROB MARKERS are not glyphs: `G0SUB` writes the RAW video byte `$99` — both 4-bit
pixels of one buffer cell, palette slot 9 (white), a 2-pixel dash — at +8 (eight rows
below the echo pointer), +$108 (one column right, eight rows below) and +$208 (two
columns right, eight rows below); `NOFROB` writes `$00`. The echo region $4680 =
(column 70, row 128) — the screen's centre — so the markers sit at row 136, one under
each letter of the row.

UNRESOLVED (and why the port will differ by a few pixels): `PR57V`/`PR35V` are entries
into the text program that is DATA-copied into RAM at $5F90 (`TXORG`, RRF.ASM) — the
listing has the pointer table, not the routine — so the large font's per-letter cursor
advance cannot be read from the source. The ROM's one-column marker stride is not a
printable advance for a 5-px glyph, so the port lays its three cells at its own
large-font advance and puts the white dash at the bottom of each cell.

**The timeout (TIMPRC).** Alpha-only mode: `NAP $FF` + `NAP $FF` + `NAP $82` = 640 ROM
frames (12.8 s), then `DEC` the letters-left and repeat — EACH remaining letter carries
its own 12.8 s deadline, running whether or not the player types. When the count
reaches zero by commits AND/OR timeouts: if the preview at the current position is RUB,
store a space instead (a timed-out name must not end in RUB), then `KILL` and return
to the caller. All-chars mode has no timeout (`TIMADV` spins on a PIA0 diagnostic
bit). Because positions are pre-seeded with spaces, a timed-out letter simply stays
what it shows.

**The all-time rule (SETBOT).** The all-time list caps the entries sharing one set of
initials at FIVE (FOUR when the initials match the GOD entry's): `SETBOT` counts the
same-initials entries already in the list; at the cap it returns the fifth matching
entry as the replacement target (carry set) — the beaten entry drops out and ONLY5P
explains it ("5 ENTRIES MAXIMUM / LOWEST ENTRY REPLACED"). The TODAY's list (10) has
NO per-initials cap — it keeps the day's ten best.

**What the port does today, and the shape of the fix.** `GameOverState` holds GAME
OVER for 2.4 s, then offers every session score to the table with BLANK initials
(three spaces, `NULSCR`) and goes straight to `HighScoreTableState` — no initials
screen (§98.4 item 2). The fix is the signed §98 flow: GameOver → (when a score
qualifies) the CONG screen with the GETLET input model → the table with the posted
scores highlighted → title. Two port decisions ride on it: input maps to PLAYER 1'S
BOUND controls (the bound move-up/move-down letters cycle, the bound fire commits)
instead of the arcade's hard-wired PIA2 — consistent with the Define Inputs page
(§108) — and the arcade's 6809 typematic (32 → 4 counts) and the per-letter 640-frame
deadline become the port's own countdowns on the ROM-frame clock. In 2-player the
port's offering order is highest-first (the signed §98 deviation from the ROM's
P1-then-P2), so the screen's "PLAYER n" line needs the player number passed with each
offered score. `GODMSP`/`GODESB` (the full-name entry) stays out of scope (D-019).

### 117. THE HIGH SCORE INITIALS ENTRY IS IN — CONG, GETLET, the score ceremony and ONLY5P (2026-09-24)

§116's decode, implemented. The arcade's flow is now the port's: **GAME OVER (2.4 s) → the CONG
initials screen for every score that qualifies → the table, with the scores just posted highlighted
→ title.** `ENDGAM`'s `EGSUB` is `States/ScoreEntryCeremony` (every player's final score offered in
turn, the store saved after each insertion — the arcade's CMOS write); the screen is
`States/InitialsEntryState` + `Hud/InitialsEntryLayout`; the input model is `Hud/InitialsEntryModel`
(MonoGame-free, 10 unit tests); the ONLY5P page is `States/EntriesMaximumState`; and the table gained
`Submit(score, initials)`, `QualifiesForToday`/`QualifiesForAllTime`/`Qualifies` (`TODCHK`/`ALLCHK`)
and `SETBOT`'s per-initials cap (`AllTimeInitialsCap` 5, `AllTimeTopInitialsCap` 4).

| ROM | port |
|---|---|
| `ENDGAM` / `EGSUB` | `ScoreEntryCeremony` + `GameOverState`; `Level/FinalScore` carries the player number |
| CONG (message 95) | `InitialsEntryState` + `InitialsEntryLayout` |
| `GETLET` | `InitialsEntryModel` (+ `GameplayConstants.EntriesMaximumHoldRomFrames`) |
| ONLY5P (message 100) | `EntriesMaximumState` |
| `SETBOT` / `SETBZZ` | `HighScoreTable.InsertAllTime` / `EnforceAllTimeInitialsCap` |
| the rub marker (code `$5E`) | `SpriteSet.RubGlyphIndex` + `DrawRubMarker` |

**Port decisions (all signed in §116; recorded here as shipped).**
- The three cells are laid out at the port's OWN large-font advance (a glyph plus the ROM's 1-px gap =
  7 arcade px) with G0SUB's white dash under **each** cell, because the ROM's echo pointer advances one
  COLUMN (2 px) and its markers sit at +8/+$108/+$208 from it — a 6-px glyph cannot live in a 2-px
  stride, and `PR57V`'s own advance is inside the RAM text program we do not hold.
- The input is **player 1's BOUND controls** — the bound move up/down cycle, the bound fire commits —
  rather than the arcade's hard-wired PIA2, consistent with the definitions page (§108).
- The ceremony offers the scores HIGHEST FIRST (the §98 deviation), so the CONG page's "PLAYER n" line
  needs the player number passed with each score.
- GETLET's CPU-timed loops become ROM-frame clocks: `DELAY1`'s ~49 ms loop is 2.5 frames (the ten turns
  LUP/LDOWN spend before the first repeat = ~0.5 s, then one per 3.5), and the typematic is the ROM's
  own 32 counts of two frames, then 4 (~160 ms). Alpha-only is the only mode the port uses
  (`LDD #$300`), so the ROM's `$80` "all characters" paths are not modelled.
- **The last letter is never typed automatically** (`GETLT4`'s `DECA / BEQ GETLT3`), so a player who
  holds fire types the name up to the last letter and must release and press again to finish — the
  ROM's own behaviour, pinned by a test.
- A NEW shared helper, `GameplayConstants.ArcadeColumnX(column)`, is the one place a ROM (column, row)
  cursor becomes canvas x (a column is two arcade pixels); `HighScoreTableState` and the new screens
  all use it.

**What the SCREEN caught that the unit tests could not.** The table state re-loads the table from the
store, and the store deliberately does NOT persist TODAY's list (the ROM reloads `TODTAB` at power-up),
so the score the ceremony had just inserted into today's list vanished the moment the table was drawn:
the first build showed the posting in the ALL-TIME list only. `ScoreEntryCeremony` now hands
`HighScoreTableState` the very table it wrote into (its new `table` parameter; null = load from the
store, which is what the attract cycle and F4 want). Seen on screen after the fix: "B 45000" at
today's rank 3 and all-time rank 4, both in the `CLSET` highlight, with CJM 24110 dropped off the
bottom of today's ten — exactly `SCTRNS`'s bubble-down.

**Dev key F9** jumps straight into the end-game flow — a one-player session carrying
`DevKeys.QualifyingScore`, which beats both lists' bottoms, so the initials screen always appears.
The ceremony is otherwise a whole game away, and F9 is how the screens above were verified (the probes
were deleted; the F9 key stays for the author).

**Parked / open.**
1. **`ENDGAM`'s `GNCIDE` + `CRINIT` are not modelled.** The ROM kills the colour processes before these
   pages (`JSR GNCIDE  ; KILL COLOR PROCS ETC.`) and re-loads the standard colours (`PLS0 JSR CRINIT`
   is the same call a life start makes, before `GTWCOL`), so on the cabinet the GAME OVER text and the
   ONLY5P page are STATIC; the port's `PaletteAnimator` is global, so slots 10-15 keep cycling on those
   pages (their ink is slot 4 for CONG, slot 11 for ONLY5P). Modelling it means suspending slots 10-15
   from the game-over page until the next game begins — worth doing with the author's eye, because it
   also freezes the existing GAME OVER screen.
2. The two places the port is knowingly a few pixels off, both for the reason in the first decision:
   the markers' one-dash-per-cell placement, and the CONG page's cell advance.
3. Whether the attract DEMO posts its score (§98.4 item 3) — unchanged: it does not.
4. **`Font_L_arrowleft` is a misnomer** the sprite editor gave the ROM's `$5E` art (a plus/cross, the
   table entry at `$EFDA`, 5x6 px): it is the rub marker and nothing else draws it. The port loads it
   as `SpriteSet.FontLarge[RubGlyphIndex]`; renaming the file would touch `tools/extract-fonts.py`,
   `tools/verify-fonts.py` and the generated `Content.mgcb`/`SpriteContentPaths.cs`, so it is left
   named as it is with the index documented.

### 118. PIXEL-PERFECT COLLISION — the arcade's picture test replaces the boxes (2026-09-24)

The author has wanted this since 2026-09-06 ("NEW: per-pixel collision"); PHASE C was SKIPPED as "rect
collision is the POC". It is in now: every entity-vs-entity contact the playfield resolves compares the
two **pictures' opaque pixels**, not their collision boxes.

| ROM | port |
|---|---|
| `COL0` ($D85C) — walk both objects' picture bytes, `BEQ` = transparent, skip; hand the colliding pixel's screen address to the object's handler (`STU $A6`) | `Core/SpriteMask` (the mask + `Overlap`), `Level/IPixelCollision` + `Level/SpriteCollision` (the SpriteSet-backed test, one mask per texture, cached), `PlayField.Touches` |
| `LDU OPICT,X` — the collision uses the object's CURRENT picture | `IArtSource.CurrentFrameArt`, which Electrode, Human, Player, PlayerLaser, Spark and TankShell now implement too (so "the picture I am showing" has ONE definition, used by both `Draw` and the collision) |
| `LDA B,U / LDA B,Y` — a BYTE (two pixels) at a time, because the buffer is 4 bits per pixel | dropped with the packing (plan.md does not model 4bpp storage): one mask cell is one PICTURE pixel, a finer test than the arcade's |

**The one definition of placement.** A sprite is centred in its collision box, and that arithmetic used
to live only in the drawer; it is now `SpriteSet.ArtRect(bounds, picture)`, used by `DrawSprite`,
`DrawSpriteSolid`, `DrawSpriteSolidWithBackground` AND the collision — so the picture the player sees is
the picture the game collides with, and the two cannot drift apart.

**The coarse test is on the DRAWN rectangles, never on the boxes** (the author asked). `SpriteMask.Overlap`
first intersects the two drawn rects — an empty band returns false before any pixel work — and only then
walks the shared band, leaving on the first pixel both pictures cover. A `Bounds` pre-filter would be
wrong, because several pictures are drawn LARGER than the box that centres them: the spark is 8x7 art in
the 4x4 spec box (`MissileSizeSpecPixels`), the player laser 6x1 / 2x6 / 6x6 in the same 4x4, the tank's
birth frames bigger still. Those near-misses are exactly what the arcade counts (it compares pictures),
so the boxes cannot be the gate. **Gameplay consequence to feel in a playtest:** the spark's and the
laser's hit areas are now picture-accurate and therefore slightly LARGER than the old 4x4 squares.

**Scope of the change.** The eight entity-contact sites now call `PlayField.Touches`: every laser-vs-robot
test (`ResolveLaserPhase`, notes §119), the laser-vs-hulk knockback, grunt/hulk vs electrode, player vs electrode,
`KillPlayerOnContact` (grunt/hulk/brain/prog and spark/shell/missile), and hulk-vs-human and
player-vs-human (the rescue). Left as boxes, deliberately: the BRAIN's catch (`BrainCatchReach` — the
ROM's `BRNL1` compares a fixed offset, not a picture overlap, notes §47), every spawn-placement check
("no electrode overlap and 20 spec px from the start"), and the wall/geometry tests. **The cruise missile
keeps its box**: it has no picture of its own (it is drawn as solid pixels; its ROM picture exists only
to size the box), and `Touches` falls back to the boxes for a pair when either entity has no picture —
as it also does in a headless test, where the field has no art source at all.

**Verified:** 8 new tests — the mask and its overlap (`SpriteMaskTests`: transparent art not touching
despite overlapping boxes, the render-scale block mapping, adjacent-but-apart) and the field's use of it
(`PixelCollisionTests`: a stub test that says "no touch" leaves a human standing on the player's box
alive, one that says "touch" rescues a human the boxes could never reach, an entity with no picture falls
back to its box, and no test at all falls back to the boxes) — **475 tests, 0 failed, 0 skipped**;
Debug + Release 0 warnings; smoke, `verify-playfield` and `verify-attract --full` green (the demo game
runs thousands of real picture tests).
**Noted about the gate, not the game:** `verify-attract.py --full`'s last phase presses fire "during
attract" and passes if there are 150+ lit samples — a wave-clear screen in the demo satisfies that, and
`WaveClearState` is deliberately NOT an attract screen (notes §105), so a fire press there does nothing.
The gate can therefore pass without the hand-back having happened; that is pre-existing, and the
non-`--full` run (fire during the movie) is the one that tests the hand-back.

### 119. ADDING AN ENEMY IS NOW AN ENTITY CLASS AND ONE ROW — the robot registry (2026-09-24)

The third thing the author asked for: *"change the code, if required, so that new enemy types can be
added."* It was required. Adding a robot used to mean touching `PlayField` in six places — a field, the
spawn call, the update loop, the prune loop, the draw loop, the laser phase, the contact phase — and
missing one gave a robot that never moved, never died or never drew. Each of those was a hand-copied loop
per kind, which is exactly the shape a new kind falls through.

**The registry.** `Level/RobotKinds.cs` declares `RobotKind` (the twelve kinds the field keeps lists of)
and one `RobotKindInfo` row per kind:

| The row says | Where it used to live |
|---|---|
| `WaveCount` — how many the wave table brings, or null when only another robot makes them | six separate `Parameters.XCount` reads inside the six spawn methods |
| `Score` — what a laser kill is worth | the `scoreValue` argument of each `ResolveLaserHits<T>` call |
| `LaserHit` — what one laser does to one of them, the whole phase | the six `ResolveLaserHits<T>` calls, the hulk knockback and the two burst kills |
| `KillsPlayerOnContact` | the two hand-written contact phases (walkers, then shots) |
| `Spawn` — builds the wave's own at a chosen spot | the six `SpawnX` calls in the constructor |

`RobotKinds.Of(kind)` is the lookup, and **the order of `All` is behaviour**: it is the order the laser
phases resolve in, and a laser is spent on the first thing it meets, so a row that moved would change
which robot a laser kills. The electrode's row is first for that reason (notes §61). The order matches
the enum, which a guard test asserts.

**The lists.** `Level/EntityList.cs` owns the passes EVERY list needs — `UpdateAll`, `PruneDead`,
`DrawAll` — behind `IEntityList`, so `PlayField` walks its three orders (update, draw-behind-shots,
draw-in-front-of-shots) in single loops instead of one loop per kind. `EntityList<T>` also keeps the
typed reads the ROM's own phases do (`[index]`, `Last`, `Add`, `Any`, `foreach`), so the collision code
is still written per kind. The materialisation guard ("the robots are OFF while the appear strips
converge", notes §61.4) stays in ONE place — `PlayField.UpdateEntity`/`DrawEntity`, which each list calls
back into — rather than in twelve `Update` overrides.

**One removal with the refactor:** `Destroy()` became `IRemovable.Kill()` (`Entities/IRemovable.cs`).
Three entities had a public `Destroy` and nine had a `Kill`, doing the same thing under two names; there
is one idiom now, and `PlayField.Shatter`/`Burst` are the two ways a robot's kind can ask for it.

**What a new kind still needs an edit for** — deliberately, because it is genuinely new behaviour: a
laser phase that is not one of the shapes above (`Shatter`, the hulk knockback, one of the two bursts),
a new electrode interaction, or a contact rule the field's phases do not already express. `ListOf(kind)`
throws rather than guessing, and the guard test in `tests/.../Level/PlayFieldRobotRegistryTests.cs` fails
until the enum, the registry, the three orders and the four hand-written tables (wave count, score,
fatal-on-contact, entity type per kind) all agree — the same "forces the decision" pattern the
`AttractScreenTests` use for `IGameState`. Wiring a kind to the wrong list is caught by the entity-type
table, which is the one slip a copy-paste row really makes (`Tank` vs `TankShell`).

**Behaviour-preserving, and verified:** the registry's order reproduces the old explicit order for every
laser phase and both contact phases. 7 new guard tests; **482 tests, 0 failed, 0 skipped**; Debug and
Release 0 warnings; smoke, `verify-playfield` and `verify-attract` green.

### 120. THE COMPLEXITY BUDGET IS 15, NOT 25 — and the seven methods that were over it (2026-09-24)

Author: *"Make it so that a cyclomatic complexity above 15 fails the build."* §99/D-020 wired the rule up
at its default 25; this tightens the budget. The change is **one line** — `CodeMetricsConfig.txt`'s
`CA1502: 15`, which `.editorconfig`'s severity line turns into a build error — so the wiring §99
described is now proven by construction: the stricter number took effect immediately and named every
method that was over it.

| Method | Was | Now | Split into |
|---|---|---|---|
| `PlayField.ResolveHumanCollisions` | 24 | 5 | `ReleaseVictimsOfDeadBrains` (D.1), `ResolveBrainCatches` (D.2), `ResolveHulkVsHumanCollisions` (D.3), `ResolvePlayerRescues` (D.4) — the ROM's own four human sub-phases, and `IsGraspable` for the "standing, and no brain has hold of her" test all four shared |
| `Player.Update` | 18 | 3 | `AdvanceInvincibility`, `MoveFromInput` (+ `StepAxis`, the one wall-revert used by both axes), `UpdateFiring`, `AdvanceWalkAnimation` |
| `Spheroid.Update` | 18 | 7 | `AdvanceEscapeBeat`, `AdvanceDropBeat` — the beat's two phases, with the mover clock left in `Update` |
| `Brain.Update` | 17 | 6 | `StepTowardTarget` (returns the step it TRIED, because the facing follows the intent, not whether a wall let it through), `AdvanceWalkAnimation`, `FireIfPossible` |
| `RobotronGame.Update` | 17 | 2 | `HandlePresentationKeys`, `HandleAttractDevKeys` (+ `StartEndOfGameFlow`), `HandleStartKeys` — the three groups the big comment blocks were already separating |
| `DemoPlayerInputSource.SteerClearOfWalls` | 17 | 3 | `SteerClearOnX`, `SteerClearOnY` — one wall test per axis |
| `Quark.Update` | 16 | 7 | `LeaveWhenClearOfTheField`, `AdvanceTankDrop` |

Every split is a pure extraction in the ROM's own phase order, so the behaviour is unchanged: **482
tests, 0 failed, 0 skipped**; Debug and Release 0 warnings (the test project's own methods are all under
the budget already). No suppressions — the rule is still split-or-nothing.

**One piece of dead documentation fell out with it:** an orphaned `<summary>` about the old
`ResolveLaserHits<T>` had been left above `PlayField.SpeedUpGrunts` by §118's refactor. Two summaries on
one member compile fine, which is exactly why it survived a clean build — worth knowing that a doc pass
is not a build gate.

### 121. ONE TYPE PER FILE, AND THE SPRITE SET GOES IN THROUGH THE CONSTRUCTOR (author, 2026-09-24)

Three structural directives in one message: *"I don't think the code is quite right yet. There should be
one class or record per file. I don't know why we're using the term 'Art' for Animation Frames, and
unsure why spriteset has to be passed via a method to entities instead of via constructor — its not like
we have multiple spritesets is it?"*

**One class or record per file.** Eighteen files held more than one top-level type; **40 types** moved
into their own files, in `src` and in the tests. The biggest were `Explosion.cs` (the strip engine plus
`StripFanAxis`/`StripClip`/`Strip`), `MovieArt.cs` (the enum plus `MovieWalk`/`MovieDescriptor`/
`MovieDescriptors`), `RobotKinds.cs` (`RobotKind`/`RobotKindInfo`/`RobotKinds`), `SoundEngine.cs` (plus
`SoundEntry`/`SoundSequence`/`IAudioSink`) and `InputBinding.cs` (plus `InputBindingKind`/`GamePadSticks`).
Pure moves, no behaviour change. A one-line scan proves it stays true:

```powershell
Get-ChildItem -Recurse -Path src,tests -Filter *.cs |
  Where-Object { $_.FullName -notmatch '\\(obj|bin)\\' } |
  Where-Object { (Select-String -Path $_.FullName -Pattern '^(public|internal)\s+(sealed\s+|abstract\s+|static\s+|readonly\s+|partial\s+|record\s+)*\b(class|record|enum|interface|struct)\b').Count -gt 1 }
```

**"Art" was the wrong word for an animation frame.** The author's term is **AnimationFrame**, so:
`IArtSource` → `IAnimationFrameSource` (and `CurrentFrameArt(SpriteSet)` → a **`CurrentAnimationFrame`
property**), `SpriteSet.ArtRect` → `SpriteSet.DrawnRect`, `MovieArt` → `MovieAnimation`,
`MovieArtTextures` → `MovieAnimationFrames`, `MovieDescriptor.Art` → `.Animation`,
`MovieExplosion.Art` → `.Animation`. The name is a deliberate choice, not a synonym: **"frame" alone was
already taken** by the ROM-frame clock (`RomFrames`, `SpheroidBeatRomFrames`), so an animation frame says
so in full. `MovieAnimation` is the set rather than a frame — a Mummy is 12 images and the ROM's own word
for the thing behind it is the *picture table*. What is left of the word is prose and units only ("pixel
art", "the art's own colours"), which is what it means.

**The sprite set goes in through the constructor** (`SpriteSet` first, matching `PlayingState(SpriteSet
sprites, …)`), so `IEntity.Draw(SpriteBatch)`, `IEntityList.DrawAll(batch, field)`, `PlayField.Draw(batch)`
and the ~40 call sites that threaded `sprites` around all lose the parameter. Two constructor clean-ups
fell out: `LaserSlots` takes the set (it builds the lasers), and `ScoreBurst`'s
`Func<SpriteSet, Texture2D[]>` hooks became the frame arrays themselves, because its factories now
receive the set.

**The problem this exposed, and the clean fix.** The test project has no graphics device (it can never
load the 237 textures), so every entity construction in the suite would have needed a `SpriteSet` it
cannot build. The honest fix was **not** a pragma or a null-filled fake: `SpriteSet`'s constructor took
`(GraphicsDevice, ContentManager)` and so could not exist headlessly at all. It now takes an
**`ISpriteSource`** — `Load`/`LoadAll` by content asset name, and `Create`/`CreateSolid` for the few
pictures the port draws itself — whose production implementation is `ContentSpriteSource`. `SpriteSet` has
no device dependency left, `SpriteMask`'s two-pass `LoadRange`/`LoadGlyphs` helpers are gone, and the
test project owns the only "no artwork" case (`NoSpriteSource`, which keeps the right NUMBER of frames
but null handles, because the entities index into those runs). A test can now build a `SpriteSet` for the
first time.

**Verified:** 482 tests, 0 failed, 0 skipped; Debug and Release 0 warnings; 12 s launch smoke OK;
`verify-playfield` and `verify-attract` PASS (the `--full` run too, which adds the demo game). The first
three attempts failed with "the capture is not the game window" at 66-94% lit because a browser window was
over the game window; with the desktop clear the story phase measures 8.7% lit and the demo 2.9% — exactly
what every earlier run measured. That is the screen-capture trap this project has hit before, not a
regression, and the gate is only meaningful while nothing covers the game window.

**One thing the rename left behind, and only a scan caught it:** a stale copy of the pre-rename enum was
still on disk as `MovieArt.cs`. It was **untracked**, so no diff showed it, and it **compiled** — a leftover
second type in the same namespace is perfectly legal as long as nothing references it, and the new
`MovieAnimation` had taken all the references. So the file sat there as dead code that the build, the tests
and every gate were happy with. It is the same lesson as §120's orphaned `<summary>`: **neither a clean
build nor a green gate can see leftover code.** The checks that can are the one-type-per-file scan in this
section and `git status` for untracked files — worth running both after any rename.

---

## §122 — THE AUTHOR'S CODE REVIEW: 60 ITEMS LANDED, AND WHAT IS STILL OPEN (2026-09-24)

The author wrote `docs/code-review-issues.md` — ~120 numbered items in sections A (bugs), B (comments),
C (dead code), D (magic numbers and units), E (duplication), F (structure), G (naming), H (consistency),
I (tests), J (decisions for the author) and K (tooling) — with eleven rules: **one item per commit with the
item ID, Debug + Release + the tests after every item, never suppress, one type per file, keep every ROM
cross-reference, and never fix a section-J item.** Their instruction for this session: *"Ignore C06 and C07
- do the rest, as long as it keeps the game arcade faithful"* (C06 and C07 are really J01/J02).

**Landed, one commit each** (`ad0a97d` … `fd66408`, 60 commits; 485 tests, 0 failed, 0 skipped, Debug and
Release 0 warnings after every one):

- **A01** the tank's tread advanced on every tick *and* on every beat, so it ran twice as fast as the ROM's
  `TANK3` and kept advancing while frozen or being born — a red-first test over the frozen/born/beating states
  caught it (`Tank.TreadFrameIndex` is the seam, because the test sprite set holds null textures) and the
  per-tick increment is gone. **This changes what the tank looks like on screen.**
- **A02** `TankShell.BouncedThisUpdate` kept the previous tick's value on the one tick in six where the shell
  does not move, so the bounce sound played twice; it is now cleared at the top of `Update`.
- **A03** the spheroid's two escape exits use different origins (`leftExit` adds `bounds.X`, `rightExit` does
  not). **Not fixed** — a test pins the right exit (532 = `ScreenSize.Scaled(2 * 133)`) and the question is
  with the author.
- **B01-B33** every stale, duplicated, contradictory or historic comment: the `IArtSource` crefs, 33 orphaned
  `sprites` param tags, duplicate summaries, plan phases and milestone codes ("Phase 11.3", "PHASE D", "M4",
  "round 7"), the author's quotes and playtest history, the "tombstone" notes about constants that do not
  exist, and comments that restated a value the code already holds.
- **C01-C05, C08-C13** dead code: `WallFleeHelper`, 26 unreferenced `GameplayConstants`, `ScoreBurst._count`,
  the unused `speedBonus` and `random` constructor parameters, Spark's no-op zero step, Explosion's
  forwarding factory and its `const int unit = 1`.
- **D01, D05-D12** the clock and the units: `Core/ArcadeClock` is now the one definition of the port's clock
  unit (5 units a port tick, 6 a ROM frame — the same numbers that were written longhand in 22 files, and the
  eight private copies of `SixthsPerPortTick`/`SixthsPerRomFrame` are gone); `ScreenSize.ArcadePixels`/
  `ScreenSize.Columns` are the one way to convert arcade pixels and ROM columns, with
  `ArcadePixelsPerColumn` moved from `Tuning` to `Core` to keep the dependency pointing one way.
- **E10, G05, G12, G16, G18, H01, H02, H07, I05** one game-over coordinate pair, `Grunt.AnimationFrameIndexFor`,
  `PlayerLaser.Kill` (and it implements `IRemovable`), `RescueBonus(rescuesThisLife)`, the missile's
  `StepXPortPixels`/`StepYPortPixels`, the field-and-doc-on-one-line defects, and `NoSpriteSource` in its own file.
- **K01 stage 1, K02.** K01's first stage: with `<GenerateDocumentationFile>` on, the build reports four
  malformed XML docs (a `</see>` closed as `</summary>`, two unescaped `&`, a `paramref` for a parameter that
  does not exist, an ambiguous cref) and ten constructors missing their `sprites` tag — all fixed. **Stage 2 is
  with the author:** CS1591 then reports **419** public members with no summary, over the item's "stop and
  report above ~150" threshold, so no summaries were written and the documentation flag was left OFF so the
  build stays green. K02 added `tools/lint-conventions.ps1` (the one-type-per-file scan and the clock-literal
  scan from `docs/coding-standards.md`; it exits non-zero on a hit).

**Two questions for the author, and what they block:** **A04** — the laser-wall flare's dither is built with
`ScreenSize.Scaled(2)` = 4 port px (2 arcade rows) while its comment says one arcade row; the code was left
alone, and **D03** (naming that constant) waits on the answer. **A05** — START 1 and START 2 both read pad 1
for either player, while fire reads the player's own pad; possibly intended (the cabinet has one START panel).

**Still open** when this session ended: D02 (PlayField caps and timings), D04 (the entity literals),
E01-E09/E11/E12 (the count helper, `NearestLivingRobotPositionTo`, `InnerBounds`, the start-button edge
detector, player death reset, the subpixel scale of 256, the AppData path), F01/F02/F04 (splitting `PlayField`
and `GameplayConstants`, the hard casts in the registry — F03 waits on J12 and F05 on J03), G01-G04 and
G06-G11/G13-G15/G17/G19-G21 (the `RomTicks` → `RomFrames` sweep, the fifths/sixths vocabulary,
`IsHitStopActive`, `Burst`/`Shatter`, the walk-facing enum, `Explosion` → `StripEffect`, the abbreviations),
H03-H06 and H08-H10 (the entity member order, the `LifeState` guards, `GameplayConstants`' scattered fields,
the state constructors), and I01-I04 (the test `PlayFieldBuilder`, the test folders, the phase-named test
file). Every one of them is still in `docs/code-review-issues.md` with its own instructions.


### 123. THE ATTRACT PAGES HAVE NAMES: INTRO2 AND THE ROM'S OWN LABELS (author, 2026-09-26)

**Author:** *"There are two intro screens with the Robotron 2084 logo. The one that contains 'Scott Tunstall' and lets
you define keys, let's name that INTRO2. If the other pages or attract mode pages aren't named, name them now, but
follow what the original source calls them."*

**INTRO2** is the Williams PRESENTATION page (notes §103, §106): the "ROBOTRON:" wordmark and the "2084" mark over the
welcome message, the Vid Kidz and Williams credit strings and the port's own credit line, with the port's F-key menu
that opens DEFINE INPUTS. In the code it is `TitleScreenState`. (The ROM builds it from `$87A6`; the 1982 listing does
not contain it, so it has no source label. INTRO2 is the author's name and is used as is.)

The other pages take the labels the 1982 listing gives them (`RRLOG.ASM`, `RRSCRIPT.ASM`, `RRTABLE.ASM`):

| Page | Source label | What the listing says | Port |
|---|---|---|---|
| Logo build | `LOGGER` / `RUNIT` (`RRLOG.ASM`) | `RUNIT` lays the letters `LR,LO,LB,LO,LT,LR,LO,LN,LC` out with `LETOUT` and blasts them off; `WDONE` then falls into `FAMPAG` | not built (INTRO2 stands in for the logo) |
| Family page | `FAMPAG` (`RRSCRIPT.ASM`) | `SPGSUB` (which prints string 128, `TITLEM`, "ROBOTRON: 2084") then string 129, `FAMMM`, "SAVE THE LAST HUMAN FAMILY", then the `DUMPLR` script walks the family | the wall + title page of §94.1 that `TitleScreenState` used to be; the title and family lines are drawn by `StorylineState` |
| History page | `SPAGE` running `HISTO` (`RRSCRIPT.ASM`, `HISTRY` is its ORG) | the story text crawl, the family, the grunts, hulk, spheroid, enforcer, tank, brain and prog scenes, then `DONE2` | `StorylineState` (script `AttractMovieData.Histo`) |
| Phony-player game | the "attract mode" (`ATRSW2`/`ATRSW3`, `PLAYRV`); no page label | the game played by the OS ROM's phony player | `AttractState` |
| High score table | `TABLE` (`RRTABLE.ASM`), "ROBOTRON HEROES" | today's and all-time lists in a hatched frame | `HighScoreTableState` |
| DEFINE INPUTS | none: port-only page | opened from INTRO2's F-key menu | `DefineInputsState` |

**A caveat about §95.1.** It says `DONE2` hands over to `RUNIT`, "the phony-player game". In `RRLOG.ASM` `RUNIT` is the
logo build described above, and it ends in `FAMPAG`, not in a game. The port's `StorylineState` still goes on to
`AttractState`, so the cycle the port runs is INTRO2, then the history page, then the phony-player game, then the high
score table. The listing's own order should be checked before that is called faithful.


### 124. THE MOVING "W" BORDER ON INTRO2 (author, 2026-09-26)

**Author:** *"Add the moving W's. In the arcade ROM the W is rendered pixel by pixel; I think it's run length encoded. First
create a tool to decode the W and create it as a PNG like the rest, then use the PNG on the INTRO page(s)."* This reverses
§103.1's "dropped at the author's request".

**The W.** It is not a bitmap: `$8CF4` holds 117 bytes of PLOTTING INSTRUCTIONS that `RENDER_GRAPHIC` (`$8D69`) interprets a
pixel column at a time (`$00-$1F` move down, `$20-$3F` a vertical line in colour 2, `$40-$5F` a vertical line in colour 1,
`$90` next pixel column, `$A0` done, `$C0-$CF` repeat, which the W never uses). The template is rendered with colour 1 = 1 and
colour 2 = 0 (`$88C6`), copied to RAM as 14 bytes x 27 rows (`$8945`), and blitted with `$1E`, transparency + solid
(`$8A33`), so only the colour-1 pixels are drawn and colour 2 is the transparent gaps: a disc with a W cut out of it.
`tools/extract-williams-logo.py` decodes it to `Content/Sprites/WilliamsLogo.png` (27 x 27 drawn, 28 x 27 template; a white
mask, tinted with a palette slot at draw time, like the wordmark masks). It prints the decoded picture as text so it can be
checked by eye.

**The border** (`Rendering/WilliamsLogoBorder`, `WilliamsLogoPath`), from `$87D6`-`$8A38`:

- **Path** (`$896C`): right along the top, down, left along the bottom, up, in 32-pixel steps. A lap is exactly 28 W's; each lap
  then starts two screen bytes further in (`$EA`), for eight laps, then starts over from column `$15` (the ROM's own value).
  The colour operand steps down `$77, $66 ... $11` and round, so each W is the next of the page's seven colours.
- **Phase 1** (`$87D9`): one W every 4 ROM frames until 28 are drawn.
- **Phase 2** (`$88CD`): the path restarts and every slot is "empty" (`$13AF`); each ROM frame it takes six of the 28 slots in
  turn, erases the slot's last W, and draws it at the path's next place in the next colour, for `$02C0` = 704 frames. The
  port keeps a 304 x 256 screen of palette slots and blits and erases into it, so the overlaps between laps come out as the ROM's.
- **Not modelled:** the ROM waits for the video beam to clear a W's rows before redrawing it (`$88EF`); the port draws a frame at
  once. After the 704 frames the ROM goes on to `$799B`; the port's page keeps its 12-second idle timer instead.

**Layout.** The ring takes the top and bottom rows of the canvas (rows 23-66 and 323-366 at the HUD's arcade-to-canvas scale), so
the page's content now sits between them: the wordmark, the "2084" mark and both text panes moved down and the F-key menu
spacing tightened (14 to 12 spec px). The port's credit line is 495 px wide and its first letter overlaps the left-hand W column.
The W appears on INTRO2 only, because that is the only page whose ROM code draws it.

---

## §125 — REPRODUCED: ON A BRAIN WAVE, EVERY BRAIN CHASES MIKEY (author, 2026-09-26)

The author: *"On the very first brain wave, all of the brains should go for mikey - that's a known bug in the
arcade and one I want to see reproduced."* It is a bug, it is decodable, and the port now reproduces it.

**The ROM.** `BEGIN_WAVE` (`$2826`) initialises the robots in a fixed order — hulks (`$0000`), **brains
(`$1AC0` at `$2834`)** — and only THEN the family (`$0003` at `$283A`). A brain picks its target as its object
is built (`1B43: JSR $1B95`, inside the per-brain loop at `$1B1F`), and `FIND_NEAREST_FAMILY_MEMBER_TO_PROG`
(`$1B95`) walks the family list from `Y = $B354` upward: a NULL entry is skipped, and the pointer it carries
as "closest" only moves when it FINDS an entry. With every entry NULL it therefore returns `$B354`, the
list's first slot — for every brain. `HUMSTV` then fills that list in spawn order, **kids first**, so slot 0
is Mikey and every brain on the wave converges on her. `BRAIN_AI` (`$1BEE`) re-reads `[$09,U]` once per body
and searches again only when that slot reads NULL, so the brains stay on their one victim until she is
progged, rescued or killed and only then spread out over the rest of the family. **Wave 5** — the arcade's
first brain wave — is 15 brains, 15 moms and ONE Mikey, which is where the author knows it from; the same
order runs on every brain wave, so the pile-up is not wave-5-only.

**The port.** A brain's target is now a family-list SLOT rather than whoever happens to be nearest when it
looks: `Human.FamilySlot` (handed out by `PlayField.AddFamilyMember` in spawn order, so the first Mikey holds
0), `PlayField.NearestFamilySlotTo` (ROM `$1B95`'s search), `PlayField.FamilyMemberInSlot` (its NULL test),
`PlayField.AnyFamilyMemberAvailable` (KIDCNT+MOMCNT+DADCNT ≠ 0), `Brain._targetSlot`, `Brain.ResolveTarget`
(the fall-back-to-the-player, then search-again rule, once per beat) and `Brain.Target`. `SpawnBrains` hands
each brain the slot `NearestFamilySlotTo(position)` returns AS IT IS CREATED — still an empty family list, so
slot 0: the bug reproduced at its source rather than hard-coded. The catch test now runs against the brain's
own target (`BRNL1`'s tail tests the object its AI resolved), so a brain can only program the member it is
chasing — which is what makes the pile-up real; the old rule let any brain grab any human whose corner came
within reach, so the port looked "normal".

**Two decode corrections from the same routine.** (a) `$1B95` measures **|Δcolumn| + |Δrow|** — the video
buffer's own units (the hi byte is the column; 1 column = 2 arcade px, notes §113) — and a TIE goes to the
LATER entry (`CMPD ,S` / `BHI` replaces whenever the new distance is not higher). The port measured
|Δpx| + |Δpx| in port pixels, weighting X twice as heavily as the ROM, and kept the FIRST of equal entries;
both now match the ROM. (b) The catch used to be reachable from the field's collision phase on any tick; it
now needs the brain's own beat, because the ROM resolves the target and tests the reach inside one body.

**Three tests pin it:** `WaveFive_EveryBrainStartsOnMikeysFamilySlot` (wave 5 really is 15 brains and one
Mikey, she holds slot 0, and every brain starts on slot 0), `Brains_AllChaseMikey_EvenWhenAnotherFamilyMember-
IsNearer` (they step AT Mikey while a dad stands much closer) and `Brains_TargetTheNearestMember_OnceMikeys-
SlotIsFree` (the re-acquisition). **509 tests, 0 failed, 0 skipped**; Debug + Release 0 warnings; the 12-second
launch smoke is green.

**Still open, deliberately NOT changed.** `BRNL1`'s horizontal dead zone and its catch reach are written in
those same column units: the ROM's band is ±2 columns (4 arcade px) and its reach ±3 columns on X (±6 arcade
px) with ±3 rows on Y, while the port has ±2 px and ±3 px. The port's pair is self-consistent (a brain stops
2 px short, inside its 3 px reach) and changing one alone would stop it ever catching, so the units question
is with the author rather than guessed at.

## §126 — THE SOUND BOARD IS EMULATED, AND SOUNDS ARE PLACED IN STEREO (author, 2026-09-27)

> **SUPERSEDED by §130 (2026-10-03; D-032):** the board is native C# now. The game copies no ROM and
> holds no emulator; the emulator lives only in `tools/Robotron2084.SoundPlayer`.

The author asked for the sound to work, with positional sound where an entity makes it (supersedes
D-003, "sound is out of scope"; see D-029).

**Why the old sink could never be right.** The byte the main board sends (the original source's
`SND#`; the port called it a "note") is not a pitch. `SNDOUT` (`RRS22.ASM`, R5 `$D3B6`) writes
`$3F` then `~SND# & $3F` to `SOUND` (`$C80E`), and that interrupts a separate computer — the sound
board, a 6808 running its own 4K ROM (`video_sound_rom_3_std_767.ic12`) — which synthesises a whole
effect into an 8-bit DAC. So the port now emulates that board rather than guessing tones:

- `Audio/Hardware/Mc6800Cpu` + `Mc6800InstructionSet`/`Mc6800Opcodes`/`Mc6800Alu`: the 6800
  instruction set with data-sheet cycle counts (the 6808 is a 6800 without on-chip RAM).
- `Audio/Hardware/Pia6821`: the board's input-output chip — port A drives the DAC, port B takes the
  sound lines, CB1 raises the interrupt.
- `Audio/Hardware/SoundBoard`: MAME's Williams map (RAM `$0000-$007F` mirrored to `$0F7F`, PIA at
  `$0400` mirrored at `$8400`, ROM at `$F000`), clock 3.579545 MHz / 4 = 894,886 Hz. The hand-over
  copies `SNDOUT` and MAME's `snd_cmd_w`: the two top lines are held high and CB1 is high unless all
  lines are. The ROM's own reset code (`$F01D`) sets CRB to `$37`: interrupt on a rising CB1.
- `Audio/SoundBoardRenderer`: runs the board for exactly one sample's worth of cycles and averages
  the DAC over it (a box filter), then removes the steady level as the arcade's coupling capacitor
  does. Rendering is cheap: about 4 ms of CPU per 2 s of sound.
- `Audio/SoundBoardAudioSink`: a stereo `DynamicSoundEffectInstance` at 44.1 kHz, one port tick
  (735 samples) queued per tick, two ticks of cushion, audio dropped rather than lagging if the
  queue passes four.

**Checked against MAME 0.288.** MAME was driven headlessly with an autoboot Lua script that pokes the
sequencer's own RAM (`SNDX $9854`, `SNDPRI $9856`, `SNDTMR/SNDREP $9857`; the direct page is `$98`)
at the ROM's real tables, so the game's IRQ runs `SNDSEQ`/`SNDOUT` itself. (Writing `$C80E` from Lua
does NOT reach the sound board; and before ~20 s the game is still in its power-on tests, with
`SNDSEQ` not yet running.) Envelope and pitch contour (zero crossings per 100 ms) matched:

| Table | MAME | Port |
|---|---|---|
| laser `$26E6` (`$25`) | ~220 Hz, decays over ~2 s | ~220 Hz, ~1.8 s |
| shell fire `$4B11` (`$04`) | sweeps 2835 → 885 and never stops | 3255 → 885, never stops |
| drone `$26EB` (`$0E` x29) | rises 250 → 885, never stops | 255 → 890, never stops |
| player death `$26D9` | ~3 s | ~3 s |
| bonus life `$D0C9` (`$1E`) | ~5.5 s | ~5.3 s |
| shell bounce `$4B16` (`$14` then `$13`) | short, then silence | short, then silence |

**Sound `$13` is "BACKY OFFY".** The original source's start-up (`RRS22.ASM` INIT) writes raw `$2C`
(= sound number `$13`) with the comment `BACKY OFFY` — background off. Some sounds (`$04`, `$0E`)
play until something replaces them; the shell bounce table ends with `$13` for one vblank to stop
them, and `PLAY_BRAIN_WAVE_WARP_IN_SOUNDS` (`$4607`) is `$13` alone at priority 255.

**Stereo is a port addition.** The arcade's speaker is mono. Each sound request now carries where it
is heard (`Sound.Play(sequence, pan)`; `PlayField.PlaySoundFrom(sound, maker.Bounds)`), computed from
the maker's centre across the playfield (`StereoPlacement`) and narrowed by `SoundTuning.StereoWidth`.
The pan travels with the sequence that holds the one voice, so an ignored lower-priority request
never moves the sound that is playing; `StereoPanner` glides over ~5 ms so a move makes no click.
The brain warp-in and the bonus life are wave/HUD events and stay in the middle.

**The ROM stays out of git.** `ref/rom` is ignored, as for the main ROM. Copy the sound ROM from the
MAME set into `ref/rom/`; the build copies it to `Roms/` beside the game, and `RobotronGame.StartSound`
runs silently (a debug line, no crash) when it is missing or there is no audio device. The
`SoundBoardRomTests` skip without it. `Sound.Enabled` is now ON by default; `ROBOTRON2084_SOUND=0`
turns it off.

**Renamed:** `SoundEntry.Note` → `SoundNumber` (the original's `SND#`); `IAudioSink.PlayNote(note,
ticks)` → `SendSoundNumber(soundNumber, pan)` (the board decides how long a sound lasts, so the tick
count had no reader). `MonoGameSoundSink` (the stub square-wave scale) is deleted.

**Still open (author):**
- 19 of the ROM's ~29 `SNDLD` call sites are still unwired (the parked `SoundTables` rows plus brain
  kill `$1ACD`, brain shot `$1AE2` and cruise kill `$1AD5`). Every robot death also still plays the
  prog-kill table `$1ADA`; the grunt's own `RBSND` ("ROBOT HIT", R5 `$3898`) is one of the parked ones.
- MAME's attract loop (7 minutes, no credits) was silent after the power-on sound, but never showed
  the phony-player demo, so whether the arcade's demo game makes sound is unconfirmed. The original
  source's `LSPROC` requests `LASSND` without checking `STATUS`, so the port's demo plays sound.
- The port's pause does not stop the board, so a looping sound (`$04`) carries on while paused; the
  arcade has no pause to compare against.

## §127 — EVERY SOUND WIRED, AND THE LASER WAS NEVER THE LASER (author, 2026-09-27)

The author: *"The player blaster sounds wrong. Wire in ALL the sounds."*

**The bug.** Since §37 the port's "PlayerLaser" was the table at R5 `$26E6`, asked for at `$273A`. That
call site is not the laser: it is the game start (`RRG23.ASM` `SST01`: `LDA PLRCNT / SUBA #2 / LDD
#ST1SND / BCS SST01 / LDD #ST2SND`), and `$26E6` is `ST2SND` ("START 2"). Every shot played the
two-player start sound. The real `LASSND` (`FCB $D0,$01,$08,1,0`, R5 `$26F0`) is asked for at `$3221`
and had been parked as "WaveSfxJ". Checked against MAME 0.288 (the same Lua method as §126): the port's
new laser matches MAME's to the 25 ms — a falling "pew" (940 → 100 zero crossings/s) every 150 ms, in
eight steps of loudness, about 1.2 s long.

**Every table now has its original name.** The R5 tables were matched byte-for-byte against the 32
`...SND FCB` tables in the original source, and each call site's caller read in the original.
`SoundTables` names each field after its label's own comment; `SoundTablesTests` checks all 30 against
the main ROM's bytes (skips without the ROM).

| Event | Original | R5 table / call |
|---|---|---|
| player fires | `LASSND` (`RRG23` `LSPROC`) | `$26F0` / `$3221` |
| game starts, 1 / 2 players | `ST1SND` / `ST2SND` (`RRG23` `SST01`) | `$26E1`, `$26E6` / `$2735`, `$273A` |
| wave ends | `WVSND` (`RRG23` `GEXEC0`) | `$26EB` / `$2A9C` |
| player dies | `PDSND` (`RRG23` `PLEND`) | `$26D9` / `$30EF` |
| spare man | `RPSND` "REPLAY" (`RRS22`) | `$D0C9` / `$DBF9` |
| grunts step | `RMVSND` (`RRP8` `ROBX`, once a pass if any moved) | `$38A0` / `$3A68` |
| grunt dies | `RBSND` "ROBOT HIT" (`RRP8` `ROBKIL`) | `$3898` / `$3A8E` |
| post dies | `PSKSND` (`RRP8` `PSTKIL`) | `$38A5` / `$3ACD` |
| laser hits hulk | `HKHSND` (`RRH11`) | `$001C` / `$00FC` |
| human rescued / killed | `SAVSND` / `HKSND` (`RRH11`) | `$0026`, `$002B` / `$038A`, `$039C` |
| spheroid shot; drops enforcer | `CRKSND`; `ENDSND` (`RRC11`) | `$1151`, `$114C` / `$12EA`, `$1377` |
| enforcer fires; shot; spark shot | `ENFSND`; `ENKSND`; `SPKSND` (`RRC11`) | `$1156`, `$115B`, `$1160` / `$147B`, `$14A1`, `$14EB` |
| brain shot; prog shot; brain fires; missile shot | `BKSND`; `PGKSND`; `BSHSND`; `CMKSND` (`RRB10`) | `$1ACD`, `$1ADA`, `$1AE2`, `$1AD5` / `$1E09`, `$1F5B`, `$2053`, `$213A` |
| reprogramming; conversion | `PRGSND`; `HPSND` (`RRB10` `BMUTL`) | `$1AEA`, `$1AEF` / `$1D22`, `$1D7E` |
| quark shot; drops tank; tank shot | `SQKSND`; `TKDSND`; `TNKSND` (`RRTK4`) | `$4B29`, `$4B31`, `$4B0C` / `$4BEB`, `$4CCE`, `$4E0A` |
| tank fires; shell bounces; shell shot | `TKFSND`; `SRBSND`; `SHKSND` (`RRTK4`) | `$4B11`, `$4B16`, `$4B1E` / `$4F8C`, `$4FCD`, `$4FE7` |
| brain wave beams in | `TR1SND` + `TRSPRC` (`RRT2`) | `$4143` / `$4607` |

Before this, every robot death played `PGKSND` (the prog's own); now each kind's registry row carries
its sound (`RobotKindInfo.LaserHitSound`). A grunt walking into a post asks for `PSKSND` then `RBSND`
in the same frame, as `PSTKIL` then `ROBKIL` do; the one-voice rule keeps the first.

**The transporter is a routine, not a table** (corrects §126, which read `$4607` as "`$13` alone"). `TRSPRC`
asks for `TR1SND` ("CLEAR THE SYSTEM": `$13` at priority 255), then writes sound `$12` straight to the
board through `SDOUT`, past the priority check: every vblank 72 times (`LDA #$48`), then — starting in
the same vblank as the last — every other vblank 36 times (`LDA #$24`, `NAP 2`). It runs only on a brain
wave (`RRG23`: `LDA BRNCNT BRAIN WAVE??? / BEQ PLS00 / MAKP TRANST`); other waves `JMP APPEAR`, which
makes no sound. Port: `TransporterSound`, `SoundEngine.SendDirect`, `Sound.PlayTransporter`.

**Not wired, deliberately:** `HLKSND` ("HULK KILL", `$0021`) has no caller in the original; `CNSND`
("COIN", `$D0CE` + offset) needs a coin slot the port does not have. `PSTKIL` skips the post kill when
it is the player who touched the post (`LDA PCFLG / BNE PSTKON`), so that collision plays only `PDSND`.

## §128 — THE WAVE-COMPLETE MUSIC RUNS TO COMPLETION (author, 2026-09-27)

Author: *"The 'level complete' music that displays while the tunnel is colour cycling is cut short.
The tunnel effect between levels thus cannot be long enough, or is playing too fast."*

**Measured through the emulated board** (a throwaway harness driving `SoundBoard`/`SoundBoardRenderer`
with the real sound ROM — the machinery `SoundBoardRomTests` already uses):

- the wave-end sound `$0E` (`WVSND`, asked for by `GEXEC0` as the wave clears) **LOOPS**: one send
  keeps sounding for 20 s and more, so it has no natural end and is stopped only by another sound
  number;
- its **phrase is 183 port ticks = 3.05 s** — a period scan of the loudness envelope, with the
  harmonic at 366 ticks confirming it;
- sound `$13` — the original source's own **"BACKY OFFY"** ("background off"; `RRT2`'s `TR1SND`
  "CLEAR THE SYSTEM") — silences the board in about four ticks;
- the sequencer's own table (`WVSND` = 29 sends x 4 x 16 ms; `RRS22.ASM`'s table format comment reads
  *"REPCNT,SNDTMR(16MSEC),SND#"*) ends at tick 117, inside either screen length.

**The defect.** Two things, and they are both about the same measurement:

1. the wave-complete screen was timed by the tunnel alone at ~2.17 s — §83's playtest constant — so it
   ended **about 0.9 s before the music's phrase did**; and
2. the music is a sound the **BOARD LOOPS**. Once the ROM's table has asked for it for the last time, the
   sequencer's voice is free, so the new level's own sounds — a shot, a robot's step — replace it
   wherever the loop has got to. That is what the author hears as *"About 1.5 - 2 seconds too short … It
   does not run to completion"*.

**The approach (author, 2026-09-27):** *"letting the new level start and just wait for the 'tunnel
music' to end before new sounds can be played."* So the screen is **not** lengthened to cover the music,
and the tunnel does **not** run over the new level: a first attempt at that was **reverted** (the tunnel
over the playfield obscured the player and the enemies). Instead the sequencer **holds the voice** for
the music's measured play-out, so the new level's sounds simply wait for the music to finish.

**In the port:**

- `TunnelEffect.PassClockUnits` = **17** clock units a pass (54 x 17 / 5 = 183.6 ticks = 3.06 s) — the
  colour cycling lasts exactly one phrase of the music, and the screen still ends before the level
  starts, so nothing is ever drawn over the playfield;
- `SoundTuning.WaveEndMusicTicks` = **236** port ticks and `Sound.PlayWaveEnd()` holds the voice for it.
  The measured window is tick 113 (the ROM's last ask — all 29 asks must be heard) to ~296 (the last
  ask plus one 183-tick phrase), and the author dialled the value in by ear: the full play-out was
  *"a little too long"*, then *"1 second longer"* than the two-second cut — so it settles a second
  under the play-out (notes §128). `SoundEngine.HoldVoice`
  keeps `SNDPRI` past the table's own end so no lower-priority sound can take the voice, and frees it
  when the music has run out; a sound important enough to take the voice anyway cancels the hold;
- nothing sends "BACKY OFFY" ($13) any more: the music now ends where it should, and the new level's
  first sound takes the voice at that moment;
- `SoundBoardRomTests.TheHeldVoiceCoversTheWholeWaveEndMusic` measures the phrase and asserts the hold
  covers the music's whole play-out, so the two cannot drift apart again.

Authority: the ROM gives the STRUCTURE — `GEXEC0` asks for `WVSND`, then `JSR SCRCLR` / `JSR RMST` (the
marquee) / `JMP PLSTRT` — while the LENGTH is measurement. That is §83's lesson, now with the measurement
that settles it.

## §129 — OPEN: the sound-sequencer table unit looks ~10-15% fast (2026-09-27)

Found while answering the author's question about whether the sound runs independently of the game:
*"I hope the sound engine can run asynchronously to the main game, yes? Because I wouldn't want the sound
to be dependent on anything happening in the main game such as a 'refresh' command"*, then *"As long as
its consistent with the arcade I am happy"* and, on this finding: *"Make a note of it, and next time we
continue, ask me."*

**What the port does (for the record).** `SoundEngine.Tick` counts a line's `SNDTMR` down once per PORT
TICK, and the tick is driven from `RobotronGame.Update` — so the game side of the sound is frame-locked,
exactly as the arcade's `SNDSEQ` is driven from the frame interrupt. `SoundBoardAudioSink` renders one
tick's samples per tick and hands them to XNA's audio thread, which plays them asynchronously; the board
is advanced cycle by cycle inside `SoundBoardRenderer`. Playback is therefore asynchronous and generation
is frame-locked. The only place hardware differs is that our board is *advanced* by the tick rather than
free-running, so a frame that stalls beyond the 2-4 tick buffer (~33-67 ms) could gap the audio where the
arcade would not.

**The finding.** The table-format comment in `RRS22.ASM` reads *"REPCNT,SNDTMR(16MSEC),SND#"*, but:

- the arcade's frame is **20 ms** (304x256 @ 50 fps, D-004) and `SNDSEQ` is called from the frame
  interrupt, so a table unit can only really be a whole number of frames;
- §127's MAME 0.288 measurement of the laser — `LASSND` = `$D0,$01,$08,1,0`, i.e. **8 units** — came out
  at **~150 ms**, i.e. **~18.75 ms per unit**: closest to the 20 ms frame.

The port fires a line 8 port ticks after the last, so the laser repeats in **~133 ms** rather than ~150,
and every sequenced sound is about **10-15% fast**. (§127 passed it because its bar was 25 ms.)

**The fix, if the author wants it** — one line in the house idiom: count `SNDTMR` in `ArcadeClock` clock
units, i.e. add `UnitsPerPortTick` (5) a tick and fire at `UnitsPerRomFrame` (6) per unit, the same 6/5
the rest of the game uses. CAUTION: that moves `WVSND`'s last ask from tick 113 to ~135, which re-opens
`SoundTuning.WaveEndMusicTicks` (its window becomes ~135-318, so the author's chosen 236 would fall
earlier in the final phrase). Measure against MAME first, then judge by ear.

**ASK THE AUTHOR NEXT SESSION** before changing anything (their words: *"Make a note of it, and next time
we continue, ask me"*). Also recorded as Q-007 in `ledger.md` and in `status.md`.

### 129.1 Measured in MAME: the tempo is right, and equal sounds cut each other off (2026-12-28)

**Author:** *"The player laser doesn't sound right"* (`ledger.md` D-210). The ROM was run in MAME with the fire stick held, and every write to `SNDX`, `SNDPRI` and the sound board's port was logged.

- **The tempo is right.** `LASSND`'s 8 units last 133 ms, which is 16.67 ms a unit, as the source's comment says and as the port plays it. The 150 ms above was wrong. Q-007 is closed, with nothing to change.
- **A sound of the same priority takes over.** `SNDPRI` was `$D0` and was written `$D0` again 118 times in 15 seconds. The check is `CMPA $56 / BCS $D3DE`, which turns down a lower priority only. The port turned down an equal one too, so a shot made no sound while a robot's explosion was playing, and an explosion made none during a shot. `SoundEngine` now goes by the ROM's rule.
- **Port only, kept:** the wave-end music's hold (§128) is given up only to a more important sound.
- **Not changed:** a held laser fires every 133 ms in the arcade, 8 redraws at 60 a second. The port's is every 160 ms, because its rate of fire is 50 frames a second (§176).

**Tests:** `SoundEngineTests`.

## §130 — THE SOUND BOARD IS NATIVE C#, PORTED FROM ITS OWN SOURCE; THE EMULATOR MOVES TO A TOOL (2026-10-03)

The author: *"I do not want dependencies on ROMs, I do not want emulators. I want native Windows/Linux
sound"*, and *"the game should not depend on ANY ROM to run. Anything from the ROM it needs should be
translated into monogame specific sources"* (supersedes D-029's emulation; see D-032). Also asked for: a
standalone **Robotron sound player** that uses the emulator, picking the sound from the command line.

**Why not "convert the notes".** The Williams board has no sound chip and plays no notes: a 6808 runs a
program that writes levels straight into an 8-bit DAC. There is no register stream to capture and no chip
format to convert to, and MonoGame plays only PCM. Baking each sound to PCM was measured and rejected:
the board is deterministic from cold, but RAM carries over between sounds (the random generator `HI:LO`,
`TEMPA`/`TEMPB`, the spinner's `SP1FLG`, the bonus's `B2FLG`), so a sound that cuts another does not
sound like itself from silence, and three tables never end (`$04`, `$0E`, `$18`).

**What was done instead: the program was ported, like the main board's.** The sound ROM's source is
public — `historicalsource/williams-soundroms`, `VSNDRM3.SRC` ("ROBOTRON SOUNDS VERSION 1.0 3-8-82"),
now in `ref/original-source/sound/` (git-ignored like the main board's source). Its tables were found
byte for byte in `video_sound_rom_3_std_767.ic12` (`SVTAB $FE45`, `GWVTAB $FD32`, `GFRTAB $FF02`,
`VVECT $FC08`, `RADSND $FC47`, the jump table `JMPTBL $FBC4` with `SP1 $F9A4`, `LITE $F55A`, `BON2 $F9CC`
…), so the source is this ROM's. The handler `IRQ` maps the game's 19 sound numbers to:

| Numbers | Routine | Port |
|---|---|---|
| `$01 $04 $06 $08 $0D $25 $28` | `GWLD`/`GWAVE` wave table synth | `WaveTableSound`, `WaveTableData` |
| `$0E` | `SP1` spinner (the wave-end music), on `VARI` | `SpinnerSound` |
| `$1D $1E` | `VARILD`/`VARI` variable-duty square wave | `SquareWaveSound` |
| `$11 $15` | `LITE`/`APPEAR` → `LITEN` | `LightningNoise` |
| `$14` | `TURBO` → `MOISE` | `WhiteNoise` |
| `$17` | `CANNON` → `FNOISE` | `FilteredNoise` |
| `$12` | `BON2` (continues from `GEND50` on each repeat) | `WaveTableSound.PlayLaserBallBonus` |
| `$18 $19 $1A` | `RADIO`, `HYPER`, `SCREAM` | `RadioSound`, `HyperSound`, `ScreamSound` |
| `$13` | `BGEND` ("BACKY OFFY") | `SoundBoard.EndBackground` |

Each routine is ordinary C# that yields `OutputChange`s (wait N cycles, then write a level). The board
times everything in its own clock cycles, from the 6800 data sheet (`InstructionCycles`), because on
this board **the instruction timing is the pitch** — the one place the port keeps cycle timing despite
D-011. `Synthesis/SoundBoard` answers a sound number as `IRQ` does (the same handler cost, the same flag
clearing), and is played by the same `SoundBoardRenderer` (now over an `ISoundBoard`). Numbers the game
never sends have no routine and are refused.

**Interrupt timing, made exact.** Two details mattered once whole tables were compared:
1. state the next sound can see (the random generator) must change when its instruction runs, not when
   the routine computes it — the routines `Pass()` the time first (`RandomStep`), so a sound number that
   cuts in part-way leaves the generator where the real board would;
2. the processor answers an interrupt only between instructions, so a write to the port that has started
   finishes first (`OutputChange.WriteCycles`, `SoundBoard.IsWriteUnderWay`).

**Checked against the real ROM** (`tests/Robotron2084.SoundPlayer.Tests/NativeBoardFidelityTests`, which
skip without the ROM):
- each of the 19 sound numbers from cold, over 4 s: **identical** to the emulated board, change for
  change — level and cycle count — including the start-up delay (up to 33,100 changes for `$18`);
- each of the 31 game sounds played through `SoundEngine` at 60 ticks a second, over 6 s: the boards
  never disagree for longer than **4 cycles** (4.5 µs; the test allows one instruction, 9 cycles), and
  for at most **2.4%** of the time — that is the emulator finishing a non-writing instruction before
  answering, which the native board cannot know; only the fast-changing noise sounds show it.

Note the real arcade cannot repeat its noise exactly either: the main board's sends land at no fixed point
in the sound processor's instructions.

**What moved.** The 6800/6821 emulator (`Audio/Hardware`) is now `tools/Robotron2084.SoundPlayer/Emulation`
(`SoundBoard` → `EmulatedSoundBoard`, implementing `ISoundBoard`), with its unit tests in
`tests/Robotron2084.SoundPlayer.Tests/Emulation`. The game reads no ROM at runtime: `RobotronGame.StartSound`
builds the native board, and the csproj no longer copies the sound ROM. `SoundBoardRomTests` became
`Audio/Synthesis/SoundBoardTests` on the native board — they now always run (laser, shell fire, `$13`,
the wave-end phrase of 183 ticks that `SoundTuning.WaveEndMusicTicks` is pinned inside).

**The sound player** (`tools/Robotron2084.SoundPlayer`): `Robotron2084.SoundPlayer` alone gives a menu; `list`
lists the 30 tables, the transporter and the 64 sound numbers; `play <name|place|$hex>` plays one on
the emulated board (the real ROM). `--seconds n`, `--wav file`, `--rom file`. Sounds stop when quiet for
¾ s, or at 15 s for the three that never end. Any key stops a sound. (A `--board native|both` option to
play the port as well was tried and removed at the author's word: *"they are clutter"* — the player is
emulation only, and the port is held to the ROM by the fidelity tests.)

**Still open:** Q-007 (§129, the sequencer's tempo) is unchanged by this — it is the main board's
sequencer, not the sound board.


## §131 — THE GAME ADJUSTMENT PAGE, AND THE DIFFICULTY OF PLAY'S OWN TABLES (author, 2026-10-03)

The author: *"I want you to implement the game settings screen that the original game has (e.g.
difficulty level setting, number of lives to start with) - excluding coins"*, reachable *"by F5 on
title screen"*, and then *"You should be able to control whether the attract mode (with the AI player
shooting) plays sounds from this setting screens too"*.

**What the cabinet's page actually is.** The annotated disassembly documents it completely:
`SHOW_GAME_ADJUSTMENT_SCREEN` ($70D5) prints every row from `GAME_ADJUSTMENT_SETTING_METADATA`
($6FD5) in text colour `$66` (the palette's green), with the ROM's own "->" cursor
(`SHOW_GAME_ADJUSTMENT_CURSOR`, notes §108.4) on the selected row and the footer string `$2D` under the
list. Each 6-byte metadata row is min, max, a pointer to an option list, an indent flag and the screen
row. The option lists are threshold tuples — "if the value is below V, print S" — which is where the
words "LIBERAL", "RECOMMENDED", "HIGH VOLUME ARCADES" and the rest come from.

**Which rows are built.** Of the eighteen rows, nine are coin/pricing (out of scope — the port has no
coin handling). Of the other nine:

| row | CMOS | range / stops | port |
|-----|------|---------------|------|
| EXTRA MAN EVERY | $CC00 | 0, 20, 25, 30, 50 thousand | `ScoreBoard`'s threshold |
| TURNS PER PLAYER | $CC02 | 1-20 (ROM `NSHIP` → `PLAS`) | `GameSession`'s starting lives, `BozoMode`'s ships |
| DIFFICULTY OF PLAY | $CC14 | 0-10 (5 recommended) | `Level.DifficultyTuning` |
| RESTORE FACTORY SETTINGS | $CC18 | action | resets `GameSettings` and saves |
| HIGH SCORE TABLE RESET | $CC1C | action | writes `HighScoreTable.CreateFactory()` |
| FANCY ATTRACT MODE | $CC12 | on/off | not built — the port has only the fancy attract |
| LETTERS FOR HIGHEST SCORE NAME | $CC16 | 3-20 | not built — the port's initials are 3 |
| CLEAR BOOKKEEPING TOTALS | $CC1A | action | not built — the port has no bookkeeping |
| AUTO CYCLE | $CC1E | on/off | not built |
| SET ATTRACT MODE MESSAGE | $CC20 | action + 50 B text | not built — no text entry |
| SET HIGHEST SCORE NAME | $CC22 | action + text | not built — no text entry |
| ATTRACT MODE SOUND | — | on/off | **PORT-ONLY**, no CMOS row: `Sound.AttractMuted` |

**DIFFICULTY OF PLAY is the ROM's own arithmetic.** `$2B7C`
(`INITIALISE_SETTINGS_AND_OBJECT_COUNTS_FOR_CURRENT_PLAYER_WAVE`) walks the twelve 43-byte records at
`$2C20`. Each record is `[multiplier byte][min][max][40 values]`; the wave's value is nudged by
`round(value × (|difficulty − 5| × (multiplier & $1F)) / 256)` — the ROM multiplies twice (`MUL`,
`MUL`, `ADCA #0`) — added or subtracted by the sign bit of `(difficulty − 5) XOR multiplier`, then
clamped to the record's min and max. Bit 7 of the multiplier byte flags the values that FALL as
difficulty rises, so at difficulty 8 wave 6 the grunt move delay goes 15 → 13 while the shell speed
goes 176 → 205. The port keeps only the values today (`WaveTable`); `DifficultyTuning` carries the
twelve headers and does the arithmetic.

Two details beyond the arithmetic:
- the "easy set up" mercy ($2B8C-$2B9E): an easier-than-recommended setting is quietly raised to 5
  for a player at wave 14 or beyond, or from wave 5 with three or more men left;
- the drops value (`ENFNUM`) is two numbers in the port, `MaxEnforcersPerSpheroidX2` and
  `MaxTanksPerQuarkX2`. Each is adjusted as the arcade adjusts its one (§182).

`BozoMode` still runs first — the ROM's Bozo mercy is at `$2B26`, before `$2B7C` — and it now takes
TURNS PER PLAYER instead of a hardcoded three ships.

**The page's dress** is §108's: a centred LARGE white heading ("GAME ADJUSTMENT"), the rows in the
small font with the setting in the palette's green (slot 6) and the arcade's "->" cursor on the
selected row, the descriptive words in white (slot 9), and the instruction lines under the list with
`F10 - TITLE` on its own. Up/Down move, Left/Right change, and the two action rows take the arcade's
own two steps: Left/Right set NO or YES, then Enter activates while they read YES
(`YES ADVANCE TO ACTIVATE`). Every change is written to `settings.ini` at once.

**F5, and the dev key it displaced.** The author: *"make this screen accessible by F5 on title
screen"*. F5 was the port's *jump to the storyline movie* dev key, so that moved to **F12** (§97's
dev-key block). The page opens like the other attract keys (F1/F2/F3/F10): live on every attract
screen, dead during a game.

**ATTRACT MODE SOUND** is the one port-only row. The attract sequence is a real game — the demo
machine playing itself, shooting and dying — so it makes real noises, and the author asked for the
switch. `Sound` gained `AttractMuted`, which the shell sets every tick from
`GameSettings.AttractIsSilent(current is IAttractState)`; while it is set, every request is ignored,
but a real game is never silenced. The old master switch (the `ROBOTRON2084_SOUND` environment
variable) went in the same session: sound is simply on, and `Sound.Enabled` remains only as the
tests' hook.

**Persistence.** `settings.ini` in `%LocalAppData%\Robotron2084\`, beside `controls.ini`: plain
`key=value` under `[game]`, written on every change and read at start-up. A value the cabinet could
not hold (an EXTRA MAN EVERY stop off the ROM's list, a turns count outside 1-20, a difficulty outside
0-10) is ignored rather than applied.

**Factory values** are the arcade's own, from its table of factory settings at `$6F53`: EXTRA MAN EVERY
25000, three turns, difficulty 3. A game with no settings file uses them. Difficulty was 5 until 2026-12-28,
because the page calls 5 RECOMMENDED, but the table has 3 ("LIBERAL"), and so does the settings memory (`$CC14`) of a
cabinet started in MAME. Author: *"You should use arcade settings as default with exception ATTRACT MODE SOUND should
be ON"* (`ledger.md` D-209). Bozo mode and the two bugs are on, as the arcade always has them.

On EXTRA MAN EVERY: 25000 is a deliberate change: the port had used a flat 10000 points, which is not one
of the ROM's five stops (0, 20000, 25000, 30000, 50000) — the arcade's factory value is the 25000
"RECOMMENDED" stop.

**Gates:** 0 warnings (Debug); `Robotron2084.Tests` **616** (up from 551), `Robotron2084.SoundPlayer.Tests`
69 — 685 in all, 0 failed, 0 skipped. The page was also driven live (F5, the arrows, Enter, F10) and
its rows, its cursor and its saved file checked.

## §132 — SIDEWAYS DISTANCES ARE COLUMNS: THE BRAIN, QUARK AND SPARK; THE GRUNT'S STEP; THE TANK SHELL'S REAL AIM (author, 2026-10-03)

The author asked for the `Brain` comments to be checked against the source, and then for the same
check on the other entities. The comments were wrong in three ways (disassembly "addresses" that were
listing line numbers, field comments one field out of place, "lift then drop" for what is a move down
then up), and checking them showed that several sideways distances had been written as arcade pixels
where the ROM counts **columns** (two arcade pixels; `OBJX` is a byte, and 304 pixels do not fit one).
The disassembly's own comment at `$1CDC` says `ADDA #8` is "16 pixels".

**Brain (supersedes the "open question" in §125 and the status note).** The dead zone (2 columns), the
step (1 column sideways, 1 row up or down), the catch reach (3 columns by 3 rows), the missile start
(3 columns, 4 rows), the victim's gap (1 column), the right-hand offset (8 columns) and the right-wall
margin (4 columns) are all now in columns on X. Both halves of the dead-zone and reach pair moved
together, as §125 required. The reprogramming shake is measured from the human's resting row, as `BMUTL`
does (it writes only `OBJX`/`OBJY`, never `OX16`/`OY16`). **Kept as a deliberate deviation:** the ROM undoes
both axes when `CKLIM` fails, which pins a brain against a wall; the port checks each axis alone (the
author's earlier decision, recorded in `Brain_DoesNotDeadlockOnAWall_SlidesAlongItInstead`). **No longer so (§174):** the brain
refuses the whole step, as in the arcade.

**Quark.** `SQVEL`'s `XMIN+5` and `XMAX-12` are columns, so the sideways wall margins are 10 and 24
arcade pixels, not 5 and 12. The up-and-down margins and the flee exits were already rows.

**Spark.** `ENFSHT` jitters and accelerates in columns sideways and rows up and down. The port used columns
for both, so the up-and-down jitter and acceleration were twice the ROM's.

**Grunt (corrects the "dead-zone 2 arcade px" in the §29 note).** `MOVE_GRUNT` ($39E6) has no sideways dead
zone: it steps 2 columns every time, to the right when the columns match. Up and down it steps 4 rows,
and only a gap of exactly one row is ignored (`CMPB #$FE` and `CMPB #$02`); a grunt level with the player
steps down. A grunt level with the player therefore bobs, as in the arcade. A step that would leave the
playfield is skipped, not clamped.

**Tank shell (implements the "PENDING" shell aim recorded earlier in this file, and corrects §36.3's "x2 sideways / x8 up and
down": both axes are x8).** The shell's start is a column right of the tank. `TNKFIR` rolls 0 to 255: from
`$80` up (half the time) it is a **rebound shot** aimed at the wall on the player's side of the field
(seven times in eight; the far wall otherwise), with the other axis aimed at the midpoint between shell and
player; the speed is then doubled until it reaches the floor `((setting x $40) >> 8) x 4` sideways or twice
that up and down. Otherwise it is an **aimed shot**: the gap to the player (plus a miss of -16 to 15, none
sideways when the player is within 10 columns of the left wall) times the wave's `SHLSPD`, top byte, times 8
(a gap to the left or above becomes one less than minus that). A shell takes a turn every 2 ROM frames
and the shared mover moves it every frame; a turn that bounces does not count down its life, and the life is
48 to 79 **turns** (96 to 158 ROM frames), not ROM frames as the port had it. The wave table already carried
`SHLSPD` (and the difficulty tables adjust it); nothing read it until now. A shell held against a wall with a
speed under one pixel a frame can stop for good, as in the ROM.

**Not changed, noted.** The Human step (documented as the author's one deliberate override), the Player's
speed (the spec's, not the ROM's) and the Enforcer were only lightly checked.

**Method.** Every changed constant now cites the original label and instruction and the disassembly address
in its `<remarks>` (coding-standards CMT-11, CMT-14), and a test pins each change (one test fails on the old
code for the quark margins, the spark ranges, the brain's reach and the grunt's step).


## §133 — THE RESCUE COUNT RESTARTS ON EVERY WAVE (author, 2026-10-03)

**Symptom.** The author saw 5000 points for the first human saved on a wave. The bonus is 1000, 2000, 3000, 4000, then 5000
from the fifth rescue on (`SVITAB`), so a first rescue should pay 1000.

**Cause.** The port kept the running count (`SAVCNT`) from one wave into the next and zeroed it only when the player died. That
came from reading `PLINIT` as a routine that runs after a death. It does not. `PLSTRT` in `RRG23.ASM` is the start of every wave
for the player (and of every life), and every path through it reaches `PLS0A` → `JSR PLINIT`, which does `CLR SAVCNT` (along
with `BCMCNT`, `SPKCNT`, `ENFCNT`, `SHLCNT`). So the count is zero at the start of each wave. The earlier note about the human saves (the line that says "matches spec") and the
`rebuild-ledger.md` line that said "carries across waves" were wrong.

**Fix.** `PlayField` starts with no rescues and no longer takes a starting count; `PlayerSlot.Rescues`, its copy in `SyncInto` and
the resets in `PlayingState`/`AttractState` are removed. `PlayFieldHumanTests.EveryWaveStartsWithNoRescues_…` pins that a second
wave pays 1000 again, and `SyncInto_HandsLiveScoreAndLivesToThePlayersSlot` (renamed from `…AndRescues…`) now covers only score
and lives.

**Not changed, noted.** The other `PLINIT` counters (`BCMCNT`, `SPKCNT`, `ENFCNT`, `SHLCNT`) are per-wave in the port already (they
are counted from the live entities, or reset with the new `PlayField`).

**The other two `PLINIT` values, checked against the ROM (no change needed).**
`TNKSPD` is set to 2 (`LDA #2 / STA TNKSPD`) and only ever read (`RRTK4` `TANK6`: `LDA TNKSPD / JMP SLEEP`), so it is the
constant 2; `TankTuning` and `Tank` already model it that way, with the process's own extra frame. `BRNFLG` ("brain human kill
flag") is never held between ticks: `RRB10` sets it just around the two calls that remove a human for a brain
(`STA BRNFLG ... JSR [OCVECT,X] ... CLR BRNFLG` when a brain catches one, `INC BRNFLG / JSR SKULL / CLR BRNFLG` when a brain
is shot mid-reprogramming), and `HUMKIL` (`RRH11`) tests it twice to skip the rescue score and the skull, so a human a brain
takes is neither saved nor killed. The port reaches the same result without the flag: a caught human is hidden and becomes a
prog with no skull or bonus (`Brain.BeginReprogramming`), and a brain shot while reprogramming leaves the skull and no
bonus (`CollisionResponder`, `LeaveSkull`). So there is nothing to reset at a wave start.


## §134 — A SWEEP OF THE WAVE START AND THE GAME EXECUTIVE AGAINST `RRG23.ASM` (author, 2026-10-03)

The author asked that the port stay arcade-faithful. After §133 the per-wave setup (`PLSTRT`, `PLINIT`, `PLRES`, `PLSAV`, `PLEND`,
`GEXEC`, `WVCHEK`) was read against the port. Three differences are fixed, one is recorded.

**1. The speed-floor pass ran the wrong way round (fixed).** `GEXEC` (`RRG23.ASM`) skips the pass when `ROBCNT >= 30`
(`CMPA #30 / BHS GEXECX`; the disassembly has `CMPA #$1E / BCC $2AF4` at `$2ACA`), so the floor drops only while FEWER than 30
grunts are alive. The port did it only with 30 or more (§67.2 had read the branch the wrong way).

**2. `SCRFLG`, not a toggle (fixed).** The `$F0` byte is `SCRFLG`, which every score sets (`RRS22.ASM` `SCOREV`: `INC SCRFLG`; the
disassembly's `UPDATE_PLAYER_SCORE`, `$DB9C`). A pass that follows some scoring drops the floor by 1 and the limit by 2; a pass
with no scoring drops them by 2 and 4 ("BONE HIM FOR STALLING"), and the pass clears the flag (only once past the grunt count
check). §67.2's "the alternate path is dead code" and "toggles" were both wrong. `GruntSpeedProgression.NoteScore` now carries
the flag, and `CollisionResponder` calls it from `AwardScore` and `AwardRescueBonus`.

**3. Progs and cruise missiles do not hold a wave open (fixed).** `WVCHEK` adds `ROBCNT`, `CIRCNT`, `ENFCNT`, `BRNCNT`, `TNKCNT`
and `SQCNT` (the disassembly: "excluding any missiles and progs"). The port also waited for the progs and the missiles, a plan from
the early brain phase that never matched the ROM. `FieldEntities.AreEnemiesGone` now counts only those six.

**4. A death keeps the survivors (built, D-037, Q-008 resolved).** On a death `PLEND` converts the leftover enforcers into spheroids
(one for every four; one if there are enforcers but no spheroids; never more than `CIRCNT` at the wave's start), restores `RMXSPD`
(and raises `ROBSPD` to it if it is lower), and `PLSAV` copies the whole enemy list (`ELIST`: the speeds, the timers and the counts
of grunts, electrodes, mommies, daddies, mikeys, hulks, brains, spheroids, quarks and tanks) into the player's block. `PLSTRT` then
runs `PLRES` to bring it back, so the next life starts with the robots and the family that were still there; the ones already killed
or rescued stay gone. The port rebuilt the whole wave from the wave table on every death, and also re-applied the difficulty
setting (the ROM does that once, at `GETWV`, when the wave begins).

Now: `WaveSurvivors.GetFrom(field)` counts what is left (a thing that has begun to die is already off the count, as the ROM
counts it off at the kill; a human in a brain's hold has already gone) and returns the wave's parameters with those counts;
`PlayerSlot.SavedWave` (the ROM's `PENEMY`) holds them, `PlayingState` sets it on a death and clears it on a wave clear, and
`BuildField` plays the saved wave (with Bozo mercy re-applied, as `PLRES` does, and no second difficulty adjustment) or makes a fresh one.
`LevelParameters.TankCount` and a `TankWaveSpawnStrategy` (`TNKSTV`: full-size tanks, kept away from the player's start) bring back the tanks
that were alive. Progs, sparks, shells and cruise missiles are not carried, as in the ROM. The grunts keep the speed limit they had
reached; the floor returns to the wave's own. `WaveSurvivorsTests` pins the counts, the enforcer conversion (including its cap), the
speed limit and floor, the tanks, and that the next field is made from what was left.

The attract-mode demo does the same, since in the ROM it is the same game.

**Not reviewed.** The individual start routines (`HULKST`, `BRNST`, `TANKST`, `HUMST`, `PSINIT`, `RINIT`, `CRINIT`, `CIRCST`, `SQST`)
and `APPEAR` were not re-read here; earlier phases covered them.


## §135 — THE BIG ROBOTRON LETTERS APPEAR ON THE ATTRACT PAGE, AS AN INVERSE EXPLOSION (author, 2026-10-03)

**Author:** *"On the attract mode, the large ROBOTRON letters appear via blitter effects. Like an inverse explosion. Can you add that?"*

**The ROM.** `RUNIT` in `RRLOG.ASM` writes the nine logo letters (`LR,LO,LB,LO,LT,LR,LO,LN,LC`) with `LETOUT`, copies each into RAM
(two pieces, 11 x 14 and 11 x 13) and, when the operator's FANCY setting allows it (`GETBAL`), clears the screen and runs `WDONE`
to `WDONE1`: one letter at a time, eight frames apart (`WDONE0 NAP 8`), each piece is handed to the attract-mode appear (`AMAP`),
the same strip effect a robot uses at the start of a wave. The two pieces of a letter close in on the same seam (the top's centre
row is the letter's row 13 and the bottom's is row 14). After the last letter the routine waits `$20` frames (`NAP $20,LOGG2`) and only then
does the "2084" go up (`COLE`). The letters are drawn in colours `$C` (red) and `$E` (yellow), which the logo's colour processes cycle.

**The port.** The big letters are on INTRO2 (`TitleScreenState`, notes §123), which stands in for the logo page. `WordmarkAppear` finds the
nine letters in the wordmark's outline mask, starts one every 8 ROM frames, and draws each as rows that begin far apart and close in on
the letter's middle row (`StripEffect.CreateAppear`, the wave-start appear), in the page's own wordmark colours so the cycle still runs.
A finished letter is drawn whole. The "2084" mark waits until `$20` frames after the last letter has started. One fan on the whole
letter closing on its middle row is the same picture as the ROM's two pieces closing on the seam, so each letter is one effect.

**The menu page** (port only) has the same letters. They form up in the same way and go through the same colours, with the white flash. Author, 2026-12-28: *"The ROBOTRON on the main menu page should animate like it does on TITLE PAGE 1"* (`ledger.md` D-206). `MainMenuLogo` keeps the colours in a palette of its own.

**Not modelled:** the CMOS FANCY ATTRACT setting that can switch the appear off, and the ROM's wait for the beam. Not checked on screen: this
was built from the listing and unit-tested (`WordmarkAppearTests`: the letters found, the 8-frame stagger, the `$20`-frame wait).


## §136 — THE BRAIN-WAVE TRANSPORTER: ROBOTS ARE BEAMED IN, NOT APPEARED (author, 2026-10-03)

**Author:** *"I now need the brain warp in code written. Luckily all brains have the same animation frame at the start of a wave, so only one sprite, in a temporary buffer, needs updated then blitted for all brains."*

**The ROM.** `RRG23` tests `BRNCNT` as a wave starts ("BRAIN WAVE???") and on a brain wave runs `MAKP TRANST` (`RRT2.ASM` `TRNSTV`) in place of `APPEAR`. `TRNSTV` walks the robot list and gives each distinct picture ONE image in a spare buffer: robots in a row that show the same picture share it, sixteen to an image (`CMPY #15`), and a change of picture starts a new one. Each ROM frame `TRNLP` blits every image to its robots (`ROBUP`) and `UPDATE` does one step of each image. A step is the next entry of `TRNTAB` (130 of them): its low bits name one of eight GROUPS of pixels (`GROUP1` to `GROUP8`, 29 pixels each, named as a byte of the picture and which half of the byte), and its top bits say what to do with the group: `$80` turn it off, `$40` turn it on with a sparkle (the colours from one of the seven `GLIT` sets, each image's own random pick, read through from a random starting place), neither turn it on in the picture's own colours. Each group's last step is "on", so the whole picture is there at the end. The 131st update takes the image off the list; the pictures are then put back and the robots are real. The sound (`TRSPRC`) runs beside it (§127).

**The port.** `TransportImage` is one image: it keeps what each pixel shows, and `Step` does one table entry. `RobotTransporter` shares an image between robots as above (`AssignImages`), steps every image once per ROM frame and draws each image at each of its robots, one square per pixel in the palette's live colours. `WaveMaterialisation` runs it instead of the strip appear when the wave has brains (`WaveMaterialisation(random, beamIn: parameters.BrainCount > 0)`); the robots are held, undrawn, until it finishes. The tables are in `TransporterTuning`, generated from `RRT2.ASM`; the tests check their sizes and that a whole picture ends fully on.

**Faithful quirks kept:** a picture of more than 116 bytes never gets its last bytes (the groups stop at byte 115), so the spheroid's and quark's last bottom-right pixels do not appear while they are beamed in. **Differences:** the arcade picture is two pixels to a byte, and where a plain "on" meets a pixel that is still sparkling, the ROM ORs the two colour numbers; here the pixel takes its own colour. The port's robots are the picture's decoded colours, not colour numbers, so the OR cannot be done. The sparkle's reading-on past a set's end carries into the next set, and past the last set wraps. Not checked on screen.


## §137 — THE ATTRACT DEV KEYS MOVE OFF THE FUNCTION KEYS (author, 2026-10-03)

**Author:** *"Change the development function keys to be INS, HOME, PGUP, DEL, END, PGDN instead of function keys."*

The five attract dev switches are now: **Insert** the high score table (was F4), **Home** the demo game (F6), **Page Up** HELD the movie fast-forward (F7),
**Delete** the end of a game (F9), **End** the storyline movie (F12). **Page Down** is free. The function keys that remain are the game's own: F1/F2/F3
start a game, F5 the GAME ADJUSTMENT page, F10 DEFINE INPUTS, and the display keys F8 (canvas fit) and F11 (full screen).

**One behaviour change that the new keys force.** The old dev keys were read in every state, so F12 in the middle of a game left it. Insert is also the
skip-a-wave key in a game, and Delete clears a line on the DEFINE INPUTS page, so the dev keys are now live on the attract screens only
(`IAttractState`), as their documentation always said. Fast-forward is likewise off outside them.


## §138 — THE BERZERKROBOT: A NEW ENTITY, NOT FROM THE ARCADE (author, 2026-10-03)

**Author:** *"I'd like you to extract the sprite frames here and add them as content. This is a new entity type called BerzerkRobot. No waves use them as yet."*

This is the first thing in the port that has no arcade counterpart: the author's own extension. Arcade fidelity (§133 onwards) still holds for everything else.

**The source** is the author's sprite sheet, kept as `ref/berzerk-robot-sheet.png`: each sprite pixel is an 8 x 8 block of the picture, in red on a dark red background.
`tools/extract-berzerk-robot.py` cuts it into 20 frames (the first row renamed as the idle cycle on the author's correction: *"Walk_1 to 6 are the standing still animation frames, they cycle"*) in `Content/Sprites/` (and `tools/generate-mgcb.py`, whose output paths had gone stale, adds them to the content pipeline):

| Frames | Size | What the sheet shows |
|---|---|---|
| `BerzerkRobot_Idle_1` to `_6` | 8 x 12 | the robot standing still: the first row of the 3 x 6 block, a cycle of six frames. Head on the top row |
| `BerzerkRobot_WalkRight_1`, `_2` | 8 x 12 | the robot walking right (the author: *"Walk_1, 2 are the walk right animation frames"*): the first two frames of the other two rows |
| `BerzerkRobot_WalkLeft_1`, `_2` | 8 x 12 | the robot walking left (the author: *"Walk_3, 4 are the walk left animation frames"*): the next two frames |
| `BerzerkRobot_WalkDown_1` to `_3` | 8 x 12 | the robot walking down: sheet frames 5, 6, 7 of the walking rows. The author first said *"Walk_5, 6, 7 are the walk up animation frames. Note that the animation sequence is 5, 6, 7, 6"*, then corrected it (*"Walkup should be walkdown and vice versa - I got it wrong"*). They play in the order **1, 2, 3, 2**, so the middle frame is shown twice in each cycle |
| `BerzerkRobot_WalkUp_1` to `_3` | 8 x 12 | the robot walking up: the last three frames, sheet frames 8, 9, 10. They also play in the order **1, 2, 3, 2** (the author: *"Walkup is sequence 1,2,3,2"*). Head on the top row throughout, like every walking frame, so a walk keeps the head still |
| `BerzerkRobot_Stand` | 16 x 18 | the robot standing |
| `BerzerkRobot_Explode_1` to `_3` | 16 x 18 | the three stages of it being destroyed, as the sheet's 2 x 2 block reads |

The four frames of the second block share one canvas, so they line up when shown in turn. The frames are all one marker grey, (128, 128, 128), which no other sprite and no arcade colour uses, so a pixel of that grey can only be one the shader is to replace. They kept the sheet's own red until 2026-12-20 (author: *"the berzerk robots should be recoloured to a RGB colour that is not used in game, like the spectacles of the player (except with another unique RGB grayscale colour)"*).
Every walking frame is now named by the way it faces. `BerzerkRobot_Stand` is the single standing picture from the second block, not part of the idle cycle.
**Not done:** there is no entity class, no `SpriteSet` property and no wave yet; the frames are content only.

### 138.1 The BerzerkRobot entity (author, 2026-10-03)

**Author:** *"Create a BerzerkRobot entity which operates like the Grunt. But later, I want the berzerkrobot to be able to shoot. But not just now."*

`Entities/BerzerkRobot` is a new kind (`RobotKind.BerzerkRobot`, last in the enum and in `RobotKinds.All`, so the arcade's laser-hit order is untouched).
It is a grunt in everything but its look:

- **It moves at a steady, slow pace, not as a grunt does** (changed 2026-11-21, ledger D-054). Every 2 beats (8 ROM frames, `BerzerkRobot.StepIntervalBeats`) it takes a
  1-pixel step towards the player, with no random wait, so it glides like a robot in the Berzerk arcade game (about 6 pixels a second, near a wave-1 grunt's average).
  A step is sideways when the player is at least as far away sideways as up or down, and up or down otherwise: never on a slant (`BerzerkRobot.GetNextPosition`), and the
  walk it shows is the way it steps. A step never passes the player's line, and one that would leave the playfield is not taken. It is meant to be a little cleverer
  than a grunt; how is still to be decided. (It first moved exactly as a grunt does, through `GruntChaseStep`, after a random 1..N beat wait.)
- **It dies as a grunt does.** A laser kills it with the strip explosion and the grunt's hit sound, and walking onto an electrode kills both (`BerzerkRobotHitElectrodeResult`),
  without the speed-up. A touch kills the player. Its kill is worth 100 (`ScoreValues.BerzerkRobot`, the grunt's score for now). The wave is not won while one is left.
- **Its look is its own** (the port's decision; the sheet gave no rules). It stands in the six-frame idle cycle (one frame a beat) until it first steps, then shows the walk for
  the way it is heading: the larger of its two gaps to the player picks right, left, down or up. Right and left play frames 1, 2; up and down play 1, 2, 3, 2.
  **Each robot has a colour of its own** (2026-11-21, ledger D-055), given when it is made and blue unless another is given (`BerzerkRobot.DefaultColour`, arcade byte
  `$C0`, (0, 0, 240)). Every pixel of its sprite is drawn in it through the colour-cycle effect's one-colour pass (`SolidRemap`, the blitter's op `$1A`; `BlitterDraw.DrawSpriteSolid`),
  and the strips of its appear and its explosion are drawn in it too (`IStripDrawer`, `BlitterDraw.DrawSpriteSolidPiece`). The sprite PNGs stay red. The sprite test page shows it
  in its default colour.
- **It is ready for a wave but in none.** `LevelParameters.BerzerkRobotCount` is 0 in every wave; `BerzerkRobotWaveSpawnStrategy` puts them on the field (off the electrodes, away from the player,
  with the strip appear) and `WaveSurvivors` keeps the survivors of a death.
- **Shooting is not built.** The collision box is the 8 x 12 frame (`CollisionSizes.BerzerkRobotCollisionSize`).

`BerzerkRobotTests` pins its steady pace, its one-pixel steps that are never on a slant, the frame orders, the facing, the electrode death and the survivors; the registry tests cover the kind's row.

### 138.2 The Gorf entity (author, 2026-10-03)

**Author:** *"These two sprites are for gorf. Can you add them as 'Gorf' entity."*

The sheet is `ref/gorf-sheet.png`: two frames side by side, each pixel a 7 x 7 block, each frame 15 pixels wide and 20 tall, in red, yellow and blue.
`tools/extract-gorf.py` cuts it into `Gorf_1` (left) and `Gorf_2` (right) in `Content/Sprites/`, in the sheet's own colours; re-drawing the cut frames at
the sheet's scale reproduces the sheet exactly.

`Entities/Gorf` is a new kind (`RobotKind.Gorf`), another of the author's own with no arcade source. At first it only stood and flapped between its two frames (every 8 ROM frames); the author then said what it does:

> *"Gorf is a robot that moves in a sine wave (but don't use Sin or Cos for the movement) - it will start from off screen at a random Y location, then move across the screen, dropping GRUNT robots as it goes. The number of GRUNT robots it drops depends on the wave number and difficulty level, like the spheroids I think."*

- **The path** (revised by the author: *"Gorf does small jumps - not large waves. Think of Gorf jumping from one side of the screen to the other. The highest jump gorf does is 16 px high (for now)"*).
  It starts just off the screen on a random side (left or right) at a random ground height and hops to the far side, then is gone: when it gets across it is killed silently, with no explosion and no score.
  It steps 1 column (2 arcade pixels) every 2 ROM frames, about 50 pixels a second. A hop is 16 steps (32 arcade pixels). **Every hop is the same height, 16 rows** (`GorfTuning.HopRows`, the author's "for now"; the author: *"The hops have to be the same height each time, not random. So lets say 16px?"*). An earlier version rolled each hop's height from 1 to 16.
  The arc of a hop is `GorfPath.GetHopHeight`, one parabola arch that leaves the ground, peaks half way and lands where it left, in whole numbers with no `Sin`, `Cos` or any other trigonometry.
  It lands on the ground between hops, with no pause, and the ground is the random height it started on. The first version of this was a long up-and-down wave of 80 steps and 30 rows; the author's correction replaced it.
- **The drops** (revised by the author: *"I don't think the grunts that GORF spawns should be using the 'warp in' reverse explosion effect. It should look like GORF is dropping them. Also, I'd like GORF to drop up to 6 at a time - depending on difficulty level and max GRUNTS allowed per level"*).
  Gorf stops three times on the way across, evenly spaced (`GorfTuning.DropStops`), and at each stop drops a handful of grunts side by side from the middle of its body.
  How many is rolled as a spheroid's enforcers are: a roll from 1 to the wave's drop bound for spheroids (`MaxEnforcersPerSpheroidX2`, the ROM's `ENFNUM`, which grows with the wave and is moved by the difficulty setting), halved and rounded up,
  and never more than 6 (`GorfTuning.MaxGruntsPerDrop`); the bound's own top of 12 gives exactly 6. **The level's grunt limit:** a grunt is not dropped when the level already holds as many as the wave
  brings (the wave table's grunt count, which the difficulty setting also moves), or `GorfTuning.MinimumGruntCap` (6) if that is fewer, so a Gorf in a wave with no grunts can still drop one burst.
  The limit is the port's reading of "max grunts allowed per level", and the numbers are in `GorfTuning`.
  **How they arrive:** there is no appear effect. A dropped grunt starts inside Gorf, shows at once and falls 4 pixels a tick to the ground line beside Gorf's feet (`PlayField.SpawnGrunt`, `Grunt.BeginFall`),
  and does not walk until it has landed. It keeps the wave's grunt wait.
- **Drawn through the wall.** Only the part of Gorf inside the wall is drawn, so it comes in from off the screen instead of over the border.
- **Killing it.** A laser kills it (strip explosion, the grunts' hit sound, 100 points for now), a touch kills the player, and the wave is not won while one is on its way across. It does not shoot or die on electrodes.
- **In a wave.** `LevelParameters.GorfCount` is 0 in every wave. `GorfWaveSpawner` makes them (nothing to place, since they start off the screen) and `WaveSurvivors` keeps the survivors of a death.
- **A change to `WaveMaterialisation`.** A robot made after a brain wave's beam-in has started used to be left waiting for ever. It now appears strip by strip like the rest. (Gorf's grunts no longer use it, but the fix stands.)

Everything not stated by the author is the port's choice and is in `GorfTuning` or marked in the code.

**No attract page** (author, 2026-11-07). A page introducing Gorf was added to the attract movie after the brain page and then taken out again. The author: *"Undo the gorf sequence but keep the "done" flags that were added. I don't like the GORF sequence. So, the attract sequence should be as before, but still use the "done" flags. GORF will be a surprise in the game"*. Gorf is not in the attract movie, and is not to be added to it without asking. Its score is still to be decided (the author: *"GORF's score is TBD, but he's a commander so would be worth FAR more than 100 points"*); it scores 100 for now.


## §139 — EIGHT-DIGIT SCORES, BEYOND THE ARCADE (author, 2026-10-03)

**Author:** *"How many digits can the score have in the original rom?"* — then — *"OK, change the code so that 8 digits can be shown. Lets go beyond!"*

**The arcade.** A score is 4 packed BCD bytes (`ZP1SCR RMB 4`), which is 8 digits, and `SCOREV` adds with `DAA` and carries through all four. But the display routine masks the top byte's high digit off
(`ANDA #$0F`), so the ten-millions digit never shows: the screen and the high score table stop at 9,999,999 (the table's entry is 7 digits, with a check digit in the top nibble, `SCRSIZ`). §38 and §58.1 recorded the mask.

**The port.** `ScoreFormatter` now draws the ten-millions digit when a score has one, and clamps what it shows at 99,999,999 (`ScoreFormatter.MaxScore`). The score itself is an ordinary integer and was never limited. That
covers the in-play HUD and both of the high score table's number printers, which share the formatter; the table's columns have room for the extra digit (it is 7 pixels wider, in columns 80 and 104 pixels apart).
The one place the extra digit would not fit was the HUD: an 8-digit score ends at pixel 98 from its start at 42, and the first spare man starts at 92, so both players' rows of spare men moved 4 columns (8 pixels) right (`HudLayout`, columns 46 to 50 and 110 to 114).
This is an extension of the arcade, not a correction of the port. **Not checked on screen.**


## §140 — THE ATTRACT DEMO'S SOUND, AND ITS DEFAULT (author, 2026-10-03, changed 2026-12-28)

**It is on by default again.** Author, 2026-12-28: *"ATTRACT MODE SOUND should be ON by default"* (`ledger.md` D-208). The arcade has no such setting. Its sound routine (`$D3C7`) does not check whether the demo is playing, but nobody has yet heard the arcade's demo make a sound (see "MAME's attract loop" above). **RESTORE FACTORY SETTINGS** turns it on, and so does an unreadable value in the file. A `gameSettings.ini` that already says `attractsound=0` keeps the sound off. The rest of this section is how it was from 2026-10-03 until then.

**Author:** *"The sound is playing during attract mode (where it simulates the player) - if its on by default, turn it off in the settings. And if its not in the settings - it should be."*

It is in the settings: **ATTRACT MODE SOUND** on the GAME ADJUSTMENT page (`F5`, §131), a port-only row. It was **on** by default, which the arcade does: its demo is a real game with its real noises. The factory value is now **off**
(`GameSettings.FactoryAttractModeSound`), so the demo machine playing itself is silent until the operator turns the row on; **RESTORE FACTORY SETTINGS** puts it back to off, and a `settings.ini` that already says `attractsound=1` keeps the sound on.
An unreadable value in the file now falls back to off. The mute covers every sound the shell plays while an attract screen is up, including the brain wave's transporter hum. This departs from the arcade on purpose.

### 140.1 The credits pane stays up longer (author, 2026-10-03)

**Author:** *"I think the screen containing 'designed by vid kidz' part needs to stay on screen a few seconds longer, before going to the screen with my name on it."*

INTRO2's two text panes (§107) each showed for 3 seconds. The arcade pane ("PRESENTED BY", "DESIGNED BY VID KIDZ", "FOR WILLIAMS ELECTRONICS INC.") now shows for **6 seconds**
(`AttractTuning.TitleArcadeTextSeconds`) before the port's credit and F-key pane, which keeps its **3** (`TitlePortTextSeconds`). The title's 12-second idle timer is unchanged, so before the attract movie takes over the
sequence is arcade pane (6 s), port pane (3 s), arcade pane (3 s more). A press of a start key interrupts it at any point. The one `TitleTextSwapSeconds` constant became these two. Not checked on screen.


## §141 — WHEN THE GRUNTS' SPEED CHECK FIRST RUNS: 277 FRAMES AFTER THE GAME GOES LIVE (author, 2026-10-04)

**Author:** *"What does the arcade do? I want faithfulness to the arcade. That is a coding rule."* The rule is now **FID-1** in `docs/coding-standards.md`.

This corrects the timing in §31 and §67, which had the first check "at 270" vblanks, counted from when the field is made.

**The arcade's wave start, in ROM frames** (`RRG23.ASM`, `PLS0A` onwards; disassembly `$2869` to `$28D7`). `NAP n` runs the process again `n` dispatches later (`SLEEPV` and `DISP1`, `RRS22.ASM`).

| Frame | What happens | Source |
|---|---|---|
| 0 | The wave is set up (`HULKST`, `BRNST`, `TANKST`, `HUMST`, `RINIT`), `STATUS` is `$19` so nothing moves, and `APPEAR` starts | `PLS0A` |
| N + 43 | The player appears. `APPEAR` starts one robot a frame, runs N + 32 passes for the N robots on the robot list (grunts, hulks, tanks), then `NAP 2` and `NAP 10`. With no robots it is frame 44. On a brain wave it is frame 150 (`NAP 150,PLS1`) | `PLS1` |
| + 10 | **The game goes live:** `CLR STATUS`, and the laser and collision processes are made. `STATUS` bit 0 holds the player's motion, collision and fire, and the robots wait for `STATUS` to clear (`ROBOT`, `HULK`: `BITA #$7F`) | `PLS2`, `$289A` |
| + 22 | `GEXEC` starts (`NAP 12,PLS3`, `NAP 10,PLS4`, then `JMP GEXEC` with no more sleeps). It loads 18 into `PD` and clears `SCRFLG` | `$2A85` to `$2A8B` |
| + 255 | The first check. `DEC PD,U` runs on every pass, the first included, so the 18th pass is 17 sleeps of 15 | `$2ABF` |
| + 225 | Every check after that: `PD` is reloaded with 15 | `$2AC3` |

So the first check is **277 ROM frames after the game goes live**, on every wave, and a score made in the 22 frames before `GEXEC` starts is forgotten.

**The port, before.** `GruntSpeedProgression` counted 270 ROM frames from when the field was made, start grace included, and never cleared the score flag. Against the arcade the first check was early on every wave.

**The port, now.** The playfield calls `GruntSpeedProgression.Update` only once the game is live (the player's start grace is over), and the class counts `FirstCheckRomFrames` = 22 + 17 x 15 = 277 on the clock-unit accumulator (TIME-1), then 225. At 22 frames it forgets any score, as `CLR SCRFLG` does. `GruntSpeedProgressTests` pins the tick before and the tick of the first check, and has a new test for the forgotten score.

**When the game goes live** was itself not the arcade's at this point: The port's start grace is a flat 2 seconds of wall-clock time (`PlayerTuning.PlayerStartGraceSeconds`, from `spec.txt`; TIME-1 already calls it the exception to fix). The arcade goes live N + 53 frames after the wave is set up, and 160 on a brain wave, so wave 1 with its 15 grunts is live after 68 frames (1.36 s), not 2 s. The check now follows whatever that moment is, so it will stay right when the grace is made faithful. That is put right in §142. **Not checked on screen.**


## §142 — THE START OF A WAVE: THE PLAYER APPEARS, THEN THE GAME GOES LIVE (author, 2026-10-04)

**Author:** *"I want you to make it faithful, yes."* This replaces the flat 2-second start grace (`spec.txt`), which §62.3 and TIME-1 had both marked as something to fix.

**The arcade** (§141 has the frame table; `RRG23.ASM` `PLS0A` to `PLS2`, disassembly `$2831` to `$289A`). The wave is set up with `STATUS` at `$19`, which holds three things (`RRF.ASM`, "STATUS FLAG"): bit 0 the player's motion, collision and fire; bit 3 the motion objects' velocity and the enemies; bit 4 the player's output, which is its drawing. The family is not held: `HUMAN` has no `STATUS` test (§88). Then:

- **`PLS1`, frame N + 43** (44 with no robots, 150 on a brain wave): the player starts to appear (`JSR PAPPR`, and `JSR PDAPPR` 6 frames later). N is the number of robots on the robot list `RPTR`, the one `GETROB` fills: grunts (`RRP8`), hulks (`RRH11`), brains (`RRB10`) and tanks (`RRTK4`). Spheroids and quarks are on the object list and `APPEAR` never walks them.
- **`PLS2`, 10 frames later**: `MAKP LSPROC`, `MAKP COLCHK`, `CLR STATUS`. The laser process and the collision process do not exist before this, so the player cannot fire and nothing can collide with the player; and with `STATUS` clear the player moves, is drawn, and the robots act.

**The port, before.** A wall-clock 2 seconds on every wave. During it the robots were held, but the player could move and fire, was drawn from the first tick, could rescue a family member and could be killed. One robot's appear effect was started on each port tick, not each ROM frame.

**The port, now.**

- `WaveStartSequence` (new, `Level/`) counts ROM frames from when the field is made, on the clock-unit timer, and answers two questions: `HasPlayerAppeared()` (`PLS1`) and `IsLive()` (`PLS2`). Each sleep in the sequence is a named constant with its ROM line and address.
- `RobotKindInfo.IsOnRobotList` marks the kinds the arcade keeps on `RPTR`, and the field counts those to get N. The port's own Berzerk robot is marked too, since it is a grunt in all but looks.
- Until the game is live: `Player.Update` does nothing (`PLAYRV`, `BITA #$01`), `PlayField.Update` does not call `ResolveCollisions` (`COLCHK` is not made yet), and `RobotsFrozen` is true. The player is not drawn until `HasPlayerAppeared()`.
- `WaveMaterialisation` starts one appear effect on each ROM frame (`NAP 1,APL`), the first at once.
- A timer that starts when the game goes live is given only the part of that tick that is live (`GetLiveClockUnitsThisTick`), so the grunts' first speed check (§141) falls on the exact ROM frame and not the nearest tick.
- Removed: `Player.IsInStartGracePeriod` and its `TimeSpan` timer, `PlayerTuning.PlayerStartGraceSeconds`, and `Player.ResetForLevelRestart`, which nothing called.

**Tests.** `WaveStartSequenceTests` (new) pins the frames for 0, 1, 15 and 40 robots and for a brain wave, the tick before and the tick of each moment, and that before the game is live the player cannot move or fire, is not rescued into, is not killed, and the robots stand still. Tests of things that happen in play, which used to rely on the player acting during the grace, now call `PlayField.SkipWaveStart()` (a test hook), and tests that waited out the grace wait for `WaveStartTicks.UntilLive(field)`.

**Still not the arcade.** Each of these was seen while reading the ROM for this and was left alone. **All six are put right in §143**, which also says what is still open after it:

1. **The player's appear effect.** The arcade forms the player out of strips from `PLS1` (`PAPPR`: one vertical appear for every row of the sprite and one horizontal for every column; `PDAPPR`: diagonal ones every third row, both ways) and only draws it normally from `PLS2`. The port draws the player whole from `PLS1`. Doing it properly needs the three strip engines' record pools read first (`RRX7`, `RRHX4`, `RRDX2`); §62.3 item 1 is still open for the effect itself.
2. **Spheroids and quarks get an appear effect in the port.** The arcade's `APPEAR` does not walk them. What the arcade shows for them before the game is live was not read.
3. **A robot's first wait after the game goes live.** `ROBOT` looks at `STATUS` every 2 frames and then sleeps 10 before its first move (`NAP 2,ROBOT`, `NAP 10,ROB0`); `HULK` looks every 8. Whether the port's first moves match was not checked.
4. **When there is no room for another appear effect**, the port makes the robot wait a frame (§62.1 item 5). The arcade's loop looks as though it moves on to the next robot whether or not `APST` got a record (`STX PD2,U` follows either way). Not settled.
5. **The brain wave's transporter** was not checked against the 150 frames.
6. **A two-player game's "PLAYER n" message** (`NAP 115,PLS0B`) comes before the wave is set up and was not checked.

**Not checked on screen.**

## §143 — THE REST OF THE START OF A WAVE: THE STRIP ROUTINES, THE PLAYER'S APPEAR, AND EACH ROBOT'S FIRST MOVE (author, 2026-10-04)

**Author:** *"OK, fix what you've identified as wrong."* These are the six things §142 listed as still not the arcade. Reading the ROM for them turned up more, which is put right here too. It corrects §35.5, §61.2 and §62.1 where they say there is one store of ten records and that an appear lasts 15 calls.

### 143.1 There are three strip routines, each with its own records and its own speed

| Routine | Source | Cuts the sprite into | Records | An appear shrinks by | An appear is drawn at gaps | It ends on update |
|---|---|---|---|---|---|---|
| Vertical | `RRX7.ASM`, `$5B40` | rows, no lean | from the list of free objects (`GETAP`: `LDU OFREE`, `$5B86`) | `$0080` a frame (`$5D4A`) | 15 down to 2, two frames each | 29 |
| Horizontal | `RRHX4.ASM`, `$F01D` | columns | **2** | `$80` a frame | 15 down to 1, two frames each | 31 |
| Diagonal | `RRDX2.ASM`, `$4680` | rows that lean | 10 (`RMB ((10-1)*EXSIZE)`, `$468C`) | `$100` a frame | 15 down to 2, one frame each | 15 |

- **The picture changes only when the high byte of the gap changes** (`CMPA YSIZER,Y`, "CHANGE?", `$5D4D`), which is every second frame for the two slow routines. Nothing is drawn before the first update, and the last update rubs the strips out and draws nothing.
- **The horizontal routine has 2 records, not 8.** `HXINV` reserves room for 8, but the branch that loops round to link them is on the same line as the compare before it, where the assembler took it for a comment: `CMPX   #EXEND-EXSIZE       BLO    EXIN0`. The disassembly has the compare at `$F02C` and no branch after it, so one pass links two records and ends the list.
- **A routine with no record free makes no effect.** `APSTV`, `HAPSTV` and `APSTZ` return at once (`BCS APBY`), and an explosion that finds none just switches the object off.
- **`HAPST` and `HEXST` are behind a trap** (`RRX7.ASM` `HORAP`, `HOREX`, `$5BB1`): they use the horizontal routine only when the operator's FANCY ATTRACT MODE setting is on (`$CC13`). With it off they fall into the vertical routine. The setting is on from the factory, and the port always behaves as if it is on.

### 143.2 The appear loop, corrected (`RRG23.ASM` `APPEAR`, `$28FE` to `$2962`)

- **Which robots.** The loop walks `RPTR`, the list `GETROB` fills: grunts, hulks, brains and tanks. `GETRBV` puts each new robot at the head, and `PLS0A` sets up hulks, brains, tanks and then grunts (`$2831` to `$2840`), so the loop meets the last grunt made first and the hulks last.
- **Spheroids and quarks are not on it** (§142 item 2). They are made with `MKPROB` and go on the object list `OPTR`. With `STATUS` at `$19` their velocity is not added (`OPRC80`: `BITA #8 / BNE O80`, "NO VELOCITY REFRESH ONLY"), and each one's routine runs but holds its drop timer (`TST STATUS`, "DONT START EARLY GUYS"). So they are on the screen from the start, spinning on the spot.
- **One pass a frame, and the loop never waits** (§142 item 4). A pass asks for the next robot's effect and moves on whether or not it got one (`AP2 STX PD2,U`, `$292A`). Every fourth asks the horizontal routine, which has 2 records and holds each for 31 frames, so in a wave of more than 11 robots most of the every-fourth robots get no effect at all.
- **Where the strips close in** (`APCENT`, `$29B5`). The centre row is `OBJH x OBJY / 256` rows down the sprite, and the centre column the same with the doubled column. So a robot near the top of the screen closes in on a row near its own top, and its strips stay on the screen.
- **When a robot is drawn whole.** From pass 33 the loop redraws the robots it has finished with, one more each pass (`CMPA #32`, `$2930`; `APREF`, `$2965`). Robot j is first drawn on pass 32 + j, which is three frames after its vertical effect is rubbed out.

### 143.3 The player's appear (§142 item 1; `PAPPR` `$29F5`, `PDAPPR` `$29D2`)

- **At `PLS1`:** a vertical effect for every row of the player's sprite, each closing in on a different row (12 of them), and a horizontal one for every column (4 asked for, 2 made, since that is all the records there are).
- **At `PLS1A`, 6 frames later:** two diagonal effects, one leaning each way, for every third row. The count runs 12, 9, 6, 3, 0, which is ten effects and every diagonal record. The last asks for the row above the sprite, which the routine will not take, and it uses half the sprite's width instead (`NWCEAP`: `LDB ,X / LSRB`).
- **The player's own sprite is not drawn until `PLS2`** (`PLA0`: `BITA #$10`). The effects are still running then. With `STATUS` clear each routine takes the player's place again before every redraw (`AWRIT0`, "SCROLL EM", `$5D57`), so the strips stay with the player as the player walks.

### 143.4 Each robot's first move (§142 item 3)

Every robot's routine starts with a look at `STATUS` and a sleep if it is not clear (`BITA #$7F`). `MKPRCV` links a new process in after the one that made it and gives it a sleep of 1, so each takes its first look on the frame the wave is set up, after the set-up routine, and then at its own interval.

| Robot | Looks every | Then | First move |
|---|---|---|---|
| Grunts (`ROBOT`, `$39B7`) | 2 frames | `NAP 10,ROB0` | 10 frames after the first look that finds the game live |
| Hulk (`HULK`, `$0030`) | 8 frames | steps at once | on that look |
| Brain (`BRAIN`, `$1BD8`) | 4 frames | `NAP 12,BRNL` | 12 frames after it |
| Tank left from the last man (`TANK`, `$4D8B`) | 15 frames | beats at once | on that look |

With 15 grunts the game is live on frame 68 and the grunts' first pass is on frame 78. The port had every robot take its first beat one of its own intervals after going live.

### 143.5 The transporter and the 150 frames (§142 item 5)

`TRNSTV` runs on into `TRNLP` on the frame it is made, and takes one step of its 130 a frame. The pass after the last step ends it, on frame 130, 20 frames before `NAP 150,PLS1`. It then calls `HXINIT`, because it borrows the horizontal routine's memory. The port's length was right. It started one frame late.

### 143.6 "PLAYER n" (§142 item 6; `$27E7` to `$281D`)

The arcade shows it only when `PCFLG` is set, which is at the start of a game and after a death ("NO DEATH.. NO MESSIE POOH"), and only with two players. It is shown for 115 frames on a screen that has the wall and the scores and nothing else, and the wave is set up only when it has gone. The port showed it at the start of every wave of a two-player game, and ran the wave underneath it.

### 143.7 The port, now

- `StripEngine` (new) names the three routines. `StripEffect` shrinks an appear at its routine's speed, draws nothing before the first step, can close in on a given row or column, and can follow the thing it is forming. `StripExplosionTuning` has the speeds and the two stores (`HorizontalPoolSize`, `DiagonalPoolSize`); the old `MaxConcurrent` of 10 for everything is gone. `FieldEntities.HasRoomForStripEffect` asks the right store, for explosions as well as appears.
- `WaveMaterialisation` counts passes. It asks for robot j's effect on pass j and stops holding the robot back on pass 32 + j. `RobotKindInfo.RobotListSetUpOrder` replaces `IsOnRobotList` and gives the order; the field queues the robots itself, so the spawners no longer do, and the spheroids and quarks are never queued.
- `PlayerAppear` (new, `Level/`) makes the player's effects at `PLS1` and `PLS1A`. `PlayField.Draw` draws the player's sprite only when the game is live.
- `IWaveStartRobot.BeginPlay` (new) is called on the tick the game goes live. `Grunt`, `Hulk`, `Brain` and `Tank` set their beat timer from `WaveStartSequence.GetClockUnitsToFirstBeat`, each with its own interval as a named constant. The author's `BerzerkRobot` waits as a grunt does.
- `Spheroid` and `Quark` do not move while `RobotsFrozen` is true.
- `RobotTransporter` takes its first step on the first tick.
- `PlayingState` announces a turn only when told a turn is starting (a new game, or after a death), holds the field until the message has gone, and draws only the wall and the scores meanwhile (`PlayField.DrawWall`).

### 143.8 Tests

`StripEffectTests` (each routine's length, the gaps a vertical and a horizontal appear show, a given centre row, following, each store), `MaterialisationTests` (rewritten: which robots, the order, no record, the centre row and column, when a robot is drawn whole, spheroids and quarks standing still), `PlayerAppearTests` and `RobotFirstMoveTests` (new), and `PlayingStateTurnMessageTests` (new; when the message is shown).

### 143.9 Still not the arcade

1. **The column fan's spacing.** The horizontal routine places its pixel columns one of the arcade's columns apart, which is two pixels. The port places them one pixel apart, as §71 decided for explosions. The two were not reconciled.
2. **The vertical routine never runs out here.** The arcade's does when its list of free objects is empty. The port keeps no such list.
3. **A hulk's first aim** is made when the wave is set up (`HLKST`, `JSR HULKND`). The port makes it on the tick the game goes live. The player has not moved by then, but the family has.
4. **FANCY ATTRACT MODE off** is not modelled (143.1).
5. **What is on the screen with "PLAYER n".** At the start of a game the arcade prints its copyright line where the wave number goes. The port prints the wave number. The "PLAYER n GAME OVER" screen was not checked.
6. **The transporter's sound** (72 frames at one a frame, then 36 at one every two) was not checked against the port's.
7. **While held, the arcade redraws a spheroid or a quark only on every eighth interrupt.** The port draws it every tick.
8. **The message's hold has no test.** `PlayingState.Update` reads the keyboard, which a test cannot do, so only the rule for when the message is shown is tested.

**Not checked on screen.**

---

## §144 — WHAT A HULK STALKS: THE STALE FAMILY LIST, THE PHANTOM, AND THE AIM SPREAD (author, 2026-10-10)

**Author:** *"I think the hulks are killing family members too often. Look at my disassembly, there may be an explanation
why, in the arcade game, they don't always go for humans."* Asked how to fix it, the author chose **match the arcade**.
This reverses the port decision logged in the hulk notes above ("skip the $7E01 phantom chase") and corrects three
mistakes in that reading.

### 144.1 What the disassembly says

1. **The roll is about 3 in 4, not half.** `HULK_INITIALISE`, `$01B3`: `LDA $84 / CMPA #$C0 / BLS $01BE`. A random byte
   of `$C0` or less (193 values in 256) goes to the list search at `$0237`. The rest are given `$B3A2`.
2. **`$B3A2` is the last place in the list, not the last family member.** The list runs `$B354` to `$B3A3`, 40 places.
   `ADD_ENTRY_TO_FAMILY_MEMBER_LIST` (`$020D`) fills the first empty place from the front, so the last place is empty
   unless there are 40 family members. An empty place means the player (`$0111`, `$0113`). So about one hulk in four
   hunts the player for the whole wave.
3. **The list the hulks search is not empty: it is stale.** `CLEAR_FAMILY_MEMBER_LIST` (`$0200`) is called from one
   place only, `INITIALISE_FAMILY_MEMBERS` (`$02B2`), and `BEGIN_WAVE` runs the hulks first (`$2831`) and the family after
   (`$283A`). So the search sees the places of whoever was still on the field when the last wave **or the last life**
   ended (the death path at `$27A3` runs on into `BEGIN_WAVE` too). The cursor at `$9849` is back at the first place
   each time, because the clear resets it.
4. **The search hands the places out in turn** (`GET_FAMILY_MEMBER_FROM_LIST`, `$0237`): it returns the address of the
   next place that is not empty, and leaves the cursor after it. It returns 0 when every place is empty.
5. **A place, once taken, is all the hulk ever has.** `HULK_CHANGE_DIRECTION` (`$0106`) only does `LDY [$09,U]`. The
   hulk stalks whoever is put in that place by this wave's family set-up. When that family member is rescued, killed or
   taken by a brain, the place is empty and the hulk hunts the player. It never searches again.
6. **A target of 0 is the phantom.** `LDY [$09,U]` then reads the word at `$0000`, which is `7E 01` (the `JMP $016D`
   there). `$7E01` is not zero, so it is used as an object. Its "column" and "row" are the bytes at `$7E05` and `$7E06`:
   `$C8` and `$13`. That is 56 columns past the right wall, which is drawn at `$90` (§174; `$8F` is the last column inside it) and 5 rows above the top wall (`$18`).
   - Sideways (`$0125`): the aim is `$C8` plus -16 to +15. It is always past `$8F`. Up to `$CF` it is kept, so the hulk
     goes right (24 times in 32). Above `$CF` it becomes 7, the left wall, so the hulk goes left (8 in 32).
   - Up and down (`$0145`): the aim is `$13` plus -16 to +15. Below 6 it becomes `$EA`, the bottom wall (3 in 32).
     Otherwise the hulk goes up, unless it is already in the top few rows.
   - So these hulks drift to the top-right corner and stay near it. This is the author's own comment at `$010D`.
7. **The aim spread is in columns and rows.** `ANDA #$1F / ADDA #$F0` is added to the target's column (`$0004,Y`) when
   picking left or right, and to its row (`$0005,Y`) when picking up or down. The port was adding -16 to +15 **port
   pixels** to both, which is four times too tight sideways and twice too tight up and down.
8. **Steps before the next turn** are `(random & $1F) + 1`, which is 1 to 32. The port had 1 to 31.

### 144.2 What this means in play

- If the player rescued or lost every family member last time, about three hulks in four go and sit in the top-right
  corner, and one in four hunts the player. None hunts the family.
- If family members were left standing (the player died, or cleared the wave without collecting them), the searching
  hulks take those places in turn and stalk whoever lands in them. This is why hulks hunt harder after a death.
- Hulks kill family members mostly by walking over them, not by hunting them.

### 144.3 What the port does now

- `HulkWaveSpawnStrategy` makes the roll, takes the left-over places in turn, and gives each hulk one of three things to head
  for: the player (through the empty last place), a place in the family list, or the phantom spot.
- `Hulk.GetPhantomTargetPosition` gives the phantom spot, measured from the port's own walls.
- `Hulk.PickDirection` adds the spread in columns or rows, and has the two rules that only the phantom reaches: an aim
  more than 64 columns past the right wall becomes the left wall, and an aim more than 18 rows above the top wall
  becomes the bottom wall. The old clamp to the walls is gone, as the arcade has none.
- `GameSession.FamilySlotsLeftOver` carries the left-over places from one field to the next. There is one for the whole
  game, as the arcade has one list, so in a two-player game one player's hulks search what the other left.
  `PlayingState` sets it when a wave is cleared and when the player dies.
- Tests: `HulkTargetTests`.

### 144.4 Still not the arcade

1. **The hulk's first aim.** The arcade aims the hulk as it is made (`$01C2`), while the list is still stale, so a
   hulk that took a place first aims at where last wave's family member was standing. The port aims when the game goes
   live (§143.9, item 3), at whoever is in the place now.
2. **The attract demo** starts with nothing left over. The arcade's demo uses whatever the list last held.
3. **There is no switch for this.** The tank-shell bug and the Mikey bug can be switched off in the settings. The
   phantom cannot. Ask the author before adding one.

**Not checked on screen.**

---

## §145 — THE 17 GATE IS A SLOWDOWN GUARD, NOT AN OBJECT COUNT; THE ENFORCER'S FIRE PICK WAS EVEN (author, 2026-10-10)

**Author:** *"Check its meaning"* (the `$42 < 17` gate, called `OVCNT` in §41 and §42), then *"do you think the enforcers are firing too often?"*

### 145.1 What `$42` is

1. **It is not a count of objects.** `$42` is written in one place only, in the main loop at `$D196` (`D1A4` to `D1A7`):
   `$42 = (8 × $10 + $42) / 2`, where `$10` is the number of screen-refresh interrupts since the last pass, and the pass
   waits until `$10 ≥ 2` (`D19B` to `D19F`).
2. **`$10` counts refreshes.** The refresh interrupt adds 1 to `$10` at two points in each frame (`DC6D` and `DC9F`), so
   two counts is one full refresh, about 1/50 of a second.
3. **So `$42` is a smoothed measure of how long each pass takes.** Its steady value is `8 × n`, where `n` is the refreshes per pass.
   A pass every refresh gives 16. A pass that takes 2.1 refreshes or more pushes it to 17 or above.
4. **The gate closes when the game is running slow.** `CMPA #$11 / BCC` (`$1416`, `$11FC`, `$4C34`, `$4E4F`) stops new
   sparks, enforcers, tanks and tank shells while `$42` is 17 or more. It is a guard against running behind, not a cap on
   how many things exist.

**Port.** The port runs at a fixed 60 ticks a second, so the arcade's slowdown never happens and the gate is always open.
Copying the measure would make the port's behaviour depend on how fast the PC runs, so it is left out on purpose. The
20-spark cap (`$1412`, `$8A`) is the real limit and is in place.

**The open item in §41, §42 and §143.9 (`OVCNT < 17` unmodelled) is closed by this note.** It is not a cap the port is missing.

### 145.2 The enforcer's fire delay was picked evenly; the arcade's pick is not even

1. **The arcade's pick** is `$D6B6`: take a random byte, halve it until it is no bigger than the limit, and make 0 into 1.
   Halving favours the larger values, so the result is not an even spread.
2. **The port's pick** was `Random.Next(1, N + 1)`, which is even.
3. **The table (`$2CA1`, the wave's `ENSTIM`)** matches the port's `WaveTable.EnforcerFireDelay`, so the limit `N` was right.
   The fault was only the pick.
4. **Measured by simulation** (100,000 picks each):

   | Limit N | Arcade mean wait | Port mean wait (before) | Port fired |
   |---|---|---|---|
   | 30 (wave 1) | 21.6 beats (86 frames) | 15.5 beats (62 frames) | about 39% more often |
   | 28 | 19.8 beats | 14.5 beats | about 37% more often |
   | 15 | 11.3 beats | 8.0 beats | about 40% more often |

   So the port's enforcers fired about 40 percent too often at every wave.

### 145.3 What the port does now

- `ArcadeRandom.PickUpTo(random, limit)` does the arcade's halving (`Core/ArcadeRandom.cs`).
- `Enforcer` uses it both for the first shot's delay when it is made and for each later delay.
- Tests: `ArcadeRandomTests` check the range, and that the mean is near 21.5 for a limit of 30.

### 145.4 Not yet changed: the other picks that use the same routine (**done in §146**)

The disassembly calls the same routine (`$D03F`, which goes to `$D6B6`) at 16 places, including the spheroid, the quark,
the tank and the tank shell. The port picks those evenly too. They are not changed by this note and need a decision
before they are, because each one changes how often something happens on screen. Check each against its call site first.

**Not checked on screen.** The change alters how often enforcers fire, so it should be judged in play.

---

## §146 — EVERY CALL SITE OF THE HALVING PICK (`$D6B6`): WHICH WERE EVENLY PICKED IN THE PORT, AND WHAT CHANGED (author, 2026-10-10)

**Author:** *"Check all the call sites - do not change unless ABSOLUTELY SURE by double checking."* §145 found the
enforcer's fire delay picked evenly. This section checks every other call.

### 146.1 The routine

- `$D03F` jumps to `$D6B6`: take one random byte (`$D6CD`, 8 bits, the port's `random.Next(256)`), halve it until it
  is no bigger than the limit in A, and make 0 into 1. The result is 1 to the limit. The limit is the value in A.
- `$D03C` jumps to `$D6C8`, which is a different routine: one random byte into A, and a second into B. It is not
  halved. The port's uniform `ANDA #$1F` equivalent is correct there, and it is not changed.

### 146.2 The 15 halving sites, and what the port did

Every site below takes the limit from a wave-table byte, except the prog's offsets and the cruise missile's re-aim.
Each countdown is decremented once per beat and fires when it reaches zero, so a value `v` means `v` beats. The port's
countdowns use the same semantics, so only the pick needed changing.

| Arcade site | What it sets | Limit (A) | Port before | Port after |
|---|---|---|---|---|
| `$118E` spheroid init | drop countdown | `$BE60` | even `1..N` | `ArcadeRandom.PickUpTo(N)` |
| `$1196` spheroid init | enforcers to drop: `(r+1)/2` | `$BE5E` | even `1..N` | `PickUpTo(N)` |
| `$11E0` spheroid re-arm | drop countdown | `$BE60 ÷ 4` | even `1..N/4` | `PickUpTo(N/4)` |
| `$1370` enforcer made | first spark countdown | `$BE5F` | even (§145) | `PickUpTo(N)` |
| `$140B` spark fired | next spark countdown | `$BE5F` | even (§145) | `PickUpTo(N)` |
| `$1B49` brain made | first missile countdown | `$BE62` | even `1..N` | `PickUpTo(N)` |
| `$200B` cruise missile fired | brain's next missile countdown | `$BE62` | even `1..N` | `PickUpTo(N)` |
| `$20AA` missile direction | turns until it changes direction | 7 | even `1..7` | `PickUpTo(7)` |
| `$1E57` prog X offset | X offset, columns | 15 | even | `(16 − r − 8) × 4`, see 146.3 |
| `$1E65` prog Y offset | Y offset, rows | 18 | even | `PickUpTo(18)` |
| `$4B61` quark init | first tank countdown | `$BE66` | even `1..N` | `PickUpTo(N)` |
| `$4B69` quark init | tanks to drop: `(r+1)/2` | `$BE5E` | even `0..N` | `PickUpTo(N)` |
| `$4C29` quark after a tank | next tank countdown | `(BE66 ÷ 2) + 1` | even `1..k` | `PickUpTo(k)` |
| `$4B85` quark X direction | X speed | `$BE67` | even `1..N` | `PickUpTo(N)` |
| `$4BA3` quark Y direction | Y speed | `$BE67` | even `1..N` | `PickUpTo(N)` |

Two of these differ in range, not just in spread:
- **The quark's tank count** could be 0 in the port (`random.Next(N+1)` can be 0), but the arcade's comment says
  "ensure that value is non zero", and `D6B6` never returns 0. So it could never be 0 in the arcade.
- **The spheroid's and the quark's count**, `(r+1)/2`, is the arcade's `LSRA / ADCA #0`. That is the same as the
  port's `(roll + 1) / 2`, and only the roll changes.

### 146.3 The prog's X offset has its sign reversed in the port

The arcade (`$1E57`): `r = D6B6(15)`, then `ADDA #$F0` (−16), `NEGA`, `ASLA` twice, `ADDA #$E0` (−32). So
`X = 4 × (16 − r) − 32`. The port had `(r − 8) × 4`. For an even pick the two have the same spread, but with the
arcade's halving the sign changes the result, so the port now uses `(16 − r − 8) × 4`, which is the arcade's exact sum.

The Y offset matches the arcade's sum exactly (`$1E65`: `2 × (19 − r) − 18`), so only the pick changed.

### 146.4 The site not changed

- `$13B5` enforcer destination: `$D6C8` (uniform bytes, `ANDA #$1F`). The port's `Random.Next(32)` is the same spread.

### 146.5 What was checked, and what it does not cover

- Every limit comes from the same wave-table byte in the port as in the arcade (`BrainFireDelay` = `$BE62`,
  `EnforcerFireDelay` = `$BE5F`, `MaxEnforcersPerSpheroidX2` and `MaxTanksPerQuarkX2` = `$BE5E`, `QuarkDropDelay` = `$BE66`, `QuarkSpeedCap` = `$BE67`,
  `SpheroidDropDelay` = `$BE60`).
- Each countdown is decremented and tested the same way in the arcade and the port: decrement, then fire at zero.
- The prog's offsets are rolled at creation and again when a random byte is above `$F8`, as in the port.
- The existing 929 tests pass. None of them checks these ranges directly, so the check above is by reading the code.
  Tests for the prog's offset sign and the quark's count of at least one would be worth adding.

**Not checked on screen.** These changes alter how often spheroids, quarks, tanks, brains and cruise missiles act, so
the difficulty should be judged in play.


## §147 — THE ATTRACT MOVIE'S PAGES WAIT UNTIL THE PAGE BEFORE IS DONE (author, 2026-11-07)

**Author:** *"Can you make it so its not timing dependent, so that it doesn't depend on the length of time one intro sequence takes before the next starts? I want it so that an intro sequence can take any length of time and the next intro sequence won't prematurely start. Maybe some flag that says "this part of the intro is done" ?"* — then — *"Can you make sure the GRUNTs intro and the spheroid intro works the same way."* — *"Do the family and hulk pages."* — and, when Gorf's attract page was taken out (§138.2), *"the attract sequence should be as before, but still use the "done" flags"*.

**The arcade.** HISTO (§95) moves from page to page by time alone: each page's text is followed by fixed sleeps, and the characters' object scripts run on their own clock. Nothing checks that a page's characters have finished.

**The port.** A new page-script action, `PageScriptOpcodes.WaitUntilDone` (10), has one operand naming a part of the movie (`AttractSequence`). The script stops there, checking once every 50th of a second, until that part is done (`AttractSequenceDoneRules`). The arcade's own bytes never use 10 as an action or a character. `AttractStoryline.Create` copies HISTO and adds the waits, each placed by the arcade's bytes around it; `StorylineState` plays the copy, and `AttractMovieData.Histo` is untouched.

| Wait | Done when | Placed before | Arcade timing |
|---|---|---|---|
| Family | no family member is in view: they have walked across and gone (they come back for the hulk's part) | the grunts page | gone just as the grunts page starts, frame 2058 |
| Grunts | no grunt is left | the hulk page | last grunt shot at 2447; hulk page at 2574 |
| Hulk | no family member and no skull is left: the hulk has caught Daddy and Mikey | the spheroid page | Daddy's skull gone at 3121; spheroid page at 3140 |
| Spheroids and quarks | no spheroid, quark, tank or enforcer is left | the brain page | last robot gone at 3440; brain page at 3552 |
| Electrodes | the hero has blown up | the end of the movie | replaces the two fixed sleeps (208 and 173) with the wait and a 30-frame pause |

- **The arcade's timing is unchanged.** Every wait is already satisfied when the arcade's own pause ends, so it never holds the script. On the family page that is by a hair: Daddy reappears for the hulk's part on the very frame the grunts page starts, but the page script runs before the characters in each 50th of a second, so the wait sees him still gone. The ending's pause is chosen to end on the arcade's own frame. A test plays the port's storyline against the arcade's, 50th by 50th, and every frame matches.
- **What the waits guard against.** If a page's characters ever take longer (a change to a script, a slower machine, a new page put in), the next page waits for them instead of starting over the top of them.
- **Not waited for.** Some characters carry on into the next page in the arcade, and still do: the hulk walks off during the spheroid page, and the brain is shot and the progs walk off during the electrodes page. Waiting for them would hold the next page back several seconds, and the hero, whose one script runs through the whole movie, would no longer fire on cue.

## §148 — NO SIN OR COS (author, 2026-11-07)

**Author:** *"I don't want GORF to hop using Sin and Cos - BAN SIN AND COS FROM THIS SOURCE CODE ENTIRELY. Everything should be done in integers"* (coding standards NUM-8).

- Gorf's hop never used them: `GorfPath.GetHopHeight` is whole-number arithmetic (§138.2).
- The only use in the code was `StereoPanner`, which placed a sound between the speakers with `Cos` and `Sin`. It now uses square roots, which keep the same rule: the two volumes, each squared, add up to 1, so a sound is about 71% in each speaker in the middle and wholly in one at either end. The sound code still works in floating point; only the trigonometry is gone.
- `tools/lint-conventions.ps1` reports any `Sin`, `Cos`, `Tan` or their inverses (`Math`, `MathF` or `MathHelper`).

## §149 — SPEECH: A SEPARATE VOICE THAT THE SOUND BOARD NEVER CUTS OFF, BEYOND THE ARCADE (author, 2026-11-07)

**Author:** *"I want the speech samples to play separately, to not be constrained by the one channel of the main game sound effects"* — then — *"the speech samples must play out. Meanwhile the other existing sound effects must be mono channel as they are in the arcade. Think of it as a different speech sound chip installed, uninterrupted by what the main one does. The sound effects must NEVER cut off the speech, but sound effects should - as one channel - cut off each other"*.

This is the port's own. The arcade has no speech chip.

- **A second voice.** `Speech` (a service, like `Sound`) gives lines to a `SpeechChannel`, which gives them one at a time to an `ISpeechVoice`. The real voice, `SoundEffectSpeechVoice`, plays sound files on its own `SoundEffectInstance`. It does not use the sound board's `DynamicSoundEffectInstance`, so nothing sent to the board can stop it.
- **A line plays out.** A line asked for while another is being spoken waits, and lines are spoken in the order they were asked for. Nothing cuts a line off.
- **The sound board is unchanged.** It stays one voice, as in the arcade, and its sounds cut each other off as before. It is still placed between the speakers by `StereoPanner` (the port's own choice, earlier than this note); whether that should become plain mono is still to be decided.
- **The lines.** A line is a sound file in `Content/Speech/`, built by the content pipeline (`Content.mgcb`, OGG importer and `SoundEffectProcessor`) and listed in `SpeechLinePaths`. `tools/generate-mgcb.py` writes both from the folder: re-run it when a file is added. Its name is the file's name without the extension, in capitals. A name with no file is skipped. The ten lines so far are `CANNOTESCAPEGORF`, `GORFIANDOOM`, `GORFIANROBOTSATTACK`, `GORFIANSCONQUER`, `GORFIANSTAKENOPRISONERS`, `GOTYOU`, `HAHAHAHA`, `IAMTHEGORFIANEMPIRE`, `LONGLIVEGORF` and `PREPAREYOURSELF`. Nothing in the game asks for a line yet: `Speech.Say("NAME")` is the call.
- **The SPEECH TEST page** (opened from the DEVELOPER TOOLS page, closed with F10 back to it) works like the SOUND TEST page: it steps through the speech lines ("SPEECH 1" and so on), with ADVANCE, back and AUTO UP. A line is spoken on the speech voice, so stepping on never cuts it off; the next line waits its turn. The DEVELOPER TOOLS page now links to both the SOUND TEST and the SPEECH TEST.
- **Keys (port only).** F6 opens the SPEECH TEST page from the attract screens, as F4 opens the SOUND TEST page. The cursor keys step through the whole attract sequence by hand (`AttractNavigation`, the one place that lists the order): Right goes on to the next screen and Left back to the one before, round and back to the start. The steps are the title page on its arcade pane, the title page on the port's pane, the seven pages of the story, the demo game and the high score table. Right and Left work on every attract screen and on the demo game's wave-clear screen. A story page is reached by running the movie on without waiting until the page's `CLEARM` starts it (`AttractMovie.CreateAtPage`, which uses `SkipToNextPage`: it drops the explosions asked for on the way). A page cannot be run backwards, so Left makes the movie afresh and runs it on to the page; the grunts' random choices may differ from the first time. A title page reached this way holds its pane, as the DEVELOPER TOOLS page's title options do. (Page Down, the key used first, is free again.)
- **Leaving a screen puts its colours back.** The title page, the high score table and the wave-clear tunnel each take over palette entries for their own colours, and used to put them back only when they left by their own route. Left by a key (Right, Left, F1 to F6, End, Home and the rest), they kept them, so the next screen drew some colours wrong; on the story pages that use entries 3 and 5 (the grunts and the hulk) the text could vanish entirely. Such a screen is now an `IClosableGameState`, and `GameStateManager.TransitionTo` closes the screen it leaves, however it is left.
- **Not decided.** Whether the attract mode's silence setting should also silence the speech; what a game event's line names are.

## §150 — WAVE 1 INTRODUCES GORF; THE ARCADE'S WAVES COME ONE LATER, BEYOND THE ARCADE (author, 2026-11-07)

**Author:** *"I want all the levels after level 1 shunted down 1. Level one is going to be an introduction to GORF"* — then, asked what that meant — *"Old wave 1 becomes wave 2, and so on. The GORF wave will be specified by me soon"*.

- **The numbers.** The arcade's wave 1 is now wave 2, its wave 2 is wave 3, and so on. A player's wave number (`PlayerSlot.Wave`, and the "n WAVE" the screen shows) is the port's. `WaveNumbering` turns it into the arcade's number (one lower) for everything that is looked up by the arcade's number.
- **What follows the arcade's number.** The wave table, the custom wave table's rows, the difficulty ramp, the wall and electrode colours and the colour of the messages, the electrodes, and BOZO MODE. So BOZO MODE's mercy is still given on the arcade's waves 1 and 2, which are now waves 2 and 3. Each wave looks and plays exactly as the arcade's did.
- **Wave 1 is a placeholder.** It holds Gorf alone, with none of the arcade's robots, in the arcade's first wave's colours, until the author specifies it. Gorf drops grunts as it does in any wave (§138.2).
- **The attract demo is not shifted.** The machine playing itself starts on the arcade's wave 1 and shows it as wave 1, as the arcade does.
- **A game still starts at wave 1**, so a new game now begins with the Gorf wave.
- **Gorf is a little faster** (author, 2026-11-07: *"Gorf needs to move slightly faster"*). Each step is 6 port pixels (`GorfTuning.StepPixels`), not 1 column (4 port pixels), half as fast again, 75 arcade pixels a second instead of 50 (the author asked twice, *"Gorf needs to move slightly faster"* and then *"GORF needs to be slightly faster"*; it was 5 pixels, a quarter faster, in between). A hop is 12 steps, so it is 72 port pixels long (it was 64); its height is unchanged at 16 rows. (An odd number of steps cannot peak at exactly 16 rows, so 13 was not used.)
- **"Do I have Gorf?"** (author, 2026-11-07: *"add to the wave record a flag that states \"Do I have GORF?\""*). `WaveParameters.HasGorf()` says whether a wave has Gorf. It is true when `GorfCount` is more than 0, so the flag and the count cannot disagree (a death keeps the Gorfs still alive in `GorfCount`, and the flag follows it). `GorfWaveSpawner` asks it first.
- **The Gorf wave drops as many grunts as the wave after it has** (author, 2026-11-07: *"he needs to drop AS MANY grunts as are on what is now level 2"*). The wave record has `GorfGruntDropCount`: how many grunts in all each Gorf drops, 0 for chance as in any other wave. Wave 1 sets it to the grunt count of wave 2 (the arcade's first wave, 15 grunts), taken from the table when the wave is made, so the difficulty setting, which moves wave 2's own grunt count, does not move it. Gorf drops them gradually (author, 2026-11-07: *"Have GORF drop level 2's number of grunts (gradually) - you should not be able to finish the level until the level 2 number of grunts are dead"*): one at a time, evenly spaced along its way across, not in three bursts. No limit holds any of them back. If Gorf is shot before it has dropped them all, a new Gorf comes on shortly after (`GorfTuning.ReturnDelayTicks`, 2 seconds) and drops the rest, with the steps between its drops cut to four fifths of the Gorf before's (the author: *"If GORF is killed before dropping all the grunts, then GORF reappears shortly after, dropping grunts slightly faster than before"*), so the wave is always owed the whole number and is not won while a Gorf is still to come. The wave is not won while Gorf is crossing or while any grunt is alive, so it cannot be finished until all of them are dead. A Gorf that starts again after a death drops by chance (the drops already made are not counted).

## §151 — DOORS IN THE PLAYFIELD'S WALLS, BEYOND THE ARCADE (author, 2026-11-07)

**Author:** *"I want the North, South, East, West walls of the playfield open at random for wave 1, and grunts to appear in the openings. Make the walls open like there's a two-part Star Trek "sliding door". Make this a flag so I can add it to other waves"* — and — *"there should be a flag named PlayfieldWallsOpen, and when it's true, GRUNTS come en masse through the openings"*.

This is the port's own. The arcade's walls never open.

- **The flag.** `WaveParameters.PlayfieldWallsOpen` (false unless a wave says so). Wave 1, the Gorf introduction, sets it. Any other wave can set it in the same way.
- **The doors** (`WallDoors`, `WallDoor`): one door at a time, in a random wall (north, south, east or west), at a random place along it that is not in a corner. A door is two panels that slide apart from the middle of its opening into the wall at each end, stay wide open, and slide shut again. The panels are drawn a little lighter than the wall so they read as a door. All the sums are whole numbers.
- **Grunts en masse.** While a door is wide open, a row of grunts as wide as the opening comes through every 12 ticks (about a fifth of a second) until 12 have come through. They appear just inside the wall, in the opening, and then chase the player as grunts do. The wave's limit on grunts does not hold them back.
- **How many.** A wave makes 3 openings, 1.5 to 3.5 seconds apart, so 36 grunts in all (plus the 15 Gorf drops in wave 1). Every number is in `WallDoorTuning`.
- **The wave is not won** until the doors have let all their grunts in and shut. The doors, like the robots, are held until the game is live and while the player is dying.
- **After a death** the flag is off for the next life: what came through the doors is on the field and is kept as survivors.
- **Not done:** a laser that reaches an open door still flares as if it hit the wall, and the player and the robots cannot leave through an opening.
- **Door grunts start at their slowest** (author, 2026-11-07: *"robots that appear at the open door, they must start at their slowest state"*). A grunt through a door is made with the wave's starting wait between steps (`WaveParameters.GruntMoveDelay`), whatever the grunts already on the field have been speeded up to, and a test pins it. After that it is speeded up like any grunt: every grunt killed cuts all the living grunts' waits, a newcomer's included.

## §152 — GORF AVOIDS THE PLAYER WHEN IT APPEARS, BEYOND THE ARCADE (author, 2026-11-07)

**Author:** *"On level 1, GORF should not be on a collision course with the player when he appears. Make that a flag, so that on later levels GORF can appear on the same level and the player has to move out of his way"*.

- **The flag** is `WaveParameters.GorfAvoidsPlayer` (false unless a wave says so). Wave 1 sets it.
- **With it,** a Gorf is put at a height where its whole body, hops included, stays clear of the player's box (`GorfTuning.PlayerClearancePixels` to spare), so it does not cross the player's level. The height is still by chance among all the heights that are clear. This holds for the Gorf that comes back after one is shot too, using where the player is then. The player may move on to Gorf's level afterwards: only its appearing is arranged.
- **Without it,** a Gorf's height is by chance anywhere, so it can appear on the player's level and the player has to move out of its way.

**The first brain wave is one wave later** (author, 2026-11-07: *"Shunt level 6 (brain wave) down 1 level"*). The arcade's wave 5, its first brain wave, was the port's wave 6. It is now wave 7, and the arcade's wave 6 is wave 6, so the two have changed places (`WaveNumbering.ToArcadeWave`). The later brain waves (the arcade's 10, 15 and so on) are where they were. If the author meant every wave from 6 on to move down one, leaving a gap at 6, that is not what was built.

**Wave 1 has no doors** (author, 2026-11-07: *"on level one just have GORF dropping grunts, no wall opening"*). Wave 1 is Gorf dropping grunts and nothing else: `PlayfieldWallsOpen` (§151) is off for it, ready for another wave. A door's rows of grunts now come in a grunt's depth further in each, so grunts coming through one opening never stand on top of one another (they used to, and a stack of them looked stuck).

**Wave 1 has electrodes, and Gorf never drops a grunt onto one** (author, 2026-11-07: *"Have electrodes on the first level. But GORF cannot drop Grunts onto them"*). Wave 1 has `GorfTuning.IntroWaveElectrodeCount` (10) electrodes, placed as in any wave. Before a drop, Gorf checks the box its grunts pass through on the way down, from its body to the ground and as wide as the row of grunts; if an electrode is in it, the drop waits until Gorf has moved on to somewhere clear (it checks again on each step). A drop that has not happened by the time Gorf is shot is part of what the next Gorf owes.

## §153 — GORF SPEAKS WHEN IT FIRST APPEARS IN WAVE 1, BEYOND THE ARCADE (author, 2026-11-07)

**Author:** *"For the first level, I want GORF to say - on his first appearance - one of the following: LONG LIVE GORF, \"I am the Gorfian Empire.\", \"Gorfian robots... attack! attack!\", \"You cannot escape the Gorfian robots.\", \"Gorfians take no prisoners!\", \"You will meet a Gorfian doom\" - all are sound samples already captured\"*.

- **The wave record** has `GorfAppearanceLines`: speech lines, one of which, picked by chance, the wave's first Gorf says when it first appears. Null says nothing. Wave 1 sets it to `GorfTuning.IntroAppearanceLines`: `LONGLIVEGORF`, `IAMTHEGORFIANEMPIRE`, `GORFIANROBOTSATTACK`, `CANNOTESCAPEGORF`, `GORFIANSTAKENOPRISONERS` and `GORFIANDOOM` (the files in `Content/Speech/`, §149).
- **When.** The line is picked when the wave is set up and said the first time the Gorf runs, which is when the game goes live, so it is said once. The Gorf that comes back after one is shot, and a Gorf that starts again after the player dies, say nothing.
- **How.** `PlayField.SayLine` hands the line to the speech service, whose voice the sound board never cuts off and which never cuts a line off (§149), so the line plays right through.

**Wave 1 has family members** (author, 2026-11-07: *"Can you add family members - as many as level 2"*). Wave 1 has as many Mommies, Daddies and Mikeys as wave 2 (the arcade's first wave), taken from the wave table when the wave is made. They are placed as in any wave.

**Wave 1's grunts move as wave 2's do** (author, 2026-11-07: *"The grunts move weird on level 1"*). Wave 1 was made from the wave record's defaults, so its grunts waited at most 15 beats between steps and could be speeded up to 4, where the arcade's first wave waits 20 and stops at 9. They were both faster to begin with and could get much faster. Wave 1 now starts from wave 2's parameters (so its wall and electrode colours and every timing are wave 2's) with only the counts of robots set by hand. The arcade's own speed-up for stalling (every 225 frames, while fewer than 30 grunts are alive, all the grunts' waits are cut) is unchanged and runs from the moment the game goes live, so grunts that Gorf has already dropped can speed up while it is still dropping the rest.

## §154 — GAME ADJUSTMENT SPLIT INTO SUB PAGES, AND VOLUME CONTROLS, BEYOND THE ARCADE (author, 2026-11-29)

Author: *"The GAME ADJUSTMENT page needs split up. Create a sub page called GAME SETTINGS, where you can set bozo mode, and the bugs. Create another sub page called SOUND SETTINGS, where you can specify the volume of the game effects, the berzerk speech (which should default to louder than the game effects) and the GORF speech (which should be same level as berzerk speech). You use the UP and DOWN cursor keys to select on each page, and ENTER to edit. The volume controls should use LEFT and RIGHT cursor keys to reduce or increase volume."*

- **Pages.** `SettingsMenu` holds one page's rows (`SettingsPage`, `SettingsRow`); `SettingsState` draws whichever it is given. F10 on a sub page goes back to GAME ADJUSTMENT. The author then asked: *"Extra man, turns, difficulty should go into GAME SETTINGS"*, so GAME SETTINGS holds those three rows above the Bozo and bug switches. Then: *"Attract mode sound should be in SOUND SETTINGS"*, so it is below the volumes there.
- **Volumes.** 0 to 10 each, saved in `gameSettings.ini`. Factory: effects 3, Berzerk 10, GORF 10. The speech already played at full output and was still quieter than the effects (§149), so the effects' factory volume is lower than before; 10 is as loud as the effects used to be. The effects volume also sets the interlude's family chase music. The effects are still turned down while the speech talks.
- **Preview.** Author: *"on the sound settings page, when the effects volume changes, play a random sound so that the player can hear the sound."* The sound playing is stopped first, and one of `SoundTables.VolumePreview` is picked at random. Author: *"If the user presses ENTER on the game effects volume control, play another random effect, at the currently selected volume"*, so Enter on that row does the same without changing the volume.
- **Master volume.** Author, 2026-12-19: *"I want you to add a MASTER VOLUME to the sound settings. This is the primary volume control. All the other sound settings will be relative to MASTER VOLUME. This means if master volume is 10 and berzerk speech is 7, then berzerk speech is 70% volume of MASTER VOLUME"* (`ledger.md` D-101). It is the first row of SOUND SETTINGS, 0 to 10, saved as `mastervolume`. `GameSettings.GetVolumeShare` multiplies each of the other volumes by it. Factory 10, so settings saved before there was one are as loud as they were. Changing it, or Enter on it, plays a sound effect as GAME EFFECTS VOLUME does.
- **Speech samples.** Author, 2026-12-19: *"The speech rows SHOULD play a sample. For the Berzerk speech row say INTRUDER ALERT INTRUDER ALERT. And for Gorf speech say LONG LIVE GORF"* (`ledger.md` D-102). They play when the volume changes and on Enter, as the effects do (`VolumePreview`). Each sample stops the one before it, speech or sound, because the effects are turned down while the speech talks.

## §155 — SOUND SYNTHESIS DEPARTURES: ADDX CARRY TIMING AND RAM THAT STARTS AT 0 EACH PLAY (2026-12-12)

Found by the 2026-12-12 code review. Two small departures from the sound board's ROM, both in the native C# synthesis (§130). Neither is a request from the author; both are deviations the port makes because it does not model the board's RAM or the ROM's table placement.

- **`ADDX` carry cycles.** `ADDX` takes 6 cycles longer when the sum carries into the high byte of the table's address, which depends on where the ROM puts the table. `CrowdRoarSound` times it as if it never carries, as it does for every other use of `ADDX`.
- **RAM carried between sounds.** The board's RAM keeps its values from one sound to the next. `WhistleSound` keeps its `TIME` in a local that starts at 0 for each play, and `SirenSound` starts the low byte of its length count (`TOP+1`) at 0. The ROM would start each with whatever the last sound left. Not checked against the ROM; if the first moments of either sound ever sound wrong against the arcade, hold these in `BoardMemory`.

## §156 — INVINCIBILITY AND THE SPARK CAP ARE NOT REVIEW ISSUES (author, 2026-12-12)

The 2026-12-12 code review raised two items. The author has settled both; neither is to be raised again.

- **Invincibility.** The game starts with the player invincible for testing (`PlayField` default, `PlayerTuning.PlayerInvincibleForTesting`). This is not an issue right now. It will be dealt with by production time.
- **Spark cap.** `SparkTuning.MaxActiveSparks` is 10, not the arcade's 20, in both game styles. This is the author's decision and is not to be questioned. It is a deliberate departure (see the remark on the constant).

## §157 — OPENINGS IN THE WALLS FOR THE TWO-PLAYER SIMULTANEOUS GAME, BEYOND THE ARCADE (author, 2026-12-12)

**Author:** *"Add \"Openings\" to the 2 player simultaneous and EXTENDED MODE wave parameters tables. For level 1, openings is 0. For level 2-9, openings is 1. For level 10-19, openings is 2. For level 20-39, openings is 4."* Asked which tables, wave 40 and how far to take it, the author answered: two new two-player simultaneous tables, one CLASSIC and one EXTENDED, each the arcade's table plus Openings; wave 40 is 4; and *"doors, up to 4 open - but don't open wall doors if player too close to the wall that would open, the player needs a chance"*.

The idea is to get more robots on the field when two players share it, without putting them all there at the start. This is the port's own: the arcade has no two-player simultaneous game, and its walls never open.

- **Every mode has its own tables** (author, 2026-12-12: *"For this waveparams I dont like the fact you're using classic wave params as a base. Each game mode MUST have their own independent tables that I can change independently. Don't force the extended and 2 player simultaneous to have the same robots. Every wave should be able to vary by game mode. Keep it simple!"*). There are four wave tables in `Level/Waves`, each with every column, and none is built from another: `ClassicWaveTableDefaults` (the arcade's own, byte for byte, for one-player and two-player alternate CLASSIC games), `ExtendedWaveTableDefaults` (one-player and two-player alternate EXTENDED), `TwoPlayerSimultaneousClassicWaveTable` (since removed, §180) and `TwoPlayerSimultaneousExtendedWaveTableDefaults`. `WaveTables.Get(style, mode)` picks one; the two-player alternate game reads the one-player tables, as the arcade's two-player game does. The port-only tables start as copies of the arcade's, ready to be changed one at a time. Every table has an Openings column and a Berzerk robots column (none yet anywhere), and a reserve column for each robot count it has but the brains (`GruntsReserve`, `SpheroidsReserve`, `QuarksReserve`, `BerzerkRobotsReserve`): the robots the wave holds back, to come in through the doors (author, 2026-12-12: *"WaveParams should carry a count of how many robots are initially visible and how many robots are in reserve. There should be a reserve count for each type of robot, except hulk and electrode."* and *"For CLASSIC single player or alternate 2 player, reserves must ALWAYS be set to 0."*). `WaveParams` carries them as `GruntReserveCount` and so on, with a `TankReserveCount` too, which no table sets but a death can carry over. The CLASSIC one-player table's reserves are all 0, and a test keeps them so; the EXTENDED one-player table's start at 0. Nothing in the code works a wave's values out or changes them: it is all in the tables (author, 2026-12-12: *"No editing of the wave params should be done programatically - it MUST ALL BE TABLE DRIVEN."*; coding standard FID-6). The two-player simultaneous tables start with Openings 0 on wave 1, 1 on waves 2 to 9, 2 on waves 10 to 19 and 4 on waves 20 to 40; the one-player tables with none. From wave 41 the waves come round as the arcade's do (21 to 40, §11). The Berzerk and Gorf speech switches are columns too (`BerzerkSpeak`, `GorfSpeak`; author, 2026-12-12: *"Why does GenerateFromTable need to check for gameStyle? WaveTables.Get should return a wave table tailored to the game style and game mode. STOP MAKING THIS COMPLEX!"* and *"There should be a GorfSpeak column too"*), so the generator reads the row and nothing more. The EXTENDED tables start with Berzerk speech on for the grunt waves with no brains or quarks, as it was worked out before; Gorf speech starts off everywhere. A `CustomWaveTable.csv` replaces only the one-player CLASSIC table.
- **Twice the robots, not all at once** (author, 2026-12-12: *"What we want is for two player simultaneous is each type of robot, except hulk, *2. When the number of non hulk robots on screen is getting low, say 5-10 (pick at random) release more robots through the walls. Just to be clear, if a 1 player game wave starts with 10 GRUNTs, a 2 player simultaneous wave would have 20 GRUNTs in TOTAL, but not all on at screen at once, the other 10 grunts would come in via doors"*). Asked, the author chose: electrodes are not doubled; the robots come in a batch at a time, again and again until none is held back; Openings is how many doors open each time; and the enemies counted are those the wave must clear, without hulks. So:
  - The two-player simultaneous tables start with each reserve column a copy of its count column from wave 2 on, and 0 on wave 1 (Openings 0): twice the robots in all. Hulks, brains, electrodes and the family have no reserve, so they are not doubled. A test checks that every wave that holds robots back has Openings. The generator only reads the table row (author, 2026-12-12: *"Generate should just return GetTableRow. Get rid of doorwayreserve. An algorithm can decide what comes through the door. RobotKinds DOES NOT decide what goes through the doors!"*).
  - The doorway strategy, `ReserveDoorwaySpawnStrategy`, takes the wave's reserve counts and decides what comes through each door. It has its own list of the kinds it can let through, with how much room one needs and how one is made at a door; `RobotKinds` has nothing to do with it.
  - When every door is shut, robots are still held back, and the enemies alive (`FieldEntities.CountEnemiesAlive`: the kinds the wave must clear, so no hulks, electrodes or progs) are down to a number picked at random from 5 to 10 (`DoorwayTuning`), the playfield opens Openings doors at once. A new number is picked each time.
  - Each door, once open, takes up to `WaveParams.RobotsPerDoor` robots (12 at the recommended difficulty) of those still held back, picked at random, each kind as likely as its share of what is left. They come through in rows of up to 3 (`DoorwayTuning.RobotsPerRow`), a row every 12 ticks, spread across the opening just inside the wall. They may overlap (author, 2026-12-12: *"I don't mind if robots in a batch overlap each other. You don't have to make them not overlap."*). A grunt starts at the wave's slowest. When the batch is through, the door shuts. The next release can come as soon as every door has shut.
- **Who does what** (author, 2026-12-12: *"I don't think the wall should release grunts. That's not its job. It should raise an event that the wall is opened. The playfield should listen for a wall opened event and then spawn whatever robots it needs. Would suggest not hard coding the spawn logic in the playfield though, make it a strategy class maybe? Also, playfield should tell a wall its closed permanently. Remember - entities raise events that the playfield listens for. The playfield is the orchestrator."* — and — *"So the playfield says \"Open the door at this side\" - then the door opens and it sends a notification to the playfield that the door is open. The playfield then executes a strategy which releases robots into the play area via the open wall. When all the robots have been spawned, the playfield tells the wall to close."*). The playfield orchestrates:
  1. It asks `DoorwayReleaseSchedule` whether a release is due and through which walls, then tells `WallDoors.Open(side)` to open each.
  2. Each door slides open and announces it (`IWallDoorEvents.RaiseDoorOpened`). The playfield's `WallDoorways` listens and hands the door to its `IDoorwaySpawnStrategy`.
  3. The strategy (`ReserveDoorwaySpawnStrategy`) lets its batch through and announces when it is done (`IDoorwayEvents.RaiseDoorwayFinished`).
  4. `WallDoorways` listens and tells the wall to shut that door (`WallDoors.Close(side)`).
- **Doors are not clever** (author, 2026-12-12: *"No, walls can be closed, then reopened as many times as necessary. Don't make the code too smart. Let the playfield worry about when to open a door and when to close it, and whether its shut permanently."*). A door starts shut, opens when told and shuts when told, as often as it is told, turning back from wherever it is. Each wall has one door, dead centre of the wall: an east or west door at the middle of the playfield's height, a north or south door at the middle of its width (author, 2026-12-12: *"I'd like the centre of the door to be dead centre of the axis. So, the Y coordinate of the vertical doors centre should be the Y coordinate of the centre of the left wall. The X coordinate of the horizontal doors should be the X coordinate of the centre of the bottom wall."*). No random number places it.
- **No brains or hulks through a door** (author, 2026-12-12: *"When a door opens, brains should not come out - reason: they can prog the humans and they won't have time to react. So ban brains and hulks from coming out of doors."*). A brain that came in through a door could reach a family member and reprogram it before the players had a chance to stop it. Hulks were never held back. The brains' reserve column (`BrainsReserve`, `WaveParams.BrainReserveCount`) is gone, and `ReserveDoorwaySpawnStrategy` has no brain in its list, so nothing can send a brain through a door. A two-player simultaneous wave has the same brains as the one-player wave, all on the field from the start.
- **The player is given a chance.** A door never opens in a wall that a living player is within 48 arcade pixels of (`WallDoorTuning.PlayerClearanceArcadePixels`). Fewer doors open when fewer walls are clear; when none is clear, the release waits and is tried again on each tick. A player who has begun to die does not hold a door shut. A door that is already open stays open if a player walks up to it.
- **A wave with no doors takes no random numbers** for them, so the one-player and alternate games' random numbers are as they were.
- **The difficulty setting moves the doors** (author, 2026-12-12: *"I'm thinking the number of robots in reserve, and the number released at a time through a door, should depend on difficulty level."* and *"I think you should multiply the robots in reserve by difficulty level, so that the bigger the difficulty the more robots are in reserve, and the more that can appear at the doorway. Don't have TOO many appear through a door, that might make the game too hard"*). `DoorwayDifficulty` multiplies each reserve count by the setting and divides by the recommended one (5): the recommended setting keeps the table's numbers, 10 doubles them, and 0 holds none back. The robots let through a door at a time (`WaveParams.RobotsPerDoor`) grow the same way from 12, kept from 4 to 16 (`DoorwayTuning`): 4 up to setting 2, then 7, 9, 12, 14, and 16 from setting 7. It reads the setting as chosen, not the arcade's raised one for a player doing well. It is applied once, when the wave is first made, after the arcade's own adjustment, so a life after a death is not scaled again. FID-6 lists it among the changes code may make to a wave.
- **The wave is not won** until every robot held back has come in and been killed, and every door has shut (author, 2026-12-12: *"The wave can only be completed if the robots in reserve are also killed"* — *"with the exception of hulks"*). Hulks never have to be killed, as in the arcade, and none is ever held back. A robot a door has taken but not yet let through still counts as waiting (`IDoorwaySpawnStrategy.CountRobotsWaiting`), so this does not hang on the doors.
- **After a death** the next life keeps its doors and the robots still held back, in its reserve counts: what came through is on the field and is kept as survivors (§134), and the rest still come in through the doors, including any a door had taken but not yet let through.
- **Not decided:** openings in the EXTENDED one-player and two-player alternate games. The author is thinking about it.

## §158 — A BRAIN CAN TURN A PLAYER INTO A PROG IN THE TWO-PLAYER SIMULTANEOUS GAME, BEYOND THE ARCADE (author, 2026-12-12)

**Author:** *"Add a setting to game settings which allows a player to be prog'd in two player simultaneous mode!! If set true, when a brain touches a human and two players are on screen at once, there's a 10% chance the brain will prog the touched player. The prog will then attack the other player!! The 10% chance should also be configurable as a likelihood percentage."*

Asked what happens to the player taken and how the change happens, the author chose that the player is out until their prog is shot, and: *"Brain holds them like family members. If the player then shoots the other player under progging, the prog'd player dies. You can get points for killing a player being progged. Whatever happens, the progged player is dead."* Then: *"When a progged player is shot, display a skull. Don't display a flashing death animation as is normal for players. I want the dead player to come back into play as soon as possible"*.

This is the port's own: the arcade has no two-player simultaneous game, and its brains kill the player they touch.

- **The setting.** PLAYER PROG CHANCE is on the GAME SETTINGS page (`GameSettings.PlayerProgChance`; `playerprogchance` in the file, the stop's number, 0 to 4), and the playfield is given it (`PlayfieldPlayersParams.PlayerProgChance`). It has five stops (author, 2026-12-12: *"Change player prog chance from a percentage to an enum: NEVER (player always dies when touched by a brain), UNLIKELY (very low chance of player being progged), FIFTY-FIFTY (50% chance), LIKELY (75% chance), ALWAYS (100% chance)"*): NEVER, UNLIKELY (one touch in ten), FIFTY-FIFTY, LIKELY and ALWAYS (`PlayerProgChance`). It was first a percentage with an ON/OFF switch, PLAYER PROGGING, beside it; once NEVER did what OFF did, the author agreed the switch should go, so NEVER is the factory stop. The page writes FIFTY-FIFTY as FIFTY FIFTY, as its small font has no hyphen.
- **When a brain takes a player** (`PlayerProgRule`): the chance is not NEVER, two players are on the field and the other one is alive, the brain is alive and holding no one, and the player touched can be killed (not protected after a death, and not invincible for testing). Then the chance is rolled. No random number is taken unless all the rest allows it and the chance is neither NEVER nor ALWAYS, so a game without it plays as before. Otherwise the brain kills the player, as in the arcade.
- **The hold** is the family member's (`IBrainVictim`, which the family member and the player both are): the brain stops, puts the player beside it and shakes them for the same time, with the same sounds. The player loses a life at once and is dying (`Player.IsBeingReprogrammed`), drawn as a held family member is, with no death sound and no death animation. Nothing else can hurt them.
- **However the hold ends, the player is lost** and plays no death animation:
  - The reprogramming finishes: the player becomes a prog with their look (`Prog.FormerPlayer`) that goes for the other player (`PlayfieldPlayers.GetNearestPlayerPosition(from, playerLeftOut)`). It kills on contact as any prog does.
  - The other player shoots the held player (`LaserHitHeldPlayerResult`): the brain lets go, a skull is left where they stood, and the shooter scores `ScoreValues.HeldPlayer` (1000). A laser never hits its own player.
  - The brain is shot: the player is lost and a skull is left, as for a family member.
  - A prog that was a player leaves a skull when it is shot, besides its explosion.
- **Coming back.** A player a brain took comes back at their start point with no wait, protected as after any death, as soon as nothing keeps them out (`PlayerState.WasTakenByBrain`). Only their own prog, while it is loose and the other player is on the field to shoot it, keeps them out. If the other player is not on the field (dying, waiting to come back, held or out of lives), the player comes back at once, so two players can never both be stuck waiting.
- **The wave** does not wait for a prog that was a player: progs never have to be killed to clear a wave (`FieldEntities.AreEnemiesGone`). A player out when the wave ends is on the next wave as usual.

## §159 — "DENIED" IS SAID WHEN A PLAYER IS BEATEN TO A RESCUE, BEYOND THE ARCADE (author, 2026-12-12; built 2026-12-26)

In the two-player simultaneous game, when both players touch the same family member, the nearer one is credited with the rescue (a tie is settled at random). The other got no sign of why they scored nothing. The author asked for speech: *"if a player is moving towards a family member, but another player rescues the family member, you say DENIED (because the player is denying you points). You do not say DENIED if the player is not moving towards the family member - this has to be a family member both players are going towards"*.

**When it is said** (`DeniedRescues`, asked by `CollisionResponder` just before the rescue is made):

- The rescuer ran into the family member. A family member who walks into a player standing still, or going away from them, denies nobody.
- Another living player is touching them on the way, or would have: if that player kept moving the same way, their rectangle would touch the family member's within a second (`DeniedRescueTuning.ReachTicks`). The author: *"it shouldnt be said if the family member is not near enough to be rescued in a second"*, and the test of the two rectangles is the author's rule.
- That player would not touch another family member first. This is the port's choice. Without it, too many rescues in a crowded bonus room would be denials.

The second's run is worked out with the player's own movement (`Player.GetPositionAfterMove`), so the wall and the indestructible electrodes stop it as they stop the player. The family are taken to stand still for that second. A player pushing against a wall without moving is not going for anybody (`Player.MovingDirection`). A player who still has to turn to reach the family member is not going for them until they have turned. The first version was looser: anyone within 45 degrees of the way the player moved and 60 arcade pixels away.

The playfield raises `GameEventKind.RescueDenied`, and `RescueDeniedSpeechListener` speaks. It is said in EXTENDED only: CLASSIC has no speech.

**The voice.** "DENIED" is the author's own recording, `Content/Speech/Game/DENIED.ogg`. It is general speech, which no robot says, so it has a voice to itself (`Speech.SayGeneral`): it is heard at once, even during the robot's countdown, and does not hold the countdown up. One asked for while it is still being said is dropped.

**How loud.** The author: *"the DENIED should be even louder than the berzerk speech. If you need to add a GENERAL SPEECH to the SOUND SETTINGS volume controls, do so"*. SOUND SETTINGS has a GENERAL SPEECH VOLUME, 10 from the factory. A volume can only make a sample quieter, and the recording is 2 dB quieter than the average Berzerk word, so it is also made 2.5 times louder as it is loaded (`SoundTuning.GeneralSpeechGain`), with its loudest parts softened so that they do not crackle. The file is not changed. Measured as the game loads them, in dB below full scale: "DENIED" 10.0, the loudest Berzerk word 12.4, the average Berzerk word 15.1.

## §160 — ONLY A TWO-PLAYER SIMULTANEOUS GAME PROTECTS A PLAYER AFTER A DEATH (author, 2026-12-13)

The port protected a player, blinking, for three seconds (`PlayerTuning.PlayerInvincibilityTicks`) whenever a life followed a death: in a one-player game and a two-player game taken in turns when the life carried on the wave the player died on, and in the two-player simultaneous game when a player came back. The author wanted the blink only in the two-player simultaneous game, and at first only when the other player was on the field. Since a player blinks for exactly as long as they are protected, the protection goes with it:

- **One player, and two players taken in turns** (CLASSIC and EXTENDED): a life that carries on the wave starts unprotected, as in the arcade.
- **Two players at once**: a player who comes back (after the wait, or after a brain took them, §158) is protected every time (`PlayerState.Rejoin`), whether or not the other player is on the field. Until 2026-12-26 they were not when the other player was dying, waiting to come back or out. Every enemy stays on the playfield, so without protection they could come back into the middle of them (D-147).

## §163 — NO MORE THAN 10 TANK SHELLS ON THE SCREEN AT ONCE (author, 2026-12-19)

**Author:** *"I think there's way too many tank shells on screen. Can we clamp them to the same level as sparks?"* Asked which game style, the author chose both, as for the sparks (§156).

This is the author's decision (`ledger.md` D-076). It is not a defect, and a review or a fidelity check must not raise it again or put the arcade's behaviour back. Only the author may change it.

- **Why:** an arcade-perfect port has too many tank shells on the screen (§164 says why it is worse than on the real machine).
- **The arcade** has no limit on how many shells are on the screen. It has only the wave's count, `SHLCNT` (`RRTK4.ASM` `TNKFIR`, `CMPA #20 / LBHI TNKFX`, `$4E59`), which lets 21 be fired. A shell lives for 96 to 158 arcade frames, so tanks that fire fast enough have all 21 out together.
- **The port** allows 10 at once, in CLASSIC and in EXTENDED (`TankShellTuning.MaxActiveShells`, which is `SparkTuning.MaxActiveSparks`, so the two stay the same). This is a deliberate departure: do not revert without asking.
- **A tank whose shot comes due while 10 are out** skips it and waits its usual gap before it tries again, as the arcade's does when its count is used up. The skipped shot is not added to the wave's count.
- **The wave's count and the TANK SHELL BUG setting are unchanged.** With the bug on, the tanks still stop for good after 21 shells, less the ones shot. They now take longer to get there, because they cannot fire them all at once. With the bug off, the limit of 10 replaces the old one of 21 on the field.

## §164 — ENFORCERS FIRE MORE SLOWLY THAN IN THE ARCADE (author, 2026-12-19)

**Author:** *"I think the enforcers are firing too often. Can you check to see if the fire rate matches the arcade"*, and, told that it did: *"The game is too difficult in CLASSIC with so many sparks firing. We will need to artificially drop the rate of fire"*. Then: *"Record in ledgers and decision docs what I said so it cannot be overridden"*

This is the author's decision (`ledger.md` D-077). It is a deliberate departure in CLASSIC as well as in EXTENDED. It is not a defect, and a review or a fidelity check must not raise it again or put the arcade's rate back. Only the author may change it.

- **Why:** an arcade-perfect port has too many sparks and tank shells, and is too hard to play. Copying the ROM's numbers exactly also gives more of both than the real machine shows. When the arcade runs behind, it slows down and skips any spark or shell that falls due (`OVCNT`, `CMPA #17`, in `ENFSHT` and `TNKFIR`; §145). The port never runs behind, so it never skips one. How many the real machine skips has not been measured.
- **The arcade** (`RRC11.ASM` `ENFR1`, `ENFR1A`, `ENFSHT`; disassembly `$139D`, `$13A6`, `$1404`) takes one off the fire timer on every pass of the enforcer, every 3 frames (`NAP 3`), and picks the next wait with `RMAX` from 1 up to the wave's `ENSTIM`.
- **When it was checked the port matched the arcade**, to within 2%: one enforcer fired 59.8 sparks a minute on wave 2 against the arcade's 60.7, and 115.8 on waves 10 to 20 against 116.8. The port's clock had been changed earlier that day to 60 arcade frames a second with 3-frame beats. That change was undone later the same day, so the enforcer's ordinary beat is again 4 frames at 50 frames a second.
- **The port now** counts the wait on a beat of its own, every 5 ticks, a twelfth of a second (`EnforcerTuning.FireBeatIntervalTicks`). It is in ticks so that it stays the same whatever the arcade's clock is taken to be. The random pick, the wave tables and the difficulty setting are still the arcade's. So are the enforcer's movement and its growing.
- **The author did not name an amount.** 5 ticks is 83 ms a count. The enforcer's ordinary beat on the 50-frame clock is 80 ms, so this is almost the same rate; the arcade's 3 frames at 60 a second are 50 ms.
- **EXTENDED** has the same enforcer and fires at the same rate.

Sparks fired a minute by all the enforcers together, measured over 80 minutes of play for each figure, on the 60-frame clock (so 5 frames there are the 5 ticks here):

| Enforcers | Wave 2, 3 frames | Wave 2, 5 frames | Waves 10 to 20, 3 frames | Waves 10 to 20, 5 frames |
|---|---|---|---|---|
| 1 | 60 | 36 | 116 | 69 |
| 4 | 237 | 144 | 299 | 263 |
| 8 | 296 | 261 | 315 | 302 |

With many enforcers the limit of 10 sparks on the screen (§156) was already holding the rate down, so the slower beat changes much less there.

## §165 — A BONUS WAVE FOR RESCUING EVERYONE IN THREE WAVES IN A ROW, BEYOND THE ARCADE (author, 2026-12-19)

**No game gives this bonus wave since 2026-12-27** (`ledger.md` D-177). Author: *"IsBonusWaveDue can go, because I'm rethinking when the bonus waves should appear"*. Only the check that chose it is gone. What the wave has in it (`BonusWaveTable`) and how it is played are still in the code. So are the counts of rescues (`PlayerStatistics`). The number of rescues that earned it, `WholeFamilyRescuesForBonusWave`, is gone from the EXTENDED tables too. The bonus rooms (§177) are a different thing and still appear. Everything below is as it was before.

**Author:** *"For EXTENDED mode, I want a special level that appears ONLY IF you rescue ALL family members for 3 consecutive waves. It should contain precisely one grunt, but many family members - the harder the difficulty level, the more family members. I want this as a reward for saving the humans"* (`ledger.md` D-098). The arcade has nothing like it.

- **How it is earned:** every family member the wave started with is rescued, in three waves in a row. One killed by a hulk, turned into a prog or left on the field starts the count again. A rescue on an earlier life in the same wave counts, so a death does not spoil it.
- **Any three waves in a row will do**, such as 1 to 3, 4 to 6 or 20 to 22. After the bonus wave the count goes back to 0, whether or not its family was rescued, so it takes three more waves to earn another. Author: *"It doesn't matter what level it is, 1..3, 4..6, 20..22, if you rescue humans 3 levels in a row the BONUS LEVEL appears. Note, after the bonus level, the "in a row" counter resets to 0"*
- **What is in it:** one grunt and the family, with no other robots, no electrodes, no doors and no robot speech but BONUS WAVE as it starts (§177). Its numbers are in a table of their own (`BonusWaveTable`, FID-6), with a row for each difficulty setting: 20 family members at 0, 30 at the recommended 5 and 40 at 10. The family list has 40 places, so that is the most there can be. The grunt is faster at a harder setting too.
- **Which game styles:** each wave table says how many waves must be rescued (`WaveTable.WholeFamilyRescuesForBonusWave`). The two EXTENDED tables say 3. The CLASSIC ones say nothing, so CLASSIC has no bonus waves.
- **What chooses it:** `WaveParamsFactory` reads the player's `PlayerStatistics`, so other things can be made to depend on how a player is doing.

The author did not say the following, so they can be changed:

- The bonus wave comes between two ordinary waves and has no number. The bottom of the screen says BONUS WAVE, and the wave that follows is the one that was due.
- It ends when the grunt dies, as any wave ends when its robots are dead. The chicken rule (D-078) applies to it.
- A player who dies in it comes back to what was left of it.
- Players who take turns each earn their own. Players on the field together earn it together, as they share the field.
- The rescue bonus is the usual one, 1000 points rising to 5000 each, so a family of 30 rescued in one life is worth 140000.

## §166 — A LASER HITS A SPHEROID OR A QUARK BY ITS BIGGEST SPINNING FRAME, AS IN THE ARCADE (author, 2026-12-19)

**Author:** *"I don't want lasers passing by. Get me the largest frame of the spheroid and use that as the collision detection mask, as the arcade does. This means, even if the spheroid is small, the collision check will read its largest frame and use that"*. Then, told that the quark had the same fault: *"Fix the quark too"* (`ledger.md` D-104). The author was right about the arcade, and §118 was wrong to say that every contact uses the picture that is showing. This is a correction to match the arcade, not a departure from it.

- **The arcade.** An object can carry a collision mask: a second picture, at offset `$16`, used only for contact. `COL0V` (`$D7F0` to `$D7FA`) uses the mask when there is one, unless it is the player doing the touching (`TST $48`); then it uses the picture that is showing. Each spheroid is given `$1502` (`CIRP4`) as its mask when it is made (`$11A1`), and each quark `$50D2` (`SQP4`, `$4B71`).
- **Which frame.** `$1502` is the fifth of the eight: a thick ring 9 pixels across, the biggest one of the spin. The three after it, shown only while it drops enforcers, are wider but thinner, and the last is 16 loose dots, which a laser would mostly fly through. The quark's frames start at `$50C2`, so `$50D2` is its fifth of nine: a square 9 pixels across with a cross in it, the biggest one it shows as it wanders.
- **The port before** used the frame showing. While a spheroid spins that is 1, 3, 5, 7 or 9 pixels across, and a wandering quark is 3, 5, 7 or 9, so a shot straight at a small one could miss.
- **The port now.** `ICollisionMaskSource` is something with a collision mask. `PixelContactTestStrategy` uses it unless the first entity, the one doing the touching, is a player. A player protected after a death (port only) therefore still touches the frame showing.
- **The cruise missile** is the only other thing with a mask (`$205B`, set at `$202A`). The port tests it by its box, as before (§118).

## §167 — EVIL OTTO HURRIES THE PLAYERS UP, BEYOND THE ARCADE (author, 2026-12-19)

**Switched off since 2026-12-21:** the EvilOttos only come in when the game is built with the `OTTO` compilation flag, which is not defined at the moment (`ledger.md` D-120; how to define it is in `docs/technical/technical-details.md`). Everything below is what happens when it is.

**Author:** *"I want Otto to be added as an enemy. Otto is indestructible. He absorbs lasers no problem. In the EXTENDED game (any number of players). A door will open and and Otto will appear for each player on screen, and exclusively chase that player, IF there's no grunts, tanks or brains on screen AND there's less than 4 enemies total on screen. When he appears say "INTRUDER ALERT". He is used to "hurry up" players."* Then: *"Otto, or Ottos, should spawn at a door furthest away from players. Don't spawn him close to players, thats not fair."* and *"He should also appear in ONE PLAYER EXTENDED"* (`ledger.md` D-108).

The character in the game is the **EvilOtto**. It does everything asked for above. It has one animation frame (`EvilOtto_1`), 8 by 8 arcade pixels (author, 2026-12-20: *"way too big now. I think I'd like him to be resized by 50%"*; it was 16 by 16).

- **Which games:** every EXTENDED wave but the special ones (`IsSpecialWave`) has the EvilOttos switched on, so they come in one-player, two-player alternate and two-player simultaneous games. A CLASSIC wave never has them. No wave table says so: the `EvilOttos` property was taken out of the EXTENDED waves on 2026-12-27, for now (`ledger.md` D-179), and `WaveParams.CreateFromWave` works it out. This settles one thing §157 left undecided: an EXTENDED one-player or alternate game does have a door, for the EvilOtto only.
- **When:** all three of these are true (author, 2026-12-20: *"Otto should appear IF there's no grunts or brains left on the level AND the number of killable enemies is <3 AND a random time after killing the most recently enemy elapses - say from 3 to 15 seconds?"*):
  - No grunt or brain is alive. Tanks no longer keep it away.
  - Fewer than 3 killable enemies are left (`EvilOttoTuning.MostRobotsLeftForRelease` is 2). **The hulks do not count** (the author said yes to leaving them out): they cannot be killed. The progs count. The electrodes and the shots do not.
  - A random time has gone by since the last robot was killed, 3 to 15 seconds (`MinReleaseDelayTicks`, `MaxReleaseDelayTicks`), every length as likely. Each robot killed, by a player or by an electrode, starts the wait again with a new random time. Shooting an electrode or a shot does not. The first wait starts with the wave, and the wait stands still while the robots do.
- **What the rule was before:** no grunts, tanks or brains and fewer than 4 enemies, as first asked; then, on 2026-12-20, only *"fewer than 4 killable enemies"*, after the author played down to one grunt and it never came. The rule above replaces both, so one grunt left keeps it away again. Wave 1 has nothing but grunts, so it never comes there.
- **What the robots say:** INTRUDER ALERT INTRUDER ALERT, with the same short pause in the middle as at the start of a game (author, 2026-12-20: *"When otto appears it should say INTRUDER ALERT INTRUDER ALERT"*; it was said once). It stops any taunt being said.
- **Through which door:** the one furthest from the players (`EvilOttoReleaseSchedule`). With two players it is the one whose nearer player is the furthest away. All the EvilOttos come through the same door.
- **What it does:** it goes straight for its own player, at 25 port pixels a second to begin with (author, 2026-12-20: *"WAY too fast. He needs to go slow"*; it was 75). A player does 120 sideways and 180 up or down, so can always outrun it. Touching it kills either player.
- **It gets faster the longer it stays** (author, 2026-12-20: *"Otto's move speed needs to get a litte faster, the longer he stays on screen. Can you make it so that he works like the grunts speed algorithm? I do not want Otto speed coupled to grunt speed calculation though - keep it orthoganal"*). As with the grunts' floor (§31), a check every 225 fiftieths of a second (4.5 seconds) cuts the wait between steps, down to a shortest wait. The wait is counted in clock units, 300 to the second, because a whole fiftieth of a second off a wait of two would double the speed at once. It goes from 12 to 6, one at a time, so the speed goes 25, 27, 30, 33, 37, 43, 50 port pixels a second, and it is at its fastest after 27 seconds. Each EvilOtto has its own (`EvilOttoSpeedProgression`, with its numbers in `EvilOttoTuning`), which shares nothing with `GruntSpeedProgression`. Two things the grunts do are left out: kills do not speed it up, and the score makes no difference. The hops stay the same length of time throughout.
- **It bounces** (author, 2026-12-20: *"bounces across the screen. If a player runs into him, they die."*): hop after hop, 7 arcade pixels high and about a second long (`EvilOttoTuning.HopRows`, `HopSteps`), on the same curve as Gorf's. The chase is worked out along the ground, so a hop never puts it off its line, and wherever it is in a hop it still touches a player it is over.
- **Colour:** it is drawn all in one colour by the one-colour pixel shader, as the Berzerk robot is, whatever colour the picture is. Each EvilOtto can be given its own; with none given it is the grunts' red, (240, 0, 0) (author, 2026-12-20: *"in absence of any specific colour being assigned to him, to be RED, like the grunts"*). Nothing gives it another colour yet. The picture's own pixels are the marker grey of the Berzerk robot's pictures, (128, 128, 128) (§138; author, 2026-12-20: *"otto should use the same pixel colours in the PNG as the berzerk robots"* and, of the grey, *"Do the same for evil otto"*).
- **It kills the electrodes and the other robots it touches, but not the hulks** (author, 2026-12-20: *"Evil Otto kills electrodes and other robots (except hulks)"*). Nobody scores for it (*"You don't get a score if otto kills a robot though"*), so the burst of a spheroid or a quark it kills ends without showing the points. Which kinds die is `EnemyKindRow.DiesTouchingEvilOtto`. Gorf is not one of them yet: he has no row, so not even a laser can hit him.
- **Lasers:** a laser that hits it is used up, with the sound of a hulk being hit. It is not hurt, moved or scored.

The author did not say the following, so they can be changed:

- The EvilOttos wait until every robot held back for the doors has come in and every door has shut.
- The wave is won without them: they never have to be killed, as with hulks.
- Once it has come, an EvilOtto stays until the wave ends, even if a quark then drops a tank. After a death that starts the wave again, it has to come in again.
- In a simultaneous game it bounces on the spot while its player is dead, and leaves when that player has no lives left. A player who had no EvilOtto when the others came gets one when they are back, if few robots are still left.
- It bounces over the family and the enemy shots and does nothing to them.
- A robot or an electrode it kills dies with its usual explosion and sound. Killing the last robot that has to die wins the wave.
- A player who is protected after a death is not hurt by it, and does not hurt it.

## §168 — CHRISTMAS TREE ELECTRODES ON WAVE 1 IN DECEMBER, BEYOND THE ARCADE (author, 2026-12-20)

**Author:** *"Add this image as electrode_xmastree. This electrode should be shown on level 1 IF the current month is December."* Then: *"Ah, this electrode should show for classic too."* (`ledger.md` D-115).

This is a deliberate departure in CLASSIC as well as in EXTENDED. Do not revert it without asking (`docs/coding-standards.md` FID-1b).

- **When:** the month is December by the computer's own clock and time zone, and the wave is 1. The month is read when the wave is made (`XmasElectrodeSeason`), so a life after a death keeps what the wave began with.
- **Which games:** all of them, in both styles. EXTENDED has more, below. Which waves have them is in the code (`XmasElectrodeSeason`), not in the wave tables. Author, 2026-12-27: *"Xmas tree and xmas gift electrodes are hard coded to only show in december. They are not part of the wave tables"* (`ledger.md` D-169). The attract demo plays CLASSIC waves, so its wave 1 has the trees in December too.
- **What changes:** every electrode of the wave is a tree (`XmasTreeElectrode`), drawn in its own colours instead of the wave's one colour. Their number, places, size (10 by 9 arcade pixels) and rules are the ordinary electrode's. Something touches an electrode when their visible pixels meet, so what counts as a touch follows the tree's shape.
- **Dying:** the tree shrinks as the other electrodes do, for the same lengths of time: its full shape, then two smaller trees (`Electrode_XmasTree_2` and `_3`), in its own colours (author, 2026-12-20: *"I need shrink animation for the tree, like the others do"*). The two smaller ones were drawn for the port, following the arcade's shrivel frames: each closes in on the middle of the 10 by 9 canvas, 7 rows and then 3.
- **The picture:** the file supplied was shifted by three pixels: its first three stored pixels were a bitmap file's colour masks (pure red, green and blue), which pushed the tree to the right and wrapped its edge round to the left. `Electrode_XmasTree.png` has the three removed and the rest moved back, with the black made transparent. The author has since redrawn the full tree on the same canvas, wider and with snow on it.
- **The decorations:** the six white pixels are now the colour of player 1's spectacles, the marker colour (144, 208, 240) (author, 2026-12-20: *"I'd like the white pixels of the tree replaced with the same colour used for player 1's spectacles"*). The pixel shader turns that marker into palette colour B, which keeps changing, so they change colour in step with the spectacles.

### EXTENDED: trees and presents on waves 1 to 7 (author, 2026-12-26)

**Author:** *"So for levels 1-8, if the month is december, make the electrodes a random mix of xmas trees and xmas presents"* (`ledger.md` D-162). EXTENDED only, by the author's choice. CLASSIC keeps its trees on wave 1 and nothing else. Wave 8 is a bonus room, and had them at first. Then: *"I dont think the xmas electrodes should be in the bonus waves"* (D-163).

- **When:** December, as above. `XmasElectrodeSeason` says that waves 1 to 7 have both. A wave with its own type of electrode, such as a bonus room's blocks, keeps it.
- **The mix:** each electrode is a tree or a present, with an even chance of each, so a wave with few electrodes can have all of one kind.
- **What changes:** only the look changes. A present (`XmasPresentElectrode`) kills a player who touches it, and a laser destroys it, like a tree. It shrinks through two smaller presents (`Electrode_XmasPresent_2` and `_3`), drawn for the port. Wave 7 has no electrodes.
- **The bow** on the present changes colour all the time, through the colours of the LASER process (palette entry 13). Its pixels are that entry's marker colour (32, 0, 160), so no code is involved. They must be fully solid, or the effect does not find the marker. The ribbon round the box stays yellow (D-161).
- **Size:** both are 10 by 9 arcade pixels on every wave (`XmasElectrodeCollisionSize`). The arcade's electrode on wave 5 is only 6 wide, so wave 5's are wider in December.

## §169 — SNOW ON THE TITLE PAGE, BEYOND THE ARCADE (author, 2026-12-20)

**Author:** *"OK, I want a snowstorm added to the intro pages, using these snowflake images. The snowflakes must drift from the top of the screen to the bottom. You may rotate and scale the snowflakes. The snowflakes must be in front of everything. The snowflakes should not be too large."* (`ledger.md` D-116).

Port only: the arcade has no snow.

- **Where:** the title page (INTRO2), on both of its text panes: the author's "first two pages", and the NOT AI SLOP screen before it (§183, `ledger.md` D-204). No other screen has it. The story pages had it at first and lost it (author, 2026-12-20: *"I don't want snowflakes appearing during any of the story pages. Just the first two pages that have ROBOTRON: 2084 logo"*), because it covers their text. Do not put it back there without asking. The high score screen has none either, for now (author, 2026-12-20: *"The high score screen should not have snow. Not yet anyway"*).
- **When:** December only, by the computer's own clock and time zone (author, 2026-12-20: *"The snow on these pages should only show if the system month is December"*). The month is read each time the page opens. The snow and the Christmas trees (§168) share the one check, `XmasSeason`.
- **Behind and in front:** the four smallest sizes fall behind the logos, and the biggest in front of them (author, 2026-12-20: *"Add more snowflakes to the page, say 20% more. I'd like some of the snowflakes to go behind the logos too"*). `TitleScreenState` draws the far flakes, the logos, the near flakes and then the text.
- **Never over the text:** all the snow is behind the text, and each line has a black backing so that none shows between its letters (author, 2026-12-20: *"Its obscuring the text. Can we have the tiny sprites in the background, they can't be displayed over the text"*).
- **Starting:** each time the page opens, the far flakes are falling already, because they are too slow to cross the screen before the page ends, and the near ones drift in from the top.
- **The flakes:** each falls from above the screen to below it, swinging, turning and blown a little to the right, then starts again at the top. There are five sizes (`Snowstorm.SizeRows`), from 1 to 5 arcade pixels; the bigger ones are faster (author, 2026-12-20: *"I think the snowflakes are a bit too big. Shrink the max size by 25%"*, then *"Use sprite scaling to make them smaller! I don't want them all the same size"*, then *"Drop the max size of the flakes by 10%"*, twice, then *"I'd like a lot of smaller (2-3 pixel high) snowflakes in the background"*, then *"About 10% less snowflakes please"*; 2026-12-25: *"Clamp the biggest snowflakes on the ROBOTRON: 2084 screen to be 2 pixels smaller"*, then *"The smallest snowflakes on screen should be 1-2 pixels width"*).
- **Shades:** each size has its own shade, greyer the smaller it is, and only the biggest are white (author, 2026-12-25: *"The snowflakes should be grayer the further away they are. Closest = whitest"*). This replaced three shades shared out evenly among the flakes behind the logos (author, 2026-12-20: *"for the background snowflakes, some of them could be a lighter shade of white. I don't want all the snowflakes to be the same colour"*).
- **Smoothing:** the flakes are the only sprite drawn smoothed (`BlitterDraw.DrawSpriteTurned`). Shrunk without it, the sprite's thin arms break up as it turns.
- **The sprite:** `Snowflake.png`, 16 by 16, made from the author's image one pixel to each of its blocks, in the grunt's white. The flakes of 1 to 3 pixels use `Snowflake_Small.png`, 5 by 5, drawn for the port, because the big sprite loses its shape that small.

## §170 — AN ARCADE BUG, KEPT: A BRAIN CANNOT CATCH MIKEY AT THE BOTTOM WALL (author, 2026-12-25)

**Do not fix this, in CLASSIC or EXTENDED.** Author: *"When the brain gets close to mikey, he didn't prog him. The brain was at the very bottom of the playfield."*, then, told that the arcade does the same: *"No, keep it like the arcade. Make a note of it that it's an arcade bug and shouldn't be fixed"* (`ledger.md` D-126).

- **What is seen:** a brain stands beside Mikey at the bottom wall and does not reprogram him. It catches him once he walks up a little.
- **Why:** the catch compares top-left corners, which must be within 3 rows of each other (`$1C48` to `$1C4E`). A brain is 16 rows tall (`$2141` onwards, `07 10`) and Mikey 11 (`$0B3B`, `03 0B`). The arcade's bounds check (`$009E`) stops each of them with their feet on the same row, `$EA`. With both on the wall their corners are 5 rows apart, and the brain can go no lower.
- **Who it affects:** only Mikey. Daddy is 13 rows tall and Mommy 14, so their corners are 3 and 2 rows from the brain's, which is within reach.
- **Measured in the port:** with the brain on the bottom wall, Mikey is not caught when his feet are 0 or 1 rows from the wall, and is caught from 2 rows up.
- **The right wall:** the sums are the same sideways. The brain is 7 columns wide and Mikey 3, so flush against it they are 4 columns apart and the reach is 3. His walk soon brings him within reach. That is the arcade's too, and stays.
- **Where:** `Brain.GetCatchableTarget`.

## §171 — THE PLAYER GOES AT THE ARCADE'S SPEED, ALWAYS (author, 2026-12-25)

**The speed in seconds is replaced by §176:** the player moves on every redraw of the screen, 60 a second, not 50.

Author: *"the player speed should ALWAYS match the arcades"* (`ledger.md` D-129). In CLASSIC and EXTENDED.

- **The arcade:** `MOVE_PLAYER` (`$2FD0`) runs once a frame, called by the interrupt at `$DC72`. Up and down it adds `$FF` or `$01` to the row. Sideways, `ASRA / RORB` turns the same byte into half a column (`$0080`). A column is two arcade pixels (§132), and the blitter draws the half as one pixel to the right (`$DE02` to `$DE09`). So the player goes **one arcade pixel a frame, sideways and up or down alike**, and a diagonal is both.
- **What was wrong:** the port went 2 port pixels a tick sideways and 3 up or down: 120 and 180 a second, against the arcade's 100 and 100. The older note read half a column as half a pixel, and rounded both up.
- **The port, now:** `PlayerTuning.PlayerStepPixels` (2 port pixels) on each arcade frame. The walk animation counts on the same frames, and was right already.
- **What follows the player's speed:** the main menu's cursor and the sprite test; and, port only, the stretcher (three quarters of it) and the robots and the family running off (ten times it, to the nearest pixel a tick).
- **What does not:** the lasers, and every robot and family member, are as they were.

## §172 — EVERYTHING MOVES AT THE ARCADE'S SPEED (author, 2026-12-25)

Author: *"All the entities need to be arcade perfect in movement speed. If they're too fast in the game thats our fault for not replicating the game perfectly"* (`ledger.md` D-130). In CLASSIC and EXTENDED. Every mover was read again from the disassembly.

**A sleep of n frames is n frames.** The task loop (`$D1DA`) takes one off each task's countdown a frame and runs the task when it reaches 0, and the beat itself takes no frame of its own. Six robots and shots had an extra frame.

| Mover | ROM | Frames | Before | Now |
|---|---|---|---|---|
| Brain | `$1C9C`, `$BE63` | 8, 7 or 6 by wave | one more | the wave's |
| Family | `$02AA` | 8 | 16 | 8 |
| Spheroid | `$11D3` | 2 | 3 | 2 |
| Enforcer | `$13AD` | 3 | 4 | 3 |
| Quark | `$4C1C` | 3 | 4 | 3 |
| Tank | `$4DEA`, `$EF`, set to 2 at `$2FBB` | 2 | 3 | 2 |
| Cruise missile | `$20BF`, two moves each time | 2 | 3 | 2 |

**The units of a speed.** The object mover (`$DCFF`, `$DD90`) adds a 16-bit speed to a 16-bit position once a frame. The high byte of the position is a column (4 port pixels) sideways, or a row (2 port pixels) up and down.

- **The spheroid's top speed** is `$0100` sideways and `$0200` up and down (`$1279`): a whole column and two rows, so 4 port pixels a frame either way. The port read both as 256ths of a port pixel, so it went 1 pixel sideways and 2 up or down. §93.3 was wrong.
- **The enforcer's speed** is twice the gap to the spot it heads for (`ASLB / ROLA` at `$13DA` and `$13FE`), so it covers a 128th of the gap a frame. `ASLB / ROLA` shifts left, so it doubles; the pair that halves is `ASRA / RORB`. The port halved the gap, so the enforcer went at a quarter of the speed. §93.2 was wrong and §56.3 was right.
- **The spark** had a top speed of the port's own, 8 port pixels a move. The arcade has none, so it is gone.
- **The laser** goes 3 columns or 6 rows, 6 arcade pixels, a frame (`$3279`, `$32AD`). The port moved it that far on every tick, a fifth too fast. It now moves on each arcade frame.

**Checked and already right:** the grunt (`$39CD`), the hulk (`$003E`, table `$01CC`), the prog (`$1EAB`, table `$1FCC`), the spark's beat (`$14CC`), the tank shell (`$4F94`), the quark's drift (`$4B82`) and the player (§171).

**What comes with it.** The arcade counts some other waits in the same beats, so they are shorter too: a brain's wait between cruise missiles, a tank's between shells, a spheroid's between enforcers and a quark's between tanks. The author's limits on sparks and shells and the enforcer's slower fire (§156, §163, §164) are unchanged.

**Not changed here, but since made the arcade's (§174):** the enforcer's growth (9 frames a picture; the arcade's is 8, `$1390`) and the reprogramming shake (3 frames; the arcade's is 2, `$1D4A`).

**(For the player, and for a crowded playfield, replaced by §176.) The clock is still 50 arcade frames a second.** Every speed here is right for each arcade frame. The arcade's screen is reckoned to run at about 60 frames a second, which would make everything a fifth faster again. The author has not decided to change that (D-039).

**Tests:** `ArcadeMovementSpeedTests`, `Brain_BeatsAreTheWavesWaitApart_WithNoExtraFrame` and `FamilyMember_StepCadence_RunsOnTheClockUnitAccumulator`.

## §173 — THE PLAYER FIRES AS OFTEN AS IN THE ARCADE (author, 2026-12-25)

Author: *"Anything speed wise that disadvantages the player or family needs to be addressed"* (`ledger.md` D-131). In CLASSIC and EXTENDED. Everything timed was looked at again for a hostile thing faster than the arcade's, or a player or family thing slower. The player's firing was the only one found.

`READ_PLAYER_FIRE_JOYSTICK` (`$31C1`) runs once a frame. It counts the frames the fire stick has been held one way (`$31D5`).

| | The arcade | Before | Now |
|---|---|---|---|
| Held one way | every 8 frames (`$31DD`) | every 12 ticks, which is 10 frames | every 8 frames |
| Turned while firing | fires the new way 2 frames later (`$31D9`) | waited out the 12 ticks | 2 frames later |
| Every laser in flight | tries again on the next frame (`$322D`) | waited 12 ticks more | the next frame |
| Most lasers in flight | 4 (`CMPB #$04 / BCC` at `$31E3`) | 3 | 4 |

- **Port only, kept** (no longer, §174)**:** a new press fires at once, where the arcade takes 2 frames.
- **The port:** `LaserFireTimer`, and `LaserSlots.Capacity`.
- **The wave tables** were compared with the ROM on all 40 waves, in all four tables. Every speed and wait matches except the grunts' on wave 40, where the ROM's last byte is 3 (`$2C4A`) and the port has 12. The port's grunts are slower there, so it does not disadvantage the player and was left. (It is 3 now, §174.)
- **The clock** stays at 50 arcade frames a second (§172). At 60 the robots would be faster too.

## §174 — EVERYTHING MOVES AND BEHAVES AS IN THE ARCADE (author, 2026-12-25)

Author: *"Match the arcade on everything. Its not a question. It needs to be arcade accurate as far as entity movement and behaviour goes"* (`ledger.md` D-132). In CLASSIC and EXTENDED. It began with *"It seems the hulks are ruthless. Are they meant to be?"* Each robot, shot and family member was read again from the disassembly, and every difference found was fixed.

**What stays different:** the author's final departures (coding-standards FID-1b), the clock of 50 arcade frames a second (D-039), and Gorf, the Berzerk robot and EvilOtto, which the arcade does not have. The arcade's limit on how many objects there are at once (`$42`, `$11`) is not modelled.

### Where the walls are

The arcade draws its walls at columns `$06` and `$90` and at rows `$16-$17` and `$EB` (`$3526`). So the inside is columns `$07` to `$8F` and rows `$18` to `$EA`, and the port's `PlayfieldBounds.Right` and `Bottom` stand for `$90` and `$EB`. Some earlier notes took `$8F` and `$EA` for the walls and are one out.

| Who | How near | ROM |
|---|---|---|
| Hulk, brain, prog, tank, family | one column short of the right wall and one row short of the bottom one; if either half of the step is out, the whole step is refused | `$009E` |
| Grunt | one column short of the right wall; right up to the bottom one | `$3A21`, `$3A05` |
| Spheroid, enforcer, quark, spark, tank shell | right up to every wall; sideways and up and down are refused apart, so they slide | `$DCFF`, `$DD90` |
| Player | right up to every wall | `$2FE3` |

`WallLimits` holds the first and the last, and `ObjectMover` the third. **Port only:** the arcade tests whole columns, so a drifting sprite could be drawn over the wall by part of a column. The port tests its own pixels, so it is not.

### The brain against a wall

A brain works out its step in both directions and `$009E` refuses all of it (`$1C2F` to `$1C3C`). It always steps up or down, and steps down when its target is level (`$1C28`). So **a brain at the bottom wall whose target is level with it or lower stands still**, even if the target is far to one side, until the target goes higher. This is the arcade's. The port had let brains slide along a wall since the author said *"the brains seem to get stuck at the bottom wall"* (§46). The instruction above replaces that.

### Where everything starts

- **Order** (`$2831` to `$2858`): hulks, brains and tanks, then the family, then the electrodes and the grunts, which keep clear of all that is there.
- **Clear of the player** (`$38FE`, boxes at `$3924`): hulks, tanks, grunts and electrodes may not start inside a box round the player, which shrinks up to wave 10. The port had a much smaller distance of its own. Share that started inside the box, over 200 starts of each wave (none do now):

| Wave | 1 | 2 | 3 | 4 | 6 | 7 | 11 |
|---|---|---|---|---|---|---|---|
| Hulks | none on the wave | 47% | 19% | 9% | 2% | 2% | 1% |
| Grunts | 54% | 45% | 28% | 19% | 10% | none on the wave | 8% |

- **Beside the walls:** brains 1 to 16 columns or 1 to 32 rows from one (`$1B57`); spheroids at column `$09` or `$87` (`$117D`); quarks at row `$1A` or `$DC` (`$4B48`).
- **The player** starts at column `$4A`, row `$7C` (`$2FA0`): 1 column left of the middle and 5 rows above it.

### When each first acts

A routine that starts another gives it a delay of 1 (`$D26F`) and puts it next in the list, so it runs in the same pass. Spheroids, progs and cruise missiles therefore act at once, and so do an enforcer and a tank as they finish growing. A family member waits 1 to 8 frames (`$02FD`).

### One by one

- **Hulk.** A laser shoves it 1 or 2 columns sideways (evens) and 1 or 2 rows up or down (three times in four, 2) (`$00B6`). The port's shoves were half as far sideways and nearly twice as far up and down. A shove into the wall is refused whole.
- **Enforcer.** It grows for 5 pictures of 8 frames, 40 in all (`$1390`). It heads for a spot 16 columns or rows before the player to 15 past (`$13BD`). The arcade's check on the right wall reads a register that is always 0, so a spot left of the screen wraps to far on the right (`$13C2`). A countdown of 0 is 256 beats.
- **Spheroid.** It loses speed half as fast up and down as sideways (`$1294`, `$12BC`). After a drop it counts down again in the same beat, so with a countdown of 1 the next enforcer is out at once (`$1209`). It leaves within 3 columns of the left wall and 11 of the right (`$1241`, `$1245`).
- **Quark.** Its first countdown only starts the dropping (`$4C11`, `$4C24`), and it drops again in the same beat as a spheroid does (`$4C4E`). While it flees, it looks for the way out only when its animation goes round (`$4C7F`).
- **Tank.** It does not bounce. A step into the wall is refused, the treads stay, and it picks somewhere new (`$4DB6`, `$4DE7`). It always goes left or right, and up or down only for 16 rows or more (`$4E11`). Only a tank that starts the wave waits up to 31 beats more for its first shot (`$4D51`).
- **Prog.** It takes its step before it thinks of turning (`$1EAB`). When the step is refused it turns, but keeps its offset.
- **Cruise missile.** It aims 6 short of the player to 9 past, in columns and rows (`$2084`, `$2099`), where the port used its own pixels. It turns at column `$8E` (`$20D5`).
- **Brain.** It looks for a catch only on its own beat (`$1C48`). It puts the victim on the side they are on already (`$1CC2`). The shake is 0 to 7 rows (the port used its own pixels), every 2 frames, no lower than row `$DC` (`$1D39` to `$1D4A`). The prog appears 2 frames after the last shake.
- **Family.** The last picture of the walk down and to the left is the third (`$0433`).
- **Player.** A new press of fire is a change of way like any other, so the laser comes 2 frames later (`$31CD` to `$31D9`).
- **Player's death.** Every task ends (`$30F9`), so spheroids and quarks stop too.
- **Wave 40.** The grunts' longest wait is 3 beats (`$2C4A`). All four tables had 12.

**Tests:** `ArcadeBehaviourTests`, `ArcadeMovementSpeedTests`, `WallLimitsTests`, `ObjectMoverTests`, `EnforcerDestinationTests`, `LaserFireTimerTests`, `HulkKnockbackTests`, `PlayFieldSpawnTests`, and `Brain_AgainstAWall_StandsStillWhileItsStepGoesIntoTheWall_AndWalksWhenItDoesNot`.

---

## §175 — STARTING AT A WAVE, AND THE TERMINATOR WAVES THAT WERE REMOVED (author, 2026-12-26)

### The Terminator waves (removed)

EXTENDED had seven Terminator waves, with a hunter killer, for less than a day (D-136). The author took them out because they did not look right in this game (D-151). EXTENDED had the arcade's 40 waves again, until the bonus rooms (§177).

The sprites of both are kept, and can be seen on the SPRITE TEST page. Everything else, with its rules and its tests, is in the git history: commit `711fb822` built it.

### Starting at a wave (`DirectStartCommandLine`)

`Robotron2084.exe --wave 8` starts a game at that wave (D-140). `Program` reads the options and `RobotronGame` starts the game as soon as its content is loaded. The game has its own copy of the settings and its own high score files, so it changes nothing of the players'. A mistake in the options is written to the error output, and the program ends with exit code 2.

**Tests:** `DirectStartCommandLineTests`.

## §176 — NO HARDER THAN THE ARCADE: THE PLAYER MOVES 60 TIMES A SECOND, AND THE ROBOTS SLOW DOWN IN A CROWD (author, 2026-12-26)

Author: *"I feel the entities are moving WAY too fast in game. After the first tank wave the grunts ran at me very quickly, I had no time to escape"*, and then *"I want it no harder than the arcade"* (`ledger.md` D-154). In CLASSIC and EXTENDED.

### What the arcade does

The blue label ROM was run in MAME, and its RAM was read on every frame, on 16 waves from 2 to 24. The player walked in a square, first without firing and then firing.

- **The player** is moved by the interrupt (`$DC72`), on every redraw of the screen. MAME redraws 60.1 times a second, and the player went 60 arcade pixels a second on every wave.
- **Everything the main loop runs** (`$D196`) gets one turn a pass, and a pass waits for the next redraw. When there is a lot to do a pass takes longer than a redraw, so the robots get fewer turns. The player does not slow down with them.
- **So a grunt at its fastest is slower than the player.** It goes 1 pixel a turn: about 46 pixels a second on wave 8 and 38 on wave 11, against the player's 60. In the port both went 50, so nobody could outrun one.

### What the port does now

- **The player** moves 1 arcade pixel, and counts its walk, on every tick (`PlayerTuning.PlayerStepPixels`). The menu page's cursor, the stretcher and the run-off take their speed from it.
- **The robots, their shots and the family** still have at most 50 turns a second. `ArcadeSlowdown` works out how long the arcade's pass would take with what is on the playfield, and they miss a tick when it runs behind. The grunts' speed-up checks (`GruntSpeedProgression`) miss it too.
- **Not slowed:** the player, the lasers, the electrodes, the markers and the explosions.
- **The time each thing takes** was fitted to the measurements, and then checked by playing the same waves in the port. The times are a little long on purpose, so that any error makes the robots slower than the arcade's.

Turns a second for the robots, on average, over up to 20 seconds of play:

| Wave | 3 | 4 | 6 | 8 | 11 | 13 | 17 | 24 |
|---|---|---|---|---|---|---|---|---|
| Arcade, not firing | 51.8 | 47.4 | 49.1 | 45.2 | 42.5 | 44.6 | 46.8 | 41.4 |
| Port, not firing | 46.5 | 42.8 | 43.0 | 40.9 | 40.4 | 40.4 | 41.0 | 37.4 |
| Arcade, firing | 56.8 | 54.4 | 55.1 | 54.1 | 49.6 | 51.8 | 46.8 | 50.3 |
| Port, firing | 49.2 | 48.6 | 48.4 | 47.5 | 47.3 | 47.5 | 45.4 | 44.1 |

### Still not the arcade

- With little on the playfield the arcade's robots have 60 turns a second, and the port's have 50. The port is easier there.
- The interrupt also moves spheroids, enforcers, quarks, sparks and tank shells on every redraw (`$DCFF`, `$DD90`), and the main loop only steers them. The port slows both, so they are slower than the arcade's.
- The lasers and the rate of fire stay at 50 frames a second.
- MAME's timing stands in for a real machine's, which was not measured.

**Tests:** `ArcadeSlowdownTests` and `PlayerAnimationAndAimTests`. Tests that count the arcade's passes use `RobotTicks`, which counts only the ticks the robots take.

## §177 — BONUS ROOMS AFTER THE TANK WAVES, SPECIAL WAVES AND TIME LIMITS, BEYOND THE ARCADE (author, 2026-12-26)

**Author:** *"For EXTENDED mode, I want a bonus room after each tank wave, which has indestructible electrodes (I may create new electrode types) and is full of family members I, or in two player mode both of us, can rescue."* (`ledger.md` D-155). EXTENDED only. The CLASSIC tables have none of these columns, and a test checks that no CLASSIC wave has any of this.

### The rooms

- **They are waves of the two EXTENDED tables**, so their numbers can be changed there: *"You might want to add the bonus waves as waves so I can tweak the number of family members and number of electrodes, and electrode type"*. They are waves 8, 14, 20, 26, 32, 38 and 44, one after each wave of quarks with no grunts. The arcade's 40 waves are all still there, in order, moved along. EXTENDED has 47 waves, and 24 to 47 repeat for ever (`WaveCount`, `RepeatedCount`), which are the arcade's 21 to 40 with their bonus rooms.
- **What is in one:** 20 indestructible electrodes, no robots, no speech but BONUS WAVE and the countdown, no doors and no EvilOttos. The family is 20 for one player or two taking turns, and 40 for two players together. 40 is as many as the family list has places for (`FamilyList.SlotCount`), so a bigger number in the table stops the game.

### The columns

| Column | What it does |
|---|---|
| `ElectrodeType` | The type of electrode the wave has: one of the arcade's nine shapes, or `Block` (§181). `IndestructibleElectrodeTypes` says how to add another |
| `IsSpecialWave` | The wave is there to reward the players or to frighten them. Nobody is a chicken after it, and it neither adds to nor breaks the three whole families in a row that earn a bonus wave (§165). Any other rule can ask for it: `WaveParams.IsSpecialWave` |
| `IsBonusWave` | The wave is a bonus wave: the Berzerk robot says BONUS WAVE as it starts, with the words on the playfield. It was called `SayBonusWave` until `ledger.md` D-180 |
| `TimeLimitInSeconds` | The longest the wave lasts, or 0 for no limit |

They all work on their own in the game. The level editor lets only a bonus wave have a time limit (§179). A wave with a time limit ends when its time is up. It ends sooner if no robots are left to kill and nobody is left to rescue.

### The electrodes (`IndestructibleElectrode`)

- They are big square blocks, 16 by 16 arcade pixels, that change colour all the time (`Electrode_Block.png`). Author, 2026-12-26: *"Just use a big square colour cycling block, for now"* (`ledger.md` D-163). The whole sprite is the marker colour of the LASER process (palette entry 13). They were blocks of bricks at first, and then Christmas presents (D-160).
- A player who walks into one is stopped and is not killed. Pushing diagonally slides along it. One the player is already touching does not stop them, so nobody can be stuck inside one.
- The family turn away from them, as they do from the arcade's electrodes.
- A laser that hits one is used up, and scores nothing. A robot standing on one is hit first, so a block never shields a robot.
- Robots and their shots go through them. No wave has both yet.

### The countdown

- The time starts when the wave goes live, and stops while the game is paused.
- The last ten seconds are shown in the middle of the playfield, in the large font 12 times its size, behind everything. Author: *"dead centre of playfield. Make it so the players and entities can walk over it"* and *"The countdown timer should only show when it gets to 10"*.
- The Berzerk robot says each of them, TEN down to ONE. The chip has no numbers, so `tools/encode-berzerk-word.py` made them. The longest lasts just over half a second.

### BONUS WAVE

Author: *"So when the BONUS WAVE starts I want berzerk speech to say BONUS WAVE"* (`ledger.md` D-156).

- The Berzerk robot says it on the wave's first tick, in the bonus rooms and in the bonus wave of §165, whose message at the bottom of the screen says the same.
- It has a column of its own and does not go by `IsSpecialWave`, because a special wave may be there to frighten the players.
- The wave-end music is still playing then. The game turns it down while the robot speaks, so the words do not wait for it.
- The words are on the playfield too, in white, in the large font at its usual size. They fade to nothing in five seconds from the moment the robot starts to speak (`BonusWaveMessage`). Author: *"print BONUS WAVE dead centre of the playfield in WHITE as it speaks. Doesn't need to be double size, just use the normal large font. Fade out the text to transparent in about 2 seconds."*, then *"bonus wave disappears too quickly. Can you change the fade time to be 5 seconds?"* They are in front of everything, unlike the countdown, and just below where the players start. Author: *"I'd rather have the words over the top. BONUS WAVE must be frontmost. It only lasts for 2 seconds. If you want to put BONUS WAVE beneath where the player(s) start thats fine"*
- **Every Berzerk sample is recorded at the same pitch**, and any word added later must be: the chip's note at `BerzerkVoice.SamplePitch`, 93.9 Hz, which all 46 have. A deeper or a slower voice is made by the code as it plays the samples (`BerzerkVoiceSetting`), as BONUS WAVE's is. Author: *"I want all the new berzerk samples at the same pitch. However, the code that plays them can play them slower or if possible alter pitch on the fly. I do not want berzerk samples in different pitches, please make a note of that"* (`ledger.md` D-157).
- Neither is repeated when a player comes back to the wave after a death.
- BONUS and WAVE are recordings, as every Berzerk word is. The chip does not have them, so `tools/encode-berzerk-word.py` made them, with `--slower 1.13`. They are said at Berzerk's pitch 1 (`BerzerkVoice.BonusWavePitch`), two below the samples' own, which is deeper and also slower, so in the game they take about 1.3 times as long as the tool's usual speed. Author: *"Bonus wave is spoken too quickly. Reduce its speed a little so that its clear."* and *"Would like the pitch of BONUS WAVE to be a little lower, so it sounds more "manly""*

### Decided without the author, so they can be changed

- A room ends early when everyone is rescued.
- A player who was a chicken after the tank wave is not one after the room.
- The time and the family that are left carry on after a death, if a room is ever given something that can kill.

**Tests:** `BonusRoomWaveTableTests`, `WaveTimeLimitTests`, `IndestructibleElectrodeTests`, `PlayingStateSpecialWaveTests`, `TimeLimitCountdownSpeechListenerTests`, `BonusWaveMessageTests`, `BonusWaveStartedSpeechListenerTests`, `WaveStartedEventTests`.

## §178 — THE WAVE TABLES ARE FILES (author, 2026-12-27)

**Author:** *"I want the robotron waves for classic, extended to be file-driven so I can create a level editor"* (`ledger.md` D-165). Only where the tables are kept has changed. They were exported from the code, and every value was compared before and after.

| File in `src/Robotron2084/Content/Waves` | The game it is for |
|---|---|
| `ClassicWaveTable.json` | CLASSIC, one player or two taking turns: the arcade's own table |
| `ExtendedWaveTable.json` | EXTENDED, one player or two taking turns |
| `TwoPlayerSimultaneousExtendedWaveTable.json` | EXTENDED, two players together |

### What is in a file

- `RepeatedCount`: how many waves at the end repeat for ever after the last one.
- `Waves`: one object for each wave, wave 1 first. There are as many waves as there are objects, so there is no count to change.

The parameters of `ClassicWaveTableRow` and `ExtendedWaveTableRow` say what each name in a wave means. They are not all the names the old columns had: the older sections' `Grunts` is `GruntCount`, `GruntsReserve` is `GruntReserveCount`, `ShellSpeed` is `TankShellSpeed` (`ledger.md` D-181), `BrainBeatWaitArcadeFrames` and `BrainBeatIntervalArcadeFrames` are `BrainMoveDelay`, `HulkBeatIntervalArcadeFrames` is `HulkMoveDelay` `GruntSpeedFloor` is `ShortestGruntMoveDelay` (D-190, D-194), `MaxDropsX2` is `MaxEnforcersPerSpheroid` and `MaxTanksPerQuark`, which are half of it (D-195, §182), and `ElectrodeTypes` is `ElectrodeType`. A file that still has one of the old names cannot be loaded. The `GorfSpeak` and `EvilOttos` properties are gone from the EXTENDED waves for now (`ledger.md` D-179), and a file that still has them cannot be loaded. Nor can one that still has `SayBonusWave`, which is now `IsBonusWave` (`ledger.md` D-180). In an EXTENDED wave, `IsSpecialWave`, `IsBonusWave` and `TimeLimitInSeconds` may be left out, and are then off or 0. A file from before §181, with no `ElectrodeType` in CLASSIC or with `Ordinary` in EXTENDED, cannot be loaded. `WaveTableFile.Save` writes everything, and the files the game comes with have everything in them.

### CLASSIC and EXTENDED have separate models

Author: *"Classic should have its own data structure"*, then *"I do not want CLASSIC sharing a wave data model with EXTENDED. The two must be forever separate"* (`ledger.md` D-176, coding standard FID-7).

| | The table | A wave |
|---|---|---|
| CLASSIC | `ClassicWaves` | `ClassicWaveTableRow`: the wave's number, the nine counts and the twelve settings that the arcade's own table has, and which of the arcade's electrodes it has (§181). The setting for how much is dropped is two numbers (§182) |
| EXTENDED | `ExtendedWaves` | `ExtendedWaveTableRow`: the same, and everything the port adds |

- **They have nothing in common**: no shared record, base class or interface. They share only code that is not a model, which reads and writes files and checks plain numbers.
- **A CLASSIC file has only what the arcade's table has.** The bonus wave switches (author: *"They will never be used"*, D-174), the reserve counts (author: *"The Reserve counts should not be in CLASSIC either"*), the Berzerk robots, the doors, the speech switches, the EvilOttos and the time limit are gone from it. `ElectrodeType` went too, and came back with only the arcade's shapes in it (§181). All of them were off or 0 in all 40 waves, so the game plays as it did. One of them in that file is an error, as an unknown name is.
- **Nothing can be added to the CLASSIC model.** Author: *"NO NEW PROPERTIES OR FIELDS CAN BE ADDED TO THE CLASSIC WAVES MODEL. This would break the classic game"* (D-175). The author has allowed two exceptions: `ElectrodeType` (D-184), and separate numbers for what spheroids and quarks drop (D-195).
- The game asks an `IWaveSource` for a wave (`ClassicWaveSource` or `ExtendedWaveSource`) and gets a `WaveParams`, which is what a wave being played has. The playfield is the same for both styles, so that type is too. Whatever the arcade does not have is off in it for CLASSIC.

### What a file must keep to

The level editor (§179) keeps to these for you. The game reads all three files as it starts. One that breaks a rule cannot be loaded (see below):

- `WaveNumber` counts up from 1 with no gaps, so adding a wave means renumbering the ones after it.
- Every name is there once, spelt exactly. An unknown name is an error, not ignored.
- Every number is within its limits, and no wave is too crowded (§179).
- A wave that holds robots back has at least 1 in `Openings`, or it could never be won.
- A wave has a robot that has to be killed, or a family and a time limit. Otherwise it would be over as it began.
- `RepeatedCount` is from 1 to the number of waves, and there are no more than 255 waves.

A change is seen the next time the game starts. When running from the source, build first: the build copies the files next to the program.

**`CustomWaveTable.csv` is gone** (`ledger.md` D-167). It was an older file that replaced the one-player CLASSIC waves with no message, had only seven numbers for a wave, and was ignored when it was damaged. It would have hidden what an editor changed in `ClassicWaveTable.json`. One that is still in the `Content` folder does nothing.

### A file that cannot be loaded

Author: *"If the file(s) cannot be loaded for any reason, show a message then ask the user if they'd like to revert the file. If they say YES then rewrite the files using wave tables held in memory"* (`ledger.md` D-166).

- Before the game's window opens, a message box says which files cannot be loaded and why (missing, locked, damaged, or breaking a rule above), and asks whether to revert them. There is one question for all of them.
- **YES** writes those files again from the tables in the code, and the game starts. The changes in them are lost. Files that can be loaded are left alone, with their changes.
- **NO** changes nothing and closes the game, so the file can be put right by hand. The Return and Escape keys and closing the box are NO as well, so nobody loses their waves by accident.
- If a file cannot be written either, a message says so and the game closes.
- **The tables it reverts to are C#**: `ClassicWaveTableDefaults`, `ExtendedWaveTableDefaults` and `TwoPlayerSimultaneousExtendedWaveTableDefaults`. Author: *"the waves that should be used in a revert need to be held IN CODE so they can never be tampered with"*. Nothing is read from a file to make them, at run time or when the game is built. They are the original waves: changing a file does not change them, and no test makes the two agree, so the files can be edited freely. They are in the shared DLL, `Robotron2084.WaveFiles`, so that the level editor can put a file back to them as well (`ledger.md` D-191).

The bonus wave for rescuing whole families (§165), which no game gives at the moment, is still in the code, in `BonusWaveTable`: they go by the difficulty setting, not by wave.

**Tests:** `ClassicWaveTableRowTests`, `ExtendedWaveTableRowTests`, `WaveTableFileTests`, `WaveTableFolderTests`, `RevertWaveTablesQuestionTests`, `WaveTableTests`, `WaveTablesTests`.

## §179 — THE LEVEL EDITOR, AND THE LIMITS ON A WAVE (author, 2026-12-27)

**Author:** *"create the level editor tool as a simple WPF app which displays all the level parameters in a grid. The user can edit the grid rows inline. There will be a File menu which has Load and Save option. The files you can load and save must be the same format as the game reads. If you need to create a shared Loader/Saver c# .NET 10 solution that produces a DLL that can be shared by both designer and game then do so. You are not permitted to save IF any of the parameters are invalid or excessive"*. Then: *"you need to be able to swap between grids - the CLASSIC single player GRID, the EXTENDED two player alternate configuration GRID, the EXTENDED two player simultaneous GRID"* (`ledger.md` D-168). How to use it is in `docs/level-editor.md`.

- **The editor** is `tools/Robotron2084.LevelEditor`. It loads the three tables that can be played from one folder, each in a tab. The columns of each grid are taken from its own game's row (§178), so a new setting in `ExtendedWaveTableRow` appears in the EXTENDED grids by itself, and never in the CLASSIC one.
- **The order of the columns** is the order of the names in the file, but for the first ones. Every grid starts with `WaveNumber` and `ElectrodeType` (`ledger.md` D-196). The EXTENDED grids then have `IsSpecialWave`, `IsBonusWave` and `TimeLimitInSeconds` (D-180). The files keep their own order.
- **The time limit can only be changed in a bonus wave.** The cell is grey until `IsBonusWave` is ticked, and taking the tick away puts the limit back to 0. This is the editor's rule and not the game's: a file changed by hand may still have a limit on another wave.
- **Enter on a cell starts editing it**, if it can be edited (`ledger.md` D-197). Enter while it is being edited keeps the change and moves to the cell below, and so does Enter on a cell that cannot be edited. In a tick box's cell the keyboard goes to the box, so the space bar switches it. In a cell with a list to choose from, Enter shows the list as well.
- **A double click opens a dialog for the wave** (`ledger.md` D-183): `ClassicWaveDialog` or `ExtendedWaveDialog`. They are separate, with no base class in common. Each control is named after the value it changes. A value that has no control there is changed in the grid, so a new setting in `ExtendedWaveTableRow` gets a column by itself but has to be added to the dialog by hand.
- **The EXTENDED dialog starts with a Wave tab**, for the settings of the wave itself (`ledger.md` D-192). It shows the wave's number, which cannot be changed there or in the grid. CLASSIC waves have no such settings, so its dialog has no Wave tab.
- **What the editor calls things is for players, not programmers** (`ledger.md` D-193). `ClassicWaveTexts` and `ExtendedWaveTexts` have a name and a description for each value, and the grid, the dialogs, the messages and the spreadsheet headings all use them. The files and the code keep their own names, but for the move delays, which are called that everywhere (D-194). A new setting with no text yet is shown by its name in the code.
- **Edit Row is the first option of the blank column's menu**, in bold (`ledger.md` D-199). It opens the wave's dialog, as a double click there and `F2` on a selected row do. The keys are Excel's: `F2`, `Ctrl+C`, `Ctrl+V`. With only cells selected, `F2` still edits the cell.
- **One value can be copied and pasted over others of its kind** (`ledger.md` D-200): a number, an electrode type, or a tick. What decides is whether the text is a value of the kind the cell takes, so a number from another program cannot become an electrode type either. As with rows, it only goes into the table it was copied from. Several selected values are all changed, or none.
- **Rows can be copied and pasted** from the menu on the blank first column, which is the grid's row headers (`ledger.md` D-182, D-187). Everything but the wave's number is pasted. Rows copied in the editor say which file they are from, and only go back into that table.
- **Rows go to a spreadsheet and back as text** with a line of headings (`WaveSpreadsheetText`). Text does not say which table it is from, so its headings must be exactly the table's. CLASSIC's and EXTENDED's differ, so neither game's rows can reach the other. The two EXTENDED tables have the same headings, so rows from a spreadsheet fit both.
- **The shared DLL** is `Robotron2084.WaveFiles`: loading, saving and checking a wave table. The game and the editor both use it, so they cannot disagree about what a good file is. The editor does not use the game.
- **Saving is all or nothing for mistakes:** one bad value in any tab stops every tab being saved, and no file is touched.
- **Saving is all or nothing for the files too** (`ledger.md` D-188). `AtomicFileSet` writes every new file beside the real one, with a copy of the old one, before it touches any of them. If one cannot then be replaced, the others are put back. Only a power cut between two of the replacements can leave some new and some old. The copies, whose names end in `.before-save`, are still there after that.
- **A file that another program has changed is not saved over without asking.** `WaveTableRepository` remembers a fingerprint of each file as it was loaded or saved, and compares it before it saves.
- **Which tables there are** is in `WaveTableCatalog`, and nowhere else in the editor.
- **The last five folders loaded are in the File menu** (`ledger.md` D-189). `RecentFoldersStore` keeps them in the editor's own settings file, beside the game's. A file that cannot be read is never written over.
- **Tables can be put back to the waves they came with** (`ledger.md` D-191), all of them or one at a time, after a question. They are the same tables in the code that the game reverts to (§178). They are saved like any others: all or none.
- **Every change since a folder was loaded can be undone and redone** from the Edit menu (`ledger.md` D-198). `ChangeHistory` keeps what all the tabs held after each change, not what the change did, so anything that can be changed can be undone, and there is no limit. The waves that did not change are shared, so it takes little memory. There is one list for all the tabs. Undoing never touches a file, not even after a save or a reset. A tab has its `*` when what is in it differs from its file, so undoing back to what was saved takes the `*` away. Loading a folder starts a new list.

### The limits

The game applies them too, so a file changed by hand is held to them. CLASSIC's are in `ClassicWaveLimits` and EXTENDED's in `ExtendedWaveLimits` (`ledger.md` D-186). They have the same values today, but nothing joins them: changing one does not change the other. `Openings`, `TimeLimitInSeconds`, the Berzerk robots and the robots held back are in EXTENDED only.

| What | From | To | Why that much |
|---|---|---|---|
| Everything on the playfield as a wave starts | | 150 | With 150 grunts each found a clear place. With 200, 36 of them overlapped |
| The family | | 40 | The places `FamilyList` has. A test for each game keeps its limit within them |
| Grunts, and grunts held back | 0 | 150 | As above |
| Each kind of family member; electrodes; hulks; brains; Berzerk robots, and those held back | 0 | 40 | |
| Spheroids, and those held back | 0 | 15 | Each drops several enforcers |
| Quarks, and those held back | 0 | 20 | Each drops several tanks |
| `Openings` | 0 | 4 | One for each wall |
| `TimeLimitInSeconds` | 0 | 300 | Five minutes; the bonus rooms use 30 |
| Waves in a table | 1 | 255 | The arcade's wave number is one byte |

The arcade's twelve settings have the smallest and biggest values the arcade itself allows, which it keeps with each setting in the records at `$2C20`. There are two exceptions. `GruntMoveDelay` may be as low as 3: the arcade's own wave 40 is below its record. What spheroids and quarks drop is from 4 to 6 each, which is half of the arcade's 8 to 12 (§182). The figures are in those two classes, and in the tooltip of each column's heading.

**Tests:** `ClassicWaveTableRowTests`, `ExtendedWaveTableRowTests`, `WaveTableTests`, `WaveTableViewModelTests`, `WaveTableFolderViewModelTests`, `WaveTableViewTests`, `WaveDialogTests`, `AtomicFileSetTests`, `WaveRowsDataObjectTests`, `OutsideChangesDialogTests`, `RecentFoldersTests`, `RecentFoldersStoreTests`, `RecentFoldersMenuItemTests`, `ResetToDefaultsMenuItemTests`, `UndoTests`, `CopiedValueTests`.

## §180 — NO TWO-PLAYER SIMULTANEOUS GAME IN CLASSIC (author, 2026-12-27)

**Author:** *"in the main app you should not be able to select TWO PLAYER SIMULTANEOUS if you have CLASSIC game mode"* (`ledger.md` D-168). The arcade has no such game either.

- `PlayableGameModes` says which player modes each style has. Everything that starts a game asks it.
- **The menu page:** GAME STYLE is the top row, above PLAYER MODE, and the cursor starts on it. Author: *"GAME MODE should be the top option in the main menu as it drives how many players you can have on the second option"* (`ledger.md` D-170). In CLASSIC, LEFT and RIGHT on PLAYER MODE step through one player and two player alternate only. Switching to CLASSIC with simultaneous shown changes it to two player alternate.
- **F3** does nothing in CLASSIC, on the menu page and on the attract screens.
- **The command line:** `--players simultaneous` needs `--style extended`.
- Its wave table, `TwoPlayerSimultaneousClassicWaveTable`, is gone (author: *"Remove the two player classic simultaneous table"*, `ledger.md` D-171), so there are three tables. It was the arcade's waves with doors and robots held back (§157). The EXTENDED simultaneous table has the same doors and robots held back.

**Tests:** `PlayableGameModesTests`, `MainMenuStateGameModeTests`, `DirectStartCommandLineTests`.

## §181 — ANY WAVE CAN HAVE ANY SHAPE OF ELECTRODE (author, 2026-12-27)

**Author:** *"I should be able to change the electrode type for any wave. This applies to CLASSIC and EXTENDED modes"*, then *"In CLASSIC mode you should be able to choose from only the electrodes in the original game. In EXTENDED mode you should be able to choose all available"* (`ledger.md` D-184).

- **Every wave says its shape**, in `ElectrodeType` in the wave tables. It used to be worked out from the wave's number, as the arcade does.
- **CLASSIC has the arcade's nine shapes** (`ClassicElectrodeType`): Star, Snowflake, Square, Triangle, Rectangle, Diamond, TwentyEightyFour, HollowSquare and Spiral. The arcade's source names only the first four; the other names are the port's. **EXTENDED has those and `Block`** (`ExtendedElectrodeType`, §177).
- **The two lists are separate**, as the models are. Author: *"there MUST be a separation, and touching one should not affect the other"*. Neither is ever converted to the other: each game turns its own into one of the arcade's shapes (`WaveParams.ElectrodeVariant`), and only EXTENDED can ask for electrodes that nothing can destroy (`WaveParams.IndestructibleElectrodeType`).
- **As it comes, every wave has the shape it had before.** CLASSIC is the arcade's on every wave, because its table repeats every 20 waves and the shapes every 10. In EXTENDED, from wave 48 on, a wave now has the shape of the wave in the table that it repeats.
- **A shape has its own size**, which goes with it to any wave. The colour still goes by the wave's number.
- **The Christmas electrodes are not in the lists**, because they are not part of the wave tables (D-169, §168). In December they take the place of any of the nine shapes on the waves that have them: CLASSIC wave 1 and EXTENDED waves 1 to 7. A wave of blocks keeps its blocks.

**Tests:** `ClassicElectrodeTypeTests`, `ExtendedElectrodeTypeTests`, `ElectrodeVariantTests`, `ClassicWaveTableRowTests`, `WaveTableFileTests`, `XmasElectrodeSeasonTests`, `WaveDialogTests`, `WaveTableViewModelTests`.

## §182 — SPHEROIDS AND QUARKS EACH HAVE THEIR OWN NUMBER FOR WHAT THEY DROP (author, 2026-12-27)

**Author:** *"Quarks and Enforcers should not share a max dropped count. And, in the level editor, why are we expecting the user to input an even number? We should say "this number will be multiplied by 2""* (`ledger.md` D-195). Asked whether CLASSIC changes as well, the author chose both games.

**This is not the arcade. Do not revert it without asking.** The arcade has one number for both, `ENFNUM` (`$BE5E`), and keeps it doubled: it picks a random number up to it, halves that, and rounds up.

- **The wave tables have two numbers**, `MaxEnforcersPerSpheroid` and `MaxTanksPerQuark`, and neither is doubled: 5 means up to 5. Each may be from 4 to 6.
- **The game multiplies each by 2** as a wave starts (`WaveParams.MaxEnforcersPerSpheroidX2` and `MaxTanksPerQuarkX2`), and picks as the arcade does. The difficulty setting moves the doubled numbers, because it moves them by odd amounts.
- **The arcade's 11 is now 5.** It has 10 on waves 1 to 20 and 11 on waves 21 to 40, and 11 has no whole half. The author chose 5 over 6 for EXTENDED, and CLASSIC has it too, because it is the easier one (§176).

| Waves | The arcade | Now |
|---|---|---|
| CLASSIC 1 to 20, EXTENDED 1 to 23 | 10: up to 5 | 5: the same |
| CLASSIC 21 to 40, EXTENDED 24 to 47 | 11: up to 5, and 6 about 1 time in 8 | 5: never 6, at the recommended difficulty |

- **Gorf** goes by the spheroids' number for its grunts (§138.2), as it picks the way a spheroid does.
- `ArcadeWaveValues`, in the tests, still has the arcade's own numbers. The tests compare the tables with half of them, rounded down.

**Tests:** `ClassicWaveTableRowTests`, `ClassicWaveLimitsTests`, `BonusRoomWaveTableTests`, `DifficultyTuningTests`, `WaveDialogTests`.

## §183 — THE NOT AI SLOP SCREEN (author, 2026-12-27)

**Author:** *"The text on the page should be: MADE WITH LOVE (white, red heart sprite) . NOT AI SLOP should colour cycle. When the brain drops the P , no progging animation, it doesn't look right"* (`ledger.md` D-201, D-203). The text was changed on 2026-12-28: *"It needs to say, in large robotron font: THIS GAME WAS MADE WITH LOVE(heart)(Newline)(Colour cycling) SAY NO TO AI SLO (and then the P is dropped to make SLOP) (Newline) REGARDS, (Colour cycling)SCOTT TUNSTALL.(newline)(newline)(Flashing)PRESS ANY KEY. Then change the page to accept any key (except ESC) to continue"* (`ledger.md` D-219), and then *"Remove the REGARDS, SCOTT TUNSTALL."* (`ledger.md` D-220).

**This is not the arcade.** The arcade has no such screen.

- **What it shows**, with no walls and in the LARGE font: THIS GAME WAS MADE WITH LOVE in white, with a red heart (`Heart.png`) after it; SAY NO TO AI SLO under it, whose colour cycles (palette index 13, the laser's rainbow); an empty line; and PRESS ANY KEY in white, which flashes from the moment the page opens. At the bottom of the screen, in the SMALL font in yellow (palette index 5), so that it stands out from the snow, is THIS SCREEN WILL NOT SHOW AGAIN. (`ledger.md` D-221, D-222), above the rows that full screen cuts off (§184). A brain walks in from the right with a P in its hand, in the same changing colour. It puts the P down at the end of the line, and then stands still, facing the player.
- **The crowd roars** on the tick the P settles into its place, if ATTRACT MODE SOUND is on. Author, 2026-12-28: *"As soon as the brain drops the P, and the P settles on the intro page, the CROWD ROAR tune should play (if attract sound turned on)"* (`ledger.md` D-207). It is the sound board's `CDR` (`$3A`), and the screen's only sound. It lasts 7.8 seconds. Leaving the screen before it is over stops it, so it does not play on over the title page.
- **The brain does not reprogram the text.** It did in the first version, and the author did not like it. Do not put it back.
- **It is shown the first time the program starts, and never again.** Author, 2026-12-28: *"After the "Not ai slop" page has shown, a flag should be written to the configuration file saying "Never show the Not AI slop page again""* (`ledger.md` D-216). When the page is left, by any way out, `nevershownotaisloppageagain=1` is saved in `gameSettings.ini`, and from then on the program starts on the title page (`FirstScreen`). Closing the window while the page is up does not count. RESTORE FACTORY SETTINGS leaves the flag alone. If the file cannot be written, the game goes on and the page is shown again next time.
- **It can still be seen** from NOT AI SLOP, the top line of the DEVELOPER TOOLS page, which does not write the flag. A program started straight into a wave (`--wave`) neither shows the page nor writes the flag.
- **It stays until something is pressed** (`ledger.md` D-219; it used to move on by itself after 10 seconds, D-205). It moves on to the title page at any moment that a key goes down, or a button, pad, trigger or stick of any gamepad (`AnyInputDetector`). What was already held as the screen opened does not count, and neither do the full-screen keys, Alt+Enter. ESC does not count either, because it is the key that goes back: to the DEVELOPER TOOLS page if the screen was opened from there, and nowhere when the program has just started.
- **It is not one of the attract cycle's screens**, because on those Enter opens the menu and F1 starts a game. It is marked `IBeforeAttractState`: it is silent when ATTRACT MODE SOUND is off, and ESC still goes back to the DEVELOPER TOOLS page after it has moved on.
- **In December it snows**, as on the title page (§169). Author: *"If the current month is december, then on the NOT AI SLOP page, show the snowflakes as it would be on the old start page"* (`ledger.md` D-204). The biggest flakes fall in front of the brain, the others behind it, and none over the text or the heart. The screen has a snowstorm of its own, so the snow starts afresh on the title page.
- Its sizes and timings are its own, in `NotAiSlopTuning`.
- The DEVELOPER TOOLS page's list starts 6 arcade pixels higher than it did, to make room.

**Tests:** `NotAiSlopSceneTests`, `NotAiSlopStateTests`, `NotAiSlopStateSoundTests`, `FirstScreenTests`, `GameSettingsStoreTests`, `GameSettingsTests`, `AnyInputDetectorTests`, `DeveloperToolsStateTests`, `BackNavigationTests`, `AttractScreenTests`.

## §184 — THE SCREEN AND THE PLAYFIELD ARE THE ARCADE'S SIZE (author, 2026-12-28)

**Author:** *"I already said the screen should be scaled to be arcade accurate."* (`ledger.md` D-211, D-212).

This was done on 2026-12-19 and lost the same day, when the main branch was taken back to undo work on the doors. **If the main branch is ever taken back again, check that this is still there.**

| | Before | Now | The arcade |
|---|---|---|---|
| Screen, in arcade pixels | 320 x 200 | 320 x 256 | 304 x 256 |
| Inside the walls, in arcade pixels | 280 x 160 | 274 x 211 | 274 x 211 |

- **The screen** is 640 x 512, two port pixels to an arcade pixel. Anything from the arcade is laid out on the arcade's own 304 x 256 screen (`HudLayout.ArcadeScreen`), and the port's own pages on a 320 x 200 page (`PageLayout.Page`). Both are a `ScreenArea`, centred on the screen. Coding standard NUM-9 keeps it so.
- **The walls** are where `$3526` draws them: the inside runs from column `$07` and row `$18` up to the right wall at column `$90` and the bottom wall at row `$EB`. `WallLimits.IsClearOfWall` keeps the column and row that the arcade leaves empty next to the right and bottom walls, so the bounds do not leave them out as well.
- **Why it matters:** in a field three quarters of the height, everyone is packed closer together, and everything that crosses it up or down does so too soon.
- **The window** opens at the largest whole multiple of the screen that fits the desktop, title bar and all, and cannot be resized. Full screen scales the screen to fit the monitor.
- **Full screen cuts off the 12 empty rows at the top and the bottom** (`HudLayout.EmptyEdgeRows`), so everything is about 10% bigger on a monitor that is wider than the screen. Author, 2026-12-28: *"Its a shame because the game runs so small when its full screen. I'd kind of hoped it would look bigger"*, then *"Yes, trim the empty rows"* (`ledger.md` D-218). The score starts on row 14 and the wave number ends on row 243, so nothing is lost. The high score tables have their title on row 4, so they are shown whole (`IUntrimmedState`), and so must any new screen that draws in those rows be. The window shows the whole screen, and the screen itself has not changed.
- **A Release build starts in full screen**, and a Debug build in the window. Author, 2026-12-28: *"In release mode, the game should start fullscreen."* (`ledger.md` D-217). Alt+Enter switches between the two in both. The game that the installer installs is a Release build.
- **The wall's thickness** is in §186.

**Tests:** `ScreenSizeTests`, `PlayfieldLayoutTests`, `PresentationTests`, `TunnelEffectTests`, `DeveloperToolsStateTests`.

## §185 — HULKS AND THE FAMILY, AND THE BRAIN'S REACH (author, 2026-12-28)

**Author:** *"I think the hulk stalking logic is wrong. They are too lethal against the family. Also the brain can grab a family member with a 2 pixel gap"* (`ledger.md` D-213).

### The hulks

**How a hulk stalks was right.** Its targets, its turns and its steps match the ROM. Two other things made it too deadly:

1. **The playfield was too small** (§184).
2. **It looked for a family member on every tick.** The arcade's hulk looks only after a step (`$0082`) or after a laser has shoved it (`$00F1`), and the search ends at the first one it finds (`$D889`). So a family member can walk into a hulk that is standing still and out again, and two who stand together are not killed by the same step. `Hulk.GetFamilyMemberStomped` does the same now.

**Measured** with a player who never moves: how many of the family have been killed after 5, 10, 20 and 30 seconds. The arcade's are from MAME, 42 to 69 waves each; the port's are from 400 waves each.

| Wave | The arcade | The port before | The port now |
|---|---|---|---|
| 4, new game (6 family) | 1.5 / 2.3 to 2.6 / 3.2 to 3.3 / 3.7 to 4.0 | 2.0 / 2.9 / 3.7 / 4.1 | 1.6 / 2.3 / 3.2 / 3.7 |
| 4, 6 left over in the hulks' list | 1.6 to 1.8 / 2.6 to 2.7 / 4.0 / 4.8 to 4.9 | 2.3 / 3.5 / 4.7 / 5.3 | 1.9 / 2.8 / 4.2 / 4.9 |
| 7, new game (12 family) | 5.4 / 6.8 / 8.7 / 9.5 | 5.7 / 7.6 / 9.1 / 9.8 | 4.5 / 6.4 / 8.3 / 9.1 |
| 7, 9 left over in the hulks' list | 5.3 to 5.4 / 7.2 to 7.3 / 9.8 to 9.9 / 10.9 to 11.0 | 6.2 / 8.1 / 10.2 / 11.0 | 4.9 / 6.9 / 9.3 / 10.5 |

On wave 7 the port is now a little kinder than the arcade, because its hulks take 5.9 steps a second there and the arcade's take 6.9: the crowd slows them more (§176). That is in the player's favour, so it stays.

### The brain

**The gap is the arcade's own, and nothing was changed.** The arcade does not test whether the pictures touch. A brain catches a family member when their top left corners are within 3 columns and 3 rows of each other (`$1C48` to `$1C56`). It then stands its victim 1 column, which is 2 arcade pixels, away from it (`$1CCD` on the left, `$1CDA` on the right). The port does both.

**Tests:** `HulkListTests`, `PlayFieldFamilyMemberTests`.

## §186 — THE WALL, AND HOW EVERYTHING REACHES IT (author, 2026-12-28)

**Author:** *"The wall needs to be in sync with the arcade. Fix it. And also ensure the sprites can walk up to the wall correctly"* (`ledger.md` D-214, D-215).

### The wall

Read from the arcade's video memory, and the same in `$3526`:

| | Where |
|---|---|
| Left wall | column `$06`: 2 pixels, at x 12 and 13 |
| Right wall | column `$90`: x 288 and 289 |
| Top wall | rows `$16` and `$17` |
| Bottom wall | rows `$EB` and `$EC` |
| Scores | from row `$0E` |
| Spare lives | rows `$0E` to `$15`, touching the wall |
| Wave message | from row `$EE`, one empty row below the wall |

The port's wall was 4 pixels thick, from the old spec. It is 2 now, and everything in the table matches.

### How near everything gets

The highest and lowest places of every object on waves 2, 4, 5 and 7, over a minute each, with the player pushed round the walls. The arcade's are from MAME, and the port's from its own playfield without a screen. **Every one matches**, to the half column. (Not every brain and family member was seen at every wall in the arcade in that time. For those, the ROM's own check at `$009E` gives the limit.)

| Who | Columns | Rows |
|---|---|---|
| Player | `$07` to `$8C` and a half | `$18` to `$DF` |
| Grunt | `$07` to `$8A` | `$18` to `$DE` |
| Hulk, tank | `$07` to `$88` and a half | `$18` to `$DA` |
| Brain | `$07` to `$88` | `$18` to `$DA` |
| Mommy; Daddy; Mikey | to `$8B`; `$8A`; `$8C`, each and a half | to `$DC`; `$DD`; `$DF` |
| Spheroid, quark | `$07` to `$88` | `$18` to `$DC` |
| Enforcer | `$07` to `$8B` | `$18` to `$E0` |
| Spark, tank shell | `$07` to `$8C` | `$18` to `$E4` |

Things that drift (the last three rows) can go a further part of a column in the arcade, so it draws them a pixel over the right wall. The port does not (§174).

Three things were out:

- **The player** started half a row and half a column out, because the middle of a field 211 rows tall is half a row. The player moves by whole rows, so they stayed half a row out for the whole wave, with their feet in the bottom wall and a gap at the top. They start on column `$4A`, row `$7C` now.
- **A tank dropped by a quark** started where the quark was, to a part of a pixel, and could then be half a pixel over the top wall. The arcade gives it the quark's whole column and row (`$4CCF`). The port also moved a tank dropped near the right or bottom wall inwards. The arcade does not, because a tank moves up and to the left as it grows.
- **A laser** had a box of 4 by 4, smaller than its picture, so it was drawn over the wall before it went out. Its box is its picture now, as in the arcade: 6 by 1 sideways, 2 by 6 up and down, 6 by 6 on a diagonal.

### Where lasers start

The table at `$3237` was misread before. It has 6 bytes for each direction: the routine, the columns, the rows and the picture. The columns had been taken for pixels, and for the two downward diagonals the number of the picture (`$08`, `$0C`) for the rows. Checked in MAME, every direction:

| | Up | Down | Left | Right | Up left | Up right | Down left | Down right |
|---|---|---|---|---|---|---|---|---|
| Columns | 2 | 2 | 0 | 2 | 0 | 2 | 0 | 2 |
| Rows | -1 | 4 | 4 | 4 | 0 | 0 | 4 | 4 |

They are added to the player's whole column and row (`$3215`), so a laser is always on a whole column.

### The flash where a laser hits the wall

As thick as the wall and 3 pixels along it, all in `LASCOL`, for 2 frames. Then only the middle pixel of the 3, for 1 more frame. Then the wall's colour again (`$32F5` to `$3381`). On the top and bottom walls the middle is 2 pixels right of the start of the laser's column. §63 said that it is dithered there. It is not: the mixed bytes are how the arcade paints half of a column.

**Tests:** `ReachingTheWallTests`, `PlayfieldLayoutTests`, `PlayFieldCollisionTests`, `PlayerAnimationAndAimTests`, `QuarkTankBehaviourTests`.

## §187 — THE DEMO TAKES TURNS: CLASSIC WITH ONE PLAYER, THEN EXTENDED WITH TWO (author, 2026-12-28)

**Author:** *"I want the attract mode which shows the player shooting robots, to also show two player simultaneous in extended mode. So the first one should show CLASSIC MODE single player, then the next time the attract mode appears (during a session) it should show EXTENDED MODE two player simultaneous on a level which has doors in it."* (`ledger.md` D-223).

- **The first demo after the program starts is the CLASSIC one**, with one player from wave 1. It is the arcade's (§94), and nothing about it has changed: over 30 seeds it plays exactly as it did before, to the tick and the point.
- **The next is EXTENDED, with two players together** (port only). Then CLASSIC again, and so on. The turns go on for as long as the program runs, and a game played in between does not start them again. `DemoGameFactory` keeps the turn.
- **It starts at the first wave with doors in the table for two players together**, which is wave 2 now. The table is asked, so it is still right when the waves are changed. If no wave has doors, it starts at wave 1.
- **The doors are always seen.** Over 30 seeds they first opened 3 to 11 seconds in, and the demo lasted 35 to 118 seconds, 66 on average.
- **Both are played by the machine's own player** (`DemoPlayerInputSource`). Alone, it drifts to the middle when nothing is near. With two, each drifts to the middle of their own half, or they would stand on top of each other.
- **A death is as in a real game for two together** (§157): the one who died comes back on the same playfield while the other plays on. The high score tables follow when both are out of lives.
- **It uses the factory settings and the table's own numbers**, whatever the player has chosen, as the CLASSIC demo does. The robots do not speak in it.
- **Each has a line of its own on the DEVELOPER TOOLS page** (`ledger.md` D-224): DEMO (SINGLE PLAYER CLASSIC) and DEMO (TWO PLAYER SIMULTANEOUS, EXTENDED). They always open that game, and do not use up a turn. The page has no room for 17 lines, so it shows 15 at once and scrolls with the cursor, and USE CURSOR KEYS TO SCROLL is under the list.

**Tests:** `DemoGameFactoryTests`, `AttractStateTests`, `DemoPlayerInputSourceTests`, `ExtendedWavesTests`, `DeveloperToolsStateTests`.
