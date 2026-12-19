using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Models;
using Robotron2084.Level;
using Robotron2084.Level.Models;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Level;

/// <summary>
///     What a hulk heads for, as the arcade decides it (notes §144; disassembly <c>HULK_INITIALISE</c> at <c>$017C</c>):
///     about one hulk in four hunts the player, and the rest take a place left over in the family list from the last wave
///     or
///     life, or head for a spot off the top-right corner when no place was left.
/// </summary>
public sealed class HulkTargetTests
{
    private const int ManyHulks = 200;

    [Fact]
    public void AHulkAimsUpToSixteenColumnsWideOfItsTarget_SoItSometimesTurnsAwayFromATargetTenColumnsOff()
    {
        var lefts = CountFirstDirections(Direction8.Left, 10);

        // The aim is the target plus -16 to +15 columns. Seven of those 32 land at or left of the hulk.
        Assert.InRange(lefts, 20, 70);
    }

    [Fact]
    public void AHulkNeverTurnsAwayFromATargetMoreThanSixteenColumnsOff()
    {
        Assert.Equal(0, CountFirstDirections(Direction8.Left, 17));
    }

    [Fact]
    public void AHulkThatTookALeftOverPlace_StalksWhoeverIsInThatPlaceNow_ThenThePlayer()
    {
        var playField = CreateField(1, 1, 1, 1);
        var player = playField.GetPlayerPosition();
        var mommy = playField.PlayfieldEntities.FamilyList.GetMemberInSlot(1)!;
        Assert.Equal(FamilyMemberKind.Mommy, mommy.Kind);

        var stalkers = playField.PlayfieldEntities.Hulks.Count(hulk => hulk.GetTargetPosition() == mommy.Position);
        var hunters = playField.PlayfieldEntities.Hulks.Count(hulk => hulk.GetTargetPosition() == player);
        Assert.Equal(ManyHulks, stalkers + hunters);
        Assert.InRange(stalkers, 130, 170);

        // Once she is gone her place is empty, and every hulk hunts the player. None picks another family member.
        mommy.Kill();
        Assert.All(playField.PlayfieldEntities.Hulks, hulk => Assert.Equal(player, hulk.GetTargetPosition()));
    }

    [Fact]
    public void AHulkWithNothingToStalk_DriftsToTheTopRightOfThePlayfield()
    {
        var playField = new PlayFieldBuilder().Build();
        playField.SkipWaveStart();
        var bounds = playField.GetPlayfieldBounds();
        var phantom = Hulk.GetPhantomTargetPosition(bounds);
        var hulk = new Hulk(TestEntityParams.Create(new Random(5)), new IntVector2(bounds.X + 40, bounds.Bottom - 80), 2, () => phantom);
        playField.PlayfieldEntities.Hulks.Add(hulk);
        playField.Player.MoveTo(new IntVector2(bounds.X + 4, bounds.Bottom - 40));

        long sumX = 0;
        long sumY = 0;
        const int Samples = 4000;
        for (var tick = 0; tick < 6000 + Samples; tick++)
        {
            playField.Update(new GameTime());
            if (tick >= 6000)
            {
                sumX += hulk.Position.X;
                sumY += hulk.Position.Y;
            }
        }

        // On average it sits in the right-hand half and the top half.
        Assert.True(sumX / Samples > bounds.X + bounds.Width / 2, $"average x {sumX / Samples}");
        Assert.True(sumY / Samples < bounds.Y + bounds.Height / 2, $"average y {sumY / Samples}");
    }

    [Fact]
    public void ALeftOverPlaceThatIsEmptyThisTime_SendsTheHulkAfterThePlayer()
    {
        // Place 5 held someone last time, but this wave's three family members only fill places 0 to 2.
        var playField = CreateField(1, 1, 1, 5);
        var player = playField.GetPlayerPosition();

        Assert.All(playField.PlayfieldEntities.Hulks, hulk => Assert.Equal(player, hulk.GetTargetPosition()));
    }

    [Fact]
    public void TheField_ReportsThePlacesThatStillHoldAFamilyMember()
    {
        var playField = new PlayFieldBuilder()
            .WithParameters(new WaveParams(1, MikeyCount: 1, MommyCount: 1, DaddyCount: 1))
            .Build();
        Assert.Equal([0, 1, 2], playField.PlayfieldEntities.FamilyList.GetOccupiedSlots());

        playField.PlayfieldEntities.FamilyList.GetMemberInSlot(0)!.Rescue();
        playField.PlayfieldEntities.FamilyList.GetMemberInSlot(2)!.BeginReprogramming();

        Assert.Equal([1], playField.PlayfieldEntities.FamilyList.GetOccupiedSlots());
    }

