using Robotron2084.Core;

namespace Robotron2084.States.Interlude;

/// <summary>
///     Paces the interlude to its music: the track's length is shared between the two phases in proportion to how far
///     each travels, so that the last figure leaves as the music ends.
/// </summary>
internal sealed class MusicPacingStrategy : IInterludePacingStrategy
{
    private readonly int _chaseDistance;
    private readonly int _chaseTicks;
    private int _phaseDistance;
    private int _phaseTicks;
    private int _ticksElapsed;
    private int _travelled;

    /// <summary>Creates the pacing strategy for an interlude.</summary>
    /// <param name="musicDuration">How long the track lasts.</param>
    /// <param name="flightDistance">How far the family's flight travels, in port pixels.</param>
    /// <param name="chaseDistance">How far the brain chase travels, in port pixels.</param>
    public MusicPacingStrategy(TimeSpan musicDuration, int flightDistance, int chaseDistance)
    {
        var musicTicks = Math.Max(2,
            (int)Math.Round(musicDuration.TotalSeconds * ArcadeClock.PortTicksPerSecond,
                MidpointRounding.AwayFromZero));
        var totalDistance = flightDistance + chaseDistance;

        _phaseDistance = flightDistance;
        _phaseTicks = Math.Clamp((int)Math.Round(musicTicks * (double)flightDistance / totalDistance), 1,
            musicTicks - 1);
        _chaseDistance = chaseDistance;
        _chaseTicks = musicTicks - _phaseTicks;
    }

    public void CoverEntryStep(int pixels)
    {
        _phaseDistance -= pixels;
    }

    public bool HasPhaseEnded(bool haveLeftScreen)
    {
        return _ticksElapsed >= _phaseTicks;
    }

    public void StartChasePhase()
    {
        _phaseDistance = _chaseDistance;
        _phaseTicks = _chaseTicks;
        _ticksElapsed = 0;
        _travelled = 0;
    }

    public int TakeStep()
    {
        _ticksElapsed++;
        var travelled = _ticksElapsed == _phaseTicks
            ? _phaseDistance
            : (int)((long)_phaseDistance * _ticksElapsed / _phaseTicks);
        var step = travelled - _travelled;
        _travelled = travelled;
        return step;
    }
}
