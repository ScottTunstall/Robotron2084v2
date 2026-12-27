using Robotron2084.Playfield;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Enemies.Gorfs;

/// <summary>The Gorfs that are to come back to drop the grunts a Gorf that was shot did not drop. Port only (notes §152).</summary>
internal sealed class GorfReturns
{
    private readonly GorfList _gorfs;
    private readonly PlayField _playField;
    private readonly List<GorfReturn> _waiting = [];

    /// <summary>Starts with no Gorf waiting to come back.</summary>
    /// <param name="playField">The playfield.</param>
    /// <param name="gorfs">The Gorfs on the playfield, which the ones that come back are added to.</param>
    public GorfReturns(PlayField playField, GorfList gorfs)
    {
        _playField = playField;
        _gorfs = gorfs;
    }

    /// <summary>Counts down to each Gorf that is to come back, and puts it on the playfield when its time is up.</summary>
    public void Update()
    {
        // Nearly always nothing is waiting, and then nothing is made.
        if (_waiting.Count == 0)
            return;

        foreach (var gorfReturn in _waiting)
            gorfReturn.Tick();

        var due = _waiting.Where(gorfReturn => gorfReturn.IsDue()).ToList();
        _waiting.RemoveAll(gorfReturn => gorfReturn.IsDue());
        foreach (var gorfReturn in due)
            BringBack(gorfReturn);
    }

    /// <summary>Says whether a Gorf is still to come back.</summary>
    public bool IsAnyWaiting()
    {
        return _waiting.Count > 0;
    }

    /// <summary>A Gorf was shot with grunts still to drop: a new one comes on a little later to drop them.</summary>
    /// <param name="gruntsOwed">How many grunts the new Gorf drops.</param>
    /// <param name="dropIntervalSteps">How many steps there are between its drops.</param>
    public void Schedule(int gruntsOwed, int dropIntervalSteps)
    {
        _waiting.Add(new GorfReturn(gruntsOwed, dropIntervalSteps, GorfTuning.ReturnDelayTicks));
    }

    /// <summary>A Gorf comes on to drop the grunts a Gorf that was shot did not drop.</summary>
    /// <param name="gorfReturn">What it has to drop.</param>
    private void BringBack(GorfReturn gorfReturn)
    {
        _gorfs.Add(new Gorf(_playField.EntityParams, new GorfPlayfieldParams(_playField.GetPlayfieldBounds()),
            new GorfDropParams(_playField.WaveParams.MaxEnforcersPerSpheroidX2, gorfReturn.GruntsOwed, gorfReturn.DropIntervalSteps)));
    }
}
