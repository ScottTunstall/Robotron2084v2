using System.Collections.Immutable;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Graphics;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Enemies.HunterKillers;

/// <summary>The flames under a hunter killer's engines, which hold it up. They are only for show: they cannot hurt anyone.</summary>
/// <remarks>
///     A robot kills a player who touches the sprite it is showing (<see cref="IAnimationFrameSource" />). The flames are
///     sprites of their own and never part of that one, so a player can walk through them.
/// </remarks>
public sealed class HunterKillerFlames
{
    /// <summary>How many animation frames each engine's flame is ahead of the one before it, so that they do not flicker together.</summary>
    private const int AnimationFramesBetweenEngines = 2;

    /// <summary>How big a flame's sprite is, in arcade pixels.</summary>
    private static readonly IntVector2 FlameSizeArcadePixels = new(6, 10);

    /// <summary>Where the flames start when both engines can be seen, from the front or from behind.</summary>
    private static readonly ImmutableArray<IntVector2> BothEngineOffsetsArcadePixels = [new(2, 26), new(34, 26)];

    /// <summary>Where the flame starts when it flies left. Only the nearer engine can be seen from the side.</summary>
    private static readonly ImmutableArray<IntVector2> LeftEngineOffsetsArcadePixels = [new(14, 27)];

    /// <summary>Where the flame starts when it flies right.</summary>
    private static readonly ImmutableArray<IntVector2> RightEngineOffsetsArcadePixels = [new(22, 27)];

    private readonly ArcadeFrameTimer _animationArcadeFrameTimer = new();
    private readonly TextureSet _textureSet;

    /// <summary>Lights the flames.</summary>
    /// <param name="textureSet">The textures the flames are drawn from.</param>
    public HunterKillerFlames(TextureSet textureSet)
    {
        _textureSet = textureSet;
    }

    /// <summary>Which animation frame the first engine's flame is showing, counting from 0.</summary>
    internal int AnimationFrameIndex { get; private set; }

    /// <summary>Makes the flames flicker. Call it once each <see cref="ArcadeClock.PortTicksPerSecond">tick</see>.</summary>
    public void Tick()
    {
        if (_animationArcadeFrameTimer.Tick(HunterKillerTuning.FlameAnimationIntervalArcadeFrames))
            AnimationFrameIndex = GetAnimationFrameIndexAfter(1);
    }

    /// <summary>Draws the flames. Draw them before the hunter killer, so that they come out from behind its engines.</summary>
    /// <param name="spriteBatch">What the flames are drawn with.</param>
    /// <param name="hunterKillerPosition">Where the hunter killer's top-left corner is, in port pixels.</param>
    /// <param name="walkSequence">Which of its sprites the hunter killer is showing.</param>
    public void Draw(SpriteBatch spriteBatch, IntVector2 hunterKillerPosition, WalkSequence walkSequence)
    {
        var flameBounds = GetFlameBounds(hunterKillerPosition, walkSequence);
        for (var engine = 0; engine < flameBounds.Length; engine++)
        {
            var animationFrameIndex = GetAnimationFrameIndexAfter(engine * AnimationFramesBetweenEngines);
            var flameTexture = _textureSet.HunterKillerFlameAnimationFrameTextures[animationFrameIndex];
            _textureSet.BlitterDraw.DrawSprite(spriteBatch, flameTexture, flameBounds[engine], Color.White);
        }
    }

    /// <summary>Gets the box each flame is drawn in, one for each engine that can be seen.</summary>
    /// <param name="hunterKillerPosition">Where the hunter killer's top-left corner is, in port pixels.</param>
    /// <param name="walkSequence">Which of its sprites the hunter killer is showing.</param>
    internal static ImmutableArray<Rectangle> GetFlameBounds(IntVector2 hunterKillerPosition, WalkSequence walkSequence)
    {
        var width = ScreenSize.ToPortPixelsFromArcadePixels(FlameSizeArcadePixels.X);
        var height = ScreenSize.ToPortPixelsFromArcadePixels(FlameSizeArcadePixels.Y);
        return
        [
            .. GetEngineOffsetsArcadePixels(walkSequence).Select(offset => new Rectangle(
                hunterKillerPosition.X + ScreenSize.ToPortPixelsFromArcadePixels(offset.X),
                hunterKillerPosition.Y + ScreenSize.ToPortPixelsFromArcadePixels(offset.Y),
                width,
                height))
        ];
    }

    /// <summary>Gets where each flame's top-left corner is from the sprite's own, in arcade pixels.</summary>
    /// <param name="walkSequence">Which of its sprites the hunter killer is showing.</param>
    private static ImmutableArray<IntVector2> GetEngineOffsetsArcadePixels(WalkSequence walkSequence)
    {
        return walkSequence switch
        {
            WalkSequence.Left => LeftEngineOffsetsArcadePixels,
            WalkSequence.Right => RightEngineOffsetsArcadePixels,
            _ => BothEngineOffsetsArcadePixels
        };
    }

    /// <summary>Gets the animation frame that comes a number of frames after the one showing, going round to the first again.</summary>
    /// <param name="animationFrames">How many frames on.</param>
    private int GetAnimationFrameIndexAfter(int animationFrames)
    {
        return (AnimationFrameIndex + animationFrames) % _textureSet.HunterKillerFlameAnimationFrameTextures.Length;
    }
}
