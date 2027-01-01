using System.Diagnostics.CodeAnalysis;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core.Models;
using Robotron2084.Graphics.Models;
using Robotron2084.Tuning;

namespace Robotron2084.Graphics;

/// <summary>
///     A fireworks display behind a page: shells are fired from the bottom of the screen, arc across it by varying amounts
///     and burst into sparks, in bursts of three sizes, in the arcade's own colours. Port only.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             Everything is integer arithmetic. Positions and speeds are whole numbers of 256ths of an arcade pixel, the
///             sparks fly out along the directions in <see cref="FireworkDirections" />, which is a table of whole numbers,
///             and the air slows a spark by shifting its speed. There is no trigonometry and no floating point.
///         </item>
///         <item>
///             Each shell is given the point it bursts at, up to <see cref="MaximumArcColumns" /> to either side of where it
///             is fired from, and flies there on an arc: gravity (<see cref="ShellGravity" />) slows its rise, and it bursts at
///             the top. Its upward speed is the whole-number square root that makes the top of the arc the burst's height
///             (<see cref="GetSquareRoot" />), and its speed across takes it the rest of the way in the same number of ticks.
///         </item>
///         <item>
///             A burst is a ring and a core. The ring's sparks are evenly spaced round the circle at the burst's speed; the
///             core's fly out in random directions at between <see cref="CoreSpeedMinimum" /> and
///             <see cref="CoreSpeedMaximum" /> 256ths of it, so the middle of the burst stays full as the ring spreads.
///         </item>
///         <item>
///             The screen is the arcade's, <see cref="HudLayout.ArcadeScreenWidth" /> by
///             <see cref="HudLayout.ArcadeScreenHeight" /> arcade pixels, and each spark is one arcade pixel.
///         </item>
///         <item>
///             A shell keeps one colour all the way up. When it bursts, the display turns colourful: neighbouring sparks
///             start on neighbouring colours of <see cref="ColourCodes" />, and every spark moves on to the next colour every
///             <see cref="ColourCycleTicks" /> ticks. A spark is white for its first <see cref="FlashTicks" /> ticks, its
///             colours are dimmer for the last third of its life, and it flickers for its last <see cref="FlickerTicks" />
///             ticks.
///         </item>
///         <item>
///             The page says where the display may go (<see cref="FireworksParams" />): the row its shells are fired from, and
///             areas it never draws in, such as a border, whose pixels then stay exactly as the page draws them.
///         </item>
///         <item>It draws nothing else: whatever the page draws after it is drawn on top.</item>
///     </list>
/// </remarks>
public sealed class Fireworks : IPageBackground
{
    /// <summary>The lowest a shell bursts, in arcade pixels from the top.</summary>
    private const int BurstBottomRow = 170;

    /// <summary>The highest a shell bursts, in arcade pixels from the top.</summary>
    private const int BurstTopRow = 40;

    /// <summary>How many ticks a spark stays on one colour before it moves on to the next.</summary>
    private const int ColourCycleTicks = 4;

    /// <summary>The fastest a core spark starts out, in 256ths of its burst's speed, plus one: 161 is just over 5/8.</summary>
    private const int CoreSpeedMaximum = 161;

    /// <summary>The slowest a core spark starts out, in 256ths of its burst's speed: 32 is 1/8.</summary>
    private const int CoreSpeedMinimum = 32;

    /// <summary>How many ticks a new spark is white for, before it takes its colours.</summary>
    private const int FlashTicks = 3;

    /// <summary>How many of its last ticks a spark flickers for, showing on every other tick.</summary>
    private const int FlickerTicks = 10;

    /// <summary>How far in from either side of the screen a shell is fired from and bursts, at least, in arcade pixels.</summary>
    private const int LaunchMarginColumns = 40;

    /// <summary>The fewest ticks between one shell going up and the next.</summary>
    private const int LaunchTicksMinimum = 12;

