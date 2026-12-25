using Robotron2084.Core;
using Robotron2084.Core.Models;

namespace Robotron2084.Playfield.Spawning.Models;

/// <summary>
///     The box around where a player starts that is kept clear of robots and electrodes at the start of a wave. It gets smaller as the
///     waves go on.
/// </summary>
/// <remarks>
///     It says where a thing's top-left corner may not be, counted from the player's top-left corner. A corner exactly on an edge is
///     allowed.
///     <list type="bullet">
///         <item>Original source: <c>SAFTY</c>.</item>
///         <item>Disassembly: <c>$38FE</c>, with the boxes at <c>$3924</c> to <c>$393B</c>.</item>
///     </list>
/// </remarks>
/// <param name="Left">How many columns the left edge is to the left of the player.</param>
/// <param name="Right">How many columns the right edge is to the right of the player.</param>
/// <param name="Above">How many rows the top edge is above the player.</param>
/// <param name="Below">How many rows the bottom edge is below the player.</param>
public readonly record struct PlayerClearArea(int Left, int Right, int Above, int Below)
{
    /// <summary>The last wave that has the box of waves 5 to 9.</summary>
    private const int LastWaveOfFifthBox = 9;

    /// <summary>The arcade's column for the player at the start of a wave.</summary>
    /// <remarks>Disassembly: <c>$2FA0</c>, <c>LDD #$4A7C</c>.</remarks>
    private const int PlayerColumn = 0x4A;

    /// <summary>The arcade's row for the player at the start of a wave.</summary>
    /// <remarks>Disassembly: <c>$2FA0</c>, <c>LDD #$4A7C</c>.</remarks>
    private const int PlayerRow = 0x7C;

    /// <summary>The arcade's boxes, as it holds them: top row, bottom row, left column, right column. The first is wave 1's.</summary>
    private static readonly PlayerClearArea[] Boxes =
    [
        CreateFromArcade(0x40, 0xB0, 0x1A, 0x7A),
        CreateFromArcade(0x48, 0xA8, 0x1A, 0x7A),
        CreateFromArcade(0x50, 0xA0, 0x2A, 0x6A),
        CreateFromArcade(0x54, 0x9D, 0x30, 0x60),
        CreateFromArcade(0x5D, 0x96, 0x35, 0x59),
        CreateFromArcade(0x62, 0x94, 0x38, 0x5C)
    ];

    /// <summary>Gets the box for a wave.</summary>
    /// <param name="waveNumber">The wave, counting from 1.</param>
    /// <remarks>Waves 1 to 4 have a box each, waves 5 to 9 share one, and wave 10 onwards share the last.</remarks>
    public static PlayerClearArea GetForWave(int waveNumber)
    {
        if (waveNumber > LastWaveOfFifthBox)
            return Boxes[^1];

        return Boxes[Math.Clamp(waveNumber, 1, Boxes.Length - 1) - 1];
    }

    /// <summary>The box for hulks and tanks, which may not be on the right edge either.</summary>
    /// <remarks>Disassembly: <c>$01AB</c> and <c>$4D46</c>, <c>BLS</c>, where the grunts have <c>BCS</c> at <c>$38CF</c>.</remarks>
    public PlayerClearArea IncludingRightEdge()
    {
        return this with { Right = Right + 1 };
    }

    /// <summary>The box for electrodes, which may be a little nearer than the robots.</summary>
    /// <remarks>
    ///     Disassembly: <c>$3975</c>, <c>ADDD #$03FC</c>, and <c>$397C</c>, <c>ADDD #$02FD</c>. The carry from the low byte makes the
    ///     3 a 4 and the 2 a 3.
    /// </remarks>
    public PlayerClearArea ForElectrodes()
    {
        return new PlayerClearArea(Left - 3, Right - 3, Above - 4, Below - 4);
    }

    /// <summary>Says whether a position is inside the box.</summary>
    /// <param name="position">The top-left corner of the thing being put down, in port pixels.</param>
    /// <param name="playerStart">The player's top-left corner, in port pixels.</param>
    public bool Contains(IntVector2 position, IntVector2 playerStart)
    {
        var x = position.X - playerStart.X;
        var y = position.Y - playerStart.Y;
        return x > -ScreenSize.ToPortPixelsFromColumns(Left) && x < ScreenSize.ToPortPixelsFromColumns(Right) &&
               y > -ScreenSize.ToPortPixelsFromArcadePixels(Above) && y < ScreenSize.ToPortPixelsFromArcadePixels(Below);
    }

    /// <summary>Turns one of the arcade's boxes into distances from the player.</summary>
    private static PlayerClearArea CreateFromArcade(int topRow, int bottomRow, int leftColumn, int rightColumn)
    {
        return new PlayerClearArea(PlayerColumn - leftColumn, rightColumn - PlayerColumn, PlayerRow - topRow, bottomRow - PlayerRow);
    }
}
