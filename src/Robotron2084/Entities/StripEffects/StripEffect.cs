using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Extensions;
using Robotron2084.Playfield;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.StripEffects;

/// <summary>The effect where a sprite is cut into strips. When something is killed, the strips fly apart.</summary>
/// <remarks>
///     When something appears, the strips start far apart and close up to make the sprite.
///     It has no <see cref="Robotron2084.Core.ArcadeFrameTimer">beat</see>. <see cref="_stepArcadeFrameTimer" /> says when it is time for the effect's
///     next step.
///     <list type="bullet">
///         <item>
///             Original source: <c>RRX7.ASM</c>/<c>RRHX4.ASM</c>/<c>RRDX2.ASM</c> (the explosion) and
///             <c>RRG23.ASM</c>, routine <c>APPEAR</c> (the appear). Both copy the object's animation frame pointer
///             (<c>OPICT</c>, notes §35.5): the appear through <c>APSTV</c>/<c>APSTZ</c>, the explosion through
///             <c>EXSTV</c>/<c>EXSTZ</c>
///         </item>
///         <item>
///             Disassembly: <c>asm/robomame.asm</c> at <c>$5C1F</c> (<c>MAKE_ENEMY_EXPLODE</c>) and <c>$473F</c>
///             (<c>CREATE_DIRECTIONAL_EXPLOSION</c>)
///         </item>
///     </list>
/// </remarks>
public sealed class StripEffect : IEntity
{
    /// <summary>How often the effect takes a step: once every <see cref="Robotron2084.Core.ArcadeClock.ArcadeFramesPerSecond">fiftieth of a second</see>, as in the arcade.</summary>
    private const int StepIntervalArcadeFrames = 1;

    /// <summary>
    ///     How much the gap between the strips shrinks on each step, when the effect is an appear. It is measured the way
    ///     <see cref="_spacingAccumulator" /> is.
    /// </summary>
    private readonly int _appearSizerStep;

    private readonly StripClip _clip;

    private readonly Func<Texture2D> _getAnimationFrame;

    /// <summary>
    ///     Works out which strip the other strips close in on or fly away from. It is given how many strips the sprite has,
    ///     and gives back a strip counted from the top or the left.
    /// </summary>
    /// <remarks>
    ///     If it is null, the middle strip is used.
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRX7.ASM</c> <c>YOF</c>, and <c>RRHX4.ASM</c> <c>XOF</c>.</item>
    ///         <item>Disassembly: the byte 5 bytes from the start of a record, as at <c>$5BEF</c>.</item>
    ///     </list>
    /// </remarks>
    private readonly Func<int, int>? _getCentreStripIndex;

    /// <summary>
    ///     Gets the box of the thing that is appearing, so that the appear can stay with it as it moves. It is null when
    ///     the effect stays where it started.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRX7.ASM</c> <c>AWRIT0</c>, <c>LDD PX / STA UL,Y</c> ("SCROLL EM"), which
    ///             moves an appear to the player once the game is live.
    ///         </item>
    ///         <item>Disassembly: <c>$5D57</c> to <c>$5D61</c>.</item>
    ///     </list>
    /// </remarks>
    private readonly Func<Rectangle>? _getFollowedBounds;

    /// <summary>The smallest gap at which an appear is still drawn.</summary>
    private readonly int _smallestAppearSpacing;

    private readonly ArcadeFrameTimer _stepArcadeFrameTimer;

    /// <summary>
    ///     Draws a strip the way the thing that is exploding or appearing draws itself, or null to draw the strip in the
    ///     animation frame's own colours.
    /// </summary>
    private readonly IStripDrawer? _stripDrawer;

    /// <summary>The strips being drawn. It is kept from draw to draw, so that drawing makes no new list.</summary>
    private readonly List<Strip> _drawStrips = [];

    // notes §52, §67.4
    private int _arcadeFramesRemaining;

    private Rectangle _bounds;

    /// <summary>True once an appear has taken its first step. The arcade draws nothing for an appear until then.</summary>
    private bool _hasAppearBeenDrawn;

    private int
        _spacingAccumulator; // 256 times the gap between the strips, so that the gap can change by less than a whole pixel at a time (ROM: YSIZER).

