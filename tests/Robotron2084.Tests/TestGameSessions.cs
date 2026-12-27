using Robotron2084.Input;
using Robotron2084.Persistence;
using Robotron2084.Session;
using Robotron2084.Session.Models;

namespace Robotron2084.Tests;

/// <summary>Makes games for the tests that need one of a particular kind.</summary>
internal static class TestGameSessions
{
    /// <summary>Starts a two-player simultaneous game. It is an EXTENDED one, because CLASSIC has no such game.</summary>
    /// <param name="firstPlayerInputSource">The first player's controls, or null for ones nobody touches.</param>
    public static GameSession CreateTwoPlayerSimultaneous(IPlayerInputSource? firstPlayerInputSource = null)
    {
        var gameSettings = GameSettings.CreateFactoryDefaults();
        gameSettings.GameStyle = GameStyle.Extended;
        return GameSession.CreateNewGame(GameMode.TwoPlayerSimultaneous, firstPlayerInputSource ?? new FakeInputSource(), new FakeInputSource(),
            gameSettings: gameSettings);
    }
}
