namespace Robotron2084.Entities.Enemies.Progs;

/// <summary>Puts the progs that brains make out of people on the playfield.</summary>
internal sealed class ProgSpawner
{
    private readonly EntityParams _entityParams;
    private readonly ProgList _progs;

    /// <summary>Makes a spawner for one playfield.</summary>
    /// <param name="entityParams">What every entity on the playfield shares.</param>
    /// <param name="progs">The progs on the playfield, which new ones are added to.</param>
    public ProgSpawner(EntityParams entityParams, ProgList progs)
    {
        _entityParams = entityParams;
        _progs = progs;
    }

    /// <summary>
    ///     A brain has finished reprogramming a family member or, in a two-player simultaneous game, a player (port only,
    ///     notes §158): the prog they turn into appears where they stand.
    /// </summary>
    /// <param name="victim">The family member or player.</param>
    /// <remarks>Original source: <c>RRB10.ASM</c> <c>BMUT</c> and <c>PROGST</c>.</remarks>
    public void Spawn(IBrainVictim victim)
    {
        _progs.Add(victim.CreateProg(_entityParams));
    }
}
