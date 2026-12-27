using Robotron2084.Entities.FamilyMembers;
using Robotron2084.Session.Models;
using Robotron2084.Waves;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Waves.Models;

/// <summary>A wave that would stop the game, or could never be won, says what is wrong with it.</summary>
public sealed class ExtendedWaveTableRowTests
{
    private static readonly ExtendedWaveTableRow PlayableWave = WaveTables.GetExtended(GameMode.OnePlayer).Waves[0];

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
    public void EveryNumberButTheWavesOwn_IsRefusedWhenItIsTooSmallOrTooBig()
    {
        var numberNames = typeof(ExtendedWaveTableRow).GetProperties().Where(property => property.PropertyType == typeof(int) && property.Name != nameof(ExtendedWaveTableRow.WaveNumber))
            .Select(property => property.Name).ToArray();

        Assert.All(numberNames, name =>
        {
            var waveLimit = ExtendedWaveLimits.Get(name);
            Assert.Contains($"{name} is {waveLimit.Minimum - 1}.", Assert.Single(GetWaveWith(name, waveLimit.Minimum - 1).GetProblems()).Message);
            Assert.Contains($"{name} is {waveLimit.Maximum + 1}.", Assert.Single(GetWaveWith(name, waveLimit.Maximum + 1).GetProblems()).Message);
            Assert.DoesNotContain(GetWaveWith(name, waveLimit.Maximum).GetProblems(), problem => problem.Message.StartsWith($"{name} is"));
            Assert.Equal([name], Assert.Single(GetWaveWith(name, int.MaxValue).GetProblems()).ParameterNames);
        });
    }

    [Fact]
    public void MoreThanThePlayfieldHasRoomFor_IsAProblem()
    {
        var fullWave = PlayableWave with { GruntCount = 100, ElectrodeCount = 20, HulkCount = 28, BerzerkRobotCount = 0, MommyCount = 1, DaddyCount = 1, MikeyCount = 0 };

        Assert.Empty(fullWave.GetProblems());
        Assert.Contains("There are 151 robots", Assert.Single((fullWave with { BrainCount = 1 }).GetProblems()).Message);
    }

    [Fact]
    public void AWaveWithOnlyHulks_WouldEndAtOnce()
    {
        var waveWithOnlyHulks = PlayableWave with { GruntCount = 0, BerzerkRobotCount = 0, HulkCount = 5 };

        Assert.Contains("would end at once", Assert.Single(waveWithOnlyHulks.GetProblems()).Message);
        Assert.Empty((waveWithOnlyHulks with { IsBonusWave = true, TimeLimitInSeconds = 30 }).GetProblems());
        Assert.Empty((waveWithOnlyHulks with { GruntReserveCount = 1, Openings = 1 }).GetProblems());
    }

    private static ExtendedWaveTableRow GetWaveWith(string parameterName, int value)
    {
        var parameters = typeof(ExtendedWaveTableRow).GetConstructors().Single().GetParameters();
        var values = parameters.Select(parameter => parameter.Name == parameterName ? value : typeof(ExtendedWaveTableRow).GetProperty(parameter.Name!)!.GetValue(PlayableWave));
        return (ExtendedWaveTableRow)Activator.CreateInstance(typeof(ExtendedWaveTableRow), values.ToArray())!;
    }
}
