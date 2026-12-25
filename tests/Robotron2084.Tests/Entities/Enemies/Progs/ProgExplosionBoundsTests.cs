using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Enemies.Progs;
using Robotron2084.Entities.FamilyMembers;
using Xunit;

namespace Robotron2084.Tests.Entities.Enemies.Progs;

/// <summary>
///     Where a prog's explosion starts. The arcade moves it left or up when the prog is close to the right wall or the
///     bottom wall (disassembly <c>PROG_COLLISION_DETECTION</c>, <c>$1F45</c> to <c>$1F53</c>).
/// </summary>
public sealed class ProgExplosionBoundsTests
{
    [Fact]
    public void AwayFromTheWalls_TheExplosionStartsAtTheProgsOwnCorner()
    {
        var playField = new PlayFieldBuilder().Build();
        playField.SkipWaveStart();
        var bounds = playField.GetPlayfieldBounds();
        var spot = new IntVector2(bounds.X + 100, bounds.Y + 100);
        var prog = new Prog(TestEntityParams.Create(new Random(3)), spot, FamilyMemberKind.Mikey);
        playField.PlayfieldEntities.Progs.Add(prog);
        playField.Update(new GameTime());

        var explosion = prog.GetExplosionBounds();

        Assert.Equal(prog.Position.X, explosion.X);
        Assert.Equal(prog.Position.Y, explosion.Y);
    }

    [Fact]
    public void InTheBottomRightCorner_TheExplosionIsMovedLeftAndUp()
    {
        var playField = new PlayFieldBuilder().Build();
        playField.SkipWaveStart();
        var bounds = playField.GetPlayfieldBounds();
        var mikeyFamilyMember = new FamilyMember(TestEntityParams.Create(new Random(1)), IntVector2.Zero, FamilyMemberKind.Mikey).GetBounds();
        var corner = new IntVector2(bounds.Right - mikeyFamilyMember.Width, bounds.Bottom - mikeyFamilyMember.Height);
        var prog = new Prog(TestEntityParams.Create(new Random(3)), corner, FamilyMemberKind.Mikey);
        playField.PlayfieldEntities.Progs.Add(prog);
        playField.Player.MoveTo(new IntVector2(bounds.X + 4, bounds.Y + 4));
        playField.Update(new GameTime());

        var explosion = prog.GetExplosionBounds();

        // Disassembly: the corner is held at column $8A and row $DB, against walls at $90 and $EB.
        Assert.Equal(bounds.Right - ScreenSize.ToPortPixelsFromColumns(0x90 - 0x8A), explosion.X);
        Assert.Equal(bounds.Bottom - ScreenSize.ToPortPixelsFromArcadePixels(0xEB - 0xDB), explosion.Y);
    }
}
