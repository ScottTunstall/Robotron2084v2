using System.Collections.Immutable;

namespace Robotron2084.Persistence.Models;

/// <summary>A file to write, and everything that will be in it.</summary>
/// <param name="Path">The file.</param>
/// <param name="Bytes">What will be in it.</param>
public sealed record FileContent(string Path, ImmutableArray<byte> Bytes);
