using System.Collections.Immutable;

namespace Robotron2084.Waves.Models;

/// <summary>Something that is wrong with a wave.</summary>
/// <param name="Message">What is wrong, in a sentence.</param>
/// <param name="ParameterNames">The names of the <see cref="WaveTableRow" /> parameters that are at fault, one or more.</param>
public sealed record WaveProblem(string Message, ImmutableArray<string> ParameterNames);
