using System.Collections.Immutable;
using Robotron2084.Session.Models;

namespace Robotron2084.Session;

/// <summary>Which game modes each game style can be played in. Everything that starts a game asks here first.</summary>
public static class PlayableGameModes
{
    /// <summary>Gets the game modes a style can be played in, in the order the menu page steps through them.</summary>
    /// <param name="gameStyle">The game style.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="gameStyle" /> is not a game style.</exception>
    /// <remarks>The arcade has no game with two players on the field at once, so CLASSIC has none (notes §180).</remarks>
    public static ImmutableArray<GameMode> Get(GameStyle gameStyle)
    {
        return gameStyle switch
        {
            GameStyle.Classic => [GameMode.OnePlayer, GameMode.TwoPlayerAlternate],
            GameStyle.Extended => [GameMode.OnePlayer, GameMode.TwoPlayerAlternate, GameMode.TwoPlayerSimultaneous],
            _ => throw new ArgumentOutOfRangeException(nameof(gameStyle), gameStyle, "Not a game style.")
        };
    }

    /// <summary>Says whether a style can be played in a mode.</summary>
    /// <param name="gameStyle">The game style.</param>
    /// <param name="gameMode">The game mode.</param>
    public static bool IsPlayable(GameStyle gameStyle, GameMode gameMode)
    {
        return Get(gameStyle).Contains(gameMode);
    }

    /// <summary>Gets the game mode to go to when the game style changes: the same one, or the style's last when it does not have it.</summary>
    /// <param name="gameStyle">The new game style.</param>
    /// <param name="gameMode">The game mode before.</param>
    public static GameMode GetClosest(GameStyle gameStyle, GameMode gameMode)
    {
        return IsPlayable(gameStyle, gameMode) ? gameMode : Get(gameStyle)[^1];
    }
}
