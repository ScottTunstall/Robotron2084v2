using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Entities.Enemies.Grunts;
using Robotron2084.Entities.Enemies.Hulks;
using Robotron2084.Entities.Extensions;
using Robotron2084.Events;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Walls;
using Robotron2084.Tests.Entities.Extensions;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Playfield;

public sealed class PlayFieldCollisionTests
{
    private static readonly GameTime TickGameTime = new(TimeSpan.FromMilliseconds(16), TimeSpan.FromMilliseconds(16));

    /// <summary>
    ///     ROM <c>$32F5</c> and <c>$3324</c>: a flash is as thick as the wall and 3 arcade pixels along it, and no part of it is
    ///     on the playfield.
    /// </summary>
    [Theory]
    [InlineData(Direction8.Up)]
    [InlineData(Direction8.Down)]
    [InlineData(Direction8.Left)]
    [InlineData(Direction8.Right)]
    [InlineData(Direction8.UpLeft)]
    [InlineData(Direction8.UpRight)]
    [InlineData(Direction8.DownLeft)]
    [InlineData(Direction8.DownRight)]
    public void ALasersFlash_FitsTheWall(Direction8 direction)
    {
        var playField = CreateEmptyField();
        var wall = playField.PlayfieldWall;
        var length = ScreenSize.ToPortPixelsFromArcadePixels(3);

        playField.SpawnLaserWallFlare(new Rectangle(wall.PlayfieldBounds.Center.X, wall.PlayfieldBounds.Center.Y, 4, 4), direction);

        var bounds = Assert.Single(playField.LaserWallFlares.Flares).GetVisibleBounds();
        Assert.False(bounds.Intersects(wall.PlayfieldBounds), $"{bounds} is on the playfield");
        Assert.True(wall.GetOuterBounds().Contains(bounds), $"{bounds} is outside the wall");
        Assert.Equal(PlayfieldWall.Thickness, Math.Min(bounds.Width, bounds.Height));
        Assert.Equal(length, Math.Max(bounds.Width, bounds.Height));
    }

    /// <summary>ROM <c>$3327</c> to <c>$334A</c>: read from the arcade's screen, for a laser going up from column <c>$4B</c>.</summary>
    [Fact]
    public void AFlashOnTheTopWall_IsWhereTheArcadePaintsIt()
    {
        var playField = new PlayFieldBuilder().WithBounds(PlayfieldLayout.GetInnerBounds()).Build();
        var laserX = HudLayout.ToPortColumnX(0x4B);

        playField.SpawnLaserWallFlare(new Rectangle(laserX, playField.PlayfieldWall.PlayfieldBounds.Y, 4, 12), Direction8.Up);

        var bounds = Assert.Single(playField.LaserWallFlares.Flares).GetVisibleBounds();
        Assert.Equal(HudLayout.ToPortX((0x4B * ScreenSize.ArcadePixelsPerByte) + 1), bounds.X);
        Assert.Equal(HudLayout.ToPortY(0x16), bounds.Y);
        Assert.Equal(HudLayout.ToPortY(0x18), bounds.Bottom);
    }

    [Fact]
    public void TakingTheWallAway_TakesItsFlaresWithIt()
    {
        var playField = new PlayFieldBuilder().Build();
        var inner = playField.PlayfieldWall.PlayfieldBounds;
        playField.SpawnLaserWallFlare(new Rectangle(inner.Right - 2, inner.Center.Y, 4, 4), Direction8.Right);

        playField.RemoveWall();

        Assert.Empty(playField.LaserWallFlares.Flares);
    }

    [Fact]
    public void ALaserFiredFromInsideTheWallDiesInsteadOfFlyingPastIt()
    {
        var playField = CreateEmptyField();
        var inner = playField.PlayfieldWall.PlayfieldBounds;

        // Fired straight down from just inside the bottom edge: the laser starts overlapping the wall, and one
        // step later it lies wholly beyond it, so a test of only where it lands would let it fly on.
        IntVector2 muzzle = new(inner.Center.X, inner.Bottom - 4);
        var laser = playField.PlayfieldPlayers.FirstPlayerState.LaserSlots.FireAndGet(muzzle, Direction8.Down);

        playField.Update(TickGameTime);

        Assert.Equal(EntityLifeState.Dead, laser!.LifeState);
        Assert.Single(playField.LaserWallFlares.Flares);
    }

