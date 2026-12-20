using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Enemies.EvilOttos;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.Players;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Models;
using Robotron2084.Session;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Entities.Enemies.EvilOttos;

/// <summary>The EvilOtto chases one player and no other (port only; notes §167).</summary>
public sealed class EvilOttoTests
{
    private static readonly int HopPixels = ScreenSize.ToPortPixelsFromArcadePixels(EvilOttoTuning.HopRows);

    private static readonly GameTime OneTick = new(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60.0));

    [Fact]
    public void ItIsTheRedOfTheGrunts_UnlessItIsGivenAnotherColour()
    {
        var playField = CreateTwoPlayerField(3);

        var redEvilOtto = new EvilOtto(playField.EntityParams, new IntVector2(100, 100), playField.Player);
        var greenEvilOtto = new EvilOtto(playField.EntityParams, new IntVector2(100, 100), playField.Player, Color.Green);

        Assert.Equal(new Color(240, 0, 0), EvilOtto.DefaultColour);
        Assert.Equal(EvilOtto.DefaultColour, redEvilOtto.Colour);
        Assert.Equal(Color.Green, greenEvilOtto.Colour);
    }

    [Fact]
    public void ItGoesStraightForItsOwnPlayer_EvenWithTheOtherOneNearer()
    {
        var playField = CreateTwoPlayerField(3);
        var secondPlayer = playField.Players[1];
        var bounds = playField.GetPlayfieldBounds();
        var evilOtto = AddEvilOtto(playField, new IntVector2(bounds.X, playField.Player.Position.Y), secondPlayer);

        for (var tick = 0; tick < ArcadeClock.PortTicksPerSecond * 20; tick++)
            evilOtto.Update(OneTick, playField);

        Assert.InRange(Math.Abs(evilOtto.GetBounds().Center.X - secondPlayer.GetBounds().Center.X), 0, 1);
        Assert.InRange(secondPlayer.GetBounds().Center.Y - evilOtto.GetBounds().Center.Y, -1, HopPixels + 1);
    }

    [Fact]
    public void ItBounces_LandingAfterEveryHop()
    {
        var heights = Enumerable.Range(1, EvilOttoTuning.HopSteps * 2).Select(EvilOtto.GetHopRisePixels).ToArray();

        Assert.Equal(HopPixels, heights.Max());
        Assert.Equal(0, heights[EvilOttoTuning.HopSteps - 1]);
        Assert.Equal(heights.Take(EvilOttoTuning.HopSteps), heights.Skip(EvilOttoTuning.HopSteps));
    }

    [Fact]
    public void ItTouchesThePlayerItIsOver_WhereverItIsInAHop()
    {
        var playField = CreateTwoPlayerField(3);
        var player = playField.Player;
        var evilOtto = AddEvilOtto(playField, player.Position, player);
        var heightsSeen = new HashSet<int>();

        for (var tick = 0; tick < ArcadeClock.PortTicksPerSecond * 2; tick++)
        {
            evilOtto.Update(OneTick, playField);
            heightsSeen.Add(evilOtto.Position.Y);
            Assert.True(evilOtto.GetBounds().Intersects(player.GetBounds()));
        }

        Assert.True(heightsSeen.Count > 1);
    }

    [Fact]
    public void AHopNeverGoesIntoTheWall()
    {
        var playField = CreateTwoPlayerField(3);
        var bounds = playField.GetPlayfieldBounds();
        var evilOtto = AddEvilOtto(playField, new IntVector2(bounds.X, bounds.Y), playField.Player);

        for (var tick = 0; tick < ArcadeClock.PortTicksPerSecond; tick++)
        {
            evilOtto.Update(OneTick, playField);
            Assert.True(bounds.Contains(evilOtto.GetBounds()));
        }
    }

    [Fact]
    public void ItIsSlowerThanAPlayer_EvenAtItsFastest()
    {
        var pixelsPerSecond = EvilOttoTuning.StepPixels * ArcadeClock.ClockUnitsPerSecond / EvilOttoTuning.MinStepIntervalClockUnits;

        Assert.True(pixelsPerSecond < Math.Min(PlayerTuning.PlayerSpeedX, PlayerTuning.PlayerSpeedY) * ArcadeClock.PortTicksPerSecond);
    }

    [Fact]
    public void ItCoversMoreGroundTheLongerItHasBeenOn()
    {
        var playField = CreateTwoPlayerField(3);
        var evilOtto = AddEvilOtto(playField, new IntVector2(playField.GetPlayfieldBounds().X, playField.Player.Position.Y), playField.Player);
        const int ticks = ArcadeClock.PortTicksPerSecond * 4;

        var start = evilOtto.Position.X;
        Update(evilOtto, playField, ticks);
        var pixelsAtFirst = evilOtto.Position.X - start;
        Update(evilOtto, playField, ArcadeClock.PortTicksPerSecond);
        start = evilOtto.Position.X;
        Update(evilOtto, playField, ticks);

        Assert.True(evilOtto.Position.X - start > pixelsAtFirst);
    }

    [Fact]
    public void ItsHopsDoNotGetFaster()
    {
        // Five hops are a whole number of ticks, so every five look the same.
        const int ticksInFiveHops = 5 * EvilOttoTuning.HopSteps * EvilOttoTuning.BeatIntervalArcadeFrames * ArcadeClock.PortTicksPerSecond /
                                    ArcadeClock.ArcadeFramesPerSecond;
        var playField = CreateTwoPlayerField(1);
        var evilOtto = AddEvilOtto(playField, new IntVector2(100, 100), playField.Players[1]);
        playField.Players[1].TakeOutOfPlay();

        var heightsAtFirst = GetHeights(evilOtto, playField, ticksInFiveHops);
        Update(evilOtto, playField, ticksInFiveHops * 10);

        Assert.Equal(heightsAtFirst, GetHeights(evilOtto, playField, ticksInFiveHops));
    }

    [Fact]
    public void ItStaysInsideTheWall()
    {
        var bounds = PlayFieldBuilder.DefaultBounds;
        var corner = new IntVector2(bounds.X, bounds.Y);

        Assert.Equal(corner, EvilOtto.GetNextPosition(corner, new Rectangle(bounds.X, bounds.Y, 1, 1), bounds));
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(0, false)]
    public void ItBouncesOnTheSpotForAPlayerWhoIsComingBack_AndLeavesOneWhoIsOut(int lives, bool isStillThere)
    {
        var playField = CreateTwoPlayerField(lives);
        var secondPlayer = playField.Players[1];
        var position = new IntVector2(100, 100);
        var evilOtto = AddEvilOtto(playField, position, secondPlayer);
        secondPlayer.TakeOutOfPlay();

        for (var tick = 0; tick < ArcadeClock.PortTicksPerSecond; tick++)
            evilOtto.Update(OneTick, playField);

        Assert.Equal(isStillThere, evilOtto.IsAlive());
        Assert.Equal(position.X, evilOtto.Position.X);
        Assert.InRange(position.Y - evilOtto.Position.Y, 0, HopPixels);
    }

    private static EvilOtto AddEvilOtto(PlayField playField, IntVector2 position, Player targetPlayer)
    {
        var evilOtto = new EvilOtto(playField.EntityParams, position, targetPlayer);
        playField.PlayfieldEntities.EvilOttos.Add(evilOtto);
        return evilOtto;
    }

    private static List<int> GetHeights(EvilOtto evilOtto, PlayField playField, int ticks)
    {
        var heights = new List<int>();
        for (var tick = 0; tick < ticks; tick++)
        {
            evilOtto.Update(OneTick, playField);
            heights.Add(evilOtto.Position.Y);
        }

        return heights;
    }

    private static void Update(EvilOtto evilOtto, PlayField playField, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
            evilOtto.Update(OneTick, playField);
    }

    private static PlayField CreateTwoPlayerField(int secondPlayerLives)
    {
        var playField = new PlayFieldBuilder()
            .WithParameters(new WaveParams(2, HulkCount: 1))
            .WithSecondPlayer(new PlayerStateParams(new FakeInputSource(), new LivesCounter(secondPlayerLives), new ScoreBoard(0)))
            .Build();
        playField.SkipWaveStart();
        return playField;
    }
}
