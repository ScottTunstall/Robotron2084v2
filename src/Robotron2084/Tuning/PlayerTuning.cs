namespace Robotron2084.Tuning;

/// <summary>The player's speed, death sequence, invincibility, fire rate and lives.</summary>
/// <remarks>
///     Per-kill point values live in <c>Session/ScoreValues.cs</c>, not here.
/// </remarks>
public static class PlayerTuning
{
    /// <summary>
    ///     How many <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">ticks</see> the playfield stands still for when the
    ///     player is killed.
    /// </summary>
    /// <remarks>Port only.</remarks>
    public const int HitStopTicks = 10;

    /// <summary>
    ///     How many <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">ticks</see> the player is hidden for in each blink
    ///     of the invincibility that follows a death.
    /// </summary>
    /// <remarks>Port only. With <see cref="InvincibilityFlickerVisibleTicks" /> it makes 15 blinks a second.</remarks>
    public const int InvincibilityFlickerHiddenTicks = 2;

    /// <summary>
    ///     How many <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">ticks</see> the player is shown for in each blink
    ///     of the invincibility that follows a death.
    /// </summary>
    /// <remarks>Port only. The player blinks for exactly as long as they cannot be killed.</remarks>
    public const int InvincibilityFlickerVisibleTicks = 2;

    /// <summary>The palette index the laser sprites are drawn in.</summary>
    /// <remarks>
    ///     Disassembly: every lit nibble of the ROM's four laser sprites (R5 <c>$35C1</c> to <c>$35DC</c>) is <c>$A</c>.
    ///     Original source: that is the LASER FLASH entry, <c>RRS22.ASM</c> <c>LF</c>, which flashes white and a random
    ///     colour of <c>COLTAB</c> every few frames.
    /// </remarks>
    public const int LaserPaletteIndex = 10;

    /// <summary>
    ///     How far a laser goes on each move, in port pixels: 6 arcade pixels, sideways and up or down alike. It moves once
    ///     every <see cref="Robotron2084.Core.ArcadeClock.MoveIntervalArcadeFrames">arcade frame</see>.
    /// </summary>
    /// <remarks>
    ///     Disassembly: <c>MOVE_PLAYER_LASER_RIGHT</c> (<c>$3279</c>), 3 columns (<c>ADDA #$03</c> at <c>$327D</c>), and
    ///     <c>MOVE_PLAYER_LASER_UP</c> (<c>$32AD</c>), 6 rows (<c>ADDA #$FA</c> at <c>$32B1</c>), each once a frame. A
    ///     diagonal laser takes both steps.
    /// </remarks>
    public const int LaserSpeed = 6 * Robotron2084.Core.ScreenSize.PortPixelsPerArcadePixel;

    /// <summary>
    ///     How many <see cref="Robotron2084.Core.ArcadeClock.ArcadeFramesPerSecond">fiftieths of a second</see> the player is drawn in
    ///     a random colour for, in each flash of the death.
    /// </summary>
    /// <remarks>Original source: <c>RRX7.ASM</c> <c>PDTHV</c> (notes §66).</remarks>
    public const int PlayerDeathColourArcadeFrames = 6;

    /// <summary>
    ///     How many <see cref="Robotron2084.Core.ArcadeClock.ArcadeFramesPerSecond">fiftieths of a second</see> there are between one
    ///     step of the death fade and the next.
    /// </summary>
    /// <remarks>Original source: <c>RRX7.ASM</c> <c>PDTHV</c>, <c>NAP 4</c> for each byte of the fade table (notes §66).</remarks>
    public const int PlayerDeathFadeArcadeFrames = 4;

    /// <summary>The palette index the player fades out in at the end of the death.</summary>
    /// <remarks>
    ///     Original source: <c>RRX7.ASM</c> <c>PDTHV</c>, colour <c>$CC</c>. This is the DECAY palette index.
    /// </remarks>
    public const int PlayerDeathFadePaletteIndex = 0x0C;

    /// <summary>How many white flashes the death has. There is a coloured flash after each of them but the last.</summary>
    /// <remarks>Original source: <c>RRX7.ASM</c> <c>PDTHV</c>, <c>LDA #10</c> (notes §66).</remarks>
    public const int PlayerDeathFlashIterations = 10;

    /// <summary>
    ///     How many <see cref="Robotron2084.Core.ArcadeClock.ArcadeFramesPerSecond">fiftieths of a second</see> the player is drawn
    ///     as a white silhouette for, at the start of each flash of the death.
    /// </summary>
    /// <remarks>Original source: <c>RRX7.ASM</c> <c>PDTHV</c> (notes §66).</remarks>
    public const int PlayerDeathWhiteArcadeFrames = 2;

    /// <summary>The palette index of the white silhouette that starts each flash of the death.</summary>
    /// <remarks>Original source: <c>RRX7.ASM</c> <c>PDTHV</c>, colour <c>$99</c>.</remarks>
    public const int PlayerDeathWhitePaletteIndex = 0x09;

