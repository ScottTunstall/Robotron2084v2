namespace Robotron2084.LevelEditor;

/// <summary>What the editor says about one of the things in a wave, in words for somebody who plays the game.</summary>
/// <param name="Label">What it is called.</param>
/// <param name="Description">What it does, for its tooltip.</param>
public sealed record WaveParameterText(string Label, string Description);
