namespace Robotron2084.Waves.Models;

/// <summary>What a bonus wave has in it at one difficulty setting: a row of <see cref="BonusWaveTable" />. Port only.</summary>
/// <param name="GruntCount">How many grunts. They are the wave's only robots.</param>
/// <param name="MommyCount">How many Mommies.</param>
/// <param name="DaddyCount">How many Daddies.</param>
/// <param name="MikeyCount">How many Mikeys.</param>
/// <param name="GruntMoveDelay">The most beats a grunt waits between steps.</param>
/// <param name="ShortestGruntMoveDelay">The fewest beats a grunt's wait can be cut down to as the wave goes on.</param>
public sealed record BonusWaveTableRow(int GruntCount, int MommyCount, int DaddyCount, int MikeyCount, int GruntMoveDelay, int ShortestGruntMoveDelay);
