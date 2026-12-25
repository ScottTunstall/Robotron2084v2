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
///     Port only.
/// </summary>
/// <remarks>
///     He runs at the speed he has in the game, with the same walk. The row is selected at once, so he may still be on his
///     way to it. If the selection moves again before he gets there, he runs straight to the new row.
/// </remarks>
internal sealed class PlayerMenuCursor
{
    /// <summary>The walk whose first animation frame shows him standing still: down, as when he appears at the start of a wave.</summary>
    private const WalkSequence StandingWalkSequence = WalkSequence.Down;

    /// <summary>How big he is drawn, in port pixels: as big as in the game.</summary>
    public static readonly Point Size = new(
        ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.PlayerCollisionSize.Width),
        ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.PlayerCollisionSize.Height));

    private readonly ArcadeFrameTimer _walkArcadeFrameTimer = new();
    private int _walkCycleIndex;
    private WalkSequence _walkSequence = StandingWalkSequence;

    /// <summary>Makes the cursor, standing at a row.</summary>
    /// <param name="rowY">The top of the row's words, in port pixels from the top of the screen.</param>
    public PlayerMenuCursor(int rowY)
    {
        Y = rowY;
    }

    /// <summary>Where he is: the top of the words of a row he would be level with, in port pixels from the top of the screen.</summary>
    public int Y { get; private set; }

    /// <summary>Which of player 1's animation frames shows him now, as a place in <see cref="TextureSet.PlayerAnimationFrameTextures" />.</summary>
    public int GetAnimationFrameIndex()
    {
        return Player.GetWalkAnimationFrameIndex(_walkSequence, _walkCycleIndex);
    }

    /// <summary>Runs one tick's way towards a row, or stands still if he is there.</summary>
    /// <param name="rowY">The top of the words of the row that is selected, in port pixels from the top of the screen.</param>
    public void Update(int rowY)
    {
        if (Y == rowY)
        {
            StartWalk(StandingWalkSequence);
            return;
        }

        var walkSequence = rowY > Y ? WalkSequence.Down : WalkSequence.Up;
        if (walkSequence != _walkSequence)
            StartWalk(walkSequence);
        else if (_walkArcadeFrameTimer.Tick(Player.WalkAnimationIntervalArcadeFrames))
            _walkCycleIndex = (_walkCycleIndex + 1) % Player.WalkCycleLength;

        Y += Math.Clamp(rowY - Y, -PlayerTuning.PlayerSpeedY, PlayerTuning.PlayerSpeedY);
    }

    /// <summary>Draws him with his middle level with the middle of a row's words.</summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    /// <param name="textureSet">The texture set, which holds his animation frames.</param>
    /// <param name="x">His left edge, in port pixels from the left of the screen.</param>
    /// <param name="textHeight">How tall the row's words are, in port pixels.</param>
    public void Draw(SpriteBatch spriteBatch, TextureSet textureSet, int x, int textHeight)
    {
        var top = Y + ((textHeight - Size.Y) / 2);
        textureSet.BlitterDraw.DrawSprite(spriteBatch, textureSet.PlayerAnimationFrameTextures[GetAnimationFrameIndex()],
            new Rectangle(new Point(x, top), Size), Color.White);
    }

    /// <summary>Shows the first animation frame of a walk.</summary>
    /// <param name="walkSequence">The walk.</param>
    private void StartWalk(WalkSequence walkSequence)
    {
        _walkSequence = walkSequence;
        _walkCycleIndex = 0;
        _walkArcadeFrameTimer.Restart();
    }
}
