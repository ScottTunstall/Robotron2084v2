using Robotron2084.Core;
using Robotron2084.Tuning;

namespace Robotron2084.States.Interlude;

/// <summary>Paces the interlude without music: fixed speeds, each phase lasting until its figures have gone.</summary>
internal sealed class FixedSpeedPacingStrategy : IInterludePacingStrategy
{
    private const int FlightPixelsPerSecond = PlayerTuning.PlayerPixelsPerSecond * 2;
    private const int ChasePixelsPerSecond = PlayerTuning.PlayerPixelsPerSecond;

    private int _pixelsPerSecond = FlightPixelsPerSecond;

    /// <summary>What is left over from the last step, which was a whole number of pixels, to add to the next.</summary>
    private int _stepRemainder;

    public void CoverEntryStep(int pixels)
    {
        // A phase ends when its figures leave the screen, so there is no distance to count down.
    }

    public bool HasPhaseEnded(bool haveLeftScreen)
    {
        return haveLeftScreen;
    }

    public void StartChasePhase()
    {
        _pixelsPerSecond = ChasePixelsPerSecond;
    }

    public int TakeStep()
    {
        _stepRemainder += _pixelsPerSecond;
        var step = _stepRemainder / ArcadeClock.PortTicksPerSecond;
        _stepRemainder %= ArcadeClock.PortTicksPerSecond;
        return step;
    }
}