    [Fact]
    public void ElectrodeLaserKill_ShrivelsForTheArcadeFrameTimes_ThenDies()
    {
        // RRP8.ASM PKPROC (the POST KILL PROCESS): the post plays its 3 death
        // sprites (PSP1 → PSP2 → PSP3), holding each for its own sleep time —
        // 6, 3, 2 arcade frames — and then the image is turned off (DMAOFF). It is a
        // shape collapse, NOT a blink (the old port toggled visibility for 2 s).
        var playField = CreateEmptyField();
        var electrode = new Electrode(TestTextures.SharedTextureSet, NullGameEvents.Instance,
            new IntVector2(playField.PlayfieldWall.PlayfieldBounds.X + 100, playField.PlayfieldWall.PlayfieldBounds.Y + 100));
        playField.PlayfieldEntities.Electrodes.Add(electrode);

        electrode.Kill();
        Assert.Equal(EntityLifeState.Dying, electrode.LifeState);

        // The ROM's sleeps are 6/3/2 → FRAMES, which on the clock-unit clock are
        // 7.2/3.6/2.4 ticks: the three shrivel steps land on ticks 8, 11 and 14.
        for (var tick = 0; tick < 13; tick++)
        {
            electrode.Update(new GameTime(), playField);
            Assert.Equal(EntityLifeState.Dying, electrode.LifeState);
        }

        electrode.Update(new GameTime(), playField);
        Assert.Equal(EntityLifeState.Dead, electrode.LifeState);
    }

    [Fact]
    public void ElectrodeVariantIsWaveDependent()
    {
        // RRG23.ASM GTWCOL: the POST IMAGE table is the third of the wave colour
        // tables, indexed by (wave-1) mod 10, with $10 bytes per variant of three
        // sprites — so the post's sprite is WAVE-DEPENDENT and repeats every
        // 10 waves: offsets $00,$10,$20,$30,$40,$50,$70,$80,$00,$60.
        int[] expectedPerWave = [0, 1, 2, 3, 4, 5, 7, 8, 0, 6];
        for (var wave = 1; wave <= expectedPerWave.Length; wave++)
            Assert.Equal(expectedPerWave[wave - 1], WavePaletteTables.GetElectrodeVariant(wave));

        // GTWL wraps the wave into 1..10 (`CMPA #9 / BLS / SUBA #10`), so the
        // sequence repeats every 10 waves.
        Assert.Equal(WavePaletteTables.GetElectrodeVariant(1), WavePaletteTables.GetElectrodeVariant(11));
        Assert.Equal(WavePaletteTables.GetElectrodeVariant(10), WavePaletteTables.GetElectrodeVariant(20));

        // An electrode is WAVE-derived — both its variant and its colour —
        // and each variant owns 3 consecutive animation frames (alive + the two shrivel
        // frames) out of the 27 electrode PNGs.
        var electrode = new Electrode(TestTextures.SharedTextureSet, NullGameEvents.Instance, new IntVector2(100, 100), 3);
        Assert.Equal(2, electrode.GetVariantIndex());
        Assert.True(electrode.GetVariantIndex() * WavePaletteTables.ElectrodeAnimationFramesPerVariant +
            WavePaletteTables.ElectrodeAnimationFramesPerVariant <= 27);

        // PSTCOL — the second of RRG23's four per-wave tables (`LDA 10,U / STA
        // PSTCOL`): $FF,$EE,$BB,$DD,$EE,$FF,$11,$BB,$DD,$AA. These are PALETTE
        // SLOTS in the arcade's doubled-nibble form ($XX = two pixels of palette index X
        // — the video is 4bpp, 2 pixels per byte, and a SOLID fill needs both
        // nibbles equal), so only the low nibble matters. The old reading took
        // them as colour BYTES, which made wave 1 white and wave 3 dark green
        // (notes §47).
        byte[] expectedPaletteIndex = [0xFF, 0xEE, 0xBB, 0xDD, 0xEE, 0xFF, 0x11, 0xBB, 0xDD, 0xAA];
        for (var wave = 1; wave <= expectedPaletteIndex.Length; wave++)
        {
            Assert.Equal(expectedPaletteIndex[wave - 1], WavePaletteTables.ElectrodePaletteIndexByWaveMod10[wave - 1]);
            Assert.Equal(expectedPaletteIndex[wave - 1] & 0x0F, WavePaletteTables.GetElectrodePaletteIndex(wave));
        }

        Assert.Equal(0x0F, WavePaletteTables.GetElectrodePaletteIndex(11)); // wraps every 10
        // Wave 1 names palette index 15 and wave 3 names palette index 11 — both CYCLING palette indices
        // (10-15), so those waves' posts cycle, like the hardware palette.
        Assert.Equal(15, WavePaletteTables.GetElectrodePaletteIndex(1));
        Assert.Equal(11, WavePaletteTables.GetElectrodePaletteIndex(3));
        Assert.Equal(1, WavePaletteTables.GetElectrodePaletteIndex(7)); // palette index 1 = RED in the ROM's own CRTAB
        Assert.Equal(new Electrode(TestTextures.SharedTextureSet, NullGameEvents.Instance, new IntVector2(0, 0)).GetTintPaletteIndex(),
            WavePaletteTables.GetElectrodePaletteIndex(1));
        Assert.True(WavePaletteTables.GetElectrodePaletteIndex(1) >= 10); // 10-15 are the cycling palette indices
    }

