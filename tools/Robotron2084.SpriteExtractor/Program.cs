// Robotron2084.SpriteExtractor — ports Robotron 2084 sprite bitmaps into 32-bit
// colour+alpha PNG assets under src/Robotron2084/Content/Sprites/.
//
// Sprite format: 4 bits per pixel, 2 pixels per byte, row by row.
// HIGH nibble = LEFT pixel, LOW nibble = RIGHT pixel.
// Each nibble is a 0-15 palette index.
//
// Blit modes (arcade blitter): palette index 0 is the blitter's
// TRANSPARENT pixel for most sprites (a 0-nibble does not draw, so sprites
// no longer paint black boxes over the wall and each other). A few sprites
// are SOLID blits (every nibble draws, 0 = black) — the arcade uses this
// for the progs' phony-burst sprite (PGXPIC); those names are listed in
// SolidNames and their 0-nibbles come out opaque.
//
// Palette: ported from the author's WmsGfxSpriteEditor
// RobotronPaletteService (WmsGfxSpriteEditor.Roms.Robotron2084/Shared/Palettes).
// That service credits Sean Riddle's Williams ripper (seanriddle.com/ripper.html)
// for the byte→RGB conversion. Palette index colour bytes: 0-9 = ROM defaults at $DA51;
// 10-15 (colour-cycling in game) = the service's de-duplicated values so every
// palette index has a distinct, identifiable RGB. No 6809 / Williams hardware modelling:
// the PNGs hold plain RGB per palette index.
//
// Usage:
//   dotnet run --project tools/Robotron2084.SpriteExtractor                                full run
//   dotnet run --project tools/Robotron2084.SpriteExtractor -- --sprite NAME [NAME ...]    one or more
//   [--quiet] suppresses the ASCII previews (summary line per sprite only)
// NAME is a name from docs/technical/robotronsprites.txt (e.g. "familydeath"),
// case-insensitive; prints the ASCII preview + PNG path for validation.
//
// Pass A (primary): the DEFINITIVE sprite source is
//   C:\Users\scott\source\repos\WmsGfxSpriteEditor\WmsGfxSpriteEditor.Roms.Robotron2084\
//   Shared\Sprites\RobotronBlueLabelSpriteRepository.cs
// (_sprites.Add(new(id, name, offset, widthInBytes, height, BitsPerPixel));
//  id and BitsPerPixel ignored — bpp is always 4). docs/technical/robotronsprites.txt
// is a committed mirror verified byte-identical to it (215
// entries: name, DECIMAL offset into the 64K ROM, width bytes, height px).
// Data is read straight from ref/rom/robotron64k.bin (byte-level authority).
// Do NOT scan/reverse-engineer the ROM for sprite locations.
//
// Pass B (fallback): original 6809 source listings (ref/original-source/*.ASM)
// for sprites Riddle's list does not cover. A frame is only emitted when its
// byte sequence is found verbatim in the ROM.
//
// Zero external dependencies; hand-rolled minimal 24-bit colour PNG writer.

using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace Robotron2084.SpriteExtractor;

internal static class Program
{
    private const string Usage = "usage: Robotron2084.SpriteExtractor [--sprite NAME [NAME ...]] [--quiet]";

    private static int Main(string[] args)
    {
        if (!TryReadArguments(args, out List<string> spriteNames, out bool quiet))
        {
            Console.WriteLine(Usage);
            return 2;
        }

        string repoRoot = FindRepoRoot();
        string romPath = Path.Combine(repoRoot, "ref/rom/robotron64k.bin");
        string listPath = Path.Combine(repoRoot, "docs/technical/robotronsprites.txt");
        string pngDir = Path.Combine(repoRoot, "src/Robotron2084/Content/Sprites");
        string mapPath = Path.Combine(repoRoot, "docs/technical/sprite-map.md");

        byte[] rom = File.ReadAllBytes(romPath);
        if (spriteNames.Count > 0)
        {
            return RunSprites(rom, listPath, pngDir, spriteNames, quiet);
        }

        Directory.CreateDirectory(pngDir);
        var extraction = new Extraction(rom, pngDir);
        extraction.RunPassA(listPath);
        extraction.RunPassC();
        extraction.RunPassB(Path.Combine(repoRoot, "ref/original-source"));
        extraction.Report(mapPath);
        return 0;
    }

