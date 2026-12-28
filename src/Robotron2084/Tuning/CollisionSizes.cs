namespace Robotron2084.Tuning;

/// <summary>The sizes of every entity's collision box, in arcade pixels or in columns and rows, as each constant says.</summary>
/// <remarks>
///     Original source: <c>RRS22.ASM</c> <c>COL0V</c> (about line 1038). The ROM does not use a fixed square. It
///     intersects each object's own sprite size (<c>ADDD OBJW,U</c> and <c>ADDD [OPICT,X]</c>), so the collision box
///     is the sprite. The sizes here are the sizes of the animation frames that are showing, taken from
///     <c>docs/technical/sprite-map.md</c>, in arcade pixels. Lasers and sparks keep the spec's 4 by 4 box.
/// </remarks>
public static class CollisionSizes
{
    /// <summary>How many columns left of the cruise missile's true coordinate its collision box starts.</summary>
    /// <remarks>Original source: <c>RRB10.ASM</c> <c>CMMOV</c>, <c>SUBD #$0101</c>.</remarks>
    public const int CruiseMissileBoxOffsetColumns = -1;

    /// <summary>How many rows above the cruise missile's true coordinate its collision box starts.</summary>
    /// <remarks>Original source: <c>RRB10.ASM</c> <c>CMMOV</c>, <c>SUBD #$0101</c>.</remarks>
    public const int CruiseMissileBoxOffsetRows = -1;

    /// <summary>The width and height of the grid cell used to place entities and of the pattern the texture factory draws, in arcade pixels.</summary>
    /// <remarks>
    ///     This is the largest entity box in width. It is not a collision box: the spec's 16 by 16 entity box is replaced
    ///     by the per-entity sizes below.
    /// </remarks>
    public const int EntitySizeArcadePixels = 16;

    /// <summary>The width and height of a spark's collision box, in arcade pixels.</summary>
    /// <remarks>It is smaller than the spark's sprite, <see cref="SparkSpriteSize" />.</remarks>
    public const int SparkBoxSizeArcadePixels = 4;

    /// <summary>How thick the wall around the playfield is, in arcade pixels.</summary>
    /// <remarks>
    ///     Disassembly: <c>DRAW_BORDER_WALLS</c> (<c>$3526</c>). The side walls are columns <c>$06</c> and <c>$90</c>, and
    ///     the top and bottom walls are rows <c>$16</c> to <c>$17</c> and <c>$EB</c> to <c>$EC</c>.
    /// </remarks>
    public const int WallThicknessArcadePixels = 2;

    /// <summary>The EvilOtto's collision box, in arcade pixels. It is the size of its animation frames.</summary>
    /// <remarks>Port only: the arcade has no EvilOtto, so this has no ROM source.</remarks>
    public static readonly (int Width, int Height) EvilOttoCollisionSize = (8, 8);

    /// <summary>The Berzerk robot's animation frame canvas, in arcade pixels.</summary>
    /// <remarks>The Berzerk robot is a new entity, so it has no ROM source.</remarks>
    public static readonly (int Width, int Height) BerzerkRobotCollisionSize = (8, 12);

    /// <summary>The brain's collision box, in arcade pixels.</summary>
    /// <remarks>
    ///     The brain sprite is 7 bytes wide by 16 rows tall (notes §18, <c>RRB10.ASM</c> decode), which is 14 by 16
    ///     pixels. A prog draws the animation frames of the family member it was converted from, and keeps that family
    ///     member's box (see <c>FamilyMemberKindExtensions.ArcadeCollisionSize</c>).
    /// </remarks>
    public static readonly (int Width, int Height) BrainCollisionSize = (14, 16);

    /// <summary>The cruise missile's collision box, in arcade pixels.</summary>
    /// <remarks>
    ///     Original source: <c>RRB10.ASM</c> <c>CMMOV</c>, <c>SUBD #$0101 / STD OBJX,X</c>. The box is the "fat" box
    ///     of <c>CMPIC</c>, <c>FCB 3,4</c>, which is 3 bytes by 4 rows and so 6 by 4 pixels. Its top-left sits one column
    ///     and one row up and to the left of the missile's true coordinate (see
    ///     <see cref="CruiseMissileBoxOffsetColumns" />). The box is for collisions only: <c>CMPIC</c> and <c>CMP1</c>
    ///     are never blitted (notes §49).
    /// </remarks>
    public static readonly (int Width, int Height) CruiseMissileCollisionSize = (6, 4);

    /// <summary>The father's collision box, in arcade pixels.</summary>
    public static readonly (int Width, int Height) DaddyCollisionSize = (10, 13);

    /// <summary>
    ///     How big each shape of electrode is, in arcade pixels, in the order of the shapes. Most are 10 by 9. The thin
    ///     one is 6 by 9, the "2084" one is 18 by 7, and the last is 10 by 10.
    /// </summary>
    /// <remarks>
    ///     Disassembly: the first two bytes of each 16-byte entry from <c>$3B05</c> to <c>$3B85</c>, which are the width
    ///     in bytes (two arcade pixels each) and the height in rows: <c>05 09</c>, and <c>03 09</c> at <c>$3B45</c>,
    ///     <c>09 07</c> at <c>$3B65</c> and <c>05 0A</c> at <c>$3B85</c>.
    /// </remarks>
    public static readonly IReadOnlyList<(int Width, int Height)> ElectrodeCollisionSizeByVariant =
    [
        (10, 9), (10, 9), (10, 9), (10, 9), (6, 9), (10, 9), (18, 7), (10, 9), (10, 10)
    ];

