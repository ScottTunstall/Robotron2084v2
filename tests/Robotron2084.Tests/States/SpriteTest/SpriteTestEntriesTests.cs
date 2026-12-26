using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Enemies.BerzerkRobots;
using Robotron2084.Entities.Enemies.EvilOttos;
using Robotron2084.Entities.Players;
using Robotron2084.Graphics;
using Robotron2084.States.SpriteTest;
using Robotron2084.States.SpriteTest.Models;
using Robotron2084.Tuning;
using Xunit;

namespace Robotron2084.Tests.States.SpriteTest;

/// <summary>The SPRITE TEST page's list: every sprite, animating at its speed in the game.</summary>
public sealed class SpriteTestEntriesTests
{
    private static readonly IReadOnlyList<SpriteTestEntry> Entries = SpriteTestEntries.Create(TestTextures.SharedTextureSet);

    [Fact]
    public void AFamilyMemberHasADifferentWalkForEachOfTheEightWays()
    {
        var mommy = GetEntry("MOMMY");

        Assert.Equal(8, Enum.GetValues<Direction8>().Select(direction => mommy.GetCycle(direction)).Distinct().Count());
    }

    [Theory]
    [InlineData("ENFORCER GROWING", EnforcerTuning.GrowSteps, EnforcerTuning.GrowIntervalArcadeFrames)]
    [InlineData("TANK GROWING", TankTuning.GrowSteps, TankTuning.GrowIntervalArcadeFrames)]
    public void AGrowingRobotShowsEachGrowFrameAsLongAsInTheGame_ThenItsGrownFrame(string name, int growSteps,
        int growIntervalArcadeFrames)
    {
        var frames = GetEntry(name).GetCycle(null)!.Frames;

        Assert.Equal(growSteps + 1, frames.Count);
        Assert.All(frames.Take(growSteps),
            frame => Assert.Equal(ArcadeClock.ToClockUnits(growIntervalArcadeFrames), frame.HoldClockUnits));
    }

    [Fact]
    public void EveryNameIsUniqueAndInTheSmallFontsCharacters()
    {
        Assert.Equal(Entries.Count, Entries.Select(entry => entry.Name).Distinct().Count());
        Assert.All(Entries, entry =>
            Assert.All(entry.Name, character => Assert.True(character == ' ' || ArcadeText.GetGlyphIndex(character) >= 0)));
    }

    [Fact]
    public void EverySpriteHasACycleToStartOn()
    {
        Assert.All(Entries, entry => Assert.Equal(0, new SpriteTestAnimator(entry, new Random(1)).FrameIndex));
    }

    [Fact]
    public void GorfFlapsAsOftenAsInTheGame_WhicheverWayIsHeld()
    {
        var gorf = GetEntry("GORF");
        var cycle = gorf.GetCycle(null)!;

        Assert.False(gorf.IsSteerable);
        Assert.Same(cycle, gorf.GetCycle(Direction8.Left));
        Assert.All(cycle.Frames, frame => Assert.Equal(ArcadeClock.ToClockUnits(GorfTuning.AnimationIntervalArcadeFrames), frame.HoldClockUnits));
    }

    [Fact]
    public void ThePortOnlyRobots_TheBerzerkRobotGorfTheEvilOttoTheHunterKillerAndTheTerminator_AreLast()
    {
        Assert.Equal(["BERZERK ROBOT", "GORF", "EVIL OTTO", "HUNTER KILLER", "TERMINATOR"], Entries.TakeLast(5).Select(entry => entry.Name));
    }

    [Fact]
    public void TheBerzerkRobotIsDrawnInItsOwnColour_AsInTheGame()
    {
        var berzerkRobot = GetEntry("BERZERK ROBOT");

        Assert.Equal(SpriteTestDrawStyle.Solid, berzerkRobot.DrawStyle);
        Assert.Equal(BerzerkRobot.DefaultColour, berzerkRobot.ShapeColour);
    }

    [Fact]
    public void TheEvilOttoIsDrawnInItsOwnColour_AsInTheGame()
    {
        var evilOtto = GetEntry("EVIL OTTO");

        Assert.Equal(SpriteTestDrawStyle.Solid, evilOtto.DrawStyle);
        Assert.Equal(EvilOtto.DefaultColour, evilOtto.ShapeColour);
    }

    [Fact]
    public void TheBerzerkRobotWaitsWhenNoWayIsHeld_AndWalksTheWayHeld()
    {
        var berzerkRobot = GetEntry("BERZERK ROBOT");

        Assert.NotNull(berzerkRobot.GetCycle(null));
        Assert.NotSame(berzerkRobot.GetCycle(null), berzerkRobot.GetCycle(Direction8.Left));
        Assert.Equal(TestTextures.SharedTextureSet.BerzerkRobotIdleAnimationFrameTextures.Length, berzerkRobot.GetCycle(null)!.Frames.Count);
    }

