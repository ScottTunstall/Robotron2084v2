namespace Robotron2084.Tuning;

/// <summary>How the NOT AI SLOP screen looks, and how long each part of it takes. Port only: the arcade has no such screen.</summary>
public static class NotAiSlopTuning
{
    /// <summary>
    ///     How long it is from one of the brain's steps to the next, in
    ///     <see cref="Robotron2084.Core.ArcadeClock.ArcadeFramesPerSecond">fiftieths of a second</see>.
    /// </summary>
    public const int BrainBeatIntervalArcadeFrames = 4;

    /// <summary>How far the brain walks with each step, in columns.</summary>
    public const int BrainStepColumns = 1;

    /// <summary>How far to the left of the brain's own left edge the letter in its hand starts, in arcade pixels.</summary>
    public const int CarriedLetterLeftArcadePixels = 3;

    /// <summary>How far below the top of the brain the letter in its hand starts, in arcade pixels.</summary>
    public const int CarriedLetterDropArcadePixels = 6;

    /// <summary>The palette index of the line the brain finishes. Its colour goes through the rainbow all the time.</summary>
    public const int CyclingTextPaletteIndex = 13;

    /// <summary>How far the brain lowers the letter to put it in its place, in arcade pixels.</summary>
    public const int LetterLoweringArcadePixels = 4;

    /// <summary>How far it is from the top of one line of text to the top of the next, in arcade pixels. The brain's head fits between them.</summary>
    public const int LineStepArcadePixels = 22;

    /// <summary>
    ///     How long the brain takes to lower the letter by one arcade pixel, in
    ///     <see cref="Robotron2084.Core.ArcadeClock.ArcadeFramesPerSecond">fiftieths of a second</see>.
    /// </summary>
    public const int LoweringIntervalArcadeFrames = 6;

    /// <summary>How far the top of the notice is above the empty rows at the bottom of the screen, in arcade pixels.</summary>
    public const int NoticeHeightAboveEmptyRowsArcadePixels = 14;

    /// <summary>The palette index of the notice: yellow, which stands out from the white and grey snow.</summary>
    public const int NoticePaletteIndex = 5;

    /// <summary>
    ///     How long the prompt is shown for, and then hidden for, in each flash, in
    ///     <see cref="Robotron2084.Core.ArcadeClock.ArcadeFramesPerSecond">fiftieths of a second</see>.
    /// </summary>
    public const int PromptFlashIntervalArcadeFrames = 20;

    /// <summary>The palette index of the rest of the text: white.</summary>
    public const int WhiteTextPaletteIndex = 9;
}
