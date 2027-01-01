using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Players;
using Robotron2084.Graphics;
using Robotron2084.Input.Models;
using Robotron2084.States.DeveloperTools;
using Robotron2084.States.Models;
using Robotron2084.States.SpriteTest.Models;
using Robotron2084.Tuning;

namespace Robotron2084.States.SpriteTest;

/// <summary>
///     The SPRITE TEST page: every sprite in the game, one at a time, animating as it does in the game. The way held on
///     a controller, or on the arrow keys with Ctrl, is the way the sprite walks.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>Port only: the arcade has no such page.</item>
///         <item>
///             The list is on the left, with the arcade's "->" cursor at the sprite showing. The sprite is drawn on the
///             right, at the size it is in the game.
///         </item>
///         <item>
///             When the keyboard and the controllers have been left alone for <see cref="IdleTicksBeforeWalkOn" />, a
///             sprite
///             that walks in the game goes, then walks on from the right-hand edge of the screen to its place, stepping
///             and
///             animating as it does when it walks left in the game. Gorf hops on. Touching any control stops the walk.
///         </item>
///         <item>The controls are in <see cref="SpriteTestControls" />. The list wraps at either end.</item>
///         <item>
///             The page draws in the same colours as the DEVELOPER TOOLS page: white for the heading and the
///             instructions, green for the list, and the sprite the cursor is on strobing.
///         </item>
///     </list>
/// </remarks>
public sealed class SpriteTestState : IClosableGameState
{
    /// <summary>Where the cursor is drawn, in arcade pixels from the left of the page: just left of the names.</summary>
    private const int CursorColumn = 12;

    /// <summary>Where the way held and the frame showing are, in arcade pixels from the top of the page.</summary>
    private const int DetailsRow = 115;

    private const string ExitLine = "ESC OR F10 OR JOYPAD B - DEVELOPER TOOLS";

    private const int ExitRow = 171;

    /// <summary>Where the first name shown in the list is, in arcade pixels from the top of the page.</summary>
    private const int FirstListRow = 29;

    private const string IdleLine = "LEAVE ALONE 10 SECONDS - WATCH IT WALK ON";

    private const int IdleLineRow = 156;

    /// <summary>
    ///     How long the keyboard and the controllers must be left alone before the sprite walks on, in
    ///     <see cref="ArcadeClock.PortTicksPerSecond">ticks</see>: ten seconds.
    /// </summary>
    private const int IdleTicksBeforeWalkOn = 10 * ArcadeClock.PortTicksPerSecond;

    private const string JoypadLine = "JOYPAD STICK - WALK   SHOULDERS - SELECT   TRIGGERS - 5 AT A TIME";

    private const int JoypadLineRow = 147;

    /// <summary>The palette index of the names in the list: green. It is one of <see cref="OwnedPaletteIndices" />.</summary>
    private const int ListPaletteIndex = 6;

    /// <summary>The gap from one name in the list to the next, in arcade pixels.</summary>
    private const int ListRowStep = 9;

    /// <summary>Where the names in the list start, in arcade pixels from the left of the page.</summary>
    private const int NameColumn = 21;

    /// <summary>Where the sprite's name is, in arcade pixels from the top of the page.</summary>
    private const int NameRow = 29;

    private const string SelectLine = "UP DOWN - SELECT   PAGE UP PAGE DOWN - 5 AT A TIME";

    private const int SelectLineRow = 129;

    /// <summary>
    ///     Where the middle of the sprite is when it is in its place, and of its name and details, in arcade pixels from the page's
    ///     left.
    /// </summary>
    private const int SpriteCentreColumn = 207;

    /// <summary>Where the middle of the sprite is, in arcade pixels from the top of the page, when it is on the ground.</summary>
    private const int SpriteCentreRow = 70;

    /// <summary>
    ///     The palette index of the heading, the instructions, the cursor and the details: white. It is one of
    ///     <see cref="OwnedPaletteIndices" />.
    /// </summary>
    private const int TextPaletteIndex = 9;

    /// <summary>The page's heading.</summary>
    private const string Title = "SPRITE TEST";

    /// <summary>Where the heading is, in arcade pixels from the top of the page.</summary>
    private const int TitleRow = 6;

    /// <summary>How many names the list shows at once. The list scrolls to keep the cursor in it.</summary>
    private const int VisibleListRows = 11;

    private const string WayLine = "CTRL AND CURSOR KEYS - WALK THAT WAY";

