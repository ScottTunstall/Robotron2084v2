using Robotron2084.Entities.FamilyMembers;
using Robotron2084.Waves;
using Xunit;

namespace Robotron2084.Tests.Waves;

/// <summary>EXTENDED's limits are its own, and leave room for what the game can hold (port only, notes §179).</summary>
public sealed class ExtendedWaveLimitsTests
{
    [Fact]
    public void TheBiggestFamily_FitsInTheFamilyList()
    {
        Assert.InRange(ExtendedWaveLimits.MostFamilyMembers, 1, FamilyList.SlotCount);
    }
}