    /// <summary>The most ticks between one shell going up and the next, plus one.</summary>
    private const int LaunchTicksMaximum = 46;

    /// <summary>
    ///     The furthest a shell bursts to the side of where it is fired from, in arcade pixels: each picks a distance up to
    ///     this, so some go almost straight up and others arc well across the screen.
    /// </summary>
    private const int MaximumArcColumns = 96;

    /// <summary>The most shells in flight at once.</summary>
    private const int MaximumShells = 3;

    /// <summary>No shell goes up while there are this many sparks or more, so the screen never fills.</summary>
    private const int MaximumSparks = 360;

    /// <summary>
    ///     How much faster a shell falls each tick, in 256ths of an arcade pixel a tick: the highest burst is reached in about
    ///     a second and a half, the lowest in under a second.
    /// </summary>
    private const int ShellGravity = 12;

    /// <summary>How much the air slows a spark each tick, as a shift: 5 takes away a 32nd of its speed.</summary>
    private const int SparkDragShift = 5;

    /// <summary>How much faster a spark falls each tick, in 256ths of an arcade pixel a tick.</summary>
    private const int SparkGravity = 3;

    /// <summary>
    ///     How far a spark's speed varies from its burst's, in 256ths of it either way: 32 makes each spark between 7/8 and
    ///     9/8 of the burst's speed, so a burst is not a perfect ring.
    /// </summary>
    private const int SparkSpeedSpread = 32;

    /// <summary>The colour code of the white a new spark flashes, in the arcade's palette byte (BBGGGRRR).</summary>
    private const byte WhiteColourCode = 0xFF;

    /// <summary>The bursts the display picks from at random, smallest first.</summary>
    internal static readonly IReadOnlyList<FireworkBurstRow> BurstRows =
    [
        new(21, 11, 230, 26),
        new(33, 17, 380, 36),
        new(48, 24, 540, 46)
    ];

    /// <summary>
    ///     The colours a burst can be, as the arcade's palette bytes (BBGGGRRR): red, yellow, green, cyan, magenta, orange and
    ///     white.
    /// </summary>
    private static readonly byte[] ColourCodes = [0x07, 0x3F, 0x38, 0xF8, 0xC7, 0x1F, 0xFF];

    private readonly int[] _burstCounts = new int[BurstRows.Count];
    private readonly FireworksParams _fireworksParams;
    private readonly Color[] _colours = [.. ColourCodes.Select(RobotronColour.CreateFromByte)];
    private readonly Color[] _dimColours = [.. ColourCodes.Select(code => RobotronColour.CreateFromByte(Dim(code)))];
    private readonly Random _random;
    private readonly List<FireworkShell> _shells = [];
    private readonly List<FireworkSpark> _sparks = [];
    private readonly Color _white = RobotronColour.CreateFromByte(WhiteColourCode);
    private int _ticksToLaunch;

    /// <summary>Makes a display with nothing in the sky yet.</summary>
    /// <param name="random">Where the display's random numbers come from: where and when shells go up, and their bursts.</param>
    /// <param name="fireworksParams">Where the display may go: the row its shells start from, and the areas it keeps out of.</param>
    /// <exception cref="ArgumentNullException"><paramref name="random" /> or <paramref name="fireworksParams" /> is null.</exception>
    /// <exception cref="ArgumentException">The shells would be fired from no lower than the lowest burst.</exception>
    public Fireworks(Random random, FireworksParams fireworksParams)
    {
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(fireworksParams);
        if (fireworksParams.LaunchRow <= BurstBottomRow)
            throw new ArgumentException($"The shells must be fired from below row {BurstBottomRow}, the lowest a shell bursts.",
                nameof(fireworksParams));

        _random = random;
        _fireworksParams = fireworksParams;
    }

