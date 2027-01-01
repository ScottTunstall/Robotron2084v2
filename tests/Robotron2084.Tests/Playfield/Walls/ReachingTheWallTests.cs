using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Extensions;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Enemies.Quarks;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.Players;
using Robotron2084.Input.Models;
using Robotron2084.Playfield;
using Robotron2084.Tests.Entities.Extensions;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Playfield.Walls;

/// <summary>Things reach the wall as they do on the arcade: right up to it, and never over it.</summary>
public sealed class ReachingTheWallTests
{
    /// <summary>
    ///     ROM <c>$2FE3</c>: the player stops at columns <c>$07</c> and <c>$8C</c> and a half, and at rows <c>$18</c> and
    ///     <c>$DF</c>, as read from the arcade while it was being played.
    /// </summary>
    [Fact]
    public void ThePlayer_StopsWhereTheArcadesDoes_AtEveryWall()
    {
        var topLeft = GetPlayerPositionAfterPushing(new IntVector2(-1, -1));
        var bottomRight = GetPlayerPositionAfterPushing(new IntVector2(1, 1));

        Assert.Equal(new IntVector2(HudLayout.ToPortColumnX(0x07), HudLayout.ToPortY(0x18)), topLeft);
        Assert.Equal(
            new IntVector2(HudLayout.ToPortColumnX(0x8C) + ScreenSize.ToPortPixelsFromArcadePixels(1), HudLayout.ToPortY(0xDF)),
            bottomRight);
    }

    /// <summary>
    ///     ROM <c>$4CCF</c>: the tank gets the quark's whole column and row, so once it has grown it is inside the wall and not
    ///     part of a pixel over it, wherever the quark was.
    /// </summary>
    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, 420)]
    [InlineData(547, 1)]
    [InlineData(547, 420)]
    public void ADroppedTank_StandsOnWholePixels_InsideTheWall(int quarkXInField, int quarkYInField)
    {
        var playField = CreateField();
        var bounds = playField.GetPlayfieldBounds();
        var quarkWidth = ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.QuarkCollisionSize.Width);
        var quarkHeight = ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.QuarkCollisionSize.Height);
        var quarkPosition = new IntVector2(
            bounds.X + Math.Min(quarkXInField, bounds.Width - quarkWidth - 1),
            bounds.Y + Math.Min(quarkYInField, bounds.Height - quarkHeight - 1));
        var quark = new Quark(TestEntityParams.Create(new Random(1)), quarkPosition, new QuarkWaveParams(10, 1));
        for (var tick = 0; tick < 200 && playField.PlayfieldEntities.Tanks.Count == 0; tick++)
            quark.Update(new GameTime(), playField);

        var tank = playField.PlayfieldEntities.Tanks[0];
        while (tank.IsGrowing())
            tank.Update(new GameTime(), playField);

        Assert.True(bounds.Contains(tank.GetBounds()), $"{tank.GetBounds()} is not inside {bounds}");
        Assert.Equal(0, (tank.Position.X - bounds.X) % ScreenSize.ToPortPixelsFromArcadePixels(1));
        Assert.Equal(0, (tank.Position.Y - bounds.Y) % ScreenSize.ToPortPixelsFromArcadePixels(1));
    }

    /// <summary>ROM <c>$3279</c> to <c>$32CF</c>: a laser that would go over the wall goes out instead.</summary>
    [Fact]
    public void ALaser_IsNeverDrawnOverTheWall()
    {
        foreach (var direction in Enum.GetValues<Direction8>())
            for (var stepsFromMiddle = 0; stepsFromMiddle < 5; stepsFromMiddle++)
            {
                var playField = CreateField();
                var bounds = playField.GetPlayfieldBounds();
                var start = new IntVector2(bounds.Center.X, bounds.Center.Y) + new IntVector2(stepsFromMiddle, stepsFromMiddle) *
                    ScreenSize.ToPortPixelsFromArcadePixels(1);
                var laser = playField.PlayfieldPlayers.FirstPlayerState.LaserSlots.FireAndGet(start, direction);
                Assert.NotNull(laser);

                AssertStaysInsideTheWall(laser, playField, direction);
                Assert.Single(playField.LaserWallFlares.Flares);
            }
    }

    private static void AssertStaysInsideTheWall(PlayerLaser laser, PlayField playField, Direction8 direction)
    {
        var bounds = playField.GetPlayfieldBounds();
        while (laser.IsAlive())
        {
            Assert.True(bounds.Contains(laser.GetBounds()), $"{direction}: {laser.GetBounds()} is over the wall");
            laser.Update(new GameTime(), playField);
        }
    }

    /// <summary>Holds the stick one way for long enough to get from the start to the corner.</summary>
    /// <param name="direction">The way to hold it.</param>
    /// <returns>Where the player ends up.</returns>
    private static IntVector2 GetPlayerPositionAfterPushing(IntVector2 direction)
    {
        var playField = new PlayFieldBuilder()
            .WithBounds(PlayfieldLayout.GetInnerBounds())
            .WithInput(new FakeInputSource(new PlayerInputState(direction, IntVector2.Zero, false)))
            .WithPlayerInvincible(true)
            .Build();
        playField.SkipWaveStart();
        for (var tick = 0; tick < 300; tick++)
            playField.Player.Update(new GameTime(), playField);

        return playField.Player.Position;
    }

    private static PlayField CreateField()
    {
        var playField = new PlayFieldBuilder().WithBounds(PlayfieldLayout.GetInnerBounds()).Build();
        playField.SkipWaveStart();
        return playField;
    }
}
