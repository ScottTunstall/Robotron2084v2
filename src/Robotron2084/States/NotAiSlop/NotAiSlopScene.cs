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
///     a line whose colour cycles, and puts it in its place. Below is a flashing prompt,
///     and at the bottom of the screen a notice in small letters.
/// </summary>
/// <remarks>Port only.</remarks>
internal sealed class NotAiSlopScene
{
    /// <summary>The line above, which the heart follows. The space at its end is the gap before the heart.</summary>
    public const string HeartLineText = "THIS GAME WAS MADE WITH LOVE ";

    /// <summary>The line the brain finishes, without the letter it brings.</summary>
    public const string LineWithoutLetter = "SAY NO TO AI SLO";

    /// <summary>The letter the brain brings.</summary>
    public const string Letter = "P";

    /// <summary>The words in small letters at the bottom of the screen.</summary>
    public const string Notice = "THIS SCREEN WILL NOT SHOW AGAIN.";

    /// <summary>The words that ask for a key.</summary>
    public const string Prompt = "PRESS ANY KEY";

    /// <summary>How tall the large font's letters are, in arcade pixels.</summary>
    private const int LetterHeightArcadePixels = 6;

    /// <summary>How many lines down from the line with the heart the prompt is. The line above it is empty.</summary>
    private const int PromptLineIndex = 3;

