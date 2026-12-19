using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Graphics;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Players;

/// <summary>
///     The stretcher that comes for a dead player when the last life of an EXTENDED game played one player at a time is lost (port only):
///     two players, in the other player's colours, carry it on from the left, empty, pick the dead player up and carry
///     them off to the right.
/// </summary>
public sealed class Stretcher
{
    /// <summary>
    ///     How far from the stretcher's left edge the body on it starts, in arcade pixels. The stretcher picks the dead
    ///     player up when the body on it is over the body on the ground.
    /// </summary>
    internal const int BodyOffsetXArcadePixels = 6;

    /// <summary>How far below the stretcher's top the carriers' feet end, in arcade pixels: the bottom of their feet is on the ground.</summary>
    internal const int FeetBottomArcadePixels = 11;

    /// <summary>How tall the stretcher's sprite is, in arcade pixels.</summary>
    internal const int HeightArcadePixels = 12;

    /// <summary>How wide the stretcher's sprite is, in arcade pixels.</summary>
    internal const int WidthArcadePixels = 24;

    private readonly ArcadeFrameTimer _walkArcadeFrameTimer = new();
    private readonly Texture2D[] _emptyAnimationFrameTextures;
    private readonly Texture2D[] _carryingAnimationFrameTextures;
    private readonly TextureSet _textureSet;
    private int _animationFrameIndex;
    private IntVector2 _position;

    /// <summary>The part of a pixel the stretcher has walked but not yet moved, in sixtieths of a pixel.</summary>
    private int _stepRemainder;

    /// <summary>Puts the empty stretcher just off the left of the screen, its carriers' feet on the ground the dead player lies on.</summary>
    /// <param name="textureSet">The sprites.</param>
    /// <param name="deadPlayerNumber">Which player died: 1 or 2. The carriers are in the other player's colours.</param>
    /// <param name="groundY">How far down the screen the ground is, in port pixels.</param>
    public Stretcher(TextureSet textureSet, int deadPlayerNumber, int groundY)
    {
        _textureSet = textureSet;
        _emptyAnimationFrameTextures = deadPlayerNumber == 2
            ? textureSet.StretcherPlayer2OffAnimationFrameTextures
            : textureSet.StretcherPlayer1OffAnimationFrameTextures;
        _carryingAnimationFrameTextures = deadPlayerNumber == 2
            ? textureSet.StretcherPlayer2OnAnimationFrameTextures
            : textureSet.StretcherPlayer1OnAnimationFrameTextures;
        _position = new IntVector2(-ScreenSize.ToPortPixelsFromArcadePixels(WidthArcadePixels),
            groundY - ScreenSize.ToPortPixelsFromArcadePixels(FeetBottomArcadePixels));
    }

    /// <summary>True once the stretcher has picked the dead player up (<see cref="PickUp" />).</summary>
    public bool IsCarrying { get; private set; }

    /// <summary>Where the stretcher's top-left corner is.</summary>
    public IntVector2 Position => _position;

    /// <summary>
    ///     Runs one <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see>: the stretcher walks to the right
    ///     at <see cref="StretcherTuning.PixelsPerSecond" />, and its carriers' legs change every
    ///     <see cref="StretcherTuning.AnimationIntervalArcadeFrames" /> arcade frames.
    /// </summary>
    public void Update()
    {
        _stepRemainder += StretcherTuning.PixelsPerSecond;
        _position += new IntVector2(_stepRemainder / ArcadeClock.PortTicksPerSecond, 0);
        _stepRemainder %= ArcadeClock.PortTicksPerSecond;
        if (_walkArcadeFrameTimer.Tick(StretcherTuning.AnimationIntervalArcadeFrames))
            _animationFrameIndex = (_animationFrameIndex + 1) % _emptyAnimationFrameTextures.Length;
    }

    /// <summary>Draws the stretcher, empty or carrying the dead player.</summary>
    /// <param name="spriteBatch">What the stretcher is drawn with.</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        var animationFrameTextures = IsCarrying ? _carryingAnimationFrameTextures : _emptyAnimationFrameTextures;
        _textureSet.BlitterDraw.DrawSprite(spriteBatch, animationFrameTextures[_animationFrameIndex], GetBounds(), Color.White);
    }

    /// <summary>Gets where the stretcher's left edge is when the body on it is over a dead player's body.</summary>
    /// <param name="deadPlayer">The dead player.</param>
    public static int GetPickUpX(DeadPlayer deadPlayer)
    {
        return deadPlayer.Position.X - ScreenSize.ToPortPixelsFromArcadePixels(BodyOffsetXArcadePixels);
    }

    /// <summary>The box the stretcher's sprite takes up.</summary>
    public Rectangle GetBounds()
    {
        return new Rectangle(_position.X, _position.Y, ScreenSize.ToPortPixelsFromArcadePixels(WidthArcadePixels),
            ScreenSize.ToPortPixelsFromArcadePixels(HeightArcadePixels));
    }

    /// <summary>The stretcher has reached the dead player: from now on it carries them.</summary>
    /// <param name="pickUpX">Where the stretcher's left edge is when the body on it is over the body on the ground.</param>
    public void PickUp(int pickUpX)
    {
        _position = _position with { X = pickUpX };
        IsCarrying = true;
    }
}
