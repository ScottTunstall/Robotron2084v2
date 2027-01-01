using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Enemies.Quarks;
using Robotron2084.Entities.Enemies.Spheroids;
using Robotron2084.Entities.Extensions;
using Robotron2084.Graphics;
using Robotron2084.Playfield;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.ScoreBursts;

/// <summary>The flashing shape and floating score number that appear for a moment when you kill a spheroid or a quark.</summary>
/// <seealso cref="Spheroid" />
/// <seealso cref="Quark" />
/// <remarks>
///     It has no <see cref="Robotron2084.Core.ArcadeFrameTimer">beat</see>. <see cref="_stepArcadeFrameTimer" /> says when it is time for the next step.
///     <list type="bullet">
///         <item>
///             Original source: <c>RRC11.ASM</c>, routine <c>CIRKIL</c>/<c>CIRKP</c> (spheroid) and
///             <c>RRTK4.ASM</c>, routine <c>SQKIL</c>/<c>CIRKV</c> (quark)
///         </item>
///         <item>Disassembly: <c>asm/robomame.asm</c> at <c>$131E</c> (<c>DRAW_SPHEROID_POINTS_VALUE</c>)</item>
///     </list>
/// </remarks>
public sealed class ScoreBurst : IEntity
{
    /// <summary>The place of the first animation frame the burst shows.</summary>
    internal const int FirstBurstAnimationFrameIndex = 2;

    private readonly Texture2D[] _animationFrameTextures;
    private readonly Rectangle _bounds;

    // Where the points are drawn: a little to the right of the dead enemy and below it.

    private readonly Texture2D _pointsTexture;

    /// <summary>Whether the points are shown after the burst. They are not when nobody scored for the kill.</summary>
    private readonly bool _showsPoints;

    private readonly ArcadeFrameTimer _stepArcadeFrameTimer = new();
    private readonly TextureSet _textureSet;
    private int _animationFrameIndex = FirstBurstAnimationFrameIndex;
    private int _burstStepsRemaining;

    /// <summary>Makes one burst. <see cref="CreateForQuark" /> and <see cref="CreateForSpheroid" /> both use it.</summary>
    /// <param name="display">The sprites the burst is drawn from and the palette indices it is drawn in.</param>
    /// <param name="count">How many steps the burst takes, counting the one that ends it.</param>
    /// <param name="bounds">The box the enemy took up when it died.</param>
    /// <param name="showsPoints">Whether the points are shown after the burst.</param>
    private ScoreBurst(ScoreBurstDisplayParams display, int count, Rectangle bounds, bool showsPoints)
    {
        _showsPoints = showsPoints;
        _textureSet = display.TextureSet;
        _animationFrameTextures = display.AnimationFrameTextures;
        _pointsTexture = display.PointsTexture;
        BurstPaletteIndex = display.BurstPaletteIndex;
        PointsPaletteIndex = display.PointsPaletteIndex;
        _bounds = bounds;

        // The first burst animation frame is already showing, so there is one step fewer left to take.
        _burstStepsRemaining = count - 1;
        PointsBounds = new Rectangle(
            bounds.X + ScreenSize.ToPortPixelsFromArcadePixels(ScoreBurstTuning.PointsOffsetXArcadePixels),
            bounds.Y + ScreenSize.ToPortPixelsFromArcadePixels(ScoreBurstTuning.PointsOffsetYArcadePixels),
            bounds.Width,
            bounds.Height);
    }

    /// <summary>Alive while the burst, and then the points, are shown. Dead after that.</summary>
    public EntityLifeState LifeState { get; private set; } = EntityLifeState.Alive;

    /// <summary>Where the dead enemy's top-left corner was. The burst is drawn there, at the enemy's size.</summary>
    public IntVector2 Position => new(_bounds.X, _bounds.Y);

    /// <summary>
    ///     Which animation frame the burst is showing. It only means something until the points are shown (see
    ///     <see cref="IsVisible" />).
    /// </summary>
    internal int AnimationFrameIndex => _animationFrameIndex;

    /// <summary>The palette index the burst is drawn in. Its colour keeps changing, so the burst shimmers.</summary>
    internal int BurstPaletteIndex { get; }

    /// <summary>True once the burst shape is over and the number is showing. (The burst shape itself is on screen before that.)</summary>
    internal bool IsVisible { get; private set; }

    /// <summary>Where the points are drawn: a little to the right of the dead enemy and below it.</summary>
    internal Rectangle PointsBounds { get; }