    /// <summary>How big the brain is, in port pixels.</summary>
    private static readonly Point BrainSize = new(
        ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.BrainCollisionSize.Width),
        ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.BrainCollisionSize.Height));

    /// <summary>The top of the line with the heart, in port pixels. All the large lines together are in the middle of the screen.</summary>
    private static readonly int HeartLineY = (ScreenSize.Height - ScreenSize.ToPortPixelsFromArcadePixels(
        (PromptLineIndex * NotAiSlopTuning.LineStepArcadePixels) + LetterHeightArcadePixels)) / 2;

    /// <summary>The top of the line the brain finishes, in port pixels.</summary>
    private static readonly int LetterLineY =
        HeartLineY + ScreenSize.ToPortPixelsFromArcadePixels(NotAiSlopTuning.LineStepArcadePixels);

    /// <summary>The top of the notice, in port pixels. It is above the rows that full screen cuts off.</summary>
    private static readonly int NoticeY = ScreenSize.Height - ScreenSize.ToPortPixelsFromArcadePixels(
        HudLayout.EmptyEdgeRows + NotAiSlopTuning.NoticeHeightAboveEmptyRowsArcadePixels);

    /// <summary>The top of the prompt, in port pixels.</summary>
    private static readonly int PromptLineY =
        HeartLineY + ScreenSize.ToPortPixelsFromArcadePixels(PromptLineIndex * NotAiSlopTuning.LineStepArcadePixels);

    private readonly ArcadeFrameTimer _beatArcadeFrameTimer = new();
    private readonly ArcadeFrameTimer _loweringArcadeFrameTimer = new();
    private readonly ArcadeFrameTimer _promptArcadeFrameTimer = new();
    private readonly NotAiSlopTextSizes _textSizes;

    /// <summary>Where the brain's top-left corner is, in port pixels.</summary>
    private IntVector2 _brainPosition;

    /// <summary>How far the letter still has to be lowered, in arcade pixels.</summary>
    private int _loweringLeftArcadePixels = NotAiSlopTuning.LetterLoweringArcadePixels;

    /// <summary>Where the brain is in its walking pattern.</summary>
    private int _walkCycleIndex;

    /// <summary>Which walk the brain is showing.</summary>
    private WalkSequence _walkSequence = WalkSequence.Left;

    /// <summary>Sets the scene: the lines in the middle of the screen, and the brain just off its right-hand edge.</summary>
    /// <param name="textSizes">How wide the lines are, and where things go along them.</param>
    public NotAiSlopScene(NotAiSlopTextSizes textSizes)
    {
        _textSizes = textSizes;
        HeartLinePosition = new IntVector2((ScreenSize.Width - textSizes.HeartLineWidth) / 2, HeartLineY);
        HeartPosition = HeartLinePosition + new IntVector2(textSizes.HeartOffset, 0);
        LetterLinePosition = new IntVector2((ScreenSize.Width - textSizes.LetterLineWidth) / 2, LetterLineY);
        LetterRestingPosition = LetterLinePosition + new IntVector2(textSizes.LetterOffset, 0);
        NoticePosition = new IntVector2((ScreenSize.Width - textSizes.NoticeWidth) / 2, NoticeY);
        PromptPosition = new IntVector2((ScreenSize.Width - textSizes.PromptWidth) / 2, PromptLineY);

        var brainY = LetterLineY - ScreenSize.ToPortPixelsFromArcadePixels(
            NotAiSlopTuning.CarriedLetterDropArcadePixels + NotAiSlopTuning.LetterLoweringArcadePixels);
        var carriedLetterLeft = ScreenSize.ToPortPixelsFromArcadePixels(NotAiSlopTuning.CarriedLetterLeftArcadePixels);
        _brainPosition = new IntVector2(ScreenSize.Width + carriedLetterLeft, brainY);
    }

    /// <summary>The box the brain takes up on the screen.</summary>
    public Rectangle BrainBounds => new(_brainPosition.X, _brainPosition.Y, BrainSize.X, BrainSize.Y);

    /// <summary>Whether the prompt is showing now. It flashes on and off.</summary>
    public bool IsPromptVisible { get; private set; } = true;

    /// <summary>Where the line with the heart is: its top-left corner.</summary>
    public IntVector2 HeartLinePosition { get; }

    /// <summary>Where the heart is: its top-left corner.</summary>
    public IntVector2 HeartPosition { get; }

    /// <summary>Where the line the brain finishes is: its top-left corner.</summary>
    public IntVector2 LetterLinePosition { get; }

    /// <summary>Where the letter the brain brings belongs: its top-left corner.</summary>
    public IntVector2 LetterRestingPosition { get; }

    /// <summary>Where the notice is: its top-left corner.</summary>
    public IntVector2 NoticePosition { get; }

    /// <summary>What is happening now.</summary>
    public NotAiSlopPhase Phase { get; private set; } = NotAiSlopPhase.CarryingLetter;

    /// <summary>Where the prompt is: its top-left corner.</summary>
    public IntVector2 PromptPosition { get; }

    /// <summary>Draws the brain.</summary>
    /// <param name="spriteBatch">What the brain is drawn with.</param>
    /// <param name="textureSet">The sprites.</param>
    public void DrawBrain(SpriteBatch spriteBatch, TextureSet textureSet)
    {
        textureSet.BlitterDraw.DrawSprite(spriteBatch, textureSet.BrainAnimationFrameTextures[GetBrainAnimationFrameIndex()],
            BrainBounds, Color.White);
    }

    /// <summary>
    ///     Draws the lines, with the heart, and the letter wherever the brain has got it to. Each line has a black backing,
    ///     so that nothing drawn before it shows between its letters.
    /// </summary>
    /// <param name="spriteBatch">What the text is drawn with.</param>
    /// <param name="textureSet">The heart and the letters.</param>
    public void DrawText(SpriteBatch spriteBatch, TextureSet textureSet)
    {
        DrawHeartLine(spriteBatch, textureSet);
        DrawLetterLine(spriteBatch, textureSet);
        DrawPrompt(spriteBatch, textureSet);
        DrawNotice(spriteBatch, textureSet);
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

    /// <summary>Moves the scene on by one <see cref="ArcadeClock.PortTicksPerSecond">tick</see>.</summary>
    public void Update()
    {
        if (_promptArcadeFrameTimer.Tick(NotAiSlopTuning.PromptFlashIntervalArcadeFrames))
            IsPromptVisible = !IsPromptVisible;

        switch (Phase)
        {
            case NotAiSlopPhase.CarryingLetter:
                UpdateCarryingLetter();
                break;
            case NotAiSlopPhase.PuttingLetterDown:
                UpdatePuttingLetterDown();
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

    /// <summary>Draws the notice in small letters.</summary>
    private void DrawNotice(SpriteBatch spriteBatch, TextureSet textureSet)
    {
        textureSet.ArcadeText.DrawTextBacking(spriteBatch, NoticePosition.X, NoticePosition.X + _textSizes.NoticeWidth,
            NoticePosition.Y, false);
        textureSet.ArcadeText.DrawSmallFontText(spriteBatch, Notice, NoticePosition.X, NoticePosition.Y,
            NotAiSlopTuning.NoticePaletteIndex);
    }

    /// <summary>Draws the prompt, when it is showing. Its backing is always there, so that the snow behind it does not come and go.</summary>
    private void DrawPrompt(SpriteBatch spriteBatch, TextureSet textureSet)
    {
        textureSet.ArcadeText.DrawTextBacking(spriteBatch, PromptPosition.X, PromptPosition.X + _textSizes.PromptWidth,
            PromptPosition.Y, true);
        if (IsPromptVisible)
            textureSet.ArcadeText.DrawLargeFontText(spriteBatch, Prompt, PromptPosition.X, PromptPosition.Y,
                NotAiSlopTuning.WhiteTextPaletteIndex);
    }
}