    /// <summary>The enforcer's collision box, in arcade pixels.</summary>
    public static readonly (int Width, int Height) EnforcerCollisionSize = (10, 11);

    /// <summary>Gorf's collision box, which is the size of its animation frame, in arcade pixels.</summary>
    /// <remarks>Gorf is a new entity, so it has no ROM source.</remarks>
    public static readonly (int Width, int Height) GorfCollisionSize = (15, 20);

    /// <summary>The grunt's collision box, in arcade pixels.</summary>
    public static readonly (int Width, int Height) GruntCollisionSize = (10, 13);

    /// <summary>The hulk's collision box, in arcade pixels.</summary>
    public static readonly (int Width, int Height) HulkCollisionSize = (14, 16);

    /// <summary>The son's collision box, in arcade pixels.</summary>
    public static readonly (int Width, int Height) MikeyCollisionSize = (6, 11);

    /// <summary>The box of a laser going diagonally, in arcade pixels.</summary>
    /// <remarks>Disassembly: the pictures at <c>$35B6</c> and <c>$35BA</c>, 3 bytes by 6 rows.</remarks>
    public static readonly (int Width, int Height) LaserDiagonalSize = (6, 6);

    /// <summary>The box of a laser going left or right, in arcade pixels.</summary>
    /// <remarks>Disassembly: the picture at <c>$35AE</c>, 3 bytes by 1 row.</remarks>
    public static readonly (int Width, int Height) LaserSidewaysSize = (6, 1);

    /// <summary>The box of a laser going up or down, in arcade pixels.</summary>
    /// <remarks>Disassembly: the picture at <c>$35B2</c>, 1 byte by 6 rows.</remarks>
    public static readonly (int Width, int Height) LaserUpAndDownSize = (2, 6);

    /// <summary>The mother's collision box, in arcade pixels.</summary>
    public static readonly (int Width, int Height) MommyCollisionSize = (8, 14);

    /// <summary>The player's collision box, in arcade pixels.</summary>
    public static readonly (int Width, int Height) PlayerCollisionSize = (8, 12);

    /// <summary>The size of the prog's burst card, in arcade pixels.</summary>
    /// <remarks>
    ///     Original source: <c>RRB10.ASM</c> <c>PGXPIC</c>, <c>FCB 6,16</c>: the prog's PHONY burst card, which is 6 bytes
    ///     by 16 rows and so 12 by 16 pixels. <c>PRGKIL</c> swaps the object's sprite descriptor to this card and then
    ///     calls the ordinary <c>EXST</c>, so the card is what the strip explosion shatters, and <c>EXSTV</c> sizes its
    ///     record from the sprite. See <see cref="Robotron2084.Entities.Enemies.Progs.Prog.GetExplosionBounds" /> (notes §90).
    /// </remarks>
    public static readonly (int Width, int Height) ProgBurstSize = (12, 16);

    /// <summary>The quark's collision box, in arcade pixels.</summary>
    public static readonly (int Width, int Height) QuarkCollisionSize = (16, 15);

    /// <summary>The skull's collision box, in arcade pixels.</summary>
    public static readonly (int Width, int Height) SkullCollisionSize = (12, 11);

    /// <summary>The size of the spark's sprite, in arcade pixels. It is bigger than the spark's collision box.</summary>
    /// <remarks>
    ///     This is the size of <c>Sprites/Spark_1</c> to <c>Spark_4</c>. The sprite is drawn centred on the
    ///     <see cref="SparkBoxSizeArcadePixels" /> box, and it is the sprite, not the box, that stops at the wall.
    /// </remarks>
    public static readonly (int Width, int Height) SparkSpriteSize = (8, 7);

    /// <summary>The spheroid's collision box, in arcade pixels.</summary>
    public static readonly (int Width, int Height) SpheroidCollisionSize = (16, 15);

    /// <summary>The tank's collision box, in arcade pixels.</summary>
    public static readonly (int Width, int Height) TankCollisionSize = (14, 16);

    /// <summary>The tank shell's collision box, in arcade pixels.</summary>
    /// <remarks>
    ///     Original source: <c>SHLP1</c>, <c>FCB 4,7</c>: the shell's sprite is 4 bytes wide (a byte is two pixels) by
    ///     7 rows, which is 8 by 7 pixels. The ROM bounds and collides a projectile against the animation frame it is
    ///     showing (notes §53).
    /// </remarks>
    public static readonly (int Width, int Height) TankShellCollisionSize = (8, 7);

    /// <summary>The Christmas electrodes' collision box, in arcade pixels: the size of their sprites, on every wave. Port only (notes §168).</summary>
    public static readonly (int Width, int Height) XmasElectrodeCollisionSize = (10, 9);
}
