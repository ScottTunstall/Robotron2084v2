namespace Robotron2084.States.NotAiSlop.Models;

/// <summary>How wide the NOT AI SLOP screen's lines are, and where things are along them, all in port pixels.</summary>
/// <param name="HeartOffset">How far the heart is from the start of its line.</param>
/// <param name="HeartLineWidth">How wide the line with the heart is, with the heart.</param>
/// <param name="LetterOffset">How far the letter the brain brings is from the start of its line.</param>
/// <param name="LetterLineWidth">How wide the line the brain finishes is, with the letter and no blank after it.</param>
/// <param name="PromptWidth">How wide the prompt is, with no blank after it.</param>
/// <param name="NoticeWidth">How wide the notice in small letters is.</param>
internal readonly record struct NotAiSlopTextSizes(
    int HeartOffset,
    int HeartLineWidth,
    int LetterOffset,
    int LetterLineWidth,
    int PromptWidth,
    int NoticeWidth);
