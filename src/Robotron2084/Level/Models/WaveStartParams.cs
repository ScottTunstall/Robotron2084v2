namespace Robotron2084.Level.Models;

/// <summary>What a playfield needs to start a wave: the wave's numbers, which of the arcade's bugs it keeps, and what the last wave left.</summary>
/// <param name="WaveParams">The wave's numbers: how many of each kind, and how fast.</param>
/// <param name="ArcadeBugs">Which of the arcade's bugs the wave keeps.</param>
/// <param name="FamilySlotsLeftOver">
///     The places in the family list that still held a family member when the last wave or life ended. The hulks pick what
///     to stalk from these. Null means none were left.
/// </param>
public sealed record WaveStartParams(WaveParams WaveParams, ArcadeBugParams ArcadeBugs, IReadOnlyList<int>? FamilySlotsLeftOver = null);
