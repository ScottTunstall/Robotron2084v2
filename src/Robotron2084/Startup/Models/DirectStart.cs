using Robotron2084.Session.Models;

namespace Robotron2084.Startup.Models;

/// <summary>A game the program starts straight away, at a wave of its own, instead of showing the title page. Port only.</summary>
/// <param name="Wave">The wave the game starts at.</param>
/// <param name="GameMode">How many people play, and whether two play together or take turns.</param>
/// <param name="GameStyle">Which game is played, or null for the one chosen on the menu page.</param>
/// <param name="IsInvincible">Whether the players cannot be killed.</param>
public sealed record DirectStart(int Wave, GameMode GameMode = GameMode.OnePlayer, GameStyle? GameStyle = null, bool IsInvincible = false);
