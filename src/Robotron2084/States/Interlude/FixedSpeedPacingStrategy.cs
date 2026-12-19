using Robotron2084.Tuning;

namespace Robotron2084.States.Interlude;

/// <summary>Paces the interlude without music: fixed speeds, each phase lasting until its figures have gone.</summary>
internal sealed class FixedSpeedPacingStrategy : IInterludePacingStrategy
{
    private const int FlightSpeed = PlayerTuning.PlayerSpeedX * 2;
    private const int ChaseSpeed = PlayerTuning.PlayerSpeedX;

    private int _speed = FlightSpeed;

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
        _speed = ChaseSpeed;
    }

    public int TakeStep()
    {
        return _speed;
    }
}
