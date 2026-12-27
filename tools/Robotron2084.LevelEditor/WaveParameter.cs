using Robotron2084.Waves.Models;

namespace Robotron2084.LevelEditor;

/// <summary>One of the things a wave table says about a wave: a column of the grid.</summary>
/// <param name="Name">Its name, as it is in the file.</param>
/// <param name="ValueType">What kind of value it is: a whole number, a switch or an enum.</param>
/// <param name="WaveLimit">The smallest and the biggest it may be in its own game, or null when it is not a number.</param>
public sealed record WaveParameter(string Name, Type ValueType, WaveLimit? WaveLimit);
