using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Entities.Enemies.Electrodes.Models;
using Robotron2084.Entities.FamilyMembers;
using Robotron2084.Events.Models;
using Robotron2084.Input.Models;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Models;
using Robotron2084.Session;
using Robotron2084.Tests.Events;
using Xunit;

namespace Robotron2084.Tests.Playfield;

/// <summary>
///     A rescue denies the other player only when both players were going for the same family member. Player 1 makes each
///     rescue. Player 2 starts 16 arcade pixels to the right of player 1, on the far side from the family member.
/// </summary>
public sealed class DeniedRescuesTests
{
    private static readonly IntVector2 Left = new(-1, 0);
    private static readonly IntVector2 DownLeft = new(-1, 1);
    private static readonly GameTime TickGameTime = new(TimeSpan.FromMilliseconds(16), TimeSpan.FromMilliseconds(16));

    /// <summary>Where the family member stands, from player 1, in arcade pixels: touching them, to the left and a little down.</summary>
    private static readonly IntVector2 TouchingPlayerOne = new(-5, 4);

    [Theory]
    [InlineData(-1, 0, -1, 0, true)] // Both go for them.
    [InlineData(-1, 0, -1, 1, true)] // Player 2 goes for them diagonally.
    [InlineData(-1, 0, 0, 0, false)] // Player 2 stands still.
    [InlineData(-1, 0, 1, 0, false)] // Player 2 goes away from them.
    [InlineData(-1, 0, 0, 1, false)] // Player 2 goes another way.
    [InlineData(0, 0, -1, 0, false)] // The family member walked into player 1, who stands still.
    [InlineData(1, 0, -1, 0, false)] // Player 1 goes away from them.
    public void ARescueIsDenied_OnlyWhenBothPlayersAreGoingForThem(int rescuerX, int rescuerY, int otherX, int otherY, bool isDenied)
    {
        var (playField, events) = CreateField(new IntVector2(rescuerX, rescuerY), new IntVector2(otherX, otherY));
        AddFamilyMember(playField, playField.Players[0].Position, TouchingPlayerOne);

        playField.Update(TickGameTime);

        AssertRescue(playField, events, isDenied);
    }

    [Fact]
    public void APlayerGoingForANearerFamilyMember_IsNotDenied()
    {
        var (playField, events) = CreateField(Left, DownLeft);
        AddFamilyMember(playField, playField.Players[0].Position, TouchingPlayerOne);
        AddFamilyMember(playField, playField.Players[1].Position, new IntVector2(-6, 14));

        playField.Update(TickGameTime);

        AssertRescue(playField, events, false);
    }

    [Theory]
    [InlineData(20, true)]
    [InlineData(47, true)] // Exactly a second's run away.
    [InlineData(48, false)] // One tick more.
    public void APlayerWhoCouldNotReachThemInASecond_IsNotDenied(int ticksOfRunningAway, bool isDenied)
    {
        var firstInput = new FakeInputSource();
        var secondInput = new FakeInputSource(new PlayerInputState(new IntVector2(1, 0), false));
        var (playField, events) = CreateField(firstInput, secondInput);
        for (var tick = 0; tick < ticksOfRunningAway; tick++)
            playField.Update(TickGameTime);
        firstInput.State = new PlayerInputState(Left, false);
        secondInput.State = new PlayerInputState(Left, false);
        AddFamilyMember(playField, playField.Players[0].Position, TouchingPlayerOne);

        playField.Update(TickGameTime);

        AssertRescue(playField, events, isDenied);
    }

    [Fact]
    public void APlayerWhoWouldRunPastUnderneathThem_IsNotDenied()
    {
        // Player 2 goes down far enough that the family member is ahead and above, but clear of the way they then run.
        var firstInput = new FakeInputSource();
        var secondInput = new FakeInputSource(new PlayerInputState(new IntVector2(0, 1), false));
        var (playField, events) = CreateField(firstInput, secondInput);
        for (var tick = 0; tick < 20; tick++)
            playField.Update(TickGameTime);
        firstInput.State = new PlayerInputState(Left, false);
        secondInput.State = new PlayerInputState(Left, false);
        AddFamilyMember(playField, playField.Players[0].Position, TouchingPlayerOne);

        playField.Update(TickGameTime);

        AssertRescue(playField, events, false);
    }

