using Robotron2084.Entities.FamilyMembers;
using Robotron2084.Session.Models;
using Robotron2084.Waves;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Waves.Models;

/// <summary>A wave that would stop the game, or could never be won, says what is wrong with it.</summary>
public sealed class WaveTableRowTests
{
    private static readonly WaveTableRow PlayableWave = WaveTables.Get(GameStyle.Classic, GameMode.OnePlayer).Waves[0];

    [Fact]
    public void AWaveThatCanBePlayed_HasNoProblems()
    {
        Assert.Empty(PlayableWave.GetProblems());
    }

    [Fact]
    public void AFamilyThatFillsEveryPlace_IsAllowed_AndOneMoreIsNot()
    {
        var fullFamily = PlayableWave with { MommyCount = FamilyList.SlotCount, DaddyCount = 0, MikeyCount = 0 };

        Assert.Empty(fullFamily.GetProblems());
        Assert.Single((fullFamily with { MikeyCount = 1 }).GetProblems());
    }

    [Fact]
    public void RobotsHeldBack_NeedADoorToComeInBy()
    {
        var waveWithNoDoors = PlayableWave with { GruntReserveCount = 5, Openings = 0 };

        Assert.Single(waveWithNoDoors.GetProblems());
        Assert.Empty((waveWithNoDoors with { Openings = 1 }).GetProblems());
    }

    [Fact]
    public void ANegativeCount_IsAProblem()
    {
        Assert.Contains("BerzerkRobotCount is -1", Assert.Single((PlayableWave with { BerzerkRobotCount = -1 }).GetProblems()));
        Assert.Contains("TimeLimitInSeconds is -1", Assert.Single((PlayableWave with { TimeLimitInSeconds = -1 }).GetProblems()));
    }

    [Fact]
    public void AnArcadeSettingOfZero_IsAProblem()
    {
        Assert.Contains("GruntMoveDelay is 0", Assert.Single((PlayableWave with { GruntMoveDelay = 0 }).GetProblems()));
    }
}
