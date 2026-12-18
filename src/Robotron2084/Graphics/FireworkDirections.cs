using Robotron2084.Core.Models;

namespace Robotron2084.Graphics;

/// <summary>
///     The directions a firework's sparks fly out in: 64 of them, evenly spaced round a circle, as whole numbers. Port only.
/// </summary>
/// <remarks>
///     Each direction is one step of length <see cref="One" /> (256), so a spark's speed is a whole number of 256ths of an
///     arcade pixel a tick. The table is written out as numbers so that the game does no trigonometry: the values are
///     256 times the cosine and sine of each 64th of a turn, rounded, starting to the right and going clockwise on the
///     screen, where Y grows downwards.
/// </remarks>
public static class FireworkDirections
{
    /// <summary>The length of every direction in the table: one arcade pixel in 256ths.</summary>
    public const int One = 256;

    /// <summary>How many bits <see cref="One" /> shifts by: dividing by 256 is shifting right by 8.</summary>
    public const int OneShift = 8;

    /// <summary>The 64 directions, each <see cref="One" /> long.</summary>
    public static readonly IReadOnlyList<IntVector2> All =
    [
        new(256, 0), new(255, 25), new(251, 50), new(245, 74), new(237, 98), new(226, 121), new(213, 142), new(198, 162),
        new(181, 181), new(162, 198), new(142, 213), new(121, 226), new(98, 237), new(74, 245), new(50, 251), new(25, 255),
        new(0, 256), new(-25, 255), new(-50, 251), new(-74, 245), new(-98, 237), new(-121, 226), new(-142, 213), new(-162, 198),
        new(-181, 181), new(-198, 162), new(-213, 142), new(-226, 121), new(-237, 98), new(-245, 74), new(-251, 50), new(-255, 25),
        new(-256, 0), new(-255, -25), new(-251, -50), new(-245, -74), new(-237, -98), new(-226, -121), new(-213, -142), new(-198, -162),
        new(-181, -181), new(-162, -198), new(-142, -213), new(-121, -226), new(-98, -237), new(-74, -245), new(-50, -251), new(-25, -255),
        new(0, -256), new(25, -255), new(50, -251), new(74, -245), new(98, -237), new(121, -226), new(142, -213), new(162, -198),
        new(181, -181), new(198, -162), new(213, -142), new(226, -121), new(237, -98), new(245, -74), new(251, -50), new(255, -25)
    ];
}
