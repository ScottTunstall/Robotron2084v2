namespace Robotron2084.States.NotAiSlop.Models;

/// <summary>How wide the NOT AI SLOP screen's two lines are, and where things are along them, all in port pixels.</summary>
/// <param name="HeartOffset">How far the heart is from the start of its line.</param>
/// <param name="HeartLineWidth">How wide the line with the heart is, with the heart.</param>
/// <param name="LetterOffset">How far the letter the brain brings is from the start of its line.</param>
/// <param name="LetterLineWidth">How wide the line the brain finishes is, with the letter and no blank after it.</param>
internal readonly record struct NotAiSlopTextSizes(int HeartOffset, int HeartLineWidth, int LetterOffset, int LetterLineWidth);
