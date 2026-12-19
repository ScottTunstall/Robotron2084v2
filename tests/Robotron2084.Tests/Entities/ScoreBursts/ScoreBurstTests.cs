using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.ScoreBursts;
using Robotron2084.Playfield;
using Robotron2084.Session;
using Robotron2084.Tests.Entities.Extensions;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Entities.ScoreBursts;

/// <summary>
///     The spheroid's and the quark's DEATH BURST (notes §64) — the ROM's
///     `CIRKP`/`CIRKV`, which is NOT the strip explosion: the enemy's own animation frames
///     play as a solid silhouette in a palette index, then its "1000" sprite is
///     displayed down-right of where it died.
/// </summary>
public sealed class ScoreBurstTests
{
    private static readonly GameTime Tick16GameTime = new(TimeSpan.FromMilliseconds(16), TimeSpan.FromMilliseconds(16));

    [Fact]
    public void EachStepTakesTwoArcadeFrames_NotTwoPortTicks()
    {
        // `NAP 2` = 2 fiftieths of a second = 12 clock units, and a port tick is 5 clock units, so a
        // step lands every 2-3 ticks (2.4). PortTicks(2) would also be 2 here,
        // but the accumulator is the repo's rule for short ROM delays (§52).
        var scoreBurst = ScoreBurst.CreateForSpheroid(TestTextures.SharedTextureSet, new Rectangle(0, 0, 16, 15));

        // Animation frame 2 is shown from the kill itself; each step is 2 fiftieths of a second.
        Assert.Equal(ScoreBurst.FirstBurstAnimationFrameIndex, scoreBurst.AnimationFrameIndex);
        Advance(scoreBurst, 2);
        Assert.Equal(2, scoreBurst.AnimationFrameIndex); // 10 clock units: not yet
        Advance(scoreBurst, 1);
        Assert.Equal(3, scoreBurst.AnimationFrameIndex); // 15 clock units: stepped, 3 left over
        Advance(scoreBurst, 1);
        Assert.Equal(3, scoreBurst.AnimationFrameIndex);
        Advance(scoreBurst, 1);
        Assert.Equal(4, scoreBurst.AnimationFrameIndex);
    }

    [Fact]
    public void ShootingAQuark_PlaysTheBurst_AndNoStripExplosion()
    {
        var playField = CreateField(quarks: 1);
        playField.SkipWaveStart();
        Settle(playField);

        var quark = playField.PlayfieldEntities.Quarks[0];
        IntVector2 aim = new(quark.GetBounds().Center.X, quark.GetBounds().Y - 6);
        var laser = playField.PlayfieldPlayers.FirstPlayerState.LaserSlots.FireAndGet(aim, Direction8.Down);
        Assert.NotNull(laser);
        playField.Update(Tick16GameTime);

        Assert.Equal(EntityLifeState.Dead, quark.LifeState);
        Assert.Single(playField.PlayfieldEntities.ScoreBursts);
        Assert.Empty(playField.PlayfieldEntities.Explosions);
    }

    [Fact]
    public void ShootingASpheroid_PlaysTheBurst_AndNoStripExplosion()
    {
        var playField = CreateField(1);
        playField.SkipWaveStart();
        Settle(playField);

        var spheroid = playField.PlayfieldEntities.Spheroids[0];
        IntVector2 aim = new(spheroid.GetBounds().Center.X, spheroid.GetBounds().Y - 6);
        var laser = playField.PlayfieldPlayers.FirstPlayerState.LaserSlots.FireAndGet(aim, Direction8.Down);
        Assert.NotNull(laser);
        playField.Update(Tick16GameTime);

        Assert.Equal(EntityLifeState.Dead, spheroid.LifeState);
        Assert.Single(playField.PlayfieldEntities.ScoreBursts);
        Assert.Empty(playField.PlayfieldEntities.Explosions); // CIRKP, not EXST
        Assert.Equal(ScoreValues.Spheroid, playField.PlayfieldPlayers.FirstPlayerState.ScoreBoard.Score); // both burst paths score $0210 = 1000
    }

    [Fact]
    public void TheArcadeColours_ArePaletteIndicesTenFifteenAndThirteen()
    {
        // `LDD #$FFAA`: $AA = palette index 10 (the current player's score palette index) for the
        // dying silhouette and $FF = palette index 15 for the points value; the quark's
        // `LDD #$DDDD` uses palette index 13 for both. All three cycle with the palette.
        var spheroid = ScoreBurst.CreateForSpheroid(TestTextures.SharedTextureSet, new Rectangle(0, 0, 16, 15));
        Assert.Equal(10, spheroid.BurstPaletteIndex);
        Assert.Equal(15, spheroid.PointsPaletteIndex);

        var quark = ScoreBurst.CreateForQuark(TestTextures.SharedTextureSet, new Rectangle(0, 0, 16, 15));
        Assert.Equal(13, quark.BurstPaletteIndex);
        Assert.Equal(13, quark.PointsPaletteIndex);
    }

