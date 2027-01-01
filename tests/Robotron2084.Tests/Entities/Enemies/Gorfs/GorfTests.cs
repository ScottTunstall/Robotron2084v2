using Microsoft.Xna.Framework;
using Robotron2084.Audio;
using Robotron2084.Audio.Models;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Entities.Enemies.Gorfs;
using Robotron2084.Entities.Enemies.Grunts;
using Robotron2084.Entities.Extensions;
using Robotron2084.Events;
using Robotron2084.Playfield;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Entities.Enemies.Gorfs;

/// <summary>Gorf: the author's own robot, which crosses the screen in a wave dropping grunts (notes §138.2).</summary>
public sealed class GorfTests
{
    private static readonly GameTime OneTickGameTime = new(TimeSpan.Zero, TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 60));

    [Fact]
    public void ABiggerWaveBoundCanDropMoreAtOnceThanASmallOne()
    {
        // A bound of 4 never gives more than 2 (a random number of 4 halved and rounded up); a bound of 12 can give 6.
        var (small, _) = RunAGorfAcross(new WaveParams(1, 30), 4, 0, 0, 3, 3, 3);
        var (big, _) = RunAGorfAcross(new WaveParams(1, 30), 12, 0, 0, 11, 11, 11);

        Assert.Equal(6, small.PlayfieldEntities.Grunts.Count(entity => !entity.IsDead()));
        Assert.Equal(18, big.PlayfieldEntities.Grunts.Count(entity => !entity.IsDead()));
    }

    [Fact]
    public void ADroppedGruntFallsFromGorfToTheGround_WithNoAppearEffect()
    {
        var playField = CreateFieldInPlay();
        var gorf = new Gorf(TestEntityParams.Create(new ScriptedRandom(0, 0, 0, 0, 0)), new GorfPlayfieldParams(playField.GetPlayfieldBounds()), new GorfDropParams(10));
        playField.PlayfieldEntities.Gorfs.Add(gorf);

        for (var tick = 0; tick < 3000 && playField.PlayfieldEntities.Grunts.Count == 0; tick++)
            playField.Update(OneTickGameTime);

        var dropped = playField.PlayfieldEntities.Grunts[0];
        Assert.True(dropped.IsFalling());
        Assert.False(playField.WaveStartPhase.IsMaterialising(dropped));
        Assert.Equal(0, playField.WaveStartPhase.GetPendingAppearCount());
        var startY = dropped.Position.Y;

        var guard = 0;
        while (dropped.IsFalling() && guard++ < 200)
            playField.Update(OneTickGameTime);

        Assert.False(dropped.IsFalling());
        Assert.True(dropped.Position.Y >= startY);
    }

    [Fact]
    public void AFallingGruntDoesNotWalkUntilItHasLanded()
    {
        var playField = CreateFieldInPlay();
        var grunt = new Grunt(TestEntityParams.Create(new Random(1)), new IntVector2(300, 100), 1);
        grunt.BeginFall(100 + 40);

        for (var tick = 0; tick < 4; tick++)
            grunt.Update(OneTickGameTime, playField);

        Assert.True(grunt.IsFalling());
        Assert.Equal(300, grunt.Position.X);
        Assert.Equal(100 + 4 * GorfTuning.FallPixelsPerTick, grunt.Position.Y);
    }

    [Fact]
    public void AGorfGivenALine_SaysItOnceWhenItFirstAppears_AndNeverAgain()
    {
        var playField = CreateFieldInPlay();
        var lines = new List<GorfLine>();
        playField.GorfLineSayer.SetSayLine(lines.Add);
        var gorf = new Gorf(TestEntityParams.Create(new Random(3)), new GorfPlayfieldParams(playField.GetPlayfieldBounds()), new GorfDropParams(10, 0, 0), GorfLine.GorfianDoom);
        playField.PlayfieldEntities.Gorfs.Add(gorf);
        Assert.Empty(lines); // not before it appears

        for (var tick = 0; tick < 200; tick++)
            playField.Update(OneTickGameTime);

        Assert.Equal([GorfLine.GorfianDoom], lines);
    }

    [Fact]
    public void AGorfGivenNoLine_SaysNothing()
    {
        var playField = CreateFieldInPlay();
        var lines = new List<GorfLine>();
        playField.GorfLineSayer.SetSayLine(lines.Add);
        playField.PlayfieldEntities.Gorfs.Add(CreateRandomGorf(playField, 4));

        for (var tick = 0; tick < 200; tick++)
            playField.Update(OneTickGameTime);

        Assert.Empty(lines);
    }

    [Fact]
    public void AGruntIsNeverDroppedOntoAnElectrode_ItsDropWaitsUntilGorfHasMovedOn()
    {
        var playField = CreateFieldInPlay(new WaveParams(1, 0));
        var gorf = new Gorf(TestEntityParams.Create(new Random(3)), new GorfPlayfieldParams(playField.GetPlayfieldBounds()), new GorfDropParams(4, 15));
        playField.PlayfieldEntities.Gorfs.Add(gorf);
        var bodyHeight = ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.GorfCollisionSize.Height);
        var gruntWidth = ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.GruntCollisionSize.Width);
        var bounds = playField.GetPlayfieldBounds();
        var groundTop = gorf.Position.Y;

        // Electrodes right under the middle of Gorf's way across, so the drops that fall there must wait.
        var electrodes = AddRowOfElectrodes(playField, new IntVector2(bounds.X + bounds.Width / 2, groundTop + bodyHeight / 2));

        var known = new HashSet<Grunt>();
        for (var tick = 0; tick < 6000 && (gorf.IsAlive() || playField.PlayfieldEntities.Gorfs.Any(other => other.IsAlive())); tick++)
        {
            playField.Update(OneTickGameTime);
            foreach (var grunt in playField.PlayfieldEntities.Grunts.Where(grunt => known.Add(grunt)))
            {
                var column = new Rectangle(grunt.Position.X, grunt.Position.Y, gruntWidth, groundTop + bodyHeight - grunt.Position.Y);
                Assert.DoesNotContain(electrodes, electrode => electrode.GetBounds().Intersects(column));
            }
        }

        Assert.True(known.Count > 5, "Gorf should still drop grunts, in the clear places");
    }

    [Fact]
    public void AHopIsAnArchThatLeavesTheGroundPeaksHalfWayAndLandsWhereItLeft_WithoutTrigonometry()
    {
        const int hopSteps = 16;
        const int height = 16;

        Assert.Equal(0, GorfPath.GetHopHeight(0, hopSteps, height));
        Assert.Equal(height, GorfPath.GetHopHeight(hopSteps / 2, hopSteps, height));
        Assert.Equal(0, GorfPath.GetHopHeight(hopSteps, hopSteps, height));

        for (var step = 0; step <= hopSteps; step++)
        {
            var up = GorfPath.GetHopHeight(step, hopSteps, height);
            Assert.InRange(up, 0, height);
            Assert.Equal(up, GorfPath.GetHopHeight(hopSteps - step, hopSteps, height));
            if (step > 0 && step <= hopSteps / 2)
                Assert.True(up >= GorfPath.GetHopHeight(step - 1, hopSteps, height));
        }
    }

    [Fact]
    public void AWaveOnlyHoldsSoManyGrunts_SoAFullOneGetsFewerOrNone()
    {
        // The wave's grunt count is 2, but a wave always holds at least six: three stops of six drop one burst and no more.
        var (playField, _) = RunAGorfAcross(new WaveParams(1, 2), 12, 0, 0, 11, 11, 11);

        Assert.Equal(GorfTuning.MinGruntCount, playField.PlayfieldEntities.Grunts.Count(entity => !entity.IsDead()));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(9, 5)]
    [InlineData(11, 6)]
    public void EachStopDropsHalfTheRandomNumberRoundedUp_AsASpheroidPicksItsEnforcers_UpToSix(int randomNumber, int expected)
    {
        // The field has no grunts of its own and a maximum of 30, so nothing holds the drops back.
        var (playField, _) = RunAGorfAcross(new WaveParams(1, 30), 12, 0, 0, randomNumber, randomNumber, randomNumber);

        Assert.Equal(3 * expected, playField.PlayfieldEntities.Grunts.Count(entity => !entity.IsDead()));
    }

    [Fact]
    public void EveryHopIsSixteenPixelsHigh_ForNow()
    {
        Assert.Equal(16, GorfTuning.HopRows);
        Assert.Equal(16, GorfPath.GetHopHeight(GorfTuning.HopSteps / 2, GorfTuning.HopSteps, GorfTuning.HopRows));
    }

    [Fact]
    public void ItCrossesTheWholeScreenAndThenIsGone_WithNoScore()
    {
        var playField = CreateFieldInPlay();
        var gorf = CreateRandomGorf(playField, 3);
        playField.PlayfieldEntities.Gorfs.Add(gorf);
        var scoreBefore = playField.PlayfieldPlayers.FirstPlayerState.ScoreBoard.Score;

        var ticks = RunUntilGone(playField, gorf);

        Assert.False(gorf.IsAlive());
        Assert.InRange(ticks, 1, 2999);
        Assert.True(gorf.Position.X >= playField.GetPlayfieldBounds().Right -
            GorfTuning.StepPixels);
        Assert.Equal(scoreBefore, playField.PlayfieldPlayers.FirstPlayerState.ScoreBoard.Score);
    }

    [Fact]
    public void ItHopsAcrossInJumpsOfTheSameHeight_AndLandsOnTheGroundBetweenThem()
    {
        var playField = CreateFieldInPlay();
        var gorf = CreateRandomGorf(playField, 21);
        var groundY = gorf.Position.Y;
        var startX = gorf.Position.X;
        const int stepPixels = GorfTuning.StepPixels;
        var highestSeen = 0;
        var peaks = new List<int>();
        var peakOfThisHop = 0;
        var lastLanding = 0;

        for (var tick = 0; tick < 3000 && gorf.IsAlive(); tick++)
        {
            gorf.Update(OneTickGameTime, playField);
            var risen = groundY - gorf.Position.Y;
            highestSeen = Math.Max(highestSeen, risen);
            peakOfThisHop = Math.Max(peakOfThisHop, risen);
            Assert.InRange(risen, 0, ScreenSize.ToPortPixelsFromArcadePixels(GorfTuning.HopRows));

            var stepsTaken = Math.Abs(gorf.Position.X - startX) / stepPixels;
            if (stepsTaken > 0 && stepsTaken % GorfTuning.HopSteps == 0 && stepsTaken != lastLanding)
            {
                lastLanding = stepsTaken;
                Assert.Equal(0, risen);
                peaks.Add(peakOfThisHop);
                peakOfThisHop = 0;
            }
        }

        Assert.Equal(ScreenSize.ToPortPixelsFromArcadePixels(GorfTuning.HopRows), highestSeen);
        Assert.True(peaks.Count > 3);
        Assert.All(peaks.Distinct(),
            peak => Assert.Equal(ScreenSize.ToPortPixelsFromArcadePixels(GorfTuning.HopRows), peak));
    }

    [Fact]
    public void ItStartsJustOffTheScreenOnARandomSide_AtARandomHeight()
    {
        var playField = CreateFieldInPlay();
        var playfield = playField.GetPlayfieldBounds();

        var fromTheLeft = CreateGorf(playField, 0, 0, 0);
        var fromTheRight = CreateGorf(playField, 1, 0, 0);

        Assert.True(fromTheLeft.GetBounds().Right <= playfield.X);
        Assert.True(fromTheRight.GetBounds().X >= playfield.Right);

        var high = CreateGorf(playField, 0, 0, 0);
        var low = CreateGorf(playField, 0, 50, 0);
        Assert.True(high.Position.Y < low.Position.Y);
        Assert.True(low.Position.Y + low.GetBounds().Height <= playfield.Bottom);
    }

    [Fact]
    public void ItStopsThreeTimesOnTheWay_EvenlySpaced()
    {
        var playField = CreateFieldInPlay();

        Assert.Equal(GorfTuning.DropStops, CreateGorf(playField, 0, 0).GetDropStopsRemaining());
        Assert.Equal(3, GorfTuning.DropStops);
    }

    [Fact]
    public void ItSwapsToTheOtherFrameEveryEightArcadeFrames_AndBackAgain()
    {
        var playField = CreateFieldInPlay();
        var gorf = CreateGorf(playField, 0, 0, 0);
        var ticksPerFrame = ArcadeClock.ToPortTicksRoundedUp(GorfTuning.AnimationIntervalArcadeFrames);
        Assert.Equal(0, gorf.AnimationFrameIndex);

        for (var tick = 0; tick < ticksPerFrame; tick++)
            gorf.Update(OneTickGameTime, playField);

        Assert.Equal(1, gorf.AnimationFrameIndex);

        for (var tick = 0; tick < ticksPerFrame; tick++)
            gorf.Update(OneTickGameTime, playField);

        Assert.Equal(0, gorf.AnimationFrameIndex);
    }

    [Fact]
    public void ThePlayersBoxIsAvoided_SoGorfIsNeverOnACollisionCourseWithThePlayerWhenItAppears()
    {
        var playField = CreateFieldInPlay();
        var bounds = playField.GetPlayfieldBounds();
        var playerBox = playField.Player.GetBounds();
        var bodyHeight = ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.GorfCollisionSize.Height);
        var hop = ScreenSize.ToPortPixelsFromArcadePixels(GorfTuning.HopRows);

        for (var seed = 0; seed < 300; seed++)
        {
            var gorf = new Gorf(TestEntityParams.Create(new Random(seed)), new GorfPlayfieldParams(bounds, playerBox), new GorfDropParams(10, 0, 0));

            var top = gorf.Position.Y - hop;
            var bottom = gorf.Position.Y + bodyHeight;
            Assert.True(bottom < playerBox.Y || top > playerBox.Bottom, $"seed {seed}: Gorf's level meets the player's");
        }
    }

    [Fact]
    public void TheSpeechLinesGorfCanSayInTheFirstWave_AreAllRealLinesOfTheSpeechVoice()
    {
        Assert.Equal(6, GorfTuning.IntroAppearanceLines.Count);
        Assert.All(GorfTuning.IntroAppearanceLines, line =>
            Assert.Contains(GorfVoice.GetLineName(line), SpeechFolders.GetLineNames(SpeechFolders.Gorf)));
    }

    [Fact]
    public void WithoutAPlayerToAvoid_GorfCanAppearOnThePlayersLevel()
    {
        var playField = CreateFieldInPlay();
        var bounds = playField.GetPlayfieldBounds();
        var playerBox = playField.Player.GetBounds();
        var bodyHeight = ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.GorfCollisionSize.Height);
        var hop = ScreenSize.ToPortPixelsFromArcadePixels(GorfTuning.HopRows);

        var meetsThePlayer = Enumerable.Range(0, 300)
            .Select(seed => new Gorf(TestEntityParams.Create(new Random(seed)), new GorfPlayfieldParams(bounds), new GorfDropParams(10)))
            .Any(gorf => gorf.Position.Y + bodyHeight >= playerBox.Y && gorf.Position.Y - hop <= playerBox.Bottom);

        Assert.True(meetsThePlayer);
    }

    private static List<Electrode> AddRowOfElectrodes(PlayField playField, IntVector2 middle)
    {
        var electrodes = new List<Electrode>();
        for (var x = middle.X - 60; x < middle.X + 60; x += 16)
        {
            var electrode = new Electrode(TestTextures.SharedTextureSet, NullGameEvents.Instance, new IntVector2(x, middle.Y));
            electrodes.Add(electrode);
            playField.PlayfieldEntities.Electrodes.Add(electrode);
        }

        return electrodes;
    }

    private static PlayField CreateFieldInPlay(WaveParams? waveParams = null)
    {
        var playField = new PlayFieldBuilder().WithParameters(waveParams ?? new WaveParams(1)).WithSeed(5).Build();
        for (var tick = 0; tick < 400 && playField.RobotsFrozen(); tick++)
            playField.Update(OneTickGameTime);

        return playField;
    }

    /// <summary>A Gorf whose random numbers are chosen: the side, the ground's height and the drops.</summary>
    private static Gorf CreateGorf(PlayField playField, params int[] randomNumbers)
    {
        return new Gorf(TestEntityParams.Create(new ScriptedRandom(randomNumbers)), new GorfPlayfieldParams(playField.GetPlayfieldBounds()), new GorfDropParams(10));
    }

    /// <summary>A Gorf that picks at random as a real game would, for the tests that run it right across.</summary>
    private static Gorf CreateRandomGorf(PlayField playField, int seed)
    {
        return new Gorf(TestEntityParams.Create(new Random(seed)), new GorfPlayfieldParams(playField.GetPlayfieldBounds()), new GorfDropParams(10));
    }

    /// <summary>Builds a field, puts a Gorf with these random numbers on it, and runs it right across.</summary>
    private static (PlayField PlayField, Gorf Gorf) RunAGorfAcross(WaveParams waveParams, int maxDropsX2,
        params int[] randomNumbers)
    {
        return RunAGorfAcrossDroppingExactly(waveParams, maxDropsX2, 0, randomNumbers);
    }

    private static (PlayField PlayField, Gorf Gorf) RunAGorfAcrossDroppingExactly(WaveParams waveParams,
            int maxDropsX2, int gruntDropCount, params int[] randomNumbers)
    {
        var playField = CreateFieldInPlay(waveParams);
        foreach (var grunt in
                 playField.PlayfieldEntities.Grunts
                     .ToList())
            grunt.Kill(); // the wave's own grunts: only the ones Gorf drops are counted

        var gorf = new Gorf(TestEntityParams.Create(new ScriptedRandom(randomNumbers)), new GorfPlayfieldParams(playField.GetPlayfieldBounds()), new GorfDropParams(maxDropsX2, gruntDropCount));
        playField.PlayfieldEntities.Gorfs.Add(gorf);
        RunUntilGone(playField, gorf);
        return (playField, gorf);
    }

    /// <summary>Runs the field until the Gorf is gone, and counts the ticks it took (or gives up).</summary>
    private static int RunUntilGone(PlayField playField, Gorf gorf)
    {
        var ticks = 0;
        while (gorf.IsAlive() && ticks < 3000)
        {
            playField.Update(OneTickGameTime);
            ticks++;
        }

        return ticks;
    }
}