    /// <summary>Reads the command line.</summary>
    /// <param name="args">The words after the program's name.</param>
    /// <param name="spriteNames">The sprites named after <c>--sprite</c>.</param>
    /// <param name="quiet">Whether <c>--quiet</c> was given.</param>
    /// <returns>False when the command line is not understood.</returns>
    private static bool TryReadArguments(string[] args, out List<string> spriteNames, out bool quiet)
    {
        spriteNames = new List<string>();
        quiet = false;
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--quiet")
            {
                quiet = true;
            }
            else if (args[i] == "--sprite")
            {
                int namesBefore = spriteNames.Count;
                while (i + 1 < args.Length && !args[i + 1].StartsWith("--"))
                {
                    spriteNames.Add(args[++i]);
                }

                if (spriteNames.Count == namesBefore)
                {
                    return false;
                }
            }
            else
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Splits a row of the sprite list into its name and the fields after it.</summary>
    /// <param name="rawLine">The row.</param>
    /// <returns>The name and the fields, or null for a blank row.</returns>
    private static (string Name, string[] Fields)? SplitListRow(string rawLine)
    {
        string line = rawLine.TrimEnd();
        if (line.Length == 0)
        {
            return null;
        }

        // name (col 1), offset decimal (col 2), width bytes (col 3), height px (col 4).
        int nameEnd = 0;
        while (nameEnd < line.Length && !char.IsWhiteSpace(line[nameEnd]))
        {
            nameEnd++;
        }

        string[] fields = line[nameEnd..].Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return (line[..nameEnd], fields);
    }

    /// <summary>Reads a row's ROM offset, width in bytes and height in pixels.</summary>
    /// <param name="fields">The fields after the name.</param>
    /// <param name="offset">The ROM offset.</param>
    /// <param name="widthBytes">The width, in bytes.</param>
    /// <param name="height">The height, in pixels.</param>
    /// <returns>False when there are too few fields or they are not numbers.</returns>
    private static bool TryReadNumbers(string[] fields, out int offset, out int widthBytes, out int height)
    {
        offset = 0;
        widthBytes = 0;
        height = 0;
        return fields.Length >= 4
            && int.TryParse(fields[0], out offset)
            && int.TryParse(fields[1], out widthBytes)
            && int.TryParse(fields[2], out height);
    }

    /// <summary>Says whether a sprite lies wholly inside the ROM.</summary>
    /// <param name="rom">The ROM.</param>
    /// <param name="offset">The ROM offset.</param>
    /// <param name="widthBytes">The width, in bytes.</param>
    /// <param name="height">The height, in pixels.</param>
    private static bool IsInsideRom(byte[] rom, int offset, int widthBytes, int height)
    {
        long size = (long)widthBytes * height;
        return widthBytes >= 1 && height >= 1 && offset >= 0 && size <= rom.Length && offset + size <= rom.Length;
    }

    /// <summary>The state of a full extraction: the sprites written, the map of them and the warnings.</summary>
    private sealed class Extraction
    {
        private readonly byte[] _rom;
        private readonly string _pngDir;
        private readonly StringBuilder _map = new();
        private readonly List<string> _warnings = new();
        private int _written;

        public Extraction(byte[] rom, string pngDir)
        {
            _rom = rom;
            _pngDir = pngDir;
            var map = new StringBuilder();
            _map.AppendLine("# Sprite map — extracted from robotron64k.bin (Release 5 solid blue)");
            _map.AppendLine();
            _map.AppendLine("24-bit colour PNGs at 1:1 arcade pixel size (4 bits/pixel; high nibble = left pixel).");
            _map.AppendLine("Palette per WmsGfxSpriteEditor RobotronPaletteService (seanriddle.com ripper conversion).");
            _map.AppendLine();
            _map.AppendLine("- **Pass A**: offsets from the definitive sprite source —");
            _map.AppendLine("  `WmsGfxSpriteEditor.../Shared/Sprites/RobotronBlueLabelSpriteRepository.cs`");
            _map.AppendLine("  (215 entries); `docs/technical/robotronsprites.txt` is a committed mirror verified identical.");
            _map.AppendLine("  Offsets are decimal into `ref/rom/robotron64k.bin`; width in bytes, height in px.");
            _map.AppendLine("- **Pass B**: frames located in the original source listings, emitted only when the");
            _map.AppendLine("  byte sequence is found verbatim in the ROM.");
            _map.AppendLine();
            _map.AppendLine("| name | source | ROM offset | size (px) | PNG | notes |");
            _map.AppendLine("|------|--------|------------|-----------|-----|-------|");

        }

        /// <summary>Pass A: Riddle's list, straight from the ROM.</summary>
        /// <param name="listPath">The list.</param>
        public void RunPassA(string listPath)
        {
            foreach (string raw in File.ReadAllLines(listPath))
            {
                (string Name, string[] Fields)? row = SplitListRow(raw);
                if (row is null || row.Value.Fields.Length < 4)
                {
                    continue;
                }

                string name = row.Value.Name;
                if (!TryReadNumbers(row.Value.Fields, out int off, out int w, out int h))
                {
                    _warnings.Add($"list: bad row: '{raw.TrimEnd()}'");
                    continue;
                }

                if (!IsInsideRom(_rom, off, w, h))
                {
                    _warnings.Add($"list: out of range: {name} off={off} {w}x{h}");
                    continue;
                }

                Emit(name, "riddle list", $"${off:X4}", MapNameA(name), w, h, _rom[off..(off + w * h)], "");
            }
        }

        /// <summary>Pass C: ROM-located extras (raw frame data at known offsets).</summary>
        public void RunPassC()
        {
            foreach ((string name, int off, int w, int h, byte[]? inline) in Extras)
            {
                byte[]? data = GetExtraData(name, off, w, h, inline);
                if (data is null)
                {
                    continue;
                }

                string source = inline is not null ? "source data" : $"${off:X4}";
                Emit(name, "rom chase", source, name, w, h, data, "pass C ");
            }
        }

        /// <summary>Pass B: source listings, ROM-verified only.</summary>
        /// <param name="sourceDir">The folder of original source listings.</param>
        public void RunPassB(string sourceDir)
        {
            string[] exclude = { "RRTEST1", "RRTEST2", "RRTESTB", "RRTESTC", "JAPDATA", "RRELESE6" };
            string[] files = Directory.GetFiles(sourceDir, "*.ASM")
                .Where(f => exclude.All(x => !Path.GetFileNameWithoutExtension(f).StartsWith(x)))
                .OrderBy(f => f, StringComparer.Ordinal)
                .ToArray();

            var emitted = new HashSet<string>();
            var seenData = new HashSet<string>();
            foreach (string file in files)
            {
                string fileName = Path.GetFileNameWithoutExtension(file);
                string[] lines = File.ReadAllLines(file);
                for (int i = 0; i < lines.Length; i++)
                {
                    ExtractFromHeader(lines, i, fileName, seenData, emitted);
                }
            }
        }

        /// <summary>Writes the map and prints the totals and the warnings.</summary>
        /// <param name="mapPath">Where the map goes.</param>
        public void Report(string mapPath)
        {
            File.WriteAllText(mapPath, _map.ToString());

            Console.WriteLine($"PNGs written: {_written} -> {_pngDir}");
            Console.WriteLine($"map:         {mapPath}");
            if (_warnings.Count > 0)
            {
                Console.WriteLine();
                Console.WriteLine($"WARNINGS ({_warnings.Count}):");
                foreach (string warning in _warnings)
                {
                    Console.WriteLine("  " + warning);
                }
            }
        }

        /// <summary>Gets the pixels of a pass C extra.</summary>
        /// <returns>The pixels, or null (with a warning) when they cannot be had.</returns>
        private byte[]? GetExtraData(string name, int off, int w, int h, byte[]? inline)
        {
            if (inline is null)
            {
                if (off >= 0 && off + w * h <= _rom.Length)
                {
                    return _rom[off..(off + w * h)];
                }

                _warnings.Add($"extra out of range: {name}");
                return null;
            }

            // The writer reads ONE ROW per `bytesPerRow` = w bytes, so inline data must
            // be exactly w*h bytes. A LONGER array is not caught downstream — the writer
            // just walks a misaligned stream and emits a plausible-looking PNG of noise
            // (which is how the prog burst sprite came out wrong: the middle rows of the
            // ProgBurst array were transcribed as eight bytes instead of six).
            if (inline.Length != w * h)
            {
                _warnings.Add($"extra {name}: inline data is {inline.Length} bytes, expected {w * h} ({w}x{h})");
                return null;
            }

            return inline;
        }

        /// <summary>Looks at the line of a source listing for a sprite header, and extracts the sprite it heads.</summary>
        private void ExtractFromHeader(string[] lines, int i, string fileName, HashSet<string> seenData, HashSet<string> emitted)
        {
            if (TryParseHeader(lines[i]) is not { } header || !WantedB(header.Label))
            {
                return;
            }

            // Pass B only supplements Pass A: skip labels already covered.
            int expected = header.Width * header.Height;
            byte[]? data = CollectData(lines, i, expected);
            if (data is null)
            {
                _warnings.Add($"{fileName}:{i + 1} {header.Label}: could not collect {expected} bytes");
                return;
            }

            if (!seenData.Add(header.Label))
            {
                return;
            }

            int off = FindBytes(_rom, data);
            if (off < 0)
            {
                _warnings.Add($"{fileName}:{i + 1} {header.Label}: NOT FOUND in ROM (source/ROM discrepancy) — skipped");
                return;
            }

            string png = MapNameB(header.Label);
            if (emitted.Contains(png))
            {
                png += "_" + header.Label;
            }

            if (emitted.Add(png))
            {
                Emit(header.Label, $"source {fileName}", $"${off:X4}", png, header.Width, header.Height, data, "pass B (ROM-verified) ");
            }
        }

        /// <summary>Writes a sprite's PNG and adds its row to the map. Font glyphs are left to <c>tools/extract-fonts.py</c>.</summary>
        private void Emit(string name, string source, string offsetText, string png, int widthBytes, int height, byte[] data, string notePrefix)
        {
            if (IsFontGlyph(png))
            {
                return;
            }

            bool solid = SolidNames.Contains(png);
            WritePng(Path.Combine(_pngDir, png + ".png"), widthBytes * 2, height, data, widthBytes, solid);
            _written++;
            _map.AppendLine($"| {name} | {source} | {offsetText} | {widthBytes * 2}×{height} | {png}.png | {notePrefix}{(solid ? "solid blit" : "")} |");
        }
    }

    private static readonly (string Name, int Off, int W, int H, byte[]? Inline)[] Extras =
        {
            // Tank shell — raw pixel data at $4FF2,
            // 7 bytes wide x 16 rows = 14x16 px (notes §11.5). The sprite metadata
            // lives elsewhere and points here; we only need the pixels.
            // Tank shell — offset confirmed by the author's own sprite repository
            // ("tankshell", 20466 = $4FF2, 4 bytes x 7 rows), and the pre-R5
            // source agrees (`RRTK4` `SHLP1 FCB 4,7`). NOTES §53: the port used to
            // extract 7x16 from here, a 224-byte window that swallowed whatever
            // follows the shell. `SHLD1`'s bytes in the source are NOT the ROM's
            // (the source predates R5), so the repository's size is the authority.
            ("TankShell", 0x4FF2, 4, 7, null),
            // Tank BIRTH frames (notes §52/§53) — the ROM's `MTNKP1..4`
            // descriptors point at this pixel data, which is CONTIGUOUS and
            // byte-identical to the pre-R5 source's `MTNKD1..4`: 4x4, 8x7, 8x8
            // and 12x12 px. `MTANK` plays one per `NAP 12`, shifting the object
            // by that descriptor's (dx,dy) each step, until the pointer reaches
            // `TNKP1` (the 14x16 tank) — so a dropped tank GROWS instead of
            // appearing full size. Pass B could not reach these (it cannot parse
            // the 6-byte animated descriptors), but the DATA is not missing.
            ("TankGrow_1", 0x5036, 2, 4, null),
            ("TankGrow_2", 0x503E, 4, 7, null),
            ("TankGrow_3", 0x505A, 4, 8, null),
            ("TankGrow_4", 0x507A, 6, 12, null),
            // Prog phony-burst (RRB10 PGXPIC/PGXD) — 6 bytes x 16 rows = 12x16,
            // SOLID blit. The pre-R5 source's bytes are NOT verbatim in the R5
            // ROM (R5 re-drew the sprite; a byte search for the PGXD pattern
            // finds nothing), and locating R5's replacement would mean
            // reverse-engineering sprite pointers, which is not done.
            // We keep the original source's burst as the port's phony burst —
            // same shape/size, correct blit mode.
            //
            // ⚠ These are PGXD's 16 `FDB` rows VERBATIM — six bytes a row. The
            // first version of this array mis-transcribed the middle rows as
            // EIGHT bytes (it split `FDB $AA00,$0000,$0AA0` into four 16-bit
            // values), so the writer — which reads `w` = 6 bytes per row — walked
            // a misaligned stream, and the PNG decoded to noise.
            ("ProgBurst", 0, 6, 16, new byte[]
            {
                0xAA,0xAA, 0xAA,0xAA, 0xAA,0xA0, // $AAAA,$AAAA,$AAA0
                0xAA,0x00, 0x00,0x00, 0x0A,0xA0, // $AA00,$0000,$0AA0
                0xAA,0x0B, 0xB0,0xBB, 0x0A,0xA0, // $AA0B,$B0BB,$0AA0
                0xAA,0x0B, 0xB0,0xBB, 0x0A,0xA0, // $AA0B,$B0BB,$0AA0
                0xAA,0x0B, 0xB0,0xBB, 0x0A,0xA0, // $AA0B,$B0BB,$0AA0
                0xAA,0x00, 0x00,0x00, 0x0A,0xA0, // $AA00,$0000,$0AA0
                0xAA,0xAA, 0xA0,0xAA, 0xAA,0xA0, // $AAAA,$A0AA,$AAA0
                0xAA,0xA0, 0x00,0x00, 0xAA,0xA0, // $AAA0,$0000,$AAA0
                0xAA,0x00, 0x00,0x00, 0x0A,0xA0, // $AA00,$0000,$0AA0
                0xAA,0x0A, 0x00,0x0A, 0x0A,0xA0, // $AA0A,$000A,$0AA0
                0xAA,0x0A, 0x00,0x0A, 0x0A,0xA0, // $AA0A,$000A,$0AA0
                0xAA,0xAA, 0x0A,0x0A, 0xAA,0xA0, // $AAAA,$0A0A,$AAA0
                0xAA,0xAA, 0x0A,0x0A, 0xAA,0xA0, // $AAAA,$0A0A,$AAA0
                0xAA,0xAA, 0x0A,0x0A, 0xAA,0xA0, // $AAAA,$0A0A,$AAA0
                0xAA,0x00, 0x0A,0x00, 0x0A,0xA0, // $AA00,$0A00,$0AA0
                0xAA,0xAA, 0xAA,0xAA, 0xAA,0xA0, // $AAAA,$AAAA,$AAA0
            }),
        };

    // ------------------------------------------------------------------
    // Sprite validation mode: extract one or more sprites from Riddle's
    // list, write their PNGs, and print ASCII previews so a human can
    // validate them (--quiet: summary lines only).

    private static int RunSprites(byte[] rom, string listPath, string pngDir, List<string> names, bool quiet)
    {
        string[] listLines = File.ReadAllLines(listPath);
        int missing = 0;
        foreach (string name in names)
        {
            if (!ExtractOne(rom, listLines, pngDir, name, quiet))
            {
                Console.WriteLine($"not extracted from {listPath}: '{name}'");
                missing++;
            }
        }

        return missing == 0 ? 0 : 1;
    }

    private static bool ExtractOne(byte[] rom, string[] listLines, string pngDir, string name, bool quiet)
    {
        foreach (string raw in listLines)
        {
            (string Name, string[] Fields)? row = SplitListRow(raw);
            if (row is null || !IsRowFor(row.Value.Name, name))
            {
                continue;
            }

            if (TryReadNumbers(row.Value.Fields, out int off, out int w, out int h))
            {
                return WriteSprite(rom, pngDir, row.Value.Name, off, w, h, quiet);
            }
        }

        return false;
    }

    /// <summary>Says whether a list row is the one asked for, by its list name or by its PNG name.</summary>
    private static bool IsRowFor(string rowName, string name) =>
        rowName.Equals(name, StringComparison.OrdinalIgnoreCase) || MapNameA(rowName).Equals(name, StringComparison.OrdinalIgnoreCase);

    /// <summary>Writes one sprite's PNG and says what was written.</summary>
    /// <returns>False when the sprite is out of range or is a font glyph, which another tool owns.</returns>
    private static bool WriteSprite(byte[] rom, string pngDir, string rowName, int off, int w, int h, bool quiet)
    {
        if (!IsInsideRom(rom, off, w, h))
        {
            Console.WriteLine($"{rowName}: out of range (off={off} {w}x{h})");
            return false;
        }

        string pngName = MapNameA(rowName);
        if (IsFontGlyph(pngName))
        {
            Console.WriteLine($"{rowName}: font glyphs are written by tools/extract-fonts.py, not by this tool.");
            return false;
        }

        byte[] data = rom[off..(off + w * h)];
        Directory.CreateDirectory(pngDir);
        string pngPath = Path.Combine(pngDir, pngName + ".png");
        WritePng(pngPath, w * 2, h, data, w, SolidNames.Contains(pngName));

        if (quiet)
        {
            Console.WriteLine($"{rowName} -> {pngName}.png  ${off:X4}  {w * 2}x{h}");
            return true;
        }

        Console.WriteLine($"{rowName} -> {pngName}.png");
        Console.WriteLine($"  ROM offset: ${off:X4} ({off})   size: {w * 2}x{h} px ({w} bytes x {h} rows)");
        Console.WriteLine($"  wrote: {pngPath}");
        PrintPreview(data, w, h);
        return true;
    }

    /// <summary>Prints a sprite as rows of characters, one per palette index, and the legend.</summary>
    private static void PrintPreview(byte[] data, int widthBytes, int height)
    {
        Console.WriteLine("  ASCII (each char = palette index; high nibble = left pixel):");
        for (int y = 0; y < height; y++)
        {
            var sb = new StringBuilder(2 * widthBytes);
            for (int x = 0; x < 2 * widthBytes; x++)
            {
                byte b = data[y * widthBytes + (x >> 1)];
                int nibble = (x & 1) == 0 ? (b >> 4) & 0xF : b & 0xF;
                sb.Append(AsciiGlyph(nibble));
            }

            Console.WriteLine($"   {y,2}  {sb}");
        }

        Console.WriteLine("  legend: " + string.Join(" ", Enumerable.Range(0, 16).Select(i => $"{AsciiGlyph(i)}={GamePalette.Colours[i]}")));
    }

    // ------------------------------------------------------------------
    // Palette — ported from WmsGfxSpriteEditor RobotronPaletteService.
    // Credit to Sean Riddle for the byte→RGB conversion
    // (https://www.seanriddle.com/ripper.html).

    private static class GamePalette
    {
        // Robotron ROM colour bytes per 16-index palette. 0-9 = ROM defaults
        // ($DA51); 10-15 = the service's de-duplicated values for the
        // in-game colour-cycling palette indices (duplicates would make a texel's palette index
        // ambiguous).
        private static readonly byte[] ColourValues =
        [
            0x00, 0x07, 0x17, 0xC7, 0x1F, 0x3F, 0x38, 0xC0,
            0xA4, 0xFF, 0xC4, 0xF4, 0xCC, 0x81, 0x45, 0x2F,
        ];

        public static readonly IReadOnlyList<Rgb> Colours = [.. ColourValues.Select(CreateFromColourValue)];

        // Port of RobotronPaletteService.ConvertColorValue (byte = BBGGGRRR):
        // R = bits 0-2 (x2, +1 if >6), G = bits 3-5 (+1 if >6), B = bits 6-7 (x5),
        // each then x16 (clamped to 255).
        private static Rgb CreateFromColourValue(byte value)
        {
            int red = (value & 0x07) << 1;
            if (red > 6)
            {
                red++;
            }

            int green = (value & 0x38) >> 2;
            if (green > 6)
            {
                green++;
            }

            int blue = ((value & 0xC0) >> 6) * 5;

            return new Rgb(
                (byte)Math.Min(255, red << 4),
                (byte)Math.Min(255, green << 4),
                (byte)Math.Min(255, blue << 4));
        }
    }

    private readonly record struct Rgb(byte R, byte G, byte B)
    {
        public override string ToString() => $"({R},{G},{B})";
    }

    // ------------------------------------------------------------------
    // Pass B helpers (source-listing parsing).

    // NOTE: `MTNKP1..4` are deliberately absent — Pass B cannot parse their
    // 6-byte animated descriptors (it reported "could not collect 8 bytes" /
    // "NOT FOUND in ROM"), and their frame data IS in the ROM: Pass C carries
    // `MTNKD1..4` at $5036/$503E/$505A/$507A. Ask for them there, not here.
    private static bool WantedB(string label) =>
        label is "SHLP1"
            or "CMPIC" or "CMP1" or "MNPIC" or "NULLP" or "CRUSB"; // PGXPIC: pass C (R5 re-drew it)

    private static (int Width, int Height, string Label)? TryParseHeader(string line)
    {
        Match m = Regex.Match(line, @"^\s*([A-Z][A-Z0-9]{0,9})\s+FCB\s+([0-9]{1,2}),([0-9]{1,2})(?=\s|$)");
        if (!m.Success)
        {
            return null;
        }

        int w = int.Parse(m.Groups[2].Value);
        int h = int.Parse(m.Groups[3].Value);
        if (w < 1 || w > 16 || h < 1 || h > 32)
        {
            return null;
        }

        return (w, h, m.Groups[1].Value);
    }

    /// <summary>Collects w*h bytes for a header at lines[hi]. Handles the optional
    /// `FDB symbol` pointer (+ delta line) then data from the symbol definition.</summary>
    private static byte[]? CollectData(string[] lines, int hi, int expected)
    {
        int? start = FindDataStart(lines, hi);
        if (start is null)
        {
            return null;
        }

        List<byte> bytes = new(expected);
        for (int j = start.Value; j < lines.Length; j++)
        {
            int[]? values = DataValues(lines[j], out bool isFdb);
            if (values is not null && AppendValues(bytes, values, isFdb, expected))
            {
                return bytes.ToArray();
            }

            // Stop if we drift into another sprite header.
            if (values is not null && TryParseHeader(lines[j]) is not null)
            {
                break;
            }
        }

        return null;
    }

    /// <summary>Finds the line where a header's data starts: the next line, or the definition of the symbol the next line points at.</summary>
    /// <returns>The line, or null when the symbol is never defined.</returns>
    private static int? FindDataStart(string[] lines, int hi)
    {
        int j = hi + 1;
        string[] t = j < lines.Length ? Tokenize(lines[j]) : Array.Empty<string>();
        if (t.Length != 2 || t[0] != "FDB" || !IsSymbol(t[1]))
        {
            return j;
        }

        string symbol = t[1];
        for (j++; j < lines.Length; j++)
        {
            if (Tokenize(lines[j]).FirstOrDefault() == symbol)
            {
                return j;
            }
        }

        return null;
    }

    /// <summary>Adds a line's values to the bytes collected so far.</summary>
    /// <returns>True when the bytes reach the count wanted.</returns>
    private static bool AppendValues(List<byte> bytes, int[] values, bool isFdb, int expected)
    {
        foreach (int v in values)
        {
            bytes.Add((byte)(v & 0xFF));
            if (isFdb)
            {
                bytes.Add((byte)((v >> 8) & 0xFF));
            }

            if (bytes.Count == expected)
            {
                return true;
            }
        }

        return false;
    }

    private static int[]? DataValues(string line, out bool isFdb)
    {
        isFdb = false;
        string[] t = Tokenize(line);
        if (t.Length == 0)
        {
            return null;
        }

        int start;
        if (t[0] is "FCB" or "FDB")
        {
            isFdb = t[0] == "FDB";
            start = 1;
        }
        else if (t.Length >= 2 && t[1] is "FCB" or "FDB")
        {
            isFdb = t[1] == "FDB";
            start = 2;
        }
        else
        {
            return null;
        }

        List<int> values = new();
        foreach (string token in t.Skip(start))
        {
            foreach (string part in token.Split(','))
            {
                if (!IsHex(part) && !IsDecimal(part))
                {
                    goto done;
                }

                values.Add(ParseValue(part));
            }
        }

    done:
        return values.Count > 0 ? values.ToArray() : null;
    }

    private static string[] Tokenize(string line) =>
        line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static bool IsSymbol(string token) =>
        token.Length > 0 && token.Length <= 10 && char.IsUpper(token[0]) && token.All(c => char.IsUpper(c) || char.IsDigit(c));

    private static bool IsHex(string token) =>
        token.Length >= 2 && token[0] == '$' && token.Skip(1).All(c => c is >= '0' and <= '9' or >= 'A' and <= 'F' or >= 'a' and <= 'f');

    private static bool IsDecimal(string token) => token.Length >= 1 && token.All(char.IsDigit);

    private static int ParseValue(string token) => token[0] == '$' ? Convert.ToInt32(token[1..], 16) : int.Parse(token);

    private static int FindBytes(byte[] haystack, byte[] needle)
    {
        if (needle.Length == 0 || needle.Length > haystack.Length)
        {
            return -1;
        }

        byte first = needle[0];
        for (int i = 0; i + needle.Length <= haystack.Length; i++)
        {
            if (haystack[i] != first)
            {
                continue;
            }

            bool ok = true;
            for (int k = 1; k < needle.Length; k++)
            {
                if (haystack[i + k] != needle[k])
                {
                    ok = false;
                    break;
                }
            }

            if (ok)
            {
                return i;
            }
        }

        return -1;
    }

    // ------------------------------------------------------------------
    // Naming.

    private static string MapNameA(string name)
    {
        if (name == "familydeath")
        {
            return "Skull";
        }

        if (name.Length == 4 && name.All(char.IsDigit))
        {
            return "Score_" + name;
        }

        return name switch
        {
            _ when name.StartsWith("mommy") => "Mommy" + Suffix(name, "mommy"),
            _ when name.StartsWith("daddy") => "Daddy" + Suffix(name, "daddy"),
            _ when name.StartsWith("mikey") => "Mikey" + Suffix(name, "mikey"),
            _ when name.StartsWith("hulk") => "Hulk" + Suffix(name, "hulk"),
            _ when name.StartsWith("sphereoid") => "Spheroid" + Suffix(name, "sphereoid"),
            _ when name.StartsWith("enforcerbullet") => "Spark" + Suffix(name, "enforcerbullet"),
            _ when name.StartsWith("enforcer") => "Enforcer" + Suffix(name, "enforcer"),
            _ when name == "player" => "PlayerBig",
            _ when name.StartsWith("brain") => "Brain" + Suffix(name, "brain"),
            _ when name.StartsWith("player") => "Player" + Suffix(name, "player"),
            _ when name.StartsWith("electrode") => "Electrode" + Suffix(name, "electrode"),
            _ when name.StartsWith("grunt") => "Grunt" + Suffix(name, "grunt"),
            _ when name.StartsWith("quark") => "Quark" + Suffix(name, "quark"),
            _ when name.StartsWith("tank") => "Tank" + Suffix(name, "tank"),
            _ when name.StartsWith("smallfont") => "Font_S_" + name["smallfont".Length..],
            _ when name == "largefont:" => "Font_L_colon", // ':' is illegal in Windows file names
            _ when name.StartsWith("largefont") => "Font_L_" + name["largefont".Length..],
            _ => name,
        };

        static string Suffix(string name, string prefix)
        {
            string num = name[prefix.Length..];
            return num.Length > 0 ? "_" + num : "";
        }
    }

    // Solid-blit sprites: the arcade blits these with EVERY nibble drawn
    // (palette index 0 = opaque black) — currently only the prog's phony-burst
    // sprite (PGXPIC, RRB10). Everything else is transparent-blit (palette index 0
    // = no pixel).
    private static readonly HashSet<string> SolidNames = new() { "ProgBurst" };

    /// <summary>
    /// Font glyphs are NOT this tool's output. <c>tools/extract-fonts.py</c>
    /// owns them: it writes white-on-transparent masters (the port tints them
    /// with the live palette index at draw time) plus the six colour-cycle
    /// MARKER variants the M4 shader needs, which this tool knows nothing
    /// about — and this tool writes palette-coloured pixels instead, which
    /// would break both paths. Two writers also hid a real bug: the Python
    /// script had the two pixels of every byte swapped (notes §60) while a run
    /// of this one was "reverted" as the suspicious change.
    /// </summary>
    private static bool IsFontGlyph(string png) => png.StartsWith("Font_L_", StringComparison.Ordinal)
        || png.StartsWith("Font_S_", StringComparison.Ordinal);

    private static string MapNameB(string label) => label switch
    {
        "SHLP1" => "TankShell",
        "PGXPIC" => "ProgBurst",
        "MTNKP1" => "TankGrow_1",
        "MTNKP2" => "TankGrow_2",
        "MTNKP3" => "TankGrow_3",
        "MTNKP4" => "TankGrow_4",
        "CMPIC" => "MissileSmall_0",
        "CMP1" => "MissileSmall_1",
        "MNPIC" => "SpareLife",
        "NULLP" => "Dot",
        "CRUSB" => "AttractCruise",
        _ => label,
    };

    // ------------------------------------------------------------------
    // ASCII preview.

    private static char AsciiGlyph(int paletteIndex)
    {
        // '0'-'9' then 'A'-'F' — matches the hex nibble notation used in the
        // notes, so rows can be cross-checked against byte dumps.
        return paletteIndex < 10 ? (char)('0' + paletteIndex) : (char)('A' + (paletteIndex - 10));
    }

    // ------------------------------------------------------------------
    // PNG writer (32-bit colour+alpha, colour type 6). Palette index 0 is transparent
    // (alpha 0) unless <paramref name="solid"/> (solid blit: palette index 0 = opaque
    // black) — see SolidNames.

    private static void WritePng(string path, int width, int height, byte[] data, int bytesPerRow, bool solid)
    {
        byte[] raw = new byte[height * (1 + width * 4)];
        for (int y = 0; y < height; y++)
        {
            int rowStart = y * (1 + width * 4);
            raw[rowStart] = 0; // filter: none
            for (int x = 0; x < width; x++)
            {
                byte b = data[y * bytesPerRow + (x >> 1)];
                int nibble = (x & 1) == 0 ? (b >> 4) & 0xF : b & 0xF;
                Rgb c = GamePalette.Colours[nibble];
                raw[rowStart + 1 + x * 4] = c.R;
                raw[rowStart + 2 + x * 4] = c.G;
                raw[rowStart + 3 + x * 4] = c.B;
                raw[rowStart + 4 + x * 4] = nibble == 0 && solid ? (byte)0xFF : (byte)(nibble == 0 ? 0 : 0xFF);
            }
        }

        using FileStream fs = File.Create(path);
        fs.Write(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
        WriteChunk(fs, "IHDR", Ihdr(width, height));
        WriteChunk(fs, "IDAT", ZlibCompress(raw));
        WriteChunk(fs, "IEND", Array.Empty<byte>());
    }

    private static byte[] Ihdr(int w, int h) => new byte[]
    {
        (byte)(w >> 24), (byte)(w >> 16), (byte)(w >> 8), (byte)w,
        (byte)(h >> 24), (byte)(h >> 16), (byte)(h >> 8), (byte)h,
        8, 6, 0, 0, 0, // bit depth 8, colour type 6 (truecolour RGBA), compression 0, filter 0, interlace 0
    };

    private static byte[] ZlibCompress(byte[] data)
    {
        using MemoryStream ms = new();
        using (ZLibStream zs = new(ms, CompressionLevel.Optimal, leaveOpen: true))
        {
            zs.Write(data, 0, data.Length);
        }

        return ms.ToArray();
    }

    private static void WriteChunk(Stream s, string type, byte[] data)
    {
        Span<byte> len = stackalloc byte[4];
        len[0] = (byte)(data.Length >> 24);
        len[1] = (byte)(data.Length >> 16);
        len[2] = (byte)(data.Length >> 8);
        len[3] = (byte)data.Length;
        s.Write(len);

        byte[] typeBytes = Encoding.ASCII.GetBytes(type);
        s.Write(typeBytes);
        s.Write(data);

        byte[] crcInput = new byte[typeBytes.Length + data.Length];
        typeBytes.CopyTo(crcInput, 0);
        data.CopyTo(crcInput, typeBytes.Length);
        Span<byte> crc = stackalloc byte[4];
        uint c = Crc32(crcInput);
        crc[0] = (byte)(c >> 24);
        crc[1] = (byte)(c >> 16);
        crc[2] = (byte)(c >> 8);
        crc[3] = (byte)c;
        s.Write(crc);
    }

    private static uint Crc32(ReadOnlySpan<byte> data)
    {
        uint[] table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            uint x = n;
            for (int k = 0; k < 8; k++)
            {
                x = (x & 1) != 0 ? 0xEDB88320 ^ (x >> 1) : x >> 1;
            }

            table[n] = x;
        }

        uint crc = 0xFFFFFFFF;
        foreach (byte b in data)
        {
            crc = table[(crc ^ b) & 0xFF] ^ (crc >> 8);
        }

        return crc ^ 0xFFFFFFFF;
    }

    private static string FindRepoRoot()
    {
        DirectoryInfo? dir = new DirectoryInfo(Environment.CurrentDirectory);
        while (dir is not null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "ref")) && Directory.Exists(Path.Combine(dir.FullName, "src")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("repo root not found from " + Environment.CurrentDirectory);
    }
}