    /// <summary>The palette index the points are drawn in.</summary>
    internal int PointsPaletteIndex { get; }

    /// <summary>How many more steps the points are shown for.</summary>
    internal int PointsStepsRemaining { get; private set; }

    /// <summary>
    ///     Runs one <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see>. On each step the burst shows
    ///     its next animation frame; when it is over the score number is shown, and then the whole thing is gone.
    /// </summary>
    /// <param name="gameTime">Not used. The burst counts <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">ticks</see>.</param>
    /// <param name="playField">Not used.</param>
    public void Update(GameTime gameTime, PlayField playField)
    {
        if (!this.IsAlive())
            return;

        if (!_stepArcadeFrameTimer.Tick(ScoreBurstTuning.StepIntervalArcadeFrames))
            return;

        if (!IsVisible)
        {
            TakeBurstStep();
            return;
        }

        if (--PointsStepsRemaining <= 0)
            LifeState = EntityLifeState.Dead;
    }

    /// <summary>Draws the burst as a shape filled with one colour. Once the burst is over, it draws the points the same way.</summary>
    /// <param name="spriteBatch">What the burst is drawn with.</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        if (!this.IsAlive())
            return;

        if (IsVisible)
        {
            _textureSet.BlitterDraw.DrawSpriteSolid(spriteBatch, _pointsTexture, PointsBounds,
                _textureSet.BlitterDraw.GetPaletteIndexColour(PointsPaletteIndex));
            return;
        }

        if (_animationFrameIndex < _animationFrameTextures.Length)
            _textureSet.BlitterDraw.DrawSpriteSolid(spriteBatch, _animationFrameTextures[_animationFrameIndex], _bounds,
                _textureSet.BlitterDraw.GetPaletteIndexColour(BurstPaletteIndex));
    }

    /// <summary>Makes the burst that a killed quark leaves. The burst and the points are drawn in the same palette index.</summary>
    /// <param name="textureSet">The shared texture set.</param>
    /// <param name="bounds">Where the quark was drawn when it died.</param>
    /// <param name="showsPoints">Whether the points are shown after the burst. False when nobody scored for the kill.</param>
    public static ScoreBurst CreateForQuark(TextureSet textureSet, Rectangle bounds, bool showsPoints = true)
    {
        return new ScoreBurst(
            new ScoreBurstDisplayParams(
                textureSet,
                textureSet.QuarkAnimationFrameTextures,
                textureSet.RescueBonusAnimationFrameTextures[0],
                ScoreBurstTuning.QuarkBurstPaletteIndex,
                ScoreBurstTuning.QuarkPointsPaletteIndex),
            ScoreBurstTuning.QuarkCount,
            bounds,
            showsPoints);
    }

    /// <summary>
    ///     Makes the burst that a killed spheroid leaves. The burst is drawn in one palette index and the points in
    ///     another.
    /// </summary>
    /// <param name="textureSet">The shared texture set.</param>
    /// <param name="bounds">Where the spheroid was drawn when it died.</param>
    /// <param name="showsPoints">Whether the points are shown after the burst. False when nobody scored for the kill.</param>
    public static ScoreBurst CreateForSpheroid(TextureSet textureSet, Rectangle bounds, bool showsPoints = true)
    {
        return new ScoreBurst(
            new ScoreBurstDisplayParams(
                textureSet,
                textureSet.SpheroidAnimationFrameTextures,
                textureSet.RescueBonusAnimationFrameTextures[0],
                ScoreBurstTuning.SpheroidBurstPaletteIndex,
                ScoreBurstTuning.SpheroidPointsPaletteIndex),
            ScoreBurstTuning.SpheroidCount,
            bounds,
            showsPoints);
    }

    /// <summary>The box the dead enemy took up, which is also the box the burst is drawn in.</summary>
    public Rectangle GetBounds()
    {
        return _bounds;
    }

    /// <summary>Shows the burst's next animation frame. When its steps run out, the burst goes and the points, if there are any, are shown in its place.</summary>
    private void TakeBurstStep()
    {
        if (--_burstStepsRemaining > 0)
        {
            _animationFrameIndex++;
            return;
        }

        if (!_showsPoints)
        {
            LifeState = EntityLifeState.Dead;
            return;
        }

        IsVisible = true;
        PointsStepsRemaining = ScoreBurstTuning.PointsSteps;
    }
}
