using System.Collections.Immutable;

namespace Robotron2084.LevelEditor;

/// <summary>Everything on the screen in a wave table at one moment, mistakes and all. It never changes.</summary>
public sealed class WaveTableContent
{
    private WaveTableContent(ImmutableArray<ImmutableArray<string>> waveTexts, string repeatedCountText)
    {
        WaveTexts = waveTexts;
        RepeatedCountText = repeatedCountText;
    }

    /// <summary>The values of each wave, wave 1 first, in the order of <see cref="WaveRowViewModel.Cells" />.</summary>
    public ImmutableArray<ImmutableArray<string>> WaveTexts { get; }

    /// <summary>How many waves repeat, as it has been typed.</summary>
    public string RepeatedCountText { get; }

    /// <summary>Notes what is on the screen for the first time.</summary>
    /// <param name="rows">The waves, wave 1 first.</param>
    /// <param name="repeatedCountText">How many waves repeat, as it has been typed.</param>
    public static WaveTableContent Create(ImmutableArray<WaveRowViewModel> rows, string repeatedCountText)
    {
        return new WaveTableContent([.. rows.Select(row => row.GetTexts())], repeatedCountText);
    }

    /// <summary>Notes what is on the screen now. It shares the waves that are still the same, so that thousands of changes can be kept.</summary>
    /// <param name="rows">The same waves as before, which may have changed.</param>
    /// <param name="repeatedCountText">How many waves repeat, as it has been typed.</param>
    public WaveTableContent CreateNext(ImmutableArray<WaveRowViewModel> rows, string repeatedCountText)
    {
        return new WaveTableContent([.. rows.Select((row, i) => GetSharedTexts(WaveTexts[i], row.GetTexts()))], repeatedCountText);
    }

    /// <summary>Says whether everything is the same as in another.</summary>
    /// <param name="other">The other.</param>
    public bool IsSameAs(WaveTableContent other)
    {
        return RepeatedCountText == other.RepeatedCountText && HasSameWavesAs(other);
    }

    /// <summary>Says whether the waves are the same as in another, however many of them repeat.</summary>
    /// <param name="other">The other.</param>
    public bool HasSameWavesAs(WaveTableContent other)
    {
        return WaveTexts.Length == other.WaveTexts.Length && WaveTexts.Zip(other.WaveTexts).All(pair => AreSame(pair.First, pair.Second));
    }

    private static ImmutableArray<string> GetSharedTexts(ImmutableArray<string> textsBefore, ImmutableArray<string> texts)
    {
        return AreSame(textsBefore, texts) ? textsBefore : texts;
    }

    /// <summary>Compares two waves. It is quick for a wave that is shared, which most of them are.</summary>
    private static bool AreSame(ImmutableArray<string> texts, ImmutableArray<string> otherTexts)
    {
        return texts == otherTexts || texts.SequenceEqual(otherTexts);
    }
}
