using Robotron2084.Level;
using Robotron2084.Level.Models;
using Xunit;

namespace Robotron2084.Tests.Level;

/// <summary>The questions the registry of robot kinds answers about its kinds, checked against hand-written lists.</summary>
public sealed class RobotKindsTests
{
    [Fact]
    public void TheKindsThatDieTouchingAInvinciblePlayer_AreEveryKindButTheHulkAndTheShots_InTheArcadesOrder()
    {
        Assert.Equal(
            [
                RobotKind.Electrode, RobotKind.Grunt, RobotKind.Spheroid, RobotKind.Enforcer, RobotKind.Quark, RobotKind.Tank,
                RobotKind.Brain, RobotKind.Prog, RobotKind.BerzerkRobot
            ],
            RobotKinds.GetKindsThatDieTouchingInvinciblePlayer().Select(kind => kind.Kind));
    }

    [Fact]
    public void TheKindsThatKillAPlayerOnContact_AreTheWalkersAndTheShots_InTheArcadesOrder()
    {
        Assert.Equal(
            [
                RobotKind.Grunt, RobotKind.Hulk, RobotKind.Brain, RobotKind.Prog, RobotKind.Spark, RobotKind.TankShell,
                RobotKind.CruiseMissile, RobotKind.BerzerkRobot
            ],
            RobotKinds.GetKindsThatKillPlayerOnContact().Select(kind => kind.Kind));
    }

    [Fact]
    public void TheDemoPlayer_ChasesEveryKindButTheElectrodesTheSparksAndTheTankShells()
    {
        Assert.Equal(
            [
                RobotKind.Grunt, RobotKind.Hulk, RobotKind.Spheroid, RobotKind.Enforcer, RobotKind.Quark, RobotKind.Tank,
                RobotKind.Brain, RobotKind.Prog, RobotKind.CruiseMissile, RobotKind.BerzerkRobot
            ],
            RobotKinds.GetKindsChasedByDemoPlayer().Select(kind => kind.Kind));
    }

    [Fact]
    public void TheKindsOnTheRobotList_AreMetInTheReverseOfTheOrderTheArcadeSetsThemUp()
    {
        Assert.Equal(
            [RobotKind.BerzerkRobot, RobotKind.Grunt, RobotKind.Tank, RobotKind.Brain, RobotKind.Hulk],
            RobotKinds.GetKindsOnRobotListInAppearOrder().Select(kind => kind.Kind));
    }
}