    [Fact]
    public void APlayerAnIndestructibleElectrodeWouldStop_IsNotDenied()
    {
        var firstInput = new FakeInputSource();
        var secondInput = new FakeInputSource(new PlayerInputState(new IntVector2(1, 0), false));
        var (playField, events) = CreateField(firstInput, secondInput);
        for (var tick = 0; tick < 30; tick++)
            playField.Update(TickGameTime);
        firstInput.State = new PlayerInputState(Left, false);
        secondInput.State = new PlayerInputState(Left, false);
        AddFamilyMember(playField, playField.Players[0].Position, TouchingPlayerOne);
        var betweenThem = playField.Players[0].Position + (new IntVector2(20, 0) * ScreenSize.PortPixelsPerArcadePixel);
        playField.PlayfieldEntities.IndestructibleElectrodes.Add(
            new IndestructibleElectrode(playField.TextureSet, betweenThem, IndestructibleElectrodeTypes.Find(ExtendedElectrodeType.Block)!));

        playField.Update(TickGameTime);

        AssertRescue(playField, events, false);
    }

    [Fact]
    public void APlayerWhoIsDying_IsNotDenied()
    {
        var (playField, events) = CreateField(Left, Left);
        playField.Update(TickGameTime);
        playField.Players[1].StartDeathForTesting();
        AddFamilyMember(playField, playField.Players[0].Position, TouchingPlayerOne);

        playField.Update(TickGameTime);

        AssertRescue(playField, events, false);
    }

    [Fact]
    public void WithOnePlayer_NobodyIsDenied()
    {
        var events = new RecordingGameEvents();
        var playField = new PlayFieldBuilder().WithInput(new FakeInputSource(new PlayerInputState(Left, false))).WithGameEvents(events).Build();
        playField.SkipWaveStart();
        AddFamilyMember(playField, playField.Players[0].Position, TouchingPlayerOne);

        playField.Update(TickGameTime);

        AssertRescue(playField, events, false);
    }

    private static void AddFamilyMember(PlayField playField, IntVector2 from, IntVector2 offsetArcadePixels)
    {
        var offset = offsetArcadePixels * ScreenSize.PortPixelsPerArcadePixel;
        playField.PlayfieldEntities.FamilyList.Add(
            new FamilyMember(TestEntityParams.Create(new Random(1)), from + offset, FamilyMemberKind.Mommy));
    }

    /// <summary>Checks that one family member was rescued, and whether that denied the other player.</summary>
    private static void AssertRescue(PlayField playField, RecordingGameEvents events, bool isDenied)
    {
        Assert.Equal(1, playField.PlayfieldPlayers.FirstPlayerState.RescuesThisLife);
        Assert.Equal(isDenied ? 1 : 0, events.Events.Count(gameEvent => gameEvent.Kind == GameEventKind.RescueDenied));
    }

    private static (PlayField PlayField, RecordingGameEvents Events) CreateField(IntVector2 firstMove, IntVector2 secondMove)
    {
        return CreateField(new FakeInputSource(new PlayerInputState(firstMove, false)),
            new FakeInputSource(new PlayerInputState(secondMove, false)));
    }

    private static (PlayField PlayField, RecordingGameEvents Events) CreateField(FakeInputSource firstInput, FakeInputSource secondInput)
    {
        var events = new RecordingGameEvents();
        var playField = new PlayFieldBuilder()
            .WithInput(firstInput)
            .WithSecondPlayer(new PlayerStateParams(secondInput, new LivesCounter(3), new ScoreBoard(0)))
            .WithGameEvents(events)
            .Build();
        playField.SkipWaveStart();
        return (playField, events);
    }
}
