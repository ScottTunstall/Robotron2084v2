using Robotron2084.Entities.Collisions;
using Robotron2084.Entities.Collisions.Models;
using Robotron2084.Entities.Players;

namespace Robotron2084.Playfield;

/// <summary>The order in which everything that touches on the playfield is found and dealt with, once a tick.</summary>
/// <remarks>The entities work out what they touch, and <see cref="CollisionResponder" /> decides what each touch means.</remarks>
internal sealed class PlayfieldCollisions
{
    private readonly CollisionResponder _collisionResponder;
    private readonly PlayField _playField;

    /// <summary>Makes the collisions for one playfield.</summary>
    /// <param name="playField">The playfield.</param>
    public PlayfieldCollisions(PlayField playField)
    {
        _playField = playField;
        _collisionResponder = new CollisionResponder(playField);
    }

    /// <summary>Responds to every collision on the playfield, in the arcade's order.</summary>
    /// <returns>The players who were killed. A player a brain has taken is not one of them (notes §158).</returns>
    /// <remarks>
    ///     Each result is responded to before the next is looked for, so each check sees the playfield as it is after each
    ///     response: a laser that has hit something is gone before the next robot is tried.
    /// </remarks>
    public PlayerList Resolve()
    {
        var playersAliveBefore = _playField.Players.GetAlivePlayers();

        foreach (var collisionResult in GetCollisionResultsInArcadeOrder())
            _collisionResponder.Respond(collisionResult);

        return [.. playersAliveBefore.GetDyingPlayers().Where(player => !player.IsBeingReprogrammed)];
    }

    /// <summary>
    ///     Finds every collision on the playfield, each entity working out what it touches, in the order the arcade checks
    ///     them. The order is behaviour: a laser is spent on the first thing it meets, and a player's death is checked
    ///     before a rescue.
    /// </summary>
    /// <returns>
    ///     The results, found one at a time. Nothing is looked for until the result before it has been responded to.
    /// </returns>
    /// <remarks>
    ///     Lasers against the wall are not here: a laser tests the wall itself as it moves. No check makes a spheroid, an
    ///     enforcer, a quark or a tank fatal to touch; they harm the player only through what they drop and fire.
    /// </remarks>
    private IEnumerable<ICollisionResult> GetCollisionResultsInArcadeOrder()
    {
        var entities = _playField.PlayfieldEntities;
        var electrodes = entities.Electrodes;
        var players = _playField.Players;
        IEnumerable<ICollisionResult>[] resultsInArcadeOrder =
        [
            _playField.PlayfieldPlayers.GetLaserHits(),
            _playField.PlayfieldPlayers.GetHeldPlayerHits(),
            entities.Grunts.GetElectrodeHits(electrodes),
            entities.BerzerkRobots.GetElectrodeHits(electrodes),
            entities.Hulks.GetElectrodeHits(electrodes),
            players.GetElectrodeHits(electrodes),
            players.GetEnemiesTouchingInvinciblePlayers(entities),
            players.GetDeadlyTouches(entities),
            entities.EvilOttos.GetEnemiesTouched(entities),
            entities.Brains.GetVictimsLost(),
            entities.Brains.GetCatches(_playField),
            entities.Hulks.GetFamilyMembersStomped(entities.FamilyList, _playField),
            entities.FamilyList.GetRescues(players)
        ];

        return resultsInArcadeOrder.SelectMany(results => results);
    }
}