    private const int WayLineRow = 138;

    /// <summary>
    ///     The palette indices the page draws its words in, put back on their usual values when the page opens, since the
    ///     screen it came from may have left them holding anything.
    /// </summary>
    private static readonly int[] OwnedPaletteIndices = [ListPaletteIndex, TextPaletteIndex];

    private readonly DefineInputsHighlight _defineInputsHighlight = new();
    private readonly IReadOnlyList<SpriteTestEntry> _entries;
    private readonly GameStateParams _gameStateParams;
    private readonly Random _random = new();
    private readonly TextureSet _textureSet;
    private SpriteTestAnimator _animator;

    /// <summary>
    ///     The last way held since the sprite came up, which a sprite that stays on its frame is still facing. It starts
    ///     facing down.
    /// </summary>
    private Direction8 _facingDirection = Direction8.Down;

    private Direction8? _heldDirection;

    private int _idleTicks;
    private InputSnapshot _previousSnapshot;
    private SpriteTestWalkOnRun? _walkOnRun;

    /// <summary>Opens the page on the first sprite.</summary>
    /// <param name="gameStateParams">The attract screens' shared services.</param>
    public SpriteTestState(GameStateParams gameStateParams)
    {
        _gameStateParams = gameStateParams;
        _textureSet = gameStateParams.TextureSet;
        _entries = SpriteTestEntries.Create(_textureSet);
        _animator = new SpriteTestAnimator(_entries[0], _random);
        _previousSnapshot = InputSnapshot.Read();
        RestorePalette();

        if (_textureSet.BlitterDraw.GamePalette is { } palette)
            _defineInputsHighlight.Start(palette);
    }

    /// <summary>The place in the list of the sprite showing, counting from 0.</summary>
    internal int Index { get; private set; }

    /// <inheritdoc />
    public void Draw(SpriteBatch spriteBatch, SpriteFont font)
    {
        DrawLargeCentred(spriteBatch, Title, ScreenSize.Width / 2, TitleRow);
        DrawList(spriteBatch);

        var entry = _entries[Index];
        DrawSmallCentred(spriteBatch, entry.Name, PageLayout.ToPortX(SpriteCentreColumn), NameRow, TextPaletteIndex);
        DrawSprite(spriteBatch, entry);
        DrawSmallCentred(spriteBatch, GetDetails(entry), PageLayout.ToPortX(SpriteCentreColumn), DetailsRow, TextPaletteIndex);

        DrawSmallCentred(spriteBatch, SelectLine, ScreenSize.Width / 2, SelectLineRow, TextPaletteIndex);
        DrawSmallCentred(spriteBatch, WayLine, ScreenSize.Width / 2, WayLineRow, TextPaletteIndex);
        DrawSmallCentred(spriteBatch, JoypadLine, ScreenSize.Width / 2, JoypadLineRow, TextPaletteIndex);
        DrawSmallCentred(spriteBatch, IdleLine, ScreenSize.Width / 2, IdleLineRow, TextPaletteIndex);
        DrawSmallCentred(spriteBatch, ExitLine, ScreenSize.Width / 2, ExitRow, TextPaletteIndex);
    }

    /// <summary>Puts the palette index the highlight used back on the game's usual colour when the page is left.</summary>
    public void Close()
    {
        if (_textureSet.BlitterDraw.GamePalette is { } palette)
            DefineInputsHighlight.Stop(palette);
    }

    /// <inheritdoc />
    public void Update(GameTime gameTime, GameStateManager gameStateManager)
    {
        if (_textureSet.BlitterDraw.GamePalette is { } palette)
            _defineInputsHighlight.Update(palette);

        HandleInput(InputSnapshot.Read(), gameStateManager);
    }

    /// <summary>Does what this tick's input asks, and moves the sprite on by one tick.</summary>
    /// <param name="now">This tick's input.</param>
    /// <param name="gameStateManager">The screens, for when the page is closed.</param>
    internal void HandleInput(InputSnapshot now, GameStateManager gameStateManager)
    {
        var presses = new InputPresses(now, _previousSnapshot);
        _previousSnapshot = now;
        if (SpriteTestControls.WasClosePressed(presses))
        {
            gameStateManager.TransitionTo(new DeveloperToolsState(_gameStateParams));
            return;
        }

        CountIdleTick(now);
        var step = SpriteTestControls.GetStep(presses);
        if (step != 0)
            MoveTo(Index + step);

        if (_walkOnRun is null && _idleTicks >= IdleTicksBeforeWalkOn)
            StartWalkOn();

        TickSprite(now);
        TickHunterKillerFlames();
    }

