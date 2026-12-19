using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Graphics;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Players;

/// <summary>
///     A player lying dead where they fell, with three flies going round over their head, when the last life of an
///     EXTENDED game played one player at a time is lost (port only). The stretcher picks them up (<see cref="Stretcher" />).
/// </summary>
public sealed class DeadPlayer
{
    /// <summary>How tall the dead player's sprite is, in arcade pixels: the body, a gap, and the flies above.</summary>
    internal const int HeightArcadePixels = 9;

    /// <summary>How wide the dead player's sprite is, in arcade pixels.</summary>
    internal const int WidthArcadePixels = 12;

    private readonly ArcadeFrameTimer _fliesArcadeFrameTimer = new();
    private readonly Texture2D[] _animationFrameTextures;
    private readonly TextureSet _textureSet;
    private int _animationFrameIndex;

    /// <summary>Lays a dead player where a player fell.</summary>
    /// <param name="textureSet">The sprites.</param>
    /// <param name="playerNumber">Which player died: 1 or 2.</param>
    /// <param name="playerBounds">The box the player took up when they died.</param>
    public DeadPlayer(TextureSet textureSet, int playerNumber, Rectangle playerBounds)
    {
        _textureSet = textureSet;
        _animationFrameTextures = playerNumber == 2
            ? textureSet.Player2DeadAnimationFrameTextures
            : textureSet.PlayerDeadAnimationFrameTextures;
        Position = GetPosition(playerBounds);
    }

    /// <summary>True until the stretcher picks the dead player up (<see cref="PickUp" />). Only then is it no longer drawn.</summary>
    public bool IsLyingThere { get; private set; } = true;

    /// <summary>Where the dead player's top-left corner is.</summary>
    public IntVector2 Position { get; }

    /// <summary>
    ///     Runs one <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see>: the flies go a step further
    ///     round every <see cref="DeadPlayerTuning.FliesStepIntervalArcadeFrames" /> arcade frames.
    /// </summary>
    public void Update()
    {
        if (_fliesArcadeFrameTimer.Tick(DeadPlayerTuning.FliesStepIntervalArcadeFrames))
            _animationFrameIndex = (_animationFrameIndex + 1) % _animationFrameTextures.Length;
    }

    /// <summary>Draws the dead player and the flies, unless the stretcher has picked them up.</summary>
    /// <param name="spriteBatch">What the dead player is drawn with.</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        if (!IsLyingThere)
            return;

        _textureSet.BlitterDraw.DrawSprite(spriteBatch, _animationFrameTextures[_animationFrameIndex], GetBounds(), Color.White);
    }

    /// <summary>The box the dead player's sprite takes up.</summary>
    public Rectangle GetBounds()
    {
        return new Rectangle(Position.X, Position.Y, ScreenSize.ToPortPixelsFromArcadePixels(WidthArcadePixels),
            ScreenSize.ToPortPixelsFromArcadePixels(HeightArcadePixels));
    }

    /// <summary>The stretcher has picked the dead player up: they are no longer lying there, and are not drawn.</summary>
    public void PickUp()
    {
        IsLyingThere = false;
    }

    /// <summary>
    ///     Works out where the dead player lies: on the ground where the player stood, which is the bottom of the player's
    ///     box, and in the middle of it from side to side.
    /// </summary>
    /// <param name="playerBounds">The box the player took up when they died.</param>
    private static IntVector2 GetPosition(Rectangle playerBounds)
    {
        var width = ScreenSize.ToPortPixelsFromArcadePixels(WidthArcadePixels);
        var height = ScreenSize.ToPortPixelsFromArcadePixels(HeightArcadePixels);
        return new IntVector2(playerBounds.Center.X - (width / 2), playerBounds.Bottom - height);
    }
}
