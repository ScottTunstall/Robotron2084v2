using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Enemies.HunterKillers;
using Robotron2084.Entities.Extensions;
using Robotron2084.Events;
using Robotron2084.Events.Models;
using Robotron2084.Graphics;
using Robotron2084.Playfield;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Missiles.HunterKillerLasers;

/// <summary>A white laser fired by a hunter killer. It flies straight, at any angle, until it reaches a wall.</summary>
/// <seealso cref="HunterKiller" />
/// <remarks>
///     It is the port's own (notes §175). It has no sprite, because it can lie at any angle: it is drawn as a line of arcade
///     pixels, and its box is round the tip.
///     <para>
///         Announces <see cref="GameEventKind.EnemyKilled" /> (for a <see cref="EnemyKind.HunterKillerLaser" />) to the
///         <see cref="IGameEvents" /> it is given, when it is killed. It announces nothing when it reaches a wall.
///     </para>
/// </remarks>
public sealed class HunterKillerLaser : IEntity, IRemovable
{
    /// <summary>The laser's colour: the brightest white the arcade has.</summary>
    internal static readonly Color Colour = RobotronColour.CreateFromByte(0xFF);

    /// <summary>How big one arcade pixel is, in port pixels.</summary>
    private static readonly int PixelSize = ScreenSize.ToPortPixelsFromArcadePixels(1);

    /// <summary>How wide and tall the box round the tip is, in port pixels.</summary>
    private static readonly int Size = ScreenSize.ToPortPixelsFromArcadePixels(HunterKillerTuning.LaserTipArcadePixels);

    private readonly BlitterDraw _blitterDraw;
    private readonly IGameEvents _gameEvents;

    /// <summary>Times the laser's moves.</summary>
    private readonly ArcadeFrameTimer _moveArcadeFrameTimer = ArcadeFrameTimer.CreateDue(ArcadeClock.MoveIntervalArcadeFrames);

    /// <summary>How far it goes on each move, sideways and up or down, in 256ths of a pixel. It never changes.</summary>
    private readonly IntVector2 _velocitySubpixels;

    /// <summary>The top-left corner of its box, in 256ths of a pixel.</summary>
    private IntVector2 _positionSubpixels;

    /// <summary>Makes a laser and aims it. It is aimed only this once.</summary>
    /// <param name="entityParams">What it shares with the rest of the game: what it is drawn with, and where it announces what happens to it.</param>
    /// <param name="muzzle">Where the middle of its tip starts.</param>
    /// <param name="aim">The place it is fired at. It flies on past it.</param>
    public HunterKillerLaser(EntityParams entityParams, IntVector2 muzzle, IntVector2 aim)
    {
        ArgumentNullException.ThrowIfNull(entityParams);

        _blitterDraw = entityParams.TextureSet.BlitterDraw;
        _gameEvents = entityParams.GameEvents;
        _positionSubpixels = (muzzle - new IntVector2(Size / 2, Size / 2)) * ScreenSize.SubpixelsPerPixel;
        _velocitySubpixels = GetVelocitySubpixels(aim - muzzle);
    }

    /// <summary>Alive until it is shot, or it reaches a wall. Then it is Dead at once.</summary>
    public EntityLifeState LifeState { get; private set; } = EntityLifeState.Alive;

    /// <summary>Where the top-left corner of the box round its tip is.</summary>
    public IntVector2 Position => ToPixels(_positionSubpixels);

    /// <summary>Runs one <see cref="ArcadeClock.PortTicksPerSecond">tick</see>. The laser moves when it is time to, and is gone when it reaches a wall.</summary>
    /// <param name="gameTime">Not used. The laser counts <see cref="ArcadeClock.PortTicksPerSecond">ticks</see>.</param>
    /// <param name="playField">The playfield, whose walls stop the laser.</param>
    public void Update(GameTime gameTime, PlayField playField)
    {
        if (!this.IsAlive() || !_moveArcadeFrameTimer.Tick(ArcadeClock.MoveIntervalArcadeFrames))
            return;

        _positionSubpixels += _velocitySubpixels;
        if (!playField.GetPlayfieldBounds().Contains(GetBounds()))
            LifeState = EntityLifeState.Dead;
    }

    /// <summary>Draws the laser as a line of arcade pixels, from its tip back the way it came.</summary>
    /// <param name="spriteBatch">What the laser is drawn with.</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        if (!this.IsAlive())
            return;

        for (var segment = 0; segment < HunterKillerTuning.LaserLengthSegments; segment++)
        {
            var segmentSubpixels = GetSegmentSubpixels(segment);
            var position = ToPixels(segmentSubpixels);
            _blitterDraw.DrawSolidRectangle(spriteBatch, new Rectangle(ToWholeArcadePixel(position.X), ToWholeArcadePixel(position.Y), Size, Size), Colour);
        }
    }

    /// <summary>The box round the laser's tip.</summary>
    public Rectangle GetBounds()
    {
        var position = Position;
        return new Rectangle(position.X, position.Y, Size, Size);
    }

    /// <summary>Kills the laser at once.</summary>
    public void Kill()
    {
        if (!this.IsAlive())
            return;

        LifeState = EntityLifeState.Dead;
        _gameEvents.Raise(new GameEvent(GameEventKind.EnemyKilled, Position, EnemyKind.HunterKillerLaser));
    }

    /// <summary>Works out how far a laser goes on each move. It is always the same distance, whatever the angle.</summary>
    /// <param name="gap">The way to the place it is fired at. With no gap at all, it goes straight down.</param>
    /// <returns>The move, sideways and up or down, in 256ths of a pixel.</returns>
    internal static IntVector2 GetVelocitySubpixels(IntVector2 gap)
    {
        const int speedSubpixels = HunterKillerTuning.LaserSpeedPixels * ScreenSize.SubpixelsPerPixel;
        if (gap == IntVector2.Zero)
            return new IntVector2(0, speedSubpixels);

        var distance = Math.Sqrt(((double)gap.X * gap.X) + ((double)gap.Y * gap.Y));
        return new IntVector2((int)Math.Round(gap.X * speedSubpixels / distance), (int)Math.Round(gap.Y * speedSubpixels / distance));
    }

    /// <summary>Gets where one of the squares the laser is drawn as goes, in 256ths of a pixel.</summary>
    /// <param name="segment">Which square, counting back from 0 at the tip.</param>
    private IntVector2 GetSegmentSubpixels(int segment)
    {
        return _positionSubpixels - new IntVector2(
            _velocitySubpixels.X * segment / HunterKillerTuning.LaserSegmentsPerMove,
            _velocitySubpixels.Y * segment / HunterKillerTuning.LaserSegmentsPerMove);
    }

    /// <summary>Turns a place in 256ths of a pixel into whole pixels.</summary>
    /// <param name="subpixels">The place, in 256ths of a pixel.</param>
    private static IntVector2 ToPixels(IntVector2 subpixels)
    {
        return new IntVector2(subpixels.X >> ScreenSize.SubpixelBits, subpixels.Y >> ScreenSize.SubpixelBits);
    }

    /// <summary>Moves a place back to the start of the arcade pixel it is in, so that the line is made of whole arcade pixels.</summary>
    /// <param name="portPixels">The place, in port pixels.</param>
    private static int ToWholeArcadePixel(int portPixels)
    {
        return portPixels - (portPixels % PixelSize);
    }
}