    /// <summary>Makes one effect. Get one from the Create methods.</summary>
    /// <param name="geometry">Where the effect is: its box, where strips may be drawn, and which strip the others centre on.</param>
    /// <param name="motion">How it moves: whether it explodes or appears, which way the sprite is cut, and how the strips lean.</param>
    /// <param name="drawing">How it is drawn: the animation frame the strips are cut from, and who draws each strip.</param>
    /// <param name="timing">When it takes its first step, and how it ends.</param>
    private StripEffect(StripEffectGeometryParams geometry, StripEffectMotionParams motion, StripEffectDrawingParams drawing,
        StripEffectTimingParams timing)
    {
        _getAnimationFrame = drawing.GetAnimationFrame;
        _stripDrawer = drawing.StripDrawer;
        _bounds = geometry.Bounds;
        Kind = motion.Kind;
        Axis = motion.Axis;
        Slope = motion.Slope;
        _clip = geometry.Clip;
        _getCentreStripIndex = geometry.GetCentreStripIndex;
        _stepArcadeFrameTimer = new ArcadeFrameTimer(timing.StartClockUnits);
        _getFollowedBounds = geometry.GetFollowedBounds;

        // How fast an appear closes up. The diagonal routine closes it twice as fast as the other two routines.
        var stripEngine = GetEngine();
        _appearSizerStep = StripEffectTuning.SlowAppearSizerStep;
        if (stripEngine == StripEngine.Diagonal)
            _appearSizerStep = StripEffectTuning.SizerStep;

        _smallestAppearSpacing = StripEffectTuning.SmallestAppearSpacing;
        var closesUpFully = timing.IsClosedUpAtTheEnd || stripEngine == StripEngine.Horizontal;
        if (closesUpFully)
            _smallestAppearSpacing = StripEffectTuning.SmallestClosedAppearSpacing;

        // The gap between the strips starts small for an explosion, which then spreads out. It starts large for an appear, which then closes up.
        _spacingAccumulator = StripEffectTuning.AppearStartSizer;
        if (motion.Kind == StripEffectKind.Explode)
            _spacingAccumulator = StripEffectTuning.ExplosionStartSizer;

        _arcadeFramesRemaining = StripEffectTuning.ExplosionFrames;
    }

    /// <summary>Alive while the effect runs. An explosion runs for a set number of steps.</summary>
    /// <remarks>
    ///     An appear runs until its strips have closed up.
    /// </remarks>
    public EntityLifeState LifeState { get; private set; } = EntityLifeState.Alive;

    /// <summary>Where the top-left corner of the effect's box is.</summary>
    public IntVector2 Position => new(_bounds.X, _bounds.Y);

    /// <summary>
    ///     Which way the sprite is cut: into rows, which move up and down, or into columns, which move left and right.
    /// </summary>
    /// <remarks>The ROM calls the code for rows "vertical" and the code for columns "horizontal".</remarks>
    internal StripFanAxis Axis { get; }

    /// <summary>Whether this is an explosion or an appear.</summary>
    internal StripEffectKind Kind { get; }

    /// <summary>How the strips lean: -1, 0 or +1 (see <see cref="GetFanForShot" />).</summary>
    internal int Slope { get; }

    /// <summary>
    ///     Runs one <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see>. When a step is due, an explosion's strips move further apart and an appear's strips move closer
    ///     together.
    /// </summary>
    /// <param name="gameTime">Not used. The effect counts <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">ticks</see>.</param>
    /// <param name="playField">Not used.</param>
    public void Update(GameTime gameTime, PlayField? playField)
    {
        if (!this.IsAlive())
            return;

        if (!_stepArcadeFrameTimer.Tick(StepIntervalArcadeFrames))
            return;

        if (Kind == StripEffectKind.Explode)
        {
            // When the explosion's time runs out, it is over. Until then, the strips move further apart on each step.
            if (--_arcadeFramesRemaining <= 0)
            {
                LifeState = EntityLifeState.Dead;
                return;
            }

            _spacingAccumulator += StripEffectTuning.SizerStep;
            return;
        }

        StepAppear();
    }

    /// <summary>
    ///     Draws the strips. Each strip is one row or one column of the sprite. When the thing that is exploding or
    ///     appearing draws its own strips (<see cref="IStripDrawer" />), it draws them, so they are in its colours.
    /// </summary>
    /// <param name="spriteBatch">What the strips are drawn with.</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        if (!this.IsAlive() || !IsVisible())
            return;

