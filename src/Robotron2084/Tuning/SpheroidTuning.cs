namespace Robotron2084.Tuning;

/// <summary>The spheroid's speed limits, the places where it leaves the screen, and where it may first appear.</summary>
/// <remarks>
///     <list type="bullet">
///         <item>Original source: <c>RRC11.ASM</c> <c>CIRCLE</c>, <c>CIRNAC</c> and <c>CIRGO</c> (notes §56)</item>
///         <item>
///             Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_SPHEROID</c> (<c>$11AD</c>),
///             <c>UPDATE_SPHEROID_MOVEMENT_DELTAS</c> (<c>$1279</c>)
///         </item>
///     </list>
///     The spheroid has no constant speed. It gathers a random acceleration and damps it by a sixty-fourth on every
///     beat, so its speed comes out of that. The limits below are the ROM's own.
/// </remarks>
public static class SpheroidTuning
{
    /// <summary>
    ///     How many <see cref="Robotron2084.Core.ArcadeClock.ArcadeFramesPerSecond">fiftieths of a second</see> pass between one
    ///     <see cref="Robotron2084.Core.ArcadeFrameTimer">beat</see> of a spheroid and the next.
    /// </summary>
    /// <remarks>
    ///     Original source: <c>RRC11.ASM</c> <c>CIRCLE</c>, <c>NAP 2</c>. Disassembly: <c>ANIMATE_SPHEROID</c>
    ///     (<c>$11AD</c>), <c>LDA #$02</c> at <c>$11D3</c>.
    /// </remarks>
    public const int BeatIntervalArcadeFrames = 2;

    /// <summary>A leaving spheroid disappears when it is this many columns or fewer from the left wall.</summary>
    /// <remarks>
    ///     Original source: <c>RRC11.ASM</c> <c>CIRC3L</c>, <c>CMPA #XMIN+3</c>. Disassembly:
    ///     <c>TIME_FOR_SPHEROID_TO_EXIT_PRONTO</c> (<c>$1222</c>), <c>CMPA #$0A</c> at <c>$1241</c>, with the inside of the
    ///     wall at column <c>$07</c>.
    /// </remarks>
    public const int EscapeExitColumnsFromLeftWall = 0x0A - 0x07;

    /// <summary>A leaving spheroid disappears when its left side is this many columns or fewer from the right wall.</summary>
    /// <remarks>
    ///     Original source: <c>RRC11.ASM</c> <c>CIRC3L</c>, <c>CMPA #XMAX-10</c>. Disassembly:
    ///     <c>TIME_FOR_SPHEROID_TO_EXIT_PRONTO</c> (<c>$1222</c>), <c>CMPA #$85</c> at <c>$1245</c>, with the wall drawn at
    ///     column <c>$90</c>.
    /// </remarks>
    public const int EscapeExitColumnsFromRightWall = 0x90 - 0x85;

    /// <summary>The fastest a spheroid may go sideways, in 256ths of a column for each frame.</summary>
    /// <remarks>
    ///     Original source: <c>RRC11.ASM</c> <c>CIRNAC</c>, the X speed limit <c>$0100</c>, which is one column for each
    ///     frame. Disassembly: <c>UPDATE_SPHEROID_MOVEMENT_DELTAS</c> (<c>$1279</c>), <c>CMPD #$0100</c> at
    ///     <c>$127E</c>.
    /// </remarks>
    public const int MaxVelocityXSubpixels = 0x0100;

    /// <summary>The fastest a spheroid may go up or down, in 256ths of a row for each frame.</summary>
    /// <remarks>
    ///     Original source: <c>RRC11.ASM</c> <c>CIRNAC</c>, the Y speed limit <c>$0200</c>, which is two rows for each
    ///     frame and so the same distance as the sideways limit. Disassembly:
    ///     <c>UPDATE_SPHEROID_MOVEMENT_DELTAS</c> (<c>$1279</c>), <c>CMPD #$0200</c> at <c>$12A5</c>.
    /// </remarks>
    public const int MaxVelocityYSubpixels = 0x0200;
}
