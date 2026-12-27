namespace Robotron2084.Waves.Models;

/// <summary>A wave table's file that cannot be loaded, and why.</summary>
/// <param name="FileName">The file's name, one of <see cref="WaveTableFileNames" />.</param>
/// <param name="Message">What is wrong, with the file's whole path in it.</param>
public sealed record WaveTableFault(string FileName, string Message);
