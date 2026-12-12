using Robotron2084.Input;
using Robotron2084.Score;

namespace Robotron2084.Level.Models;

/// <summary>What a field needs to put a player on it: their controls, their lives and their score.</summary>
/// <param name="PlayerInputSource">Where the player's moves come from.</param>
/// <param name="LivesCounter">The player's count of lives, which the field's player changes.</param>
/// <param name="ScoreBoard">The player's score board, which the field adds to for their kills and rescues.</param>
public sealed record PlayerStateParams(IPlayerInputSource PlayerInputSource, LivesCounter LivesCounter, ScoreBoard ScoreBoard);
