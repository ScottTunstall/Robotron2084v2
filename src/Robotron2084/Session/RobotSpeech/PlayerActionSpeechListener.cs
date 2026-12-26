using System.Collections.Immutable;
using Robotron2084.Entities;
using Robotron2084.Events;
using Robotron2084.Events.Models;

namespace Robotron2084.Session.RobotSpeech;

/// <summary>
///     Tells the robots' taunts when a player kills a robot, destroys an electrode or rescues a family member
///     (<see cref="RobotTaunts.RecordPlayerAction" />). Port only.
/// </summary>
/// <param name="robotTaunts">The robots' taunts.</param>
public sealed class PlayerActionSpeechListener(RobotTaunts robotTaunts) : IGameEventListener
{
    /// <summary>The enemies that are neither robots nor electrodes: shooting one is not enough.</summary>
    private static readonly ImmutableArray<EnemyKind> EnemyShotKinds = [EnemyKind.Spark, EnemyKind.TankShell, EnemyKind.CruiseMissile, EnemyKind.HunterKillerLaser];

    /// <summary>Passes on the event when it is something useful a player has done; any other event is left alone.</summary>
    /// <param name="gameEvent">What happened.</param>
    public void Handle(GameEvent gameEvent)
    {
        if (IsRescue(gameEvent) || IsRobotOrElectrodeKilledByPlayer(gameEvent))
            robotTaunts.RecordPlayerAction();
    }

    /// <summary>Says whether an event is a player rescuing a family member.</summary>
    /// <param name="gameEvent">What happened.</param>
    private static bool IsRescue(GameEvent gameEvent)
    {
        return gameEvent.Kind == GameEventKind.FamilyMemberRescued;
    }

    /// <summary>Says whether an event is a player killing a robot or destroying an electrode.</summary>
    /// <param name="gameEvent">What happened.</param>
    private static bool IsRobotOrElectrodeKilledByPlayer(GameEvent gameEvent)
    {
        return gameEvent is { Kind: GameEventKind.PlayerKilledEnemy, Enemy: { } enemyKind } && !EnemyShotKinds.Contains(enemyKind);
    }
}