        // FillStrips works in the sprite's own pixels, so it is given the sprite's own width and height.
        var animationFrameTexture = _getAnimationFrame();
        FillStrips(_drawStrips, animationFrameTexture.Width, animationFrameTexture.Height);
        foreach (var strip in _drawStrips)
            DrawStrip(spriteBatch, animationFrameTexture, strip);
    }

    /// <summary>Makes an appear for an entity. The strips start far apart and close up to make the sprite.</summary>
    /// <param name="animationFrameSource">The thing that is appearing. The animation frame it is showing is used.</param>
    /// <param name="bounds">The box the sprite is drawn in.</param>
    /// <param name="axis">Which way the sprite is cut: into rows or into columns.</param>
    /// <param name="slope">How the strips lean: -1, 0 or +1.</param>
    /// <param name="clip">The inside of the playfield. A strip outside it is not drawn.</param>
    /// <param name="getCentreStripIndex">
    ///     Works out which strip the others close in on. It is given how many strips the sprite
    ///     has, and gives back a strip counted from the top or the left. If it is null, the middle strip is used.
    /// </param>
    /// <param name="startClockUnits">
    ///     How far into the wait for its first step the effect starts, in <see cref="Robotron2084.Core.ArcadeClock.ClockUnitsPerSecond">clock units</see> (see
    ///     <see cref="ArcadeFrameTimer" />). This makes the first step come at the right time. It is below zero when the effect has
    ///     to wait longer than usual for its first step.
    /// </param>
    /// <returns>The new appear.</returns>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRG23.ASM</c> <c>APPEAR</c>, which makes one of these as the screen is redrawn;
    ///             <c>RRX7.ASM</c> <c>APSTV</c>, <c>RRHX4.ASM</c> <c>HAPSTV</c> and <c>RRDX2.ASM</c> <c>APSTZ</c>
    ///         </item>
    ///         <item>
    ///             Disassembly: <c>$5BC6</c> (the vertical routine), <c>$F066</c> (the horizontal one) and
    ///             <c>$46E6</c> (the diagonal one)
    ///         </item>
    ///     </list>
    /// </remarks>
    public static StripEffect CreateAppear(IAnimationFrameSource animationFrameSource, Rectangle bounds, StripFanAxis axis, int slope,
        StripClip clip, Func<int, int>? getCentreStripIndex = null, int startClockUnits = 0)
    {
        return new StripEffect(
            new StripEffectGeometryParams(bounds, clip, getCentreStripIndex),
            new StripEffectMotionParams(StripEffectKind.Appear, axis, slope),
            new StripEffectDrawingParams(() => animationFrameSource.GetCurrentAnimationFrameTexture(), animationFrameSource as IStripDrawer),
            new StripEffectTimingParams(startClockUnits));
    }

    /// <summary>
    ///     Makes the explosion for something that has been killed. The way the killing laser was going decides how the
    ///     sprite is cut and how the strips lean.
    /// </summary>
    /// <param name="deadExplodable">The thing that was killed. Its explosion sprite and its explosion box are used.</param>
    /// <param name="direction">The way the killing laser was going, or null if it was not killed by a laser.</param>
    /// <param name="clip">The inside of the playfield. A strip outside it is not drawn.</param>
    /// <returns>The new explosion.</returns>
    /// <remarks>
    ///     ROM: the "make an enemy explode" routine, which goes on to the code for a straight explosion or for a
    ///     leaning one. The box is at the object's position and is the size of the sprite the object shows, which can be
    ///     bigger than the object's <see cref="IEntity.GetBounds" />.
    /// </remarks>
    public static StripEffect CreateExplosion(IExplodable deadExplodable, Direction8? direction, StripClip clip)
    {
        var (axis, slope) = GetFanForShot(direction);
        return new StripEffect(
            new StripEffectGeometryParams(deadExplodable.GetExplosionBounds(), clip),
            new StripEffectMotionParams(StripEffectKind.Explode, axis, slope),
            new StripEffectDrawingParams(() => deadExplodable.GetExplosionAnimationFrameTexture(), deadExplodable as IStripDrawer),
            new StripEffectTimingParams());
    }

    /// <summary>
    ///     Makes an appear that stays with the thing that is appearing as that thing moves. The player's appear does
    ///     this, because it is still running when the game goes live and the player can walk.
    /// </summary>
    /// <typeparam name="T">The kind of thing that is appearing.</typeparam>
    /// <param name="source">
    ///     The thing that is appearing. Its animation frame and its box are looked up again as the effect
    ///     runs.
    /// </param>
    /// <param name="axis">Which way the sprite is cut: into rows or into columns.</param>
    /// <param name="slope">How the strips lean: -1, 0 or +1.</param>
    /// <param name="clip">The inside of the playfield. A strip outside it is not drawn.</param>
    /// <param name="centreStripIndex">Which strip the others close in on, counted from the top or the left.</param>
    /// <param name="startClockUnits">How far into the wait for its first step the effect starts, in <see cref="Robotron2084.Core.ArcadeClock.ClockUnitsPerSecond">clock units</see>.</param>
    /// <returns>The new appear.</returns>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRX7.ASM</c> <c>AWRIT0</c> ("SCROLL EM"), <c>RRHX4.ASM</c> <c>AWRIT0</c>
    ///             ("SCROLL PLAYER APPEAR") and <c>RRDX2.ASM</c> <c>AWRIT0</c>, each of which moves the appear to
    ///             the player when <c>STATUS</c> is clear
    ///         </item>
    ///         <item>Disassembly: <c>$5D57</c> to <c>$5D61</c> for the vertical routine</item>
    ///     </list>
    /// </remarks>
    public static StripEffect CreateFollowingAppear<T>(T source, StripFanAxis axis, int slope, StripClip clip,
        int centreStripIndex, int startClockUnits)
        where T : IEntity, IAnimationFrameSource
    {
        return new StripEffect(
            new StripEffectGeometryParams(source.GetBounds(), clip, _ => centreStripIndex, () => source.GetBounds()),
            new StripEffectMotionParams(StripEffectKind.Appear, axis, slope),
            new StripEffectDrawingParams(() => source.GetCurrentAnimationFrameTexture(), source as IStripDrawer),
            new StripEffectTimingParams(startClockUnits));
    }

    /// <summary>The box of the thing that is exploding or appearing.</summary>
    public Rectangle GetBounds()
    {
        return _bounds;
    }

    /// <summary>Makes an appear for a sprite that is not an entity. The letters of the logo on the attract pages use it.</summary>
    /// <param name="animationFrameTexture">The sprite that is appearing.</param>
    /// <param name="bounds">The box the sprite is drawn in.</param>
    /// <param name="axis">Which way the sprite is cut: into rows or into columns.</param>
    /// <param name="clip">The area strips may be drawn in. A strip outside it is not drawn.</param>
    /// <returns>The new appear.</returns>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRLOG.ASM</c> <c>WDONE1</c>, which asks the attract-mode appear
    ///             (<c>AMAP</c>) for each letter. That appear draws the strips closed up before it ends
    ///             (<c>RRX7.ASM</c> <c>AWW2</c>, "FORCE SIZE OF 1").
    ///         </item>
    ///         <item>Disassembly: <c>$5B98</c> and <c>$5D7C</c> to <c>$5D85</c>.</item>
    ///     </list>
    /// </remarks>
    internal static StripEffect CreateAppear(Texture2D animationFrameTexture, Rectangle bounds, StripFanAxis axis,
        StripClip clip)
    {
        return new StripEffect(
            new StripEffectGeometryParams(bounds, clip),
            new StripEffectMotionParams(StripEffectKind.Appear, axis, 0),
            new StripEffectDrawingParams(() => animationFrameTexture),
            new StripEffectTimingParams(isClosedUpAtTheEnd: true));
    }

    /// <summary>Works out how a sprite is cut and how its strips lean, from the way the killing laser was going.</summary>
    /// <param name="direction">The way the killing laser was going, or null if it was not killed by a laser.</param>
    /// <returns>Which way the sprite is cut, and how the strips lean: -1, 0 or +1.</returns>
    /// <remarks>
    ///     The strips fly apart across the path of the laser, not along it. A laser going straight up or down cuts the
    ///     sprite into columns, which fly apart sideways. A laser going straight left or right, or a kill with no laser,
    ///     cuts it into rows, which fly apart up and down. A diagonal laser cuts it into rows that lean. It is easy to get
    ///     the first two the wrong way round.
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRX7.ASM</c> <c>EXSTV</c>, which picks the kind of explosion from the laser's
    ///             direction
    ///         </item>
    ///         <item>
    ///             Disassembly: <c>asm/robomame.asm</c> at <c>$5C1F</c>, the routine behind the jump at <c>$5B43</c> that
    ///             creates an explosion
    ///         </item>
    ///     </list>
    /// </remarks>
    internal static (StripFanAxis Axis, int Slope) GetFanForShot(Direction8? direction)
    {
        return direction switch
        {
            // A laser going straight up or straight down cuts the sprite into columns.
            Direction8.Up or Direction8.Down => (StripFanAxis.Columns, 0),

            // A laser going straight left or straight right cuts the sprite into rows. So does a kill that was not made by a laser.
            Direction8.Left or Direction8.Right or null => (StripFanAxis.Rows, 0),

            // A laser going diagonally cuts the sprite into rows, and the rows lean (see _slope).
            Direction8.UpLeft or Direction8.DownRight => (StripFanAxis.Rows, -1),
            Direction8.UpRight or Direction8.DownLeft => (StripFanAxis.Rows, 1),
            _ => (StripFanAxis.Rows, 0)
        };
    }

    /// <summary>Works out where a sprite's top-left corner goes when the sprite is drawn in the middle of a box.</summary>
    /// <param name="bounds">The box, in port pixels.</param>
    /// <param name="spriteWidth">How wide the sprite is, in its own pixels.</param>
    /// <param name="spriteRows">How tall the sprite is, in its own rows.</param>
    /// <returns>Where the sprite's top-left corner goes, in arcade pixels across and rows down.</returns>
    internal static (int Left, int Top) GetSpritePlacement(
        Rectangle bounds, int spriteWidth, int spriteRows)
    {
        var boundsWidth = bounds.Width / ScreenSize.PortPixelsPerArcadePixel;
        var boundsRows = bounds.Height / ScreenSize.PortPixelsPerArcadePixel;

        return (
            (bounds.X / ScreenSize.PortPixelsPerArcadePixel) + ((boundsWidth - spriteWidth) / 2),
            (bounds.Y / ScreenSize.PortPixelsPerArcadePixel) + ((boundsRows - spriteRows) / 2));
    }

    /// <summary>Says which of the arcade's three strip routines runs this effect.</summary>
    /// <returns>
    ///     The horizontal routine when the sprite is cut into columns. The diagonal routine when it is cut into rows that
    ///     lean. The vertical routine when it is cut into rows that do not lean.
    /// </returns>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRX7.ASM</c> <c>EXSTV</c>, which picks the routine from the laser's
    ///             direction.
    ///         </item>
    ///         <item>Disassembly: <c>$5C1F</c>.</item>
    ///     </list>
    /// </remarks>
    internal StripEngine GetEngine()
    {
        if (Axis == StripFanAxis.Columns)
            return StripEngine.Horizontal;

        return Slope == 0 ? StripEngine.Vertical : StripEngine.Diagonal;
    }

    /// <summary>The gap between the strips now, in the sprite's own pixels. It is never less than 1.</summary>
    internal int GetSpacing()
    {
        return Math.Max(1, _spacingAccumulator >> 8);
    }

    /// <summary>Works out where every strip goes on this step. It changes nothing, so tests can check the shape.</summary>
    /// <param name="spriteWidth">How wide the sprite is, in its own pixels.</param>
    /// <param name="spriteRows">How tall the sprite is, in its own rows.</param>
    /// <returns>The strips to draw on this step, in the order they are drawn.</returns>
    /// <remarks>
    ///     This is how the arcade places the strips:
    ///     <code>
    /// YSIZE  = YSIZER >> 8                     ; the gap on this step (1, 2, 3, …)
    /// base   = YCENT − YSIZE*YOF + YSIZE/2     ; the screen row of the first strip
    /// strip i:   row = base + i*YSIZE          ; each strip after it is one gap further down
    /// </code>
    ///     When the gap is 1, the first strip is on the sprite's top row and every strip touches the next, so the sprite
    ///     looks whole. This is the ROM's own "1 unit is the minimum" rule. As the gap grows, the first strip moves up
    ///     while the later strips move down, so the sprite tears apart both upwards and downwards. The strips spread from
    ///     the middle of the sprite, so both halves spread the same distance. A diagonal shot also makes the strips lean.
    ///     The same sums are done on columns for a shot going up or down. Spreading from the middle is what the ROM does:
    ///     it uses the sprite's top plus half its height. Spreading from the point the laser hit would look lopsided,
    ///     because a laser hits the near edge of the sprite. A strip outside the playfield is left out. It is not moved
    ///     back inside.
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRX7.ASM</c>, <c>RRHX4.ASM</c> and <c>RRDX2.ASM</c>, which each place the strips for
    ///             their own way of cutting a sprite
    ///         </item>
    ///         <item>
    ///             Disassembly: the three routines that start at <c>$5B6C</c>, <c>$F03A</c> and <c>$46B2</c>
    ///             (see <see cref="StripEngine" />)
    ///         </item>
    ///     </list>
    /// </remarks>
    internal IReadOnlyList<Strip> GetStrips(int spriteWidth, int spriteRows)
    {
        var strips = new List<Strip>();
        FillStrips(strips, spriteWidth, spriteRows);
        return strips;
    }

    /// <summary>
    ///     Puts the strips of <see cref="GetStrips" /> into a list, in place of what it held, so that a caller that draws on
    ///     every frame can keep one list.
    /// </summary>
    /// <param name="strips">The list to fill.</param>
    /// <param name="spriteWidth">The sprite's width, in its own pixels.</param>
    /// <param name="spriteRows">The sprite's height, in its own pixels.</param>
    internal void FillStrips(List<Strip> strips, int spriteWidth, int spriteRows)
    {
        strips.Clear();
        var extent = GetExtent(spriteWidth, spriteRows);

        // The gap is counted in the sprite's own pixels, for rows and for columns alike. Counting a column as 2 pixels wide would make the strips fly apart twice as fast as in the arcade.
        var spacing = GetSpacing();

        // The strips spread out from one chosen strip, or from the middle strip when none was chosen.
        var split = GetCentreStripIndex(extent);

        // The sprite is drawn in the middle of its box, so this finds where the sprite's own top-left corner is.
        var (spriteLeft, spriteTop) = GetSpritePlacement(_bounds, spriteWidth, spriteRows);

        // How far each strip slides to the side for a diagonal shot. A strip slides further the further it is from the chosen strip, and strips on opposite sides of the chosen strip slide opposite ways.
        // The slide is not scaled up with the screen, because then the strips would slide too far.
        var drift = Slope * (spacing >> 1) * ScreenSize.ArcadePixelsPerByte;

        var fanOffset = split - (spacing * split) + GetHalfGap(spacing, split);
        for (var i = 0; i < extent; i++)
        {
            var along = fanOffset + (i * spacing);
            var lateral = (i - split) * drift;
            var strip = CreateStrip(i, along, lateral, new Point(spriteLeft, spriteTop));
            if (IsInside(strip.X, strip.Y, spriteWidth, spriteRows))
                strips.Add(strip);
        }
    }

    /// <summary>Says whether the effect has anything on the screen. An appear has nothing until its first step.</summary>
    internal bool IsVisible()
    {
        return Kind == StripEffectKind.Explode || _hasAppearBeenDrawn;
    }

    /// <summary>Draws one strip: one row or one column of the sprite, drawn PortPixelsPerArcadePixel times bigger on the screen.</summary>
    /// <param name="spriteBatch">What to draw with.</param>
    /// <param name="animationFrameTexture">The sprite.</param>
    /// <param name="strip">The strip.</param>
    private void DrawStrip(SpriteBatch spriteBatch, Texture2D animationFrameTexture, Strip strip)
    {
        const int scale = ScreenSize.PortPixelsPerArcadePixel;
        var left = strip.X * scale;
        var top = strip.Y * scale;
        var source = new Rectangle(strip.SourceIndex, 0, 1, animationFrameTexture.Height);
        var destination = new Rectangle(left, top, scale, animationFrameTexture.Height * scale);
        var isOneRow = Axis == StripFanAxis.Rows;
        if (isOneRow)
        {
            source = new Rectangle(0, strip.SourceIndex, animationFrameTexture.Width, 1);
            destination = new Rectangle(left, top, animationFrameTexture.Width * scale, scale);
        }

        if (_stripDrawer is { } stripDrawer)
            stripDrawer.DrawStrip(spriteBatch, animationFrameTexture, source, destination);
        else
            spriteBatch.Draw(animationFrameTexture, destination, source, Color.White);
    }

    /// <summary>Gets how many strips the sprite is cut into: its rows, or its columns.</summary>
    /// <param name="spriteWidth">How wide the sprite is, in its own pixels.</param>
    /// <param name="spriteRows">How tall the sprite is, in its own rows.</param>
    private int GetExtent(int spriteWidth, int spriteRows)
    {
        return Axis == StripFanAxis.Rows ? spriteRows : spriteWidth;
    }

    /// <summary>Gets which strip the others close in on or fly away from.</summary>
    /// <param name="extent">How many strips the sprite is cut into.</param>
    /// <returns>The strip the effect was given, or the middle one when it was given none.</returns>
    private int GetCentreStripIndex(int extent)
    {
        return _getCentreStripIndex?.Invoke(extent) ?? (extent / 2);
    }

    /// <summary>Gets the half gap that every strip is moved on by.</summary>
    /// <param name="spacing">The gap between the strips, in the sprite's own pixels.</param>
    /// <param name="split">The chosen strip.</param>
    /// <remarks>The arcade has a bug here, and it is kept: when the chosen strip is the very first strip, the half gap is left out.</remarks>
    private static int GetHalfGap(int spacing, int split)
    {
        return split == 0 ? 0 : spacing >> 1;
    }

    /// <summary>Makes one strip, from where it is along the way the strips spread out and how far it has slid to the side.</summary>
    /// <param name="sourceIndex">The row or column of the sprite the strip is.</param>
    /// <param name="along">How far the strip is down from the sprite's top, or across from its left when the sprite is cut into columns.</param>
    /// <param name="lateral">How far the strip has slid the other way.</param>
    /// <param name="spriteTopLeft">Where the sprite's own top-left corner is.</param>
    private Strip CreateStrip(int sourceIndex, int along, int lateral, Point spriteTopLeft)
    {
        if (Axis == StripFanAxis.Rows)
            return new Strip(sourceIndex, spriteTopLeft.X + lateral, spriteTopLeft.Y + along);

        return new Strip(sourceIndex, spriteTopLeft.X + along, spriteTopLeft.Y + lateral);
    }

    /// <summary>Says whether a strip is inside the area strips may be drawn in. A strip outside it is not drawn.</summary>
    /// <param name="x">Where the strip's left edge is.</param>
    /// <param name="y">Where the strip's top edge is.</param>
    /// <param name="spriteWidth">How wide the sprite is, in its own pixels.</param>
    /// <param name="spriteRows">How tall the sprite is, in its own rows.</param>
    /// <remarks>The ROM makes the same check on each strip.</remarks>
    private bool IsInside(int x, int y, int spriteWidth, int spriteRows)
    {
        if (Axis == StripFanAxis.Rows)
            return x >= _clip.MinX && x + spriteWidth <= _clip.MaxX && y >= _clip.MinY && y < _clip.MaxY;

        return y >= _clip.MinY && y + spriteRows <= _clip.MaxY && x >= _clip.MinX && x < _clip.MaxX;
    }

    /// <summary>
    ///     Takes one step of an appear, which makes the gap between the strips a little smaller. The strips are only
    ///     redrawn when the gap has shrunk by a whole pixel.
    /// </summary>
    /// <remarks>
    ///     The appear is over when the gap would be smaller than the smallest its routine draws.
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>AWRITE</c> in <c>RRX7.ASM</c>, <c>RRHX4.ASM</c> and <c>RRDX2.ASM</c>:
    ///             <c>CMPA YSIZER,Y</c> ("CHANGE?") skips the step when the whole number of rows has not changed, and the
    ///             tests after <c>AWRIT1</c> end the appear
    ///         </item>
    ///         <item>Disassembly: <c>$5D48</c> to <c>$5D85</c> for the vertical routine</item>
    ///     </list>
    /// </remarks>
    private void StepAppear()
    {
        var next = _spacingAccumulator - _appearSizerStep;
        if (next >> 8 == _spacingAccumulator >> 8)
        {
            _spacingAccumulator = next;
            return;
        }

        if (next >> 8 < _smallestAppearSpacing)
        {
            LifeState = EntityLifeState.Dead;
            return;
        }

        _spacingAccumulator = next;
        _hasAppearBeenDrawn = true;
        if (_getFollowedBounds is not null)
            _bounds = _getFollowedBounds();
    }
}
