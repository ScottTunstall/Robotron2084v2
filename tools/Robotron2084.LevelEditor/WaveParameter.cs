namespace Robotron2084.LevelEditor;

/// <summary>One of the things a wave table says about a wave: a column of the grid.</summary>
/// <param name="Name">Its name, as it is in the file.</param>
/// <param name="ValueType">What kind of value it is: a whole number, a switch or an enum.</param>
public sealed record WaveParameter(string Name, Type ValueType);
