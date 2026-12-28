using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Enemies.Brains;
using Robotron2084.Graphics;
using Robotron2084.States.NotAiSlop.Models;
using Robotron2084.Tuning;

namespace Robotron2084.States.NotAiSlop;

/// <summary>
///     The action of the NOT AI SLOP screen: under a line of white text with a red heart, a brain brings the last letter of
///     a line whose colour cycles, and puts it in its place.
/// </summary>
/// <remarks>Port only.</remarks>
internal sealed class NotAiSlopScene
{
    /// <summary>The line above, which the heart follows. The space at its end is the gap before the heart.</summary>
    public const string HeartLineText = "MADE WITH LOVE ";

    /// <summary>The line the brain finishes, without the letter it brings.</summary>
    public const string LineWithoutLetter = "NOT AI SLO";

    /// <summary>The letter the brain brings.</summary>
    public const string Letter = "P";

    /// <summary>How tall the large font's letters are, in arcade pixels.</summary>
    private const int LetterHeightArcadePixels = 6;

    /// <summary>How big the brain is, in port pixels.</summary>
    private static readonly Point BrainSize = new(
        ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.BrainCollisionSize.Width),
        ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.BrainCollisionSize.Height));

    /// <summary>The top of the line with the heart, in port pixels. The two lines together are in the middle of the screen.</summary>
    private static readonly int HeartLineY = (ScreenSize.Height - ScreenSize.ToPortPixelsFromArcadePixels(
        NotAiSlopTuning.LineStepArcadePixels + LetterHeightArcadePixels)) / 2;

    /// <summary>The top of the line the brain finishes, in port pixels.</summary>
    private static readonly int LetterLineY =
        HeartLineY + ScreenSize.ToPortPixelsFromArcadePixels(NotAiSlopTuning.LineStepArcadePixels);

    private readonly ArcadeFrameTimer _beatArcadeFrameTimer = new();
    private readonly ArcadeFrameTimer _loweringArcadeFrameTimer = new();
    private readonly NotAiSlopTextSizes _textSizes;

    /// <summary>Where the brain's top-left corner is, in port pixels.</summary>
    private IntVector2 _brainPosition;

    /// <summary>How far the letter still has to be lowered, in arcade pixels.</summary>
    private int _loweringLeftArcadePixels = NotAiSlopTuning.LetterLoweringArcadePixels;

    /// <summary>How long the brain has stood still at the end, in ticks.</summary>
    private int _standingStillTicks;

    /// <summary>Where the brain is in its walking pattern.</summary>
    private int _walkCycleIndex;

    /// <summary>Which walk the brain is showing.</summary>
    private WalkSequence _walkSequence = WalkSequence.Left;

    /// <summary>Sets the scene: the two lines in the middle of the screen, and the brain just off its right-hand edge.</summary>
    /// <param name="textSizes">How wide the lines are, and where the heart and the letter go in them.</param>
    public NotAiSlopScene(NotAiSlopTextSizes textSizes)
    {
        _textSizes = textSizes;
        HeartLinePosition = new IntVector2((ScreenSize.Width - textSizes.HeartLineWidth) / 2, HeartLineY);
        HeartPosition = HeartLinePosition + new IntVector2(textSizes.HeartOffset, 0);
        LetterLinePosition = new IntVector2((ScreenSize.Width - textSizes.LetterLineWidth) / 2, LetterLineY);
        LetterRestingPosition = LetterLinePosition + new IntVector2(textSizes.LetterOffset, 0);

        var brainY = LetterLineY - ScreenSize.ToPortPixelsFromArcadePixels(
            NotAiSlopTuning.CarriedLetterDropArcadePixels + NotAiSlopTuning.LetterLoweringArcadePixels);
        var carriedLetterLeft = ScreenSize.ToPortPixelsFromArcadePixels(NotAiSlopTuning.CarriedLetterLeftArcadePixels);
        _brainPosition = new IntVector2(ScreenSize.Width + carriedLetterLeft, brainY);
    }

    /// <summary>The box the brain takes up on the screen.</summary>
    public Rectangle BrainBounds => new(_brainPosition.X, _brainPosition.Y, BrainSize.X, BrainSize.Y);

    /// <summary>Where the line with the heart is: its top-left corner.</summary>
    public IntVector2 HeartLinePosition { get; }

    /// <summary>Where the heart is: its top-left corner.</summary>
    public IntVector2 HeartPosition { get; }

    /// <summary>Where the line the brain finishes is: its top-left corner.</summary>
    public IntVector2 LetterLinePosition { get; }

    /// <summary>Where the letter the brain brings belongs: its top-left corner.</summary>
    public IntVector2 LetterRestingPosition { get; }

    /// <summary>What is happening now.</summary>
    public NotAiSlopPhase Phase { get; private set; } = NotAiSlopPhase.CarryingLetter;

    /// <summary>Draws the brain.</summary>
    /// <param name="spriteBatch">What the brain is drawn with.</param>
    /// <param name="textureSet">The sprites.</param>
    public void DrawBrain(SpriteBatch spriteBatch, TextureSet textureSet)
    {
        textureSet.BlitterDraw.DrawSprite(spriteBatch, textureSet.BrainAnimationFrameTextures[GetBrainAnimationFrameIndex()],
            BrainBounds, Color.White);
    }

    /// <summary>
    ///     Draws the two lines, with the heart, and the letter wherever the brain has got it to. Each line has a black backing,
    ///     so that nothing drawn before it shows between its letters.
    /// </summary>
    /// <param name="spriteBatch">What the text is drawn with.</param>
    /// <param name="textureSet">The heart and the letters.</param>
    public void DrawText(SpriteBatch spriteBatch, TextureSet textureSet)
    {
        DrawHeartLine(spriteBatch, textureSet);
        DrawLetterLine(spriteBatch, textureSet);
    }

    /// <summary>Gets which of the brain's animation frames is showing, counting from 0.</summary>
    public int GetBrainAnimationFrameIndex()
    {
        return Brain.GetWalkAnimationFrameIndex(_walkSequence, _walkCycleIndex);
    }

    /// <summary>Gets where the letter the brain brings is now: its top-left corner.</summary>
    public IntVector2 GetLetterPosition()
    {
        var x = _brainPosition.X - ScreenSize.ToPortPixelsFromArcadePixels(NotAiSlopTuning.CarriedLetterLeftArcadePixels);
        var y = LetterLineY - ScreenSize.ToPortPixelsFromArcadePixels(_loweringLeftArcadePixels);
        return new IntVector2(x, y);
    }

    /// <summary>Says whether the brain has stood still for long enough at the end.</summary>
    public bool IsOver()
    {
        return _standingStillTicks >= NotAiSlopTuning.StandingStillSeconds * ArcadeClock.PortTicksPerSecond;
    }

    /// <summary>Moves the scene on by one <see cref="ArcadeClock.PortTicksPerSecond">tick</see>.</summary>
    public void Update()
    {
        switch (Phase)
        {
            case NotAiSlopPhase.CarryingLetter:
                UpdateCarryingLetter();
                break;
            case NotAiSlopPhase.PuttingLetterDown:
                UpdatePuttingLetterDown();
                break;
            case NotAiSlopPhase.StandingStill:
                _standingStillTicks++;
                break;
        }
    }

    /// <summary>Walks the brain a step to the left when it is time to, until its letter is over the end of the line.</summary>
    private void UpdateCarryingLetter()
    {
        if (!_beatArcadeFrameTimer.Tick(NotAiSlopTuning.BrainBeatIntervalArcadeFrames))
            return;

        var pixelsToGo = GetLetterPosition().X - LetterRestingPosition.X;
        var stepPixels = ScreenSize.ToPortPixelsFromColumns(NotAiSlopTuning.BrainStepColumns);
        _brainPosition += new IntVector2(-Math.Min(stepPixels, pixelsToGo), 0);
        _walkCycleIndex = (_walkCycleIndex + 1) % Brain.WalkCycleLength;
        if (pixelsToGo > stepPixels)
            return;

        _walkCycleIndex = 0;
        Phase = NotAiSlopPhase.PuttingLetterDown;
    }

    /// <summary>Lowers the letter a little when it is time to. Once it is down, the brain turns to face the player.</summary>
    private void UpdatePuttingLetterDown()
    {
        if (!_loweringArcadeFrameTimer.Tick(NotAiSlopTuning.LoweringIntervalArcadeFrames))
            return;

        _loweringLeftArcadePixels--;
        if (_loweringLeftArcadePixels > 0)
            return;

        _walkSequence = WalkSequence.Down;
        Phase = NotAiSlopPhase.StandingStill;
    }

    /// <summary>Draws the white line and its heart.</summary>
    private void DrawHeartLine(SpriteBatch spriteBatch, TextureSet textureSet)
    {
        textureSet.ArcadeText.DrawTextBacking(spriteBatch, HeartLinePosition.X, HeartLinePosition.X + _textSizes.HeartLineWidth,
            HeartLinePosition.Y, true);
        textureSet.ArcadeText.DrawLargeFontText(spriteBatch, HeartLineText, HeartLinePosition.X, HeartLinePosition.Y,
            NotAiSlopTuning.WhiteTextPaletteIndex);

        var heartTexture = textureSet.HeartTexture;
        var heartBounds = new Rectangle(HeartPosition.X, HeartPosition.Y,
            ScreenSize.ToPortPixelsFromArcadePixels(heartTexture.Width), ScreenSize.ToPortPixelsFromArcadePixels(heartTexture.Height));
        textureSet.BlitterDraw.DrawSprite(spriteBatch, heartTexture, heartBounds, Color.White);
    }

    /// <summary>Draws the line the brain finishes, and its last letter wherever it is, in the same changing colour.</summary>
    private void DrawLetterLine(SpriteBatch spriteBatch, TextureSet textureSet)
    {
        // The backing goes under the letter only once it is in its place, so it never hides a part of the brain's hand.
        var backingWidth = _textSizes.LetterOffset;
        if (Phase == NotAiSlopPhase.StandingStill)
            backingWidth = _textSizes.LetterLineWidth;

        textureSet.ArcadeText.DrawTextBacking(spriteBatch, LetterLinePosition.X, LetterLinePosition.X + backingWidth,
            LetterLinePosition.Y, true);

        var letterPosition = GetLetterPosition();
        textureSet.ArcadeText.DrawLargeFontText(spriteBatch, LineWithoutLetter, LetterLinePosition.X, LetterLinePosition.Y,
            NotAiSlopTuning.CyclingTextPaletteIndex);
        textureSet.ArcadeText.DrawLargeFontText(spriteBatch, Letter, letterPosition.X, letterPosition.Y,
            NotAiSlopTuning.CyclingTextPaletteIndex);
    }
}
