using Microsoft.Xna.Framework;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Missiles.TankShells;
using Robotron2084.Playfield;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Entities.Missiles.TankShells;

/// <summary>
///     How many shells the tanks may fire in a wave, and that there are never more than 10 on the screen, however fast they
///     fire. This is not the arcade, which has no limit but the wave's count of shells (notes §163).
/// </summary>
public sealed class TankShellLimitTests
{
    private static readonly TimeSpan OneTickSpan = TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 60);

    [Fact]
    public void WithTheBug_TheWavesCountRunsOut_AndALaserKillGivesOneBack()
    {
        var tankShellLimit = new TankShellLimit([], true);
        FireUntilTheCountRunsOut(tankShellLimit);

        Assert.False(tankShellLimit.CanFireShell());

        tankShellLimit.CountShellDestroyed();
        Assert.True(tankShellLimit.CanFireShell());
    }

    [Fact]
    public void WithoutTheBug_TheWavesCountDoesNotMatter()
    {
        var tankShellLimit = new TankShellLimit([], false);
        FireUntilTheCountRunsOut(tankShellLimit);

        Assert.True(tankShellLimit.CanFireShell());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AFullScreenOfShells_StopsTheTanks(bool tankShellBugEnabled)
    {
        TankShellList tankShells = [];
        var tankShellLimit = new TankShellLimit(tankShells, tankShellBugEnabled);
        for (var i = 0; i < TankShellTuning.MaxActiveShells; i++)
        {
            Assert.True(tankShellLimit.CanFireShell());
            tankShells.Add(new TankShell(TestEntityParams.Create(new Random(i)), new IntVector2(300, 200),
                new TankShellAimParams(new IntVector2(400, 300), 1, PlayFieldBuilder.DefaultBounds)));
        }

        Assert.False(tankShellLimit.CanFireShell());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AtTheFastestFire_TheFieldFillsTheLimitAndNoMore(bool tankShellBugEnabled)
    {
        Assert.Equal(TankShellTuning.MaxActiveShells, GetMostShellsAtOnce(1, 1, tankShellBugEnabled));
    }

    [Theory]
    [InlineData(1, 32)]
    [InlineData(2, 12)]
    [InlineData(3, 4)]
    public void NoMoreThanTheLimitIsOnTheFieldAtOnce(int seed, int fireDelay)
    {
        var mostShells = GetMostShellsAtOnce(fireDelay, seed, false);

        Assert.True(mostShells > 0, "the tanks never fired");
        Assert.True(mostShells <= TankShellTuning.MaxActiveShells, $"{mostShells} shells at once");
    }

    [Fact]
    public void TheLimitIsTen_TheSameAsForSparks()
    {
        Assert.Equal(10, TankShellTuning.MaxActiveShells);
        Assert.Equal(SparkTuning.MaxActiveSparks, TankShellTuning.MaxActiveShells);
    }

    [Fact]
    public void AShellThatIsGoneMakesRoomForAnotherAtOnce()
    {
        var playField = new PlayFieldBuilder().Build();
        for (var shell = 0; shell < TankShellTuning.MaxActiveShells; shell++)
        {
            Assert.True(playField.TankShellLimit.CanFireShell());
            playField.MidWaveSpawners.TankShellSpawner.Spawn(GetTankPosition(playField, shell));
        }

        Assert.False(playField.TankShellLimit.CanFireShell());

        playField.PlayfieldEntities.TankShells[0].Kill();

        Assert.True(playField.TankShellLimit.CanFireShell());
    }

    private static void FireUntilTheCountRunsOut(TankShellLimit tankShellLimit)
    {
        for (var i = 0; i <= SpawnTuning.MaxShellCount; i++)
        {
            Assert.True(tankShellLimit.CanFireShell());
            tankShellLimit.CountShellFired();
        }
    }

    private static int GetMostShellsAtOnce(int fireDelay, int seed, bool tankShellBugEnabled)
    {
        var playField = new PlayFieldBuilder()
            .WithParameters(new WaveParams(1, TankFireDelay: fireDelay))
            .WithTankShellBug(tankShellBugEnabled)
            .WithSeed(seed)
            .Build();
        for (var tank = 0; tank < 8; tank++)
            playField.MidWaveSpawners.TankSpawner.Spawn(GetTankPosition(playField, tank));

        var mostShells = 0;
        for (var tick = 0; tick < 6000; tick++)
        {
            playField.Update(new GameTime(TimeSpan.Zero, OneTickSpan));
            mostShells = Math.Max(mostShells, playField.PlayfieldEntities.TankShells.CountAlive());
        }

        return mostShells;
    }

    private static IntVector2 GetTankPosition(PlayField playField, int tank)
    {
        var bounds = playField.GetPlayfieldBounds();
        return new IntVector2(bounds.X + 60 + (tank * 40), bounds.Y + 60 + (tank % 3 * 60));
    }
}