    [Fact]
    public void TheBerzerkRobotWalksAtASteadyPace_OneSmallStepEveryTwoBeats_WithNoRandomWait()
    {
        var walkCycle = GetEntry("BERZERK ROBOT").GetCycle(Direction8.Left)!;
        var stepClockUnits = ArcadeClock.ToClockUnits(BerzerkRobot.StepIntervalBeats * BerzerkRobot.BeatIntervalArcadeFrames);

        Assert.Equal(1, walkCycle.RandomHoldMax);
        Assert.All(walkCycle.Frames, frame => Assert.Equal(stepClockUnits, frame.HoldClockUnits));
        Assert.Equal([BerzerkRobot.StepPixels], GetEntry("BERZERK ROBOT").WalkOn!.StepPortPixels);
    }

    [Theory]
    [InlineData("PLAYER 1")]
    [InlineData("PLAYER 2")]
    [InlineData("MOMMY")]
    [InlineData("DADDY")]
    [InlineData("MIKEY")]
    [InlineData("GRUNT")]
    [InlineData("HULK")]
    [InlineData("BRAIN")]
    [InlineData("SPHEROID")]
    [InlineData("ENFORCER")]
    [InlineData("QUARK")]
    [InlineData("TANK")]
    [InlineData("BERZERK ROBOT")]
    [InlineData("GORF")]
    [InlineData("XMAS PRESENT ELECTRODE")]
    [InlineData("XMAS TREE ELECTRODE")]
    [InlineData("BLOCK ELECTRODE")]
    public void TheListHasEveryCharacter_Once(string name)
    {
        Assert.Single(Entries, entry => entry.Name == name);
    }

    [Fact]
    public void TheListHasOneElectrodeForEachShape()
    {
        var shapes = TestTextures.SharedTextureSet.ElectrodeAnimationFrameTextures.Length / WavePaletteTables.ElectrodeAnimationFramesPerVariant;

        Assert.Equal(shapes, Entries.Count(entry => entry.Name.StartsWith("ELECTRODE ", StringComparison.Ordinal)));
    }

    [Fact]
    public void ThePlayerGoingDiagonally_ShowsTheSameWalkAsGoingSideways_SoTheWalkDoesNotStartAgain()
    {
        var player = GetEntry("PLAYER 1");

        Assert.Same(player.GetCycle(Direction8.Left), player.GetCycle(Direction8.UpLeft));
        Assert.Same(player.GetCycle(Direction8.Right), player.GetCycle(Direction8.DownRight));
        Assert.NotSame(player.GetCycle(Direction8.Up), player.GetCycle(Direction8.Down));
        Assert.Null(player.GetCycle(null));
    }

    [Fact]
    public void PlayerTwoComesStraightAfterPlayerOne_AndWalksTheSameWay()
    {
        var playerOne = GetEntry("PLAYER 1");
        var playerTwo = GetEntry("PLAYER 2");

        Assert.Equal(Entries.ToList().IndexOf(playerOne) + 1, Entries.ToList().IndexOf(playerTwo));
        Assert.True(playerTwo.IsSteerable);
        Assert.Null(playerTwo.GetCycle(null));
        Assert.Equal(playerOne.WalkOn!.StepPortPixels, playerTwo.WalkOn!.StepPortPixels);
        Assert.All(Enum.GetValues<Direction8>(), direction =>
            Assert.Equal(playerOne.GetCycle(direction)!.Frames.Select(frame => frame.HoldClockUnits),
                playerTwo.GetCycle(direction)!.Frames.Select(frame => frame.HoldClockUnits)));
    }

    [Fact]
    public void ThePlayerWalksOnlyWhileAWayIsHeld_ChangingFrameAsOftenAsInTheGame()
    {
        var animator = new SpriteTestAnimator(GetEntry("PLAYER 1"), new Random(1));
        for (var tick = 0; tick < 10; tick++)
            animator.Tick(null);
        Assert.Equal(0, animator.FrameIndex);

        animator.Tick(Direction8.Left); // turning to the left walk starts it
        Assert.Equal(0, animator.FrameIndex);

        var walk = GetEntry("PLAYER 1").GetCycle(Direction8.Left)!;
        Assert.Equal(Player.WalkCycleLength, walk.Frames.Count);
        Assert.All(walk.Frames,
            frame => Assert.Equal(Player.WalkAnimationIntervalTicks * ArcadeClock.UnitsPerPortTick, frame.HoldClockUnits));
    }

    [Fact]
    public void TheDeadPlayersAndTheStretchersComeStraightAfterThePlayers_PlayerOnesFirst_OnBeforeOff()
    {
        var names = Entries.Select(entry => entry.Name).ToList();

        Assert.Equal([
            "PLAYER 1", "PLAYER 2", "PLAYER 1 DEAD", "PLAYER 2 DEAD", "PLAYER 1 STRETCHER (ON)", "PLAYER 1 STRETCHER (OFF)",
            "PLAYER 2 STRETCHER (ON)", "PLAYER 2 STRETCHER (OFF)"
        ], names.Take(8));
    }

