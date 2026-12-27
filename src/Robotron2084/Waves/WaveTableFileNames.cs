using System.Collections.Immutable;

namespace Robotron2084.Waves;

/// <summary>The names of the wave tables' files, in the game's <c>Content/Waves</c> folder.</summary>
public static class WaveTableFileNames
{
    /// <summary>The waves of a one-player or two-player alternate CLASSIC game.</summary>
    public const string Classic = "ClassicWaveTable.json";

    /// <summary>The waves of a one-player or two-player alternate EXTENDED game.</summary>
    public const string Extended = "ExtendedWaveTable.json";

    /// <summary>The waves of a two-player simultaneous CLASSIC game.</summary>
    public const string TwoPlayerSimultaneousClassic = "TwoPlayerSimultaneousClassicWaveTable.json";

    /// <summary>The waves of a two-player simultaneous EXTENDED game.</summary>
    public const string TwoPlayerSimultaneousExtended = "TwoPlayerSimultaneousExtendedWaveTable.json";

    /// <summary>All four names.</summary>
    public static readonly ImmutableArray<string> All = [Classic, Extended, TwoPlayerSimultaneousClassic, TwoPlayerSimultaneousExtended];
}
