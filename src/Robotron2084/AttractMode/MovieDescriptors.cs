using Robotron2084.AttractMode.Models;

namespace Robotron2084.AttractMode;

/// <summary>The kinds of character in the attract movie, found by the address the scripts name them with.</summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             Every entry was read out of the arcade's R5 ROM image: the sprite-table pointers, the animation frame
///             counts and the walk tables.
///         </item>
///         <item>Original source: <c>RRSCRIPT.ASM</c> descriptors, found by the address the scripts pass to <c>SETOB</c> (notes §95.6)</item>
///         <item>Disassembly: the unlabelled descriptors from $7E41</item>
///     </list>
/// </remarks>
public static class MovieDescriptors
{
    private const int Brain = 0x7E7D;
    private const int Cruise = 0x86B0;
    private const int Daddy = 0x7E53;
    private const int Electrodes = 0x7E8F;
    private const int Enforcer = 0x7E93;
    private const int Grunt = 0x7E8B;
    private const int Hulk = 0x7E6F;
    private const int Mikey = 0x7E61;
    private const int Mommy = 0x7E41;
    private const int Points = 0x7EB5;
    private const int Quark = 0x7EA5;
    private const int Skull = 0x7EB9;
    private const int Spheroid = 0x7EA9;
    private const int Tank = 0x7EB1;
    private const int TankGrow = 0x7EAD;
    private const int You = 0x7E97;

    /// <summary>Every kind of character the movie's scripts name, with the address each is named by.</summary>
    private static readonly (int Address, MovieDescriptor Descriptor)[] All =
    [
        (Mommy, new MovieDescriptor(MovieAnimation.Mommy, 12, MovieWalk.FamilyMember)),
        (Daddy, new MovieDescriptor(MovieAnimation.Daddy, 12, MovieWalk.FamilyMember)),
        (Mikey, new MovieDescriptor(MovieAnimation.Mikey, 12, MovieWalk.FamilyMember)),
        (Hulk, new MovieDescriptor(MovieAnimation.Hulk, 12, MovieWalk.Hulk)),
        (Brain, new MovieDescriptor(MovieAnimation.Brain, 12, MovieWalk.BrainStep, 2, 8)),
        (Grunt, new MovieDescriptor(MovieAnimation.Grunt, 3)),
        (Electrodes, new MovieDescriptor(MovieAnimation.Electrodes, 36)),
        (Enforcer, new MovieDescriptor(MovieAnimation.Enforcer, 6)),
        (You, new MovieDescriptor(MovieAnimation.Player, 12, MovieWalk.BrainStep, 1, 2)),
        (Quark, new MovieDescriptor(MovieAnimation.Quark, 9)),
        (Spheroid, new MovieDescriptor(MovieAnimation.Spheroid, 8)),
        (TankGrow, new MovieDescriptor(MovieAnimation.TankGrow, 5)),
        (Tank, new MovieDescriptor(MovieAnimation.Tank, 4)),
        (Points, new MovieDescriptor(MovieAnimation.Points, 5)),
        (Skull, new MovieDescriptor(MovieAnimation.Skull, 1)),
        (Cruise, new MovieDescriptor(MovieAnimation.Cruise, 1))
    ];

    /// <summary>Resolves a SETOB operand, or null when the address is not a movie descriptor.</summary>
    public static MovieDescriptor? Resolve(int address)
    {
        foreach (var (addr, descriptor) in All)
            if (addr == address)
                return descriptor;

        return null;
    }
}
