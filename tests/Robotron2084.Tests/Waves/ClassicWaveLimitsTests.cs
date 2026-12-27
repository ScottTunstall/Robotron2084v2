using Robotron2084.Entities.FamilyMembers;
using Robotron2084.Waves;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Waves;

/// <summary>CLASSIC's limits are the arcade's for its twelve settings, and are not joined to EXTENDED's.</summary>
public sealed class ClassicWaveLimitsTests
{
    /// <summary>Disassembly: the records at $2C20. GruntMoveDelay's lowest is 3 because the arcade's own wave 40 is below its record.</summary>
    [Theory]
    [InlineData("MaxEnforcersPerSpheroid", 4, 6)]
    [InlineData("MaxTanksPerQuark", 4, 6)]
    [InlineData("GruntMoveDelay", 3, 20)]
    [InlineData("ShortestGruntMoveDelay", 3, 10)]
    [InlineData("EnforcerFireDelay", 13, 40)]
    [InlineData("SpheroidDropDelay", 12, 40)]
    [InlineData("HulkMoveDelay", 5, 9)]
    [InlineData("BrainFireDelay", 25, 80)]
    [InlineData("BrainMoveDelay", 6, 10)]
    [InlineData("TankFireDelay", 20, 40)]
    [InlineData("TankShellSpeed", 160, 255)]
    [InlineData("QuarkDropDelay", 12, 48)]
    [InlineData("QuarkMaxSpeed", 40, 68)]
    public void ASetting_HasTheArcadesLimits(string parameterName, int minimum, int maximum)
    {
        Assert.Equal(new WaveLimit(minimum, maximum), ClassicWaveLimits.Get(parameterName));
    }

    [Theory]
    [InlineData("Openings")]
    [InlineData("GruntReserveCount")]
    [InlineData("TimeLimitInSeconds")]
    public void AnythingTheArcadeDoesNotHave_HasNoLimit(string parameterName)
    {
        Assert.Throws<ArgumentException>(() => ClassicWaveLimits.Get(parameterName));
    }

    [Fact]
    public void TheBiggestFamily_FitsInTheFamilyList()
    {
        Assert.InRange(ClassicWaveLimits.MostFamilyMembers, 1, FamilyList.SlotCount);
    }
}
