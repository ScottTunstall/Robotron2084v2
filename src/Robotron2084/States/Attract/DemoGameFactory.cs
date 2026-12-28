using System.Collections.Immutable;
using Robotron2084.Persistence;
using Robotron2084.Session;
using Robotron2084.Session.Models;
using Robotron2084.Tuning;
using Robotron2084.Waves;

namespace Robotron2084.States.Attract;

/// <summary>
///     Makes the games the machine plays by itself in attract mode, a different kind each time: the CLASSIC one-player game,
///     then the EXTENDED game with two players together, and round again.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             The CLASSIC game is the arcade's demo, from wave 1 (notes §94). The EXTENDED one is port only (notes §187). It starts at
///             the first wave whose robots come in through doors.
///         </item>
///         <item>
///             There is one for as long as the program runs, so that a game played in between does not start the turns again. The
///             screens share it (<see cref="States.Models.GameStateParams" />).
///         </item>
///         <item>Every player is driven by a <see cref="DemoPlayerInputSource" /> of their own. The settings are the factory ones, whatever the player has chosen.</item>
///     </list>
/// </remarks>
public sealed class DemoGameFactory
{
    /// <summary>What makes each kind of game, in the order they are shown.</summary>
    private readonly ImmutableArray<Func<GameSession>> _createDemoGames;

    private readonly Random _random;
    private int _nextDemoGameIndex;

    /// <summary>Makes a factory whose first game is the CLASSIC one.</summary>
    /// <param name="random">The game's shared source of random numbers, which the players use.</param>
    /// <exception cref="ArgumentNullException"><paramref name="random" /> is null.</exception>
    public DemoGameFactory(Random random)
    {
        ArgumentNullException.ThrowIfNull(random);

        _random = random;
        _createDemoGames = [CreateClassicOnePlayer, CreateExtendedTwoPlayerSimultaneous];
    }

    /// <summary>Makes a new game of the kind whose turn it is. The next call makes the next kind.</summary>
    /// <exception cref="PersistenceException">The wave table's file cannot be read, or has waves in it that cannot be played.</exception>
    public GameSession Create()
    {
        var createDemoGame = _createDemoGames[_nextDemoGameIndex];
        _nextDemoGameIndex = (_nextDemoGameIndex + 1) % _createDemoGames.Length;
        return createDemoGame();
    }

    /// <summary>Makes the arcade's demo: one player, from wave 1. It does not use up a turn.</summary>
    public GameSession CreateClassicOnePlayer()
    {
        return GameSession.CreateNewGame(GameMode.OnePlayer, new DemoPlayerInputSource(_random, 1), gameSettings: CreateGameSettings(GameStyle.Classic));
    }

    /// <summary>Makes a game with two players on the playfield together, from the first wave with doors, or from wave 1 when no wave has any. It does not use up a turn.</summary>
    /// <exception cref="PersistenceException">The wave table's file cannot be read, or has waves in it that cannot be played.</exception>
    public GameSession CreateExtendedTwoPlayerSimultaneous()
    {
        const GameMode gameMode = GameMode.TwoPlayerSimultaneous;
        var firstWaveWithDoors = WaveTables.GetExtended(gameMode).GetFirstWaveWithDoors();
        return GameSession.CreateNewGame(
            gameMode,
            new DemoPlayerInputSource(_random, 1),
            new DemoPlayerInputSource(_random, 2),
            gameSettings: CreateGameSettings(GameStyle.Extended),
            startingWave: firstWaveWithDoors ?? PlayerTuning.StartingWaveNumber);
    }

    /// <summary>Makes the factory settings for a game style.</summary>
    /// <param name="gameStyle">The game style.</param>
    private static GameSettings CreateGameSettings(GameStyle gameStyle)
    {
        var gameSettings = GameSettings.CreateFactoryDefaults();
        gameSettings.GameStyle = gameStyle;
        return gameSettings;
    }
}
