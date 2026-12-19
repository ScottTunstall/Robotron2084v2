namespace Robotron2084.Playfield.LastLifeLost.Models;

/// <summary>The steps of <see cref="LastLifeLostSequence" />, in the order they come.</summary>
public enum LastLifeLostPhase
{
    /// <summary>The dead player lies where they fell, and the robots and the family stand still, looking at them.</summary>
    LyingStill,

    /// <summary>The robots and the family run off the screen.</summary>
    RunningOff,

    /// <summary>The wall has gone, and the empty stretcher walks on from the left to the dead player.</summary>
    StretcherComing,

    /// <summary>The stretcher has picked the dead player up and carries them off to the right.</summary>
    StretcherGoing,

    /// <summary>The stretcher is off the screen: the sequence is over.</summary>
    Over
}