    /// <inheritdoc />
    [SuppressMessage("Minor Code Smell", "S3267:Loops should be simplified with LINQ expressions",
        Justification = "Runs on every frame: LINQ would make an iterator each time.")]
    public void Draw(SpriteBatch spriteBatch, BlitterDraw blitterDraw)
    {
        foreach (var shell in _shells)
            DrawDot(spriteBatch, blitterDraw, shell.X, shell.Y, _colours[shell.ColourIndex]);

        foreach (var spark in _sparks)
            if (IsShowing(spark))
                DrawDot(spriteBatch, blitterDraw, spark.X, spark.Y, GetColour(spark));
    }

    /// <inheritdoc />
    public void Update()
    {
        LaunchWhenDue();
        UpdateShells();
        foreach (var spark in _sparks)
            spark.Update(SparkGravity, SparkDragShift);

        _sparks.RemoveAll(spark => !spark.IsAlive());
    }

    /// <summary>
    ///     Gets which of the display's colours a spark is on now: the colour it started on, moved on by one every
    ///     <see cref="ColourCycleTicks" /> ticks of its life, round and round the colours.
    /// </summary>
    internal static int GetColourIndex(FireworkSpark spark)
    {
        return (spark.ColourIndex + (spark.GetAgeTicks() / ColourCycleTicks)) % ColourCodes.Length;
    }

    /// <summary>
    ///     Gets the whole-number square root of a number, rounded down, by whole-number arithmetic alone: the root is built a
    ///     bit at a time from the highest, keeping each bit whose square still fits.
    /// </summary>
    /// <param name="value">The number, 0 or more.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value" /> is negative.</exception>
    internal static int GetSquareRoot(int value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);

        var remainder = value;
        var root = 0;
        var bit = 1 << 30;
        while (bit > remainder)
            bit >>= 2;

        while (bit != 0)
        {
            if (remainder >= root + bit)
            {
                remainder -= root + bit;
                root = (root >> 1) + bit;
            }
            else
            {
                root >>= 1;
            }

            bit >>= 2;
        }

