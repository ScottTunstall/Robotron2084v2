using Microsoft.Xna.Framework;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Entities.Enemies.Grunts;
using Robotron2084.Entities.Enemies.Hulks;
using Robotron2084.Entities.Extensions;
using Robotron2084.Events;
using Robotron2084.Events.Models;
using Robotron2084.Playfield;
using Robotron2084.Tests.Entities.Extensions;
using Robotron2084.Tests.Events;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Playfield;

/// <summary>The playfield announces an enemy killed by a player, and only by a player.</summary>
public sealed class PlayerKilledEnemyEventTests
{
    private readonly RecordingGameEvents _recording = new();
    private readonly PlayField _playField;
    private readonly IntVector2 _spot;

    public PlayerKilledEnemyEventTests()
    {
        _playField = new PlayFieldBuilder().WithParameters(new WaveParams(1)).WithSeed(1).WithGameEvents(_recording).Build();
        _playField.SkipWaveStart();
        _spot = new IntVector2(_playField.GetPlayfieldBounds().X + 60, _playField.GetPlayfieldBounds().Y + 60);
    }

    [Fact]
    public void AGruntShot_IsAnnounced()
    {
        AddGrunt(_spot);

        Shoot();

        Assert.Equal([EnemyKind.Grunt], GetKilledByPlayer());
    }

    [Fact]
    public void AnElectrodeShot_IsAnnounced()
    {
        AddElectrode();

        Shoot();

        Assert.Equal([EnemyKind.Electrode], GetKilledByPlayer());
    }

    [Fact]
    public void AGruntThatTouchesAnInvinciblePlayer_IsAnnounced()
    {
        _playField.Player.ProtectAfterDeath();
        AddGrunt(_playField.Player.Position);

        _playField.Update(new GameTime());

        Assert.Equal([EnemyKind.Grunt], GetKilledByPlayer());
    }

    [Fact]
    public void AHulkShot_IsNotAnnounced_AsItIsNotKilled()
    {
        _playField.PlayfieldEntities.Hulks.Add(new Hulk(_playField.EntityParams, _spot, 8, static () => IntVector2.Zero));

        Shoot();

        Assert.Contains(_recording.Events, gameEvent => gameEvent.Kind == GameEventKind.HulkKnockedBack);
        Assert.Empty(GetKilledByPlayer());
    }

    [Fact]
    public void AGruntThatWalksIntoAnElectrode_IsNotAnnounced()
    {
        AddElectrode();
        var grunt = AddGrunt(_spot);

        _playField.Update(new GameTime());

        Assert.False(grunt.IsAlive());
        Assert.Empty(GetKilledByPlayer());
    }

    private void AddElectrode()
    {
        _playField.PlayfieldEntities.Electrodes.Add(new Electrode(TestTextures.SharedTextureSet, NullGameEvents.Instance, _spot));
    }

    private Grunt AddGrunt(IntVector2 position)
    {
        var grunt = new Grunt(TestEntityParams.Create(new Random(1)), position, 15);
        _playField.PlayfieldEntities.Grunts.Add(grunt);
        return grunt;
    }

    private List<EnemyKind?> GetKilledByPlayer()
    {
        return [.. _recording.Events.Where(gameEvent => gameEvent.Kind == GameEventKind.PlayerKilledEnemy).Select(gameEvent => gameEvent.Enemy)];
    }

    /// <summary>Fires a laser that is over the spot after its first move.</summary>
    private void Shoot()
    {
        Assert.NotNull(_playField.PlayfieldPlayers.FirstPlayerState.LaserSlots.FireAndGet(new IntVector2(_spot.X + 6, _spot.Y - 12), Direction8.Down));
        _playField.Update(new GameTime());
    }
}
