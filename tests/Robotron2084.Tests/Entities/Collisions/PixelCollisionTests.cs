using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Graphics;
using Robotron2084.Graphics.Models;
using Robotron2084.Playfield;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Entities.Collisions;

/// <summary>
///     The playfield's contact test (notes §118): with an <see cref="IPixelCollision" /> the sprites' pixels
///     decide, and without one — or for an entity that shows no sprite of its own — the collision boxes do.
/// </summary>
public sealed class PixelCollisionTests
{
    /// <summary>A one-pixel sprite, which is all the stub below needs to describe.</summary>
    private static readonly SpriteMask DotSpriteMask = SpriteMask.CreateFromPixels(1, 1, [(0, 0)]);

    [Fact]
    public void AnEntityWithNoSpriteOfItsOwn_FallsBackToItsBox()
    {
        var playField = CreateField(new StubPixelCollision(false, false));
        playField.SkipWaveStart();
        var familyMember = playField.PlayfieldEntities.FamilyList[0];
        familyMember.MoveTo(playField.Player.Position);

        playField.Update(new GameTime());

        Assert.Equal(1, playField.PlayfieldPlayers.FirstPlayerState.RescuesThisLife);
    }

    [Fact]
    public void ASpriteThatDoesNotTouchDoesNotRescue_EvenWhereTheBoxesOverlap()
    {
        var playField = CreateField(new StubPixelCollision(false));
        var familyMember = playField.PlayfieldEntities.FamilyList[0];
        familyMember.MoveTo(playField.Player.Position);

        playField.Update(new GameTime());

        Assert.Equal(EntityLifeState.Alive, familyMember.LifeState);
        Assert.Equal(0, playField.PlayfieldPlayers.FirstPlayerState.RescuesThisLife);
    }

    [Fact]
    public void ASpriteThatTouchesRescues_EvenWhereTheBoxesMiss()
    {
        var playField = CreateField(new StubPixelCollision(true));
        playField.SkipWaveStart();
        var familyMember = playField.PlayfieldEntities.FamilyList[0];

        // Well outside the player's box, so nothing but the sprite test could rescue this family member.
        var inner = playField.PlayfieldWall.PlayfieldBounds;
        familyMember.MoveTo(new IntVector2(inner.Center.X + ScreenSize.ToPortPixelsFromArcadePixels(60), inner.Center.Y));

        playField.Update(new GameTime());

        Assert.Equal(1, playField.PlayfieldPlayers.FirstPlayerState.RescuesThisLife);
    }

    [Fact]
    public void WithNoContactTestAtAll_TheBoxesDecide()
    {
        var playField = CreateField(null);
        playField.SkipWaveStart();
        var familyMember = playField.PlayfieldEntities.FamilyList[0];
        familyMember.MoveTo(playField.Player.Position);

        playField.Update(new GameTime());

        Assert.Equal(1, playField.PlayfieldPlayers.FirstPlayerState.RescuesThisLife);
    }

    private static PlayField CreateField(IPixelCollision? pixelCollision)
    {
        return new PlayFieldBuilder().WithParameters(OneMikey()).WithSeed(99).WithPixelCollision(pixelCollision).Build();
    }

    private static WaveParams OneMikey()
    {
        return new WaveParams(
            1,
            0,
            0,
            0,
            0,
            1,
            0);
    }

    /// <summary>A contact test the test drives: every pair gets the same answer, whatever the boxes say.</summary>
    private sealed class StubPixelCollision(bool touching, bool hasShape = true) : IPixelCollision
    {
        public SpriteShape? GetShape(IEntity entity)
        {
            return hasShape ? new SpriteShape(DotSpriteMask, new Rectangle(0, 0, 1, 1)) : null;
        }

        public SpriteShape? GetCollisionMaskShape(IEntity entity)
        {
            return GetShape(entity);
        }

        public bool Overlaps(SpriteShape a, SpriteShape b)
        {
            return touching;
        }
    }
}