    [Fact]
    public void LaserHitsElectrode_ElectrodeStartsDying_LaserIsDead_AndNoScoreIsAwarded()
    {
        var playField = CreateEmptyField();
        playField.SkipWaveStart();
        IntVector2 spot = new(playField.PlayfieldWall.PlayfieldBounds.X + 100, playField.PlayfieldWall.PlayfieldBounds.Y + 100);
        var electrode = new Electrode(TestTextures.SharedTextureSet, NullGameEvents.Instance, spot);
        playField.PlayfieldEntities.Electrodes.Add(electrode);

        // The laser moves 12 px on its first Update before collisions resolve;
        // from just above the electrode's top-left, moving Down, it still
        // overlaps the 10x9 arcade pixel electrode box.
        IntVector2 laserOrigin = new(spot.X + 6, spot.Y - 12);
        var laser = playField.PlayfieldPlayers.FirstPlayerState.LaserSlots.FireAndGet(laserOrigin, Direction8.Down);
        Assert.NotNull(laser);

        playField.Update(new GameTime());

        Assert.Equal(EntityLifeState.Dying, electrode.LifeState);
        Assert.Equal(EntityLifeState.Dead, laser!.LifeState);
        // Arcade-fidelity: destroying a post scores NOTHING (no SCORE call in
        // PSTKIL / ELECTRODE_COLLISION_HANDLER - notes 11.3).
        Assert.Equal(0, playField.PlayfieldPlayers.FirstPlayerState.ScoreBoard.Score); // ScoreValues.Electrode
    }

    [Fact]
    public void LaserHitsGrunt_GruntDiesImmediately_AndExplodes()
    {
        var playField = CreateEmptyField();
        playField.SkipWaveStart();
        IntVector2 spot = new(playField.PlayfieldWall.PlayfieldBounds.X + 200, playField.PlayfieldWall.PlayfieldBounds.Y + 100);
        var grunt = new Grunt(TestEntityParams.Create(new Random(1)), spot, 15);
        playField.PlayfieldEntities.Grunts.Add(grunt);

        var laser = playField.PlayfieldPlayers.FirstPlayerState.LaserSlots.FireAndGet(spot, Direction8.Down);
        playField.Update(new GameTime());

        // RRP8.ASM ROBKIL: `LDA PCFLG / BNE ROBKON / JSR EXST` — a laser kill
        // goes straight to the explosion ("BLOW HIM UP!!!!") with NO Dying
        // (blink) phase. The flash in the ROM is the PLAYER-CONTACT path
        // (ROBKON → DMAON), which this port does not model yet.
        Assert.Equal(EntityLifeState.Dead, grunt.LifeState);
        Assert.Equal(EntityLifeState.Dead, laser!.LifeState);
        Assert.Equal(100, playField.PlayfieldPlayers.FirstPlayerState.ScoreBoard.Score); // ScoreValues.Grunt
        Assert.Single(playField.PlayfieldEntities.Explosions); // the grunt's death visual
    }

