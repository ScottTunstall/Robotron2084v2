using Microsoft.Xna.Framework;
using Robotron2084.Core;

namespace Robotron2084.Tuning;

/// <summary>How the message at the start of a bonus wave looks. Port only. The wave tables say which waves have it.</summary>
public static class BonusWaveMessageTuning
{
    /// <summary>What the message says.</summary>
    public const string Text = "BONUS WAVE";

    /// <summary>How many <see cref="ArcadeClock.PortTicksPerSecond">port ticks</see> the message takes to fade away: five seconds.</summary>
    public const int FadeTicks = 5 * ArcadeClock.PortTicksPerSecond;

    /// <summary>
    ///     How many arcade pixels below the middle of the playfield the middle of the message is. It is just clear of the players
    ///     where they start.
    /// </summary>
    public const int RowsBelowMiddle = 14;

    /// <summary>The colour of the message before it starts to fade.</summary>
    public static readonly Color Colour = Color.White;
}