    /// <summary>Counts a tick with nothing touched. Touching anything starts the count again, and ends a walk on.</summary>
    /// <param name="now">This tick's input.</param>
    private void CountIdleTick(InputSnapshot now)
    {
        if (!SpriteTestControls.IsAnyControlTouched(now))
        {
            _idleTicks++;
            return;
        }

        _idleTicks = 0;
        _walkOnRun = null;
    }

    /// <summary>Moves the sprite on by a tick: its walk on, or the way the controls hold it.</summary>
    /// <param name="now">This tick's input.</param>
    private void TickSprite(InputSnapshot now)
    {
        if (_walkOnRun is { } walkOnRun)
        {
            TickWalkOn(walkOnRun);
            return;
        }

        _heldDirection = SpriteTestControls.ReadHeldDirection(now);
        _animator.Tick(_heldDirection);
    }

    /// <summary>Moves to a sprite, wrapping at either end of the list, and starts its animation from the beginning.</summary>
    /// <param name="index">The place in the list.</param>
    private void MoveTo(int index)
    {
        var count = _entries.Count;
        Index = (index % count + count) % count;
        _animator = new SpriteTestAnimator(_entries[Index], _random);
        _facingDirection = Direction8.Down;
        _walkOnRun = null;
    }

    /// <summary>Gets the name of a way, in characters the small font has.</summary>
    private static string GetWayName(Direction8 direction)
    {
        return direction switch
        {
            Direction8.Up => "UP",
            Direction8.UpRight => "UP RIGHT",
            Direction8.Right => "RIGHT",
            Direction8.DownRight => "DOWN RIGHT",
            Direction8.Down => "DOWN",
            Direction8.DownLeft => "DOWN LEFT",
            Direction8.Left => "LEFT",
            _ => "UP LEFT"
        };
    }

    /// <summary>Draws a line in the large font, centred on a column of the screen in port pixels, on a row of the page in arcade pixels.</summary>
    private void DrawLargeCentred(SpriteBatch spriteBatch, string text, int centreColumn, int y)
    {
        var width = ScreenSize.ToPortPixelsFromArcadePixels(_textureSet.ArcadeText.MeasureLargeText(text));
        _textureSet.ArcadeText.DrawLargeFontText(spriteBatch, text, centreColumn - (width / 2), PageLayout.ToPortY(y), TextPaletteIndex);
    }

    /// <summary>
    ///     Draws the part of the list around the cursor: the names in green, the one the cursor is on strobing, with the
    ///     arcade's "->" at its left.
    /// </summary>
    private void DrawList(SpriteBatch spriteBatch)
    {
        var firstShown = Math.Clamp(Index - VisibleListRows / 2, 0, Math.Max(0, _entries.Count - VisibleListRows));
        var lastShown = Math.Min(_entries.Count, firstShown + VisibleListRows);
        for (var index = firstShown; index < lastShown; index++)
        {
            var y = PageLayout.ToPortY(FirstListRow + ((index - firstShown) * ListRowStep));
            var paletteIndex = ListPaletteIndex;
            if (index == Index)
            {
                _textureSet.BlitterDraw.DrawGlyphStatic(spriteBatch, _textureSet.CursorArrowTexture, PageLayout.ToPortX(CursorColumn), y,
                    TextPaletteIndex);
                paletteIndex = DefineInputsHighlight.PaletteIndex;
            }

            _textureSet.ArcadeText.DrawSmallFontText(spriteBatch, _entries[index].Name, PageLayout.ToPortX(NameColumn), y, paletteIndex);
        }
    }

    /// <summary>Draws a line in the small font, centred on a column of the screen in port pixels, on a row of the page in arcade pixels.</summary>
    private void DrawSmallCentred(SpriteBatch spriteBatch, string text, int centreColumn, int y, int paletteIndex)
    {
        var width = ScreenSize.ToPortPixelsFromArcadePixels(_textureSet.ArcadeText.MeasureSmallText(text));
        _textureSet.ArcadeText.DrawSmallFontText(spriteBatch, text, centreColumn - (width / 2), PageLayout.ToPortY(y), paletteIndex);
    }

