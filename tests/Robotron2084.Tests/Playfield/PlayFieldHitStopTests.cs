using Microsoft.Xna.Framework;
using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Entities.Extensions;
using Robotron2084.Events;
using Robotron2084.Playfield;
using Robotron2084.Tuning;
using Xunit;

namespace Robotron2084.Tests.Playfield;

/// <summary>The hit-stop: the playfield stands still for a moment when the only player is killed (port only).</summary>
public sealed class PlayFieldHitStopTests
{
    private const int TickLimit = 1000;

    private static readonly GameTime TickGameTime = new(TimeSpan.FromMilliseconds(16), TimeSpan.FromMilliseconds(16));

    [Fact]
    public void APlayerKilledByATouch_TakesTheHitStopLongerToFinishDying()
    {
        var touched = CreateField();
        var player = touched.Player;
        touched.PlayfieldEntities.Electrodes.Add(new Electrode(TestTextures.SharedTextureSet, NullGameEvents.Instance, player.Position));
        touched.Update(TickGameTime);
        Assert.True(player.IsDying());

        var untouched = CreateField();
        untouched.Player.StartDeathForTesting();

        Assert.Equal(CountTicksUntilDead(untouched) + PlayerTuning.HitStopTicks, CountTicksUntilDead(touched));
    }

    private static PlayField CreateField()
    {
        var playField = new PlayFieldBuilder().WithPlayerInvincible(false).Build();
        playField.SkipWaveStart();
        return playField;
    }

    private static int CountTicksUntilDead(PlayField playField)
    {
        var ticks = 0;
        while (!playField.Player.IsDead() && ticks < TickLimit)
        {
            playField.Update(TickGameTime);
            ticks++;
        }

        Assert.True(playField.Player.IsDead(), "the player never finished dying");
        return ticks;
    }
}