    /// <summary>
    ///     How many <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">ticks</see> the player is protected for after coming
    ///     back from a death: three seconds, counted from when they can move again. A robot or an electrode that touches a
    ///     protected player dies, apart from a hulk.
    /// </summary>
    /// <remarks>Port only: only in a two-player simultaneous game, each time a player comes back.</remarks>
    public const int PlayerInvincibilityTicks = PlayerInvincibilitySeconds * Robotron2084.Core.ArcadeClock.PortTicksPerSecond;

    /// <summary>How many seconds the player is protected for after coming back from a death.</summary>
    /// <remarks>Port only.</remarks>
    public const int PlayerInvincibilitySeconds = 3;

    /// <summary>
    ///     In a two-player simultaneous game, how many <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">ticks</see>
    ///     a player who has died waits, once the death is over, before coming back on the field. The other player plays on
    ///     meanwhile.
    /// </summary>
    /// <remarks>Port only: the arcade has no simultaneous game.</remarks>
    public const int RejoinDelayTicks = 60;

    /// <summary>
    ///     In a two-player simultaneous game, how far either side of the middle of the playfield each player starts, in
    ///     arcade pixels: player 1 to the left, player 2 to the right.
    /// </summary>
    /// <remarks>Port only: the arcade has no simultaneous game.</remarks>
    public const int SimultaneousStartOffsetArcadePixels = 8;

    /// <summary>How many columns right of the middle of the playfield the player's left edge is at the start of a wave.</summary>
    /// <remarks>Disassembly: <c>$2FA0</c>, <c>LDD #$4A7C</c>, where the middle column is <c>$4B</c>.</remarks>
    public const int StartColumnsFromMiddle = -1;

    /// <summary>How many rows below the middle of the playfield the player's top edge is at the start of a wave.</summary>
    /// <remarks>Disassembly: <c>$2FA0</c>, <c>LDD #$4A7C</c>, where the middle row is <c>$81</c>.</remarks>
    public const int StartRowsFromMiddle = -5;

    /// <summary>
    ///     How far the player goes on each <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see>, in
    ///     port pixels: one arcade pixel, sideways and up or down alike. A diagonal is both at once.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRF.ASM</c> <c>PLAYER</c>.</item>
    ///         <item>
    ///             Disassembly: <c>asm/robomame.asm</c> <c>MOVE_PLAYER</c> (<c>$2FD0</c>), run by the interrupt at <c>$DC72</c>
    ///             on every redraw of the screen, 60 a second, however far behind the robots are. Up and down it adds <c>FF</c> or <c>01</c> to the row. Sideways <c>ASRA / RORB</c>
    ///             makes that half a column, and a column is two arcade pixels.
    ///         </item>
    ///     </list>
    /// </remarks>
    public const int PlayerStepPixels = Robotron2084.Core.ScreenSize.PortPixelsPerArcadePixel;

    /// <summary>How far the player goes in a second, in port pixels, sideways and up or down alike.</summary>
    public const int PlayerPixelsPerSecond = PlayerStepPixels * Robotron2084.Core.ArcadeClock.PortTicksPerSecond;

    /// <summary>
    ///     How long the player's toes are up, and then down, while they tap a foot, in arcade frames: a little under
    ///     a fifth of a second each.
    /// </summary>
    /// <remarks>Port only: the arcade's player never taps a foot.</remarks>
    public const int TapIntervalArcadeFrames = 9;

    /// <summary>The wave the first game starts at.</summary>
    /// <remarks>The arcade spec says "assigned level 1".</remarks>
    public const int StartingWaveNumber = 1;

    /// <summary>
    ///     The values the death fade writes into the palette index it fades in, one after another. The last one ends the
    ///     fade.
    /// </summary>
    /// <remarks>Original source: <c>RRX7.ASM</c> <c>PD2TAB</c>: <c>FF F6 AD A4 5B 52 09 00</c>.</remarks>
    public static readonly IReadOnlyList<byte> PlayerDeathFadeValues = [0xFF, 0xF6, 0xAD, 0xA4, 0x5B, 0x52, 0x09, 0x00];

    /// <summary>The palette indices the death flash picks its random colour from, one at random for each flash.</summary>
    /// <remarks>
    ///     Original source: <c>RRX7.ASM</c> <c>PDCTAB</c>, <c>FCB $00,$11,$33,$77</c>, which are doubled-nibble palette
    ///     indices 0, 1, 3 and 7.
    /// </remarks>
    public static readonly IReadOnlyList<int> PlayerDeathFlashPaletteIndices = [0x00, 0x01, 0x03, 0x07];

    /// <summary>
    ///     A playtest aid: when true the player cannot be killed at all, so that new robot types can be playtested across
    ///     whole waves. It is a property, not a constant, so that the guard on it does not fold to unreachable code.
    /// </summary>
    /// <remarks>
    ///     This is meant to be false once the gameplay is confirmed working.
    /// </remarks>
    public static bool PlayerInvincibleForTesting => true;
}
