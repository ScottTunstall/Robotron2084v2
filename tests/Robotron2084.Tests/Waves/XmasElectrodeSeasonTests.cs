using Robotron2084.Entities.Enemies.Electrodes.Models;
using Robotron2084.Session.Models;
using Robotron2084.Waves;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Waves;

/// <summary>The Christmas electrodes take the place of the arcade's own electrode and no other (port only, notes §168).</summary>
public sealed class XmasElectrodeSeasonTests
{
    [Theory]
    [InlineData(ElectrodeType.Ordinary, true)]
    [InlineData(ElectrodeType.Block, false)]
    public void AWaveWithItsOwnTypeOfElectrode_KeepsIt_EvenInDecember(ElectrodeType electrodeType, bool isChristmas)
    {
        var waveParams = new WaveParams(5, ElectrodeCount: 20, ElectrodeType: electrodeType);

        var december = XmasElectrodeSeason.Apply(waveParams, GameStyle.Extended, FakeTimeProvider.CreateForMonth(12));

        Assert.Equal(isChristmas, december.EnableXmasTreeElectrodes);
        Assert.Equal(isChristmas, december.EnableXmasPresentElectrodes);
    }
}
