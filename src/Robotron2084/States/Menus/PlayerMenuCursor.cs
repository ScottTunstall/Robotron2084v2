using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Entities;
using Robotron2084.Entities.Players;
using Robotron2084.Graphics;
using Robotron2084.Tuning;

namespace Robotron2084.States.Menus;

/// <summary>
///     The menu page's cursor: player 1, who runs up or down to the row that is selected, and stands still there facing the front.
///     When the page is left alone he puts his hands on his hips and taps a foot. Port only.
/// </summary>
/// <remarks>
///     He runs at the speed he has in the game, with the same walk. The row is selected at once, so he may still be on his
///     way to it. If the selection moves again before he gets there, he runs straight to the new row.
/// </remarks>
internal sealed class PlayerMenuCursor
{
    /// <summary>How many animation frames the tapping has: the toes up, and the toes down.</summary>
    private const int TappingAnimationFrameCount = 2;

    /// <summary>The walk whose first animation frame shows him standing still: down, as when he appears at the start of a wave.</summary>
    private const WalkSequence StandingWalkSequence = WalkSequence.Down;

    /// <summary>How big he is drawn, in port pixels: as big as in the game.</summary>
    public static readonly Point Size = new(
        ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.PlayerCollisionSize.Width),
        ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.PlayerCollisionSize.Height));

    private readonly ArcadeFrameTimer _tapArcadeFrameTimer = new();
    private readonly ArcadeFrameTimer _walkArcadeFrameTimer = new();
    private int _walkCycleIndex;
    private WalkSequence _walkSequence = StandingWalkSequence;

    /// <summary>Makes the cursor, standing at a row.</summary>
    /// <param name="rowY">The top of the row's words, in port pixels from the top of the screen.</param>
    public PlayerMenuCursor(int rowY)
    {
        Y = rowY;
    }

    /// <summary>True while he stands with his hands on his hips, tapping a foot.</summary>
    public bool IsTapping { get; private set; }

    /// <summary>
    ///     Which animation frame of the tapping shows him now, while he <see cref="IsTapping" />, as a place in
    ///     <see cref="TextureSet.PlayerTappingAnimationFrameTextures" />.
    /// </summary>
    public int TappingAnimationFrameIndex { get; private set; }

    /// <summary>Where he is: the top of the words of a row he would be level with, in port pixels from the top of the screen.</summary>
    public int Y { get; private set; }

    /// <summary>Which of player 1's animation frames shows him now, while he is not tapping his foot, as a place in <see cref="TextureSet.PlayerAnimationFrameTextures" />.</summary>
    public int GetAnimationFrameIndex()
    {
        return Player.GetWalkAnimationFrameIndex(_walkSequence, _walkCycleIndex);
    }

    /// <summary>Runs one tick's way towards a row. If he is there, he stands still, or taps his foot when the page is left alone.</summary>
    /// <param name="rowY">The top of the words of the row that is selected, in port pixels from the top of the screen.</param>
    /// <param name="isLeftAlone">True once the player has not touched the page for long enough that he is tired of waiting.</param>
    public void Update(int rowY, bool isLeftAlone)
    {
        if (Y == rowY && isLeftAlone)
        {
            Tap();
            return;
        }

        IsTapping = false;
        if (Y == rowY)
        {
            StartWalk(StandingWalkSequence);
            return;
        }

        WalkTowards(rowY);
    }

    /// <summary>Draws him with his middle level with the middle of a row's words.</summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    /// <param name="textureSet">The texture set, which holds his animation frames.</param>
    /// <param name="x">His left edge, in port pixels from the left of the screen.</param>
    /// <param name="textHeight">How tall the row's words are, in port pixels.</param>
    public void Draw(SpriteBatch spriteBatch, TextureSet textureSet, int x, int textHeight)
    {
        var top = Y + ((textHeight - Size.Y) / 2);
        var texture = IsTapping
            ? textureSet.PlayerTappingAnimationFrameTextures[TappingAnimationFrameIndex]
            : textureSet.PlayerAnimationFrameTextures[GetAnimationFrameIndex()];
        textureSet.BlitterDraw.DrawSprite(spriteBatch, texture, new Rectangle(new Point(x, top), Size), Color.White);
    }

    /// <summary>Takes a tick's walk up or down towards a row, without going past it.</summary>
    /// <param name="rowY">How far down the row is, in port pixels.</param>
    private void WalkTowards(int rowY)
    {
        var walkSequence = rowY > Y ? WalkSequence.Down : WalkSequence.Up;
        if (walkSequence != _walkSequence)
            StartWalk(walkSequence);
        else if (_walkArcadeFrameTimer.TickInClockUnits(Player.WalkAnimationIntervalTicks * ArcadeClock.UnitsPerPortTick))
            _walkCycleIndex = (_walkCycleIndex + 1) % Player.WalkCycleLength;

        Y += Math.Clamp(rowY - Y, -PlayerTuning.PlayerStepPixels, PlayerTuning.PlayerStepPixels);
    }

    /// <summary>Shows the first animation frame of a walk.</summary>
    /// <param name="walkSequence">The walk.</param>
    private void StartWalk(WalkSequence walkSequence)
    {
        _walkSequence = walkSequence;
        _walkCycleIndex = 0;
        _walkArcadeFrameTimer.Restart();
    }

    /// <summary>Runs one tick of tapping his foot. It starts with the toes up.</summary>
    private void Tap()
    {
        if (!IsTapping)
        {
            IsTapping = true;
            TappingAnimationFrameIndex = 0;
            StartWalk(StandingWalkSequence);
            _tapArcadeFrameTimer.Restart();
            return;
        }

        if (_tapArcadeFrameTimer.Tick(PlayerTuning.TapIntervalArcadeFrames))
            TappingAnimationFrameIndex = (TappingAnimationFrameIndex + 1) % TappingAnimationFrameCount;
    }
}
