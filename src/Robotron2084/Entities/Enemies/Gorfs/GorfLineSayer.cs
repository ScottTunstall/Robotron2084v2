using Robotron2084.Audio;
using Robotron2084.Audio.Models;

namespace Robotron2084.Entities.Enemies.Gorfs;

/// <summary>Says the Gorfs' lines, on the speech voice that nothing on the sound board can cut off (port only, notes §153).</summary>
internal sealed class GorfLineSayer
{
    private Action<GorfLine> _sayLine = static gorfLine => Speech.SayGorf(gorfLine);

    /// <summary>Says a line.</summary>
    /// <param name="gorfLine">The line.</param>
    public void Say(GorfLine gorfLine)
    {
        _sayLine(gorfLine);
    }

    /// <summary>Changes what says the lines, so that a test can hear them without a speech voice (test hook).</summary>
    /// <param name="sayLine">What to call with each line.</param>
    internal void SetSayLine(Action<GorfLine> sayLine)
    {
        _sayLine = sayLine;
    }
}
