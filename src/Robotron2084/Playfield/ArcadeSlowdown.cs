using Robotron2084.Core;

namespace Robotron2084.Playfield;

/// <summary>
///     Slows the robots down when there is a lot on the playfield, as happens in the arcade. The player is never slowed
///     down.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             Disassembly: the main loop at <c>$D196</c> gives every robot its turn, and waits for the next redraw of the
///             screen (<c>$D19B</c>). When the turns take longer than one redraw, the next turns start late.
///         </item>
///         <item>
///             The player is moved by the interrupt instead (<c>$DC72</c>), on every redraw, however late the main loop is.
///         </item>
///         <item>
///             The times are not in the arcade's source. They were measured on the arcade program, and are a little long, so
///             that the robots are never faster than the arcade's (notes §176).
///         </item>
///     </list>
/// </remarks>
internal sealed class ArcadeSlowdown
{
    /// <summary>How much time there is in one tick, which is one redraw of the arcade's screen. Every time in this class is in this unit.</summary>
    private const int TimePerTick = 10_000;

    /// <summary>How long a pass of the arcade's main loop takes with nothing on the playfield.</summary>
    private const int EmptyPassTime = 9_400;

    private const int BrainTime = 50;
    private const int DrifterTime = 110;
    private const int ExplosionTime = 650;
    private const int FamilyMemberTime = 40;
    private const int GruntStepTime = 150;
    private const int HulkTime = 70;
    private const int ProgOrCruiseMissileTime = 50;
    private const int TankTime = 160;

    private readonly PlayfieldEntities _playfieldEntities;

    /// <summary>The time that has gone by and has not been used by the robots yet.</summary>
    private int _timeGathered;

    /// <summary>Makes the slowdown for one wave.</summary>
    /// <param name="playfieldEntities">Everything on the playfield but the players.</param>
    public ArcadeSlowdown(PlayfieldEntities playfieldEntities)
    {
        ArgumentNullException.ThrowIfNull(playfieldEntities);

        _playfieldEntities = playfieldEntities;
    }

    /// <summary>True when the robots, their shots and the family miss this <see cref="ArcadeClock.PortTicksPerSecond">tick</see>.</summary>
    public bool IsRobotsTickMissed { get; private set; }

    /// <summary>Counts one <see cref="ArcadeClock.PortTicksPerSecond">tick</see>, and works out whether the robots miss it.</summary>
    public void Update()
    {
        _timeGathered += TimePerTick;
        var robotsTickTime = GetRobotsTickTime();
        IsRobotsTickMissed = _timeGathered < robotsTickTime;
        if (!IsRobotsTickMissed)
            _timeGathered -= robotsTickTime;
    }

    /// <summary>
    ///     Gets how long the arcade takes over as much as the robots do in one tick. It is never less than a tick, so the
    ///     robots never go faster than <see cref="ArcadeClock.ArcadeFramesPerSecond" /> makes them.
    /// </summary>
    private int GetRobotsTickTime()
    {
        var robotsTickTime = GetPassTime() * ArcadeClock.UnitsPerPortTick / ArcadeClock.UnitsPerArcadeFrame;
        return Math.Max(TimePerTick, robotsTickTime);
    }

    /// <summary>Gets how long one pass of the arcade's main loop takes with what is on the playfield now.</summary>
    private int GetPassTime()
    {
        return EmptyPassTime + GetWalkersTime() + GetDriftersTime() + (_playfieldEntities.Explosions.Count * ExplosionTime);
    }

    private int GetWalkersTime()
    {
        var progsAndCruiseMissiles = _playfieldEntities.Progs.Count + _playfieldEntities.CruiseMissiles.Count;
        return _playfieldEntities.Grunts.GetAverageStepTime(GruntStepTime) +
               (_playfieldEntities.Hulks.Count * HulkTime) +
               (_playfieldEntities.Tanks.Count * TankTime) +
               (_playfieldEntities.Brains.Count * BrainTime) +
               (progsAndCruiseMissiles * ProgOrCruiseMissileTime) +
               (_playfieldEntities.FamilyList.Count * FamilyMemberTime);
    }

    /// <summary>Gets the time taken by the things that drift, which the arcade keeps on one list (<c>$9817</c>).</summary>
    private int GetDriftersTime()
    {
        var drifters = _playfieldEntities.Spheroids.Count + _playfieldEntities.Enforcers.Count + _playfieldEntities.Quarks.Count +
                       _playfieldEntities.Sparks.Count + _playfieldEntities.TankShells.Count;
        return drifters * DrifterTime;
    }
}
