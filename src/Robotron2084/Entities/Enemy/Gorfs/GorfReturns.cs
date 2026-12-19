using Robotron2084.Playfield.Spawning;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Enemy.Gorfs;

/// <summary>The Gorfs that are to come back to drop the grunts a Gorf that was shot did not drop. Port only (notes §152).</summary>
internal sealed class GorfReturns
{
    private readonly MidWaveSpawner _midWaveSpawner;
    private readonly List<GorfReturn> _waiting = [];

    /// <summary>Starts with no Gorf waiting to come back.</summary>
    /// <param name="midWaveSpawner">What puts a Gorf on the playfield when its time is up.</param>
    public GorfReturns(MidWaveSpawner midWaveSpawner)
    {
        _midWaveSpawner = midWaveSpawner;
    }

    /// <summary>Counts down to each Gorf that is to come back, and puts it on the playfield when its time is up.</summary>
    public void Update()
    {
        foreach (var gorfReturn in _waiting)
            gorfReturn.Tick();

        var due = _waiting.Where(gorfReturn => gorfReturn.IsDue()).ToList();
        _waiting.RemoveAll(gorfReturn => gorfReturn.IsDue());
        foreach (var gorfReturn in due)
            _midWaveSpawner.SpawnReturningGorf(gorfReturn.GruntsOwed, gorfReturn.DropIntervalSteps);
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
}