    [Fact]
    public void LaserHitsHulk_HulkIsKnockedBackInLaserDirection_NeverKilled()
    {
        var playField = CreateEmptyField();
        playField.SkipWaveStart();
        IntVector2 spot = new(playField.PlayfieldWall.PlayfieldBounds.X + 200, playField.PlayfieldWall.PlayfieldBounds.Y + 200);
        var hulk = new Hulk(TestEntityParams.Create(new Random(7)), spot, 8, static () => IntVector2.Zero);
        playField.PlayfieldEntities.Hulks.Add(hulk);
        var positionBefore = hulk.Position;

        // Laser moving Left knocks the hulk left. Spawn it to the RIGHT of the hulk so the
        // first 12 arcade pixel move still leaves it overlapping the 14x16 arcade pixel hulk box.
        var laser = playField.PlayfieldPlayers.FirstPlayerState.LaserSlots.FireAndGet(new IntVector2(spot.X + 32, spot.Y), Direction8.Left);
        playField.Update(new GameTime());

        Assert.Equal(EntityLifeState.Alive, hulk.LifeState); // indestructible
        Assert.Equal(EntityLifeState.Dead, laser!.LifeState);
        Assert.True(hulk.Position.X < positionBefore.X, "hulk should be pushed in the laser's direction of travel");
    }

    [Fact]
    public void LaserLeavingThePlayfield_LeavesAFlashOnTheWall_ThatShrinksThenGoes()
    {
        var playField = CreateEmptyField();
        var slots = playField.PlayfieldPlayers.FirstPlayerState.LaserSlots;
        var laser = slots.FireAndGet(
            new IntVector2(playField.PlayfieldWall.PlayfieldBounds.Center.X, playField.PlayfieldWall.PlayfieldBounds.Top + 40), Direction8.Up);
        Assert.NotNull(laser);

        // Fly it up into the top wall.
        var guard = 0;
        while (laser!.IsAlive() && guard++ < 200)
            playField.Update(TickGameTime);

        // The laser is gone and its flash is on the top wall.
        Assert.Equal(EntityLifeState.Dead, laser.LifeState);
        Assert.Single(playField.LaserWallFlares.Flares);
        var flare = playField.LaserWallFlares.Flares[0];
        Assert.Equal(playField.PlayfieldWall.GetOuterBounds().Y, flare.GetVisibleBounds().Y);

        // The whole of it for two fiftieths of a second, its middle for one more, and then nothing.
        for (var units = 3 * ArcadeClock.UnitsPerArcadeFrame; units > 0; units -= ArcadeClock.UnitsPerPortTick)
        {
            var expected = flare.FullBounds;
            if (units <= ArcadeClock.UnitsPerArcadeFrame)
                expected = flare.MiddleBounds;

            Assert.Equal(expected, Assert.Single(playField.LaserWallFlares.Flares).GetVisibleBounds());
            playField.Update(TickGameTime);
        }

        Assert.Empty(playField.LaserWallFlares.Flares);
    }

    [Fact]
    public void PlayerContactWithARobot_KillsUnlessThePlaytestAidIsOn()
    {
        // The attract demo must not run on the playtest aid, or its player walks
        // through every robot. The aid is per player and the DEMO clears
        // it (`AttractState`), so contact kills there and only there (notes §97.5).
        var aided = CreateEmptyField();
        aided.SkipWaveStart();
        aided.PlayfieldEntities.Grunts.Add(new Grunt(TestEntityParams.Create(new Random(1)), aided.Player.Position, 15));
        aided.Update(new GameTime());
        Assert.Equal(EntityLifeState.Alive, aided.Player.LifeState);

        var demoPlayField = CreateEmptyField(false);
        demoPlayField.SkipWaveStart();
        demoPlayField.PlayfieldEntities.Grunts.Add(new Grunt(TestEntityParams.Create(new Random(1)), demoPlayField.Player.Position, 15));
        demoPlayField.Update(new GameTime());
        Assert.Equal(EntityLifeState.Dying, demoPlayField.Player.LifeState);
    }

    // The playtest aid (`PlayerInvincibleForTesting`) makes contact a no-op
    // for a played game, so this test builds its field with the aid OFF — which
    // is exactly what the attract demo does: the machine plays by the arcade's rules
    // (notes §97.5).
    [Fact]
    public void PlayerWalksIntoElectrode_BothStartDying()
    {
        var playField = CreateEmptyField(false);
        playField.SkipWaveStart();
        var electrode = new Electrode(TestTextures.SharedTextureSet, NullGameEvents.Instance, playField.Player.Position); // directly on the player
        playField.PlayfieldEntities.Electrodes.Add(electrode);

        var livesBefore = playField.Player.Lives;
        playField.Update(new GameTime());

        Assert.Equal(EntityLifeState.Dying, electrode.LifeState);
        Assert.Equal(EntityLifeState.Dying, playField.Player.LifeState);
        Assert.Equal(livesBefore - 1, playField.Player.Lives);
    }