    [Fact]
    public void TheBurstShowsTheEnemysAnimationFrames_FromTwo_UpToTheArcadeCount()
    {
        var bounds = new Rectangle(100, 200, 16, 15);
        var scoreBurst = ScoreBurst.CreateForSpheroid(TestTextures.SharedTextureSet, bounds);

        Assert.Equal(ScoreBurst.FirstBurstAnimationFrameIndex, scoreBurst.AnimationFrameIndex);
        Assert.False(scoreBurst.IsVisible);

        // One tick at a time, recording every change: the clock-unit accumulator makes a
        // step land on a 2- or 3-tick boundary depending on its phase, so batching
        // ticks would alias the sequence.
        var seen = new List<int>();
        for (var i = 0; i < 60 && !scoreBurst.IsVisible; i++)
        {
            var before = scoreBurst.AnimationFrameIndex;
            Advance(scoreBurst, 1);
            if (scoreBurst.AnimationFrameIndex != before)
                seen.Add(scoreBurst.AnimationFrameIndex);
        }

        // Animation frames 2..7 for the spheroid: `LDA #7` IS the last animation frame's index,
        // and because the ROM tests the countdown BEFORE drawing, the last step
        // draws nothing — so the showing ends there.
        Assert.Equal([3, 4, 5, 6, 7], seen);
        Assert.Equal(ScoreBurst.FirstBurstAnimationFrameIndex, seen[0] - 1); // it started on 2
        Assert.True(scoreBurst.IsVisible);
        Assert.Equal(ScoreBurstTuning.PointsSteps, scoreBurst.PointsStepsRemaining);
    }

    [Fact]
    public void ThePointsValueShowsForThirtySteps_ThenTheBurstIsGone()
    {
        var scoreBurst = ScoreBurst.CreateForSpheroid(TestTextures.SharedTextureSet, new Rectangle(0, 0, 16, 15));

        // 36 steps in total (6 burst + 30 points) x 12 clock units = 432 clock units, and
        // 5 clock units accrue a tick => 86 ticks leave it alive, the 87th kills it.
        Advance(scoreBurst, 86);
        Assert.Equal(EntityLifeState.Alive, scoreBurst.LifeState);
        Assert.True(scoreBurst.IsVisible);
        Advance(scoreBurst, 1);
        Assert.Equal(EntityLifeState.Dead, scoreBurst.LifeState);
    }

    [Fact]
    public void ThePointsValueSits_OneColumnRight_FiveRowsDown()
    {
        var bounds = new Rectangle(100, 200, 16, 15);
        var scoreBurst = ScoreBurst.CreateForQuark(TestTextures.SharedTextureSet, bounds);

        // The ROM adds #$0105 to the blitter's column:row destination.
        Assert.Equal(
            new Rectangle(
                bounds.X + ScreenSize.ToPortPixelsFromArcadePixels(ScoreBurstTuning.PointsOffsetXArcadePixels),
                bounds.Y + ScreenSize.ToPortPixelsFromArcadePixels(ScoreBurstTuning.PointsOffsetYArcadePixels),
                bounds.Width,
                bounds.Height),
            scoreBurst.PointsBounds);
    }

    [Fact]
    public void TheQuarkBurst_ShowsItsLastAnimationFrame_IndexEight()
    {
        // The quark has NINE animation frames (SQP0..SQP8) and `LDA #8`, so its burst
        // reaches index 8 — one further than the spheroid's.
        var scoreBurst = ScoreBurst.CreateForQuark(TestTextures.SharedTextureSet, new Rectangle(0, 0, 16, 15));
        var last = scoreBurst.AnimationFrameIndex;
        while (!scoreBurst.IsVisible && last < 20)
        {
            Advance(scoreBurst, 3);
            last = scoreBurst.AnimationFrameIndex;
        }

        Assert.True(scoreBurst.IsVisible);
        Assert.Equal(ScoreBurstTuning.QuarkCount, last);
    }

    private static void Advance(ScoreBurst scoreBurst, int ticks)
    {
        for (var i = 0; i < ticks; i++)
            // The burst reads neither the field nor the clock — it counts ticks.
            scoreBurst.Update(Tick16GameTime, null!);
    }

    private static PlayField CreateField(int spheroids = 0, int quarks = 0)
    {
        var waveParams = new WaveParams(
            1,
            HulkCount: 0,
            SpheroidCount: spheroids,
            QuarkCount: quarks,
            ElectrodeCount: 0,
            MaxEnforcersPerSpheroid: 0,
            MaxTanksPerQuark: 0,
            EnemySpeedBonus: 0);

        return new PlayFieldBuilder().WithParameters(waveParams).WithSeed(7).Build();
    }

    /// <summary>Drains the wave-start appear chain so only kill effects remain.</summary>
    private static void Settle(PlayField playField)
    {
        for (var i = 0; i < 30; i++)
            playField.Update(Tick16GameTime);

        Assert.Empty(playField.PlayfieldEntities.Explosions);
    }
}
