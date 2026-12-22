using Robotron2084.Core;

namespace Robotron2084.Session.RobotSpeech;

/// <summary>
///     How long it is since a player last did something useful, and since they were last called a chicken for doing nothing. Port only.
/// </summary>
/// <remarks>Killing a robot, destroying an electrode and rescuing a family member are useful. With two players on the field, either may do it.</remarks>
/// <param name="random">Picks how long it is until the next taunt.</param>
internal sealed class PlayerIdleTimer(Random random)
{
    /// <summary>How long a player can do nothing useful before the robots call them a chicken, in seconds.</summary>
    public const int IdleSeconds = 10;

    /// <summary>The shortest time from calling a player a chicken for doing nothing to doing it again, in seconds.</summary>
    public const int ShortestSecondsBetweenTaunts = 30;

    /// <summary>The longest time that is picked from calling a player a chicken for doing nothing to doing it again, in seconds.</summary>
    public const int LongestSecondsBetweenTaunts = 40;

    private int _idleTicks;

    /// <summary>Ticks left before the player can be called a chicken again; 0 when they can.</summary>
    private int _ticksUntilNextTaunt;

    /// <summary>Counts one <see cref="ArcadeClock.PortTicksPerSecond">tick</see> in which the player could have done something.</summary>
    public void Tick()
    {
        _idleTicks++;
        if (_ticksUntilNextTaunt > 0)
            _ticksUntilNextTaunt--;
    }

    /// <summary>
    ///     Records that the player has just been called a chicken, and picks at random how long it is until it can be done again: from
    ///     <see cref="ShortestSecondsBetweenTaunts" /> to <see cref="LongestSecondsBetweenTaunts" /> seconds.
    /// </summary>
    public void RecordTaunt()
    {
        const int shortestTicks = ShortestSecondsBetweenTaunts * ArcadeClock.PortTicksPerSecond;
        const int longestTicks = LongestSecondsBetweenTaunts * ArcadeClock.PortTicksPerSecond;
        _ticksUntilNextTaunt = random.Next(shortestTicks, longestTicks + 1);
    }

    /// <summary>Starts the count of doing nothing useful again. The time until the next taunt carries on.</summary>
    public void Restart()
    {
        _idleTicks = 0;
    }

    /// <summary>
    ///     Says whether the player has done nothing useful for <see cref="IdleSeconds" /> seconds, and the time picked after the last
    ///     taunt (<see cref="RecordTaunt" />) is over.
    /// </summary>
    public bool IsTauntDue()
    {
        return _ticksUntilNextTaunt == 0 && _idleTicks >= IdleSeconds * ArcadeClock.PortTicksPerSecond;
    }
}