    [Fact]
    public void TheHulksTakeTheLeftOverPlacesInTurn()
    {
        var playField = CreateField(1, 1, 1, 0, 2);
        var mikey = playField.PlayfieldEntities.FamilyList.GetMemberInSlot(0)!.Position;
        var daddy = playField.PlayfieldEntities.FamilyList.GetMemberInSlot(2)!.Position;

        var mikeyStalkers = playField.PlayfieldEntities.Hulks.Count(hulk => hulk.GetTargetPosition() == mikey);
        var daddyStalkers = playField.PlayfieldEntities.Hulks.Count(hulk => hulk.GetTargetPosition() == daddy);

        // The search goes round the list, so the two places are handed out alternately.
        Assert.InRange(mikeyStalkers - daddyStalkers, 0, 1);
        Assert.InRange(mikeyStalkers + daddyStalkers, 130, 170);
    }

    [Fact]
    public void ThePhantomTarget_IsOffTheTopRightCornerOfThePlayfield()
    {
        var bounds = new Rectangle(40, 60, 500, 300);

        var phantom = Hulk.GetPhantomTargetPosition(bounds);

        // Disassembly: the bytes $C8 and $13 at $7E05/$7E06, against the right wall at column $8F and the top wall at row $18.
        Assert.Equal(bounds.Right + ScreenSize.ToPortPixelsFromColumns(0xC8 - 0x8F), phantom.X);
        Assert.Equal(bounds.Y - ScreenSize.ToPortPixelsFromArcadePixels(0x18 - 0x13), phantom.Y);
    }

    [Fact]
    public void WithNobodyLeftOver_AboutThreeHulksInFourHeadForThePhantom_AndTheRestHuntThePlayer()
    {
        var playField = CreateField(1, 1, 1);
        var phantom = Hulk.GetPhantomTargetPosition(playField.GetPlayfieldBounds());
        var player = playField.GetPlayerPosition();

        var phantoms = playField.PlayfieldEntities.Hulks.Count(hulk => hulk.GetTargetPosition() == phantom);
        var hunters = playField.PlayfieldEntities.Hulks.Count(hulk => hulk.GetTargetPosition() == player);

        // Nobody stalks a family member, even though there is a family on the field.
        Assert.Equal(ManyHulks, phantoms + hunters);
        // 193 in 256 search the list and find nothing: about 151 of 200.
        Assert.InRange(phantoms, 130, 170);
    }

    /// <summary>
    ///     Counts, over many hulks, how many first turn a given way when their target is a number of columns to their
    ///     right.
    /// </summary>
    private static int CountFirstDirections(Direction8 direction, int targetColumnsToTheRight)
    {
        var playField = new PlayFieldBuilder().Build();
        playField.SkipWaveStart();
        var bounds = playField.GetPlayfieldBounds();
        var spot = new IntVector2(bounds.X + 200, bounds.Y + 100);
        var target = new IntVector2(spot.X + ScreenSize.ToPortPixelsFromColumns(targetColumnsToTheRight), spot.Y);
        var hulks = new List<Hulk>();
        for (var seed = 0; seed < ManyHulks; seed++)
        {
            var hulk = new Hulk(TestEntityParams.Create(new Random(seed)), spot, 8, () => target);
            hulks.Add(hulk);
            playField.PlayfieldEntities.Hulks.Add(hulk);
        }

        // The first update after the game goes live is the hulk's first aim, which is always left or right.
        playField.Update(new GameTime());

        return hulks.Count(hulk => hulk.Direction == direction);
    }

    /// <summary>Makes a field with many hulks and a small family, with the given places left over from the last field.</summary>
    private static PlayField CreateField(int mikeys, int mommies, int daddies, params int[] familySlotsLeftOver)
    {
        return new PlayFieldBuilder()
            .WithParameters(new WaveParams(1, MikeyCount: mikeys, MommyCount: mommies, DaddyCount: daddies,
                HulkCount: ManyHulks))
            .WithFamilySlotsLeftOver(familySlotsLeftOver)
            .Build();
    }
}