        return root;
    }

    /// <summary>How many bursts of each size there have been, in the order of <see cref="BurstRows" /> (test hook).</summary>
    internal IReadOnlyList<int> GetBurstCounts()
    {
        return _burstCounts;
    }

    /// <summary>How many shells are in flight (test hook).</summary>
    internal int GetShellCount()
    {
        return _shells.Count;
    }

    /// <summary>Where each shell in flight is, in arcade pixels (test hook).</summary>
    internal IReadOnlyList<Point> GetShellPositions()
    {
        return [.. _shells.Select(shell => new Point(shell.X >> FireworkDirections.OneShift, shell.Y >> FireworkDirections.OneShift))];
    }

    /// <summary>How fast each shell in flight is going, in 256ths of an arcade pixel a tick (test hook).</summary>
    internal IReadOnlyList<IntVector2> GetShellVelocities()
    {
        return [.. _shells.Select(shell => new IntVector2(shell.VelocityX, shell.VelocityY))];
    }

    /// <summary>Which of the display's colours each spark is on now (test hook).</summary>
    internal IReadOnlyList<int> GetSparkColourIndices()
    {
        return [.. _sparks.Select(GetColourIndex)];
    }

    /// <summary>How many sparks are in the sky (test hook).</summary>
    internal int GetSparkCount()
    {
        return _sparks.Count;
    }

    /// <summary>How fast each spark is going, in 256ths of an arcade pixel a tick (test hook).</summary>
    internal IReadOnlyList<IntVector2> GetSparkVelocities()
    {
        return [.. _sparks.Select(spark => new IntVector2(spark.VelocityX, spark.VelocityY))];
    }

    /// <summary>Says whether the display draws at a pixel: on the screen, and outside every area it keeps out of.</summary>
    /// <param name="column">The pixel's column, in arcade pixels.</param>
    /// <param name="row">The pixel's row, in arcade pixels.</param>
    [SuppressMessage("Minor Code Smell", "S3267:Loops should be simplified with LINQ expressions",
        Justification = "Asked for every dot on every frame: a LINQ lambda would capture the arguments and make a delegate each time.")]
    internal bool IsDrawnAt(int column, int row)
    {
        if (column < 0 || column >= HudLayout.ArcadeScreenWidth || row < 0 || row >= HudLayout.ArcadeScreenHeight)
            return false;

        foreach (var keepOutArea in _fireworksParams.KeepOutAreas)
            if (keepOutArea.Contains(column, row))
                return false;

        return true;
    }

    /// <summary>
    ///     Gets the dimmer form of a colour: each of its red, green and blue parts halved, with the bits of the palette byte
    ///     alone.
    /// </summary>
    /// <param name="colourCode">The colour, as the arcade's palette byte (BBGGGRRR).</param>
    private static byte Dim(byte colourCode)
    {
        var red = (colourCode & 0x07) >> 1;
        var green = ((colourCode >> 3) & 0x07) >> 1;
        var blue = ((colourCode >> 6) & 0x03) >> 1;
        return (byte)((blue << 6) | (green << 3) | red);
    }

    /// <summary>
    ///     Gets the column a shell bursts at: an arc's distance to the side of where it is fired from, or the same distance to
    ///     the other side if that would take it nearer the screen's edge than <see cref="LaunchMarginColumns" />.
    /// </summary>
    private static int GetBurstColumn(int launchColumn, int arcColumns)
    {
        var burstColumn = launchColumn + arcColumns;
        if (burstColumn < LaunchMarginColumns || burstColumn >= HudLayout.ArcadeScreenWidth - LaunchMarginColumns)
            burstColumn = launchColumn - arcColumns;

        return burstColumn;
    }

    /// <summary>Says whether a spark shows this tick: always, except on every other tick while it flickers out.</summary>
    private static bool IsShowing(FireworkSpark spark)
    {
        return spark.TicksLeft > FlickerTicks || ((spark.TicksLeft + spark.FlickerPhase) & 1) == 0;
    }

    /// <summary>
    ///     Adds one spark of a burst at the shell's place, flying along a direction at a speed. Neighbouring sparks start on
    ///     neighbouring colours and flicker on alternate ticks.
    /// </summary>
    private void AddSpark(FireworkShell shell, IntVector2 direction, int speed, int sparkIndex)
    {
        var velocityX = direction.X * speed >> FireworkDirections.OneShift;
        var velocityY = direction.Y * speed >> FireworkDirections.OneShift;
        var colourIndex = (shell.ColourIndex + sparkIndex) % ColourCodes.Length;
        _sparks.Add(new FireworkSpark(shell.X, shell.Y, velocityX, velocityY, shell.BurstRow.SparkLifeTicks, colourIndex, sparkIndex & 1));
    }

    /// <summary>
    ///     Throws a shell's sparks out: its ring evenly round the circle from a random starting direction, then its slower
    ///     core in random directions.
    /// </summary>
    private void Burst(FireworkShell shell)
    {
        var burstRow = shell.BurstRow;
        var directions = FireworkDirections.All;
        var firstDirection = _random.Next(directions.Count);
        for (var sparkIndex = 0; sparkIndex < burstRow.RingSparkCount; sparkIndex++)
        {
            var direction = directions[(firstDirection + (sparkIndex * directions.Count / burstRow.RingSparkCount)) % directions.Count];
            var speedFraction = FireworkDirections.One + _random.Next(-SparkSpeedSpread, SparkSpeedSpread + 1);
            AddSpark(shell, direction, burstRow.SparkSpeed * speedFraction >> FireworkDirections.OneShift, sparkIndex);
        }

        for (var sparkIndex = burstRow.RingSparkCount; sparkIndex < burstRow.SparkCount; sparkIndex++)
        {
            var direction = directions[_random.Next(directions.Count)];
            var speedFraction = _random.Next(CoreSpeedMinimum, CoreSpeedMaximum);
            AddSpark(shell, direction, burstRow.SparkSpeed * speedFraction >> FireworkDirections.OneShift, sparkIndex);
        }

        for (var rowIndex = 0; rowIndex < BurstRows.Count; rowIndex++)
            if (BurstRows[rowIndex] == burstRow)
                _burstCounts[rowIndex]++;
    }

    /// <summary>
    ///     Draws one arcade pixel at a point given in 256ths of an arcade pixel, unless it is off the screen or in an area the
    ///     display keeps out of.
    /// </summary>
    private void DrawDot(SpriteBatch spriteBatch, BlitterDraw blitterDraw, int x, int y, Color colour)
    {
        var column = x >> FireworkDirections.OneShift;
        var row = y >> FireworkDirections.OneShift;
        if (!IsDrawnAt(column, row))
            return;

        var left = HudLayout.ToPortX(column);
        var top = HudLayout.ToPortY(row);
        var bounds = new Rectangle(left, top, HudLayout.ToPortX(column + 1) - left, HudLayout.ToPortY(row + 1) - top);
        blitterDraw.DrawSolidRectangle(spriteBatch, bounds, colour);
    }

    /// <summary>
    ///     Gets the colour a spark is drawn in this tick: white when new, then the colour it is on now, dimmer in the last
    ///     third of its life.
    /// </summary>
    private Color GetColour(FireworkSpark spark)
    {
        if (spark.GetAgeTicks() < FlashTicks)
            return _white;

        if (spark.TicksLeft * 3 < spark.LifeTicks)
            return _dimColours[GetColourIndex(spark)];

        return _colours[GetColourIndex(spark)];
    }

    /// <summary>Sends a new shell up from the bottom of the screen at a random place, with a random burst and colour.</summary>
    /// <summary>
    ///     Fires a shell from the launch row at a burst point up to <see cref="MaximumArcColumns" /> to its side: its upward
    ///     speed makes the top of its arc the burst's height, and its speed across reaches the burst's column in the same time.
    /// </summary>
    private void Launch()
    {
        var launchColumn = _random.Next(LaunchMarginColumns, HudLayout.ArcadeScreenWidth - LaunchMarginColumns);
        var burstColumn = GetBurstColumn(launchColumn, _random.Next(-MaximumArcColumns, MaximumArcColumns + 1));
        var burstRow = _random.Next(BurstTopRow, BurstBottomRow + 1);

        // At the top of an arc, speed squared is twice gravity times height: in 256ths, v * v = 2 * g * (h << 8).
        var riseHeight = (_fireworksParams.LaunchRow - burstRow) << FireworkDirections.OneShift;
        var riseSpeed = GetSquareRoot(2 * ShellGravity * riseHeight);
        var riseTicks = (riseSpeed + ShellGravity - 1) / ShellGravity;
        var velocityX = ((burstColumn - launchColumn) << FireworkDirections.OneShift) / riseTicks;

        _shells.Add(new FireworkShell(
            launchColumn << FireworkDirections.OneShift,
            _fireworksParams.LaunchRow << FireworkDirections.OneShift,
            velocityX,
            -riseSpeed,
            ShellGravity,
            BurstRows[_random.Next(BurstRows.Count)],
            _random.Next(ColourCodes.Length)));
    }

    /// <summary>Counts down to the next shell, and sends it up when it is due and the sky has room for it.</summary>
    private void LaunchWhenDue()
    {
        if (_ticksToLaunch > 0)
        {
            _ticksToLaunch--;
            return;
        }

        if (_shells.Count >= MaximumShells || _sparks.Count >= MaximumSparks)
            return;

        Launch();
        _ticksToLaunch = _random.Next(LaunchTicksMinimum, LaunchTicksMaximum);
    }

    /// <summary>Moves the shells along their arcs, and bursts each one that has reached the top of its arc.</summary>
    private void UpdateShells()
    {
        foreach (var shell in _shells)
        {
            shell.Update();
            if (shell.HasReachedBurstPoint())
                Burst(shell);
        }

        _shells.RemoveAll(shell => shell.HasReachedBurstPoint());
    }
}
