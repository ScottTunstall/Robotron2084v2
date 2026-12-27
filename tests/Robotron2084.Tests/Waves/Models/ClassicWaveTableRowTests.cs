using Robotron2084.Entities.Enemies.Electrodes.Models;
using Robotron2084.Waves;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Waves.Models;

/// <summary>A CLASSIC wave has what the arcade's has and no more, and one that could not be played says what is wrong with it.</summary>
/// <remarks>When one of the first two tests fails, CLASSIC was changed: undo the change, and leave the test as it is.</remarks>
public sealed class ClassicWaveTableRowTests
{
    private static readonly ClassicWaveTableRow PlayableWave = WaveTables.GetClassic().Waves[0];

    [Fact]
    public void TheClassicModel_HasNothingNew()
    {
        Assert.Equal(["RepeatedCount", "Waves"], GetPropertyNames(typeof(ClassicWaves)));
        Assert.Equal(
        [
            "WaveNumber",
            "GruntCount",
            "ElectrodeCount",
            "MommyCount",
            "DaddyCount",
            "MikeyCount",
            "HulkCount",
            "BrainCount",
            "SpheroidCount",
            "QuarkCount",
            "MaxEnforcersPerSpheroid",
            "MaxTanksPerQuark",
            "GruntMoveDelay",
            "ShortestGruntMoveDelay",
            "EnforcerFireDelay",
            "SpheroidDropDelay",
            "HulkMoveDelay",
            "BrainFireDelay",
            "BrainMoveDelay",
            "TankFireDelay",
            "TankShellSpeed",
            "QuarkDropDelay",
            "QuarkMaxSpeed",
            "ElectrodeType"
        ], GetPropertyNames(typeof(ClassicWaveTableRow)));
    }

    [Theory]
    [InlineData(typeof(ClassicWaves), typeof(ExtendedWaves))]
    [InlineData(typeof(ClassicWaveTableRow), typeof(ExtendedWaveTableRow))]
    public void TheClassicAndExtendedModels_HaveNoTypeInCommon(Type classicType, Type extendedType)
    {
        Assert.Equal(typeof(object), classicType.BaseType);
        Assert.Equal(typeof(object), extendedType.BaseType);
        Assert.Empty(classicType.GetInterfaces().Intersect(extendedType.GetInterfaces()));
    }

    [Fact]
    public void TheClassicModel_UsesNoTypeOfExtendeds()
    {
        Assert.Equal(typeof(ClassicElectrodeType), typeof(ClassicWaveTableRow).GetProperty("ElectrodeType")!.PropertyType);
        Assert.Equal(typeof(ExtendedElectrodeType), typeof(ExtendedWaveTableRow).GetProperty("ElectrodeType")!.PropertyType);
    }

    [Fact]
    public void EveryClassicWave_CanBePlayed()
    {
        Assert.All(WaveTables.GetClassic().Waves, wave => Assert.Empty(wave.GetProblems()));
    }

    [Fact]
    public void AClassicWave_HasNothingThePortAdds()
    {
        Assert.All(WaveTables.GetClassic().Waves, wave =>
        {
            var waveParams = WaveParams.CreateFromWave(wave.WaveNumber, wave);

            var arcadeOnly = new WaveParams(wave.WaveNumber, wave.GruntCount, wave.ElectrodeCount, wave.MommyCount, wave.DaddyCount, wave.MikeyCount,
                wave.HulkCount, wave.BrainCount, wave.SpheroidCount, wave.QuarkCount, wave.MaxEnforcersPerSpheroid * 2, wave.MaxTanksPerQuark * 2,
                wave.GruntMoveDelay, wave.ShortestGruntMoveDelay, wave.EnforcerFireDelay, wave.SpheroidDropDelay, wave.HulkMoveDelay, wave.BrainFireDelay,
                wave.BrainMoveDelay, wave.TankFireDelay, wave.TankShellSpeed, wave.QuarkDropDelay, wave.QuarkMaxSpeed,
                ElectrodeVariant: (int)wave.ElectrodeType);
            Assert.Equal(arcadeOnly, waveParams);
        });
    }

    [Fact]
    public void SpheroidsAndQuarks_DropHalfTheArcadesNumber_RoundedDown()
    {
        var arcadeDrops = ArcadeWaveValues.Rows.Select(row => row[ArcadeWaveValues.DropsIndex] / 2).ToArray();

        Assert.Equal(arcadeDrops, WaveTables.GetClassic().Waves.Select(wave => wave.MaxEnforcersPerSpheroid));
        Assert.Equal(arcadeDrops, WaveTables.GetClassic().Waves.Select(wave => wave.MaxTanksPerQuark));
    }

    [Fact]
    public void SpheroidsAndQuarks_EachHaveTheirOwnNumber()
    {
        var waveParams = WaveParams.CreateFromWave(1, PlayableWave with { MaxEnforcersPerSpheroid = 4, MaxTanksPerQuark = 6 });

        Assert.Equal(8, waveParams.MaxEnforcersPerSpheroidX2);
        Assert.Equal(12, waveParams.MaxTanksPerQuarkX2);
    }

    [Fact]
    public void ANumberThatIsTooBig_IsAProblem()
    {
        Assert.Equal("GruntCount is 151. It must be from 0 to 150.", Assert.Single((PlayableWave with { GruntCount = 151 }).GetProblems()).Message);
    }

    [Fact]
    public void EveryNumber_IsRefusedWhenItIsTooBig()
    {
        var names = GetPropertyNames(typeof(ClassicWaveTableRow)).Skip(1).Where(name => name != nameof(ClassicWaveTableRow.ElectrodeType));

        Assert.All(names, name =>
        {
            var parameters = typeof(ClassicWaveTableRow).GetConstructors().Single().GetParameters();
            var values = parameters.Select(parameter => parameter.Name == name ? int.MaxValue : typeof(ClassicWaveTableRow).GetProperty(parameter.Name!)!.GetValue(PlayableWave));
            var wave = (ClassicWaveTableRow)Activator.CreateInstance(typeof(ClassicWaveTableRow), values.ToArray())!;
            Assert.Equal([name], Assert.Single(wave.GetProblems()).ParameterNames);
        });
    }

    [Fact]
    public void MoreThanThePlayfieldHasRoomFor_IsAProblem()
    {
        Assert.StartsWith("The family is 41.", Assert.Single((PlayableWave with { MommyCount = 40, DaddyCount = 1 }).GetProblems()).Message);
        Assert.StartsWith("There are 151 robots",
            Assert.Single((PlayableWave with { GruntCount = 100, ElectrodeCount = 20, HulkCount = 29, MommyCount = 1, DaddyCount = 1 }).GetProblems()).Message);
    }

    [Fact]
    public void AWaveWithOnlyHulks_WouldEndAtOnce()
    {
        Assert.Contains("would end at once", Assert.Single((PlayableWave with { GruntCount = 0, HulkCount = 5 }).GetProblems()).Message);
    }

    private static string[] GetPropertyNames(Type type)
    {
        return [.. type.GetProperties().Select(property => property.Name)];
    }
}
