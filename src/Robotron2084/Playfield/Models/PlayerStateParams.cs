using Robotron2084.Input;
using Robotron2084.Session;

namespace Robotron2084.Playfield.Models;

/// <summary>What a playfield needs to put a player on it: their controls, their lives and their score.</summary>
public sealed record PlayerStateParams
{
    /// <summary>Makes the parameters for one player.</summary>
    /// <param name="playerInputSource">Where the player's moves come from.</param>
    /// <param name="livesCounter">The player's count of lives, which the playfield's player changes.</param>
    /// <param name="scoreBoard">The player's score board, which the playfield adds to for their kills and rescues.</param>
    /// <exception cref="ArgumentNullException">Any of them is null.</exception>
    public PlayerStateParams(IPlayerInputSource playerInputSource, LivesCounter livesCounter, ScoreBoard scoreBoard)
    {
        ArgumentNullException.ThrowIfNull(playerInputSource);
        ArgumentNullException.ThrowIfNull(livesCounter);
        ArgumentNullException.ThrowIfNull(scoreBoard);

        PlayerInputSource = playerInputSource;
        LivesCounter = livesCounter;
        ScoreBoard = scoreBoard;
    }

    /// <summary>Where the player's moves come from.</summary>
    public IPlayerInputSource PlayerInputSource { get; }

    /// <summary>The player's count of lives, which the playfield's player changes.</summary>
    public LivesCounter LivesCounter { get; }

    /// <summary>The player's score board, which the playfield adds to for their kills and rescues.</summary>
    public ScoreBoard ScoreBoard { get; }
}