    [Theory]
    [InlineData("PLAYER 1 DEAD")]
    [InlineData("PLAYER 2 DEAD")]
    public void ADeadPlayersFliesGoRoundThroughFourFrames_WhicheverWayIsHeld(string name)
    {
        var deadPlayer = GetEntry(name);
        var cycle = deadPlayer.GetCycle(null)!;

        Assert.False(deadPlayer.IsSteerable);
        Assert.Null(deadPlayer.WalkOn);
        Assert.Same(cycle, deadPlayer.GetCycle(Direction8.Left));
        Assert.Equal(4, cycle.Frames.Count);
        Assert.All(cycle.Frames,
            frame => Assert.Equal(ArcadeClock.ToClockUnits(DeadPlayerTuning.FliesStepIntervalArcadeFrames), frame.HoldClockUnits));
    }

    [Theory]
    [InlineData("PLAYER 1 STRETCHER (ON)")]
    [InlineData("PLAYER 1 STRETCHER (OFF)")]
    [InlineData("PLAYER 2 STRETCHER (ON)")]
    [InlineData("PLAYER 2 STRETCHER (OFF)")]
    public void AStretcherWalksOnTheSpotThroughItsTwoFrames_WhicheverWayIsHeld(string name)
    {
        var stretcher = GetEntry(name);
        var cycle = stretcher.GetCycle(null)!;

        Assert.False(stretcher.IsSteerable);
        Assert.Null(stretcher.WalkOn);
        Assert.Same(cycle, stretcher.GetCycle(Direction8.Right));
        Assert.Equal(2, cycle.Frames.Count);
        Assert.All(cycle.Frames,
            frame => Assert.Equal(ArcadeClock.ToClockUnits(StretcherTuning.AnimationIntervalArcadeFrames), frame.HoldClockUnits));
    }

    [Fact]
    public void TheHunterKillerShowsTheSpriteForTheWayHeld_AndASidewaysOneOnADiagonal()
    {
        TextureSet textureSet = new(new DistinctTextureSource());
        var hunterKiller = SpriteTestEntries.Create(textureSet).Single(entry => entry.Name == "HUNTER KILLER");

        Assert.True(hunterKiller.IsSteerable);
        Assert.Null(hunterKiller.GetCycle(null));
        AssertShows(textureSet.HunterKillerUpTexture, Direction8.Up);
        AssertShows(textureSet.HunterKillerDownTexture, Direction8.Down);
        AssertShows(textureSet.HunterKillerLeftTexture, Direction8.Left, Direction8.UpLeft, Direction8.DownLeft);
        AssertShows(textureSet.HunterKillerRightTexture, Direction8.Right, Direction8.UpRight, Direction8.DownRight);

        void AssertShows(Texture2D expectedTexture, params Direction8[] directions)
        {
            Assert.All(directions, direction =>
                Assert.Same(expectedTexture, Assert.Single(hunterKiller.GetCycle(direction)!.Frames).Texture));
        }
    }

    [Theory]
    [InlineData(Direction8.Left, 0)]
    [InlineData(Direction8.UpLeft, 0)]
    [InlineData(Direction8.Right, 3)]
    [InlineData(Direction8.DownRight, 3)]
    [InlineData(Direction8.Down, 6)]
    [InlineData(Direction8.Up, 9)]
    public void TheTerminatorStandsBetweenItsTwoSteps_InTheWalkForTheWayHeld(Direction8 direction, int standFrame)
    {
        TextureSet textureSet = new(new DistinctTextureSource());
        var terminator = SpriteTestEntries.Create(textureSet).Single(entry => entry.Name == "TERMINATOR");
        var walk = textureSet.TerminatorAnimationFrameTextures[standFrame..(standFrame + 3)];

        var frames = terminator.GetCycle(direction)!.Frames;
        Assert.Equal([walk[0], walk[1], walk[0], walk[2]], frames.Select(frame => frame.Texture));
        Assert.All(frames,
            frame => Assert.Equal(ArcadeClock.ToClockUnits(TerminatorTuning.WalkAnimationIntervalArcadeFrames), frame.HoldClockUnits));
    }

    [Fact]
    public void OnlyTheHunterKillerHasFlames()
    {
        Assert.Equal("HUNTER KILLER", Assert.Single(Entries, entry => entry.HunterKillerFlames is not null).Name);
    }

    [Fact]
    public void TheTanksTreadsRunBackwardsWhileItGoesLeft_AndForwardsOtherwise()
    {
        var tank = GetEntry("TANK");

        Assert.Same(tank.GetCycle(Direction8.Left), tank.GetCycle(Direction8.DownLeft));
        Assert.NotSame(tank.GetCycle(Direction8.Left), tank.GetCycle(Direction8.Right));
        Assert.Same(tank.GetCycle(Direction8.Right), tank.GetCycle(null));
    }

    private static SpriteTestEntry GetEntry(string name)
    {
        return Entries.Single(entry => entry.Name == name);
    }
}
