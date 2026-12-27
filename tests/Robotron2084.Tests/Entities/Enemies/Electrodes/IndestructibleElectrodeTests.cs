using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Entities.Enemies.Electrodes.Models;
using Robotron2084.Entities.Enemies.Grunts;
using Robotron2084.Entities.Extensions;
using Robotron2084.Input.Models;
using Robotron2084.Playfield;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Entities.Enemies.Electrodes;

/// <summary>An indestructible electrode only stands in the way (port only; notes §177).</summary>
public sealed class IndestructibleElectrodeTests
{
    private static readonly GameTime Tick = new();

    [Theory]
    [InlineData(ExtendedElectrodeType.Block, 0, 5)]
    [InlineData(null, 5, 0)]
    public void TheWavesElectrodeType_DecidesWhichElectrodesItHas(ExtendedElectrodeType? electrodeType, int ordinaryCount, int indestructibleCount)
    {
        var playField = new PlayFieldBuilder().WithParameters(new WaveParams(1, ElectrodeCount: 5, IndestructibleElectrodeType: electrodeType)).Build();

        Assert.Equal(ordinaryCount, playField.PlayfieldEntities.Electrodes.Count);
        Assert.Equal(indestructibleCount, playField.PlayfieldEntities.IndestructibleElectrodes.Count);
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(-1, 0)]
    [InlineData(0, 1)]
    [InlineData(0, -1)]
    public void APlayerWhoWalksIntoOne_IsStopped_AndIsNotKilled(int moveX, int moveY)
    {
        var playField = CreateField(new PlayerInputState(new IntVector2(moveX, moveY), IntVector2.Zero, false));
        var start = playField.Player.GetBounds();
        var electrode = AddElectrode(playField, new IntVector2(start.X + (moveX * 60), start.Y + (moveY * 60)));

        for (var tick = 0; tick < 120; tick++)
            playField.Update(Tick);

        var player = playField.Player;
        Assert.True(player.IsAlive());
        Assert.False(player.GetBounds().Intersects(electrode.GetBounds()));
        Assert.NotEqual(start, player.GetBounds());

        // The player stands right against it.
        var oneStepOn = player.GetBounds();
        oneStepOn.Offset(moveX * ScreenSize.PortPixelsPerArcadePixel, moveY * ScreenSize.PortPixelsPerArcadePixel);
        Assert.True(oneStepOn.Intersects(electrode.GetBounds()));
    }

    [Fact]
    public void APlayerPushingDiagonally_SlidesAlongIt()
    {
        var playField = CreateField(new PlayerInputState(new IntVector2(1, 1), IntVector2.Zero, false));
        var start = playField.Player.GetBounds();
        AddElectrode(playField, new IntVector2(start.Right, start.Y));

        playField.Update(Tick);

        Assert.Equal(start.X, playField.Player.Position.X);
        Assert.True(playField.Player.Position.Y > start.Y);
    }

    [Fact]
    public void APlayerAlreadyTouchingOne_CanWalkOffIt()
    {
        var playField = CreateField(new PlayerInputState(new IntVector2(1, 0), IntVector2.Zero, false));
        var start = playField.Player.Position;
        AddElectrode(playField, start);

        playField.Update(Tick);

        Assert.True(playField.Player.Position.X > start.X);
    }

    [Fact]
    public void ALaserThatHitsOne_IsUsedUp_AndTheElectrodeStays_AndNothingIsScored()
    {
        var playField = CreateField(default);
        var electrode = AddElectrode(playField, playField.Player.Position + new IntVector2(80, 0));
        Assert.True(playField.PlayfieldPlayers.TryFireLaser(playField.Player, playField.Player.Position + new IntVector2(0, 8), Direction8.Right));

        for (var tick = 0; tick < 60; tick++)
            playField.Update(Tick);

        Assert.Empty(playField.PlayfieldPlayers.GetActiveLasers());
        Assert.Empty(playField.LaserWallFlares.Flares);
        Assert.True(electrode.IsAlive());
        Assert.Contains(electrode, playField.PlayfieldEntities.IndestructibleElectrodes);
        Assert.Equal(0, playField.PlayfieldPlayers.FirstPlayerState.ScoreBoard.Score);
    }

    [Fact]
    public void ALaserThatMeetsARobotStandingOnOne_HitsTheRobot()
    {
        var playField = CreateField(default);
        var position = playField.Player.Position + new IntVector2(80, 0);
        AddElectrode(playField, position);
        var grunt = new Grunt(playField.EntityParams, position, 15);
        playField.PlayfieldEntities.Grunts.Add(grunt);
        Assert.True(playField.PlayfieldPlayers.TryFireLaser(playField.Player, playField.Player.Position + new IntVector2(0, 8), Direction8.Right));

        for (var tick = 0; tick < 60; tick++)
            playField.Update(Tick);

        Assert.False(grunt.IsAlive());
    }

    [Fact]
    public void TheFamilyNeverWalkIntoOne()
    {
        var waveParams = new WaveParams(8, ElectrodeCount: 20, MommyCount: 14, DaddyCount: 12, MikeyCount: 14, IndestructibleElectrodeType: ExtendedElectrodeType.Block);
        var playField = new PlayFieldBuilder().WithParameters(waveParams).Build();
        playField.SkipWaveStart();
        var starts = playField.PlayfieldEntities.FamilyList.Select(familyMember => familyMember.Position).ToList();

        for (var tick = 0; tick < 1200; tick++)
        {
            playField.Update(Tick);
            foreach (var familyMember in playField.PlayfieldEntities.FamilyList)
                Assert.False(playField.PlayfieldEntities.IndestructibleElectrodes.HasAliveTouching(familyMember.GetBounds()));
        }

        Assert.NotEqual(starts, playField.PlayfieldEntities.FamilyList.Select(familyMember => familyMember.Position));
    }

    [Fact]
    public void EveryArcadeTypeHasNoRow_AndEveryOtherTypeHasOne()
    {
        var arcadeShapeCount = CollisionSizes.ElectrodeCollisionSizeByVariant.Count;
        var arcadeTypes = Enumerable.Range(0, arcadeShapeCount).Select(variant => (ExtendedElectrodeType)variant).ToArray();
        Assert.All(arcadeTypes, electrodeType => Assert.Null(IndestructibleElectrodeTypes.Find(electrodeType)));
        Assert.All(Enum.GetValues<ExtendedElectrodeType>().Except(arcadeTypes),
            electrodeType => Assert.Single(IndestructibleElectrodeTypes.All, row => row.ElectrodeType == electrodeType));
    }

    private static IndestructibleElectrode AddElectrode(PlayField playField, IntVector2 position)
    {
        var electrode = new IndestructibleElectrode(playField.TextureSet, position, IndestructibleElectrodeTypes.Find(ExtendedElectrodeType.Block)!);
        playField.PlayfieldEntities.IndestructibleElectrodes.Add(electrode);
        return electrode;
    }

    /// <summary>Makes a live playfield with one player, who can be killed, and nothing else on it.</summary>
    /// <param name="playerInputState">What the player holds down all the time.</param>
    private static PlayField CreateField(PlayerInputState playerInputState)
    {
        var playField = new PlayFieldBuilder().WithInput(new FakeInputSource(playerInputState)).WithPlayerInvincible(false).Build();
        playField.SkipWaveStart();
        return playField;
    }
}
