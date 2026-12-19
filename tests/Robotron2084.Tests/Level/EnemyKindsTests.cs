using Robotron2084.Entities.Models;
using Robotron2084.Level;
using Robotron2084.Level.Models;
using Xunit;

namespace Robotron2084.Tests.Level;

/// <summary>The questions the registry of enemy kinds answers about its kinds, checked against hand-written lists.</summary>
public sealed class EnemyKindsTests
{
    [Fact]
    public void TheKindsThatDieTouchingAInvinciblePlayer_AreEveryKindButTheHulkAndTheShots_InTheArcadesOrder()
    {
        Assert.Equal(
            [
                EnemyKind.Electrode, EnemyKind.Grunt, EnemyKind.Spheroid, EnemyKind.Enforcer, EnemyKind.Quark, EnemyKind.Tank,
                EnemyKind.Brain, EnemyKind.Prog, EnemyKind.BerzerkRobot
            ],
            EnemyKinds.KindsThatDieTouchingInvinciblePlayer.Select(kind => kind.Kind));
    }

    [Fact]
    public void TheKindsThatKillAPlayerOnContact_AreTheWalkersAndTheShots_InTheArcadesOrder()
    {
        Assert.Equal(
            [
                EnemyKind.Grunt, EnemyKind.Hulk, EnemyKind.Brain, EnemyKind.Prog, EnemyKind.Spark, EnemyKind.TankShell,
                EnemyKind.CruiseMissile, EnemyKind.BerzerkRobot
            ],
            EnemyKinds.KindsThatKillPlayerOnContact.Select(kind => kind.Kind));
    }

    [Fact]
    public void TheDemoPlayer_ChasesEveryKindButTheElectrodesTheSparksAndTheTankShells()
    {
        Assert.Equal(
            [
                EnemyKind.Grunt, EnemyKind.Hulk, EnemyKind.Spheroid, EnemyKind.Enforcer, EnemyKind.Quark, EnemyKind.Tank,
                EnemyKind.Brain, EnemyKind.Prog, EnemyKind.CruiseMissile, EnemyKind.BerzerkRobot
            ],
            EnemyKinds.KindsChasedByDemoPlayer.Select(kind => kind.Kind));
    }

    [Fact]
    public void TheKindsOnTheRobotList_AreMetInTheReverseOfTheOrderTheArcadeSetsThemUp()
    {
        Assert.Equal(
            [EnemyKind.BerzerkRobot, EnemyKind.Grunt, EnemyKind.Tank, EnemyKind.Brain, EnemyKind.Hulk],
            EnemyKinds.KindsOnRobotListInAppearOrder.Select(kind => kind.Kind));
    }
}