    /// <summary>
    ///     Draws the sprite showing at its size in the game, in its own draw style: in its place, or where it has got to
    ///     on its walk.
    /// </summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    /// <param name="entry">The sprite showing.</param>
    private void DrawSprite(SpriteBatch spriteBatch, SpriteTestEntry entry)
    {
        var texture = _animator.GetCurrentAnimationFrameTexture();
        var bounds = GetHomeBounds();
        if (_walkOnRun is { } walkOnRun)
            bounds = bounds with { X = walkOnRun.X, Y = bounds.Y - walkOnRun.Rise };

        entry.HunterKillerFlames?.Draw(spriteBatch, new IntVector2(bounds.X, bounds.Y),
            Player.GetWalkSequence(_facingDirection));

        var blitterDraw = _textureSet.BlitterDraw;
        switch (entry.DrawStyle)
        {
            case SpriteTestDrawStyle.Solid:
                blitterDraw.DrawSpriteSolid(spriteBatch, texture, bounds,
                    entry.ShapeColour ?? blitterDraw.GetPaletteIndexColour(entry.ShapePaletteIndex));
                break;

            case SpriteTestDrawStyle.SolidWithBackground:
                blitterDraw.DrawSpriteSolidWithBackground(spriteBatch, texture, bounds,
                    blitterDraw.GetPaletteIndexColour(entry.BackgroundPaletteIndex),
                    blitterDraw.GetPaletteIndexColour(entry.ShapePaletteIndex));
                break;

            default:
                blitterDraw.DrawSprite(spriteBatch, texture, bounds, Color.White);
                break;
        }
    }

    /// <summary>Gets the line under the sprite: the way held, if the sprite can be steered, and the frame showing.</summary>
    /// <param name="entry">The sprite showing.</param>
    private string GetDetails(SpriteTestEntry entry)
    {
        var frame = $"FRAME {_animator.FrameIndex + 1} OF {_animator.FrameCount}";
        if (!entry.IsSteerable)
            return frame;

        var way = "NONE";
        if (_heldDirection is { } held)
            way = GetWayName(held);

        return $"{way}   {frame}";
    }

    /// <summary>Gets the box the sprite showing takes up when it is in its place, at its size in the game.</summary>
    private Rectangle GetHomeBounds()
    {
        var texture = _animator.GetCurrentAnimationFrameTexture();
        var width = ScreenSize.ToPortPixelsFromArcadePixels(texture.Width);
        var height = ScreenSize.ToPortPixelsFromArcadePixels(texture.Height);
        return new Rectangle(PageLayout.ToPortX(SpriteCentreColumn) - (width / 2), PageLayout.ToPortY(SpriteCentreRow) - (height / 2), width,
            height);
    }

    /// <summary>Puts the page's own palette indices back on their usual values.</summary>
    private void RestorePalette()
    {
        if (_textureSet.BlitterDraw.GamePalette is not { } palette)
            return;

        palette.ResetToDefault(OwnedPaletteIndices);
    }

    /// <summary>
    ///     Takes the sprite off the page, to walk on again from beyond the right-hand edge of the screen. A sprite that
    ///     does not walk in the game stays where it is, and is tried again after another wait.
    /// </summary>
    private void StartWalkOn()
    {
        _idleTicks = 0;
        if (_entries[Index].WalkOn is not { } walkOn)
            return;

        _animator = new SpriteTestAnimator(_entries[Index], _random);
        _walkOnRun = new SpriteTestWalkOnRun(walkOn, ScreenSize.Width, _animator);
    }

    /// <summary>
    ///     Turns the hunter killer's flames to the way held, if there is one, and makes them flicker. It does nothing for
    ///     any other sprite.
    /// </summary>
    private void TickHunterKillerFlames()
    {
        if (_heldDirection is { } heldDirection)
            _facingDirection = heldDirection;

        _entries[Index].HunterKillerFlames?.Tick();
    }

    /// <summary>Moves the walk on by one tick: the sprite walks left, and stops when it reaches its place.</summary>
    /// <param name="walkOnRun">The walk.</param>
    private void TickWalkOn(SpriteTestWalkOnRun walkOnRun)
    {
        _heldDirection = Direction8.Left;
        _animator.Tick(_heldDirection);
        walkOnRun.Tick(_animator);
        if (walkOnRun.X > GetHomeBounds().X)
            return;

        // It has arrived. It stands in its place, and the wait for the next walk starts again.
        _walkOnRun = null;
        _idleTicks = 0;
    }
}