    [Fact]
    public void WallAndLaserCollidePaletteIndices_FollowTheArcadeWaveTables()
    {
        // WALCOL — the FIRST of RRG23's four per-wave tables (`LDA ,U / STA
        // WALCOL`), and LASCOL — the FOURTH (`LDA 30,U / STA LASCOL`, which
        // RRF.ASM names "LASER WALL COLLIDE COLOR"). Both are palette SLOTS in
        // the doubled-nibble form, indexed by (wave-1) mod 10.
        byte[] wall = [0x22, 0x55, 0x11, 0xEE, 0x77, 0x33, 0x44, 0x88, 0x00, 0xCC];
        byte[] laser = [0x99, 0x00, 0x99, 0x66, 0x99, 0x99, 0x99, 0x11, 0xAA, 0x99];

        for (var wave = 1; wave <= wall.Length; wave++)
        {
            Assert.Equal(wall[wave - 1], WavePaletteTables.WallPaletteIndexByWaveMod10[wave - 1]);
            Assert.Equal(wall[wave - 1] & 0x0F, WavePaletteTables.GetWallPaletteIndex(wave));
            Assert.Equal(laser[wave - 1], WavePaletteTables.LaserWallPaletteIndexByWaveMod10[wave - 1]);
            Assert.Equal(laser[wave - 1] & 0x0F, WavePaletteTables.GetLaserWallPaletteIndex(wave));
        }

        // The wall is NOT the port's old hard-coded palette index 11, and it is different
        // on (nearly) every wave — that colour change IS the arcade's look.
        Assert.NotEqual(11, WavePaletteTables.GetWallPaletteIndex(1));
        Assert.Equal(2, WavePaletteTables.GetWallPaletteIndex(1)); // $22 = palette index 2 = ORANGE
        Assert.Equal(1, WavePaletteTables.GetWallPaletteIndex(3)); // $11 = palette index 1 = RED
        Assert.Equal(14, WavePaletteTables.GetWallPaletteIndex(4)); // $EE = a CYCLING palette index
        Assert.Equal(12, WavePaletteTables.GetWallPaletteIndex(10)); // $CC = a CYCLING palette index
        Assert.True(WavePaletteTables.GetWallPaletteIndex(4) >= 10 && WavePaletteTables.GetWallPaletteIndex(10) >= 10);

        // Faithful but surprising: wave 9's border is BLACK (palette index 0) and wave 2's
        // laser-wall flare is black too — the ROM's own tables mean that.
        Assert.Equal(0, WavePaletteTables.GetWallPaletteIndex(9));
        Assert.Equal(0, WavePaletteTables.GetLaserWallPaletteIndex(2));

        // The laser-wall flare is NOT the laser's own palette index: wave 1 white (palette index 9),
        // wave 4 green (palette index 6), wave 8 red (palette index 1), wave 9 a cycling palette index.
        Assert.Equal(9, WavePaletteTables.GetLaserWallPaletteIndex(1));
        Assert.Equal(6, WavePaletteTables.GetLaserWallPaletteIndex(4));
        Assert.Equal(1, WavePaletteTables.GetLaserWallPaletteIndex(8));
        Assert.Equal(10, WavePaletteTables.GetLaserWallPaletteIndex(9));

        // Both wrap every 10 waves (the ROM's GTWCOL subtract-10 loop).
        Assert.Equal(WavePaletteTables.GetWallPaletteIndex(1), WavePaletteTables.GetWallPaletteIndex(11));
        Assert.Equal(WavePaletteTables.GetWallPaletteIndex(9), WavePaletteTables.GetWallPaletteIndex(19));
        Assert.Equal(WavePaletteTables.GetWallPaletteIndex(10), WavePaletteTables.GetWallPaletteIndex(20));
        Assert.Equal(WavePaletteTables.GetLaserWallPaletteIndex(2), WavePaletteTables.GetLaserWallPaletteIndex(12));
    }

    private static PlayField CreateEmptyField(bool playerInvincibleForTesting = true)
    {
        var waveParams = new WaveParams(
            1,
            ElectrodeCount: 0,
            HulkCount: 0,
            SpheroidCount: 0,
            QuarkCount: 0);

        return new PlayFieldBuilder().WithParameters(waveParams).WithSeed(99)
            .WithPlayerInvincible(playerInvincibleForTesting).Build();
    }
}
