using Robotron2084.Audio.Synthesis.Models;

using static Robotron2084.Audio.Synthesis.InstructionCycles;

namespace Robotron2084.Audio.Synthesis;

/// <summary>
///     An air raid siren: a triangle wave whose length is a count that climbs, then falls, by a sweep that
///     itself grows.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             Original source: <c>VSNDRM3.SRC</c>, routines <c>ZIREN</c> ("SIREN   AIR RAID"), <c>ZIRLOP</c>
///             ("FLAT TRIANGLE LOOP") and <c>ZIRT</c>.
///         </item>
///         <item>Disassembly: none in this repo (the sound ROM is not disassembled).</item>
///     </list>
///     The low byte of the length count (<c>TOP+1</c>) is not set before the sound, so it starts as whatever the
///     board's memory held; the port starts it at 0, as the board's memory is when the board is first switched on. A departure: see notes §155.
/// </remarks>
internal sealed class SirenSound
{
    /// <summary>
    ///     <c>ZIREN2</c> after the triangle: <c>BSR</c> counted with it; then the 16-bit add (<c>LDAA</c>, <c>ADDA</c>,
    ///     <c>STAA</c>, <c>LDAA</c>, <c>ADCA</c>, <c>STAA</c>), <c>DEX</c>, <c>BNE</c>.
    /// </summary>
    private const int AddSweepCycles =
        CallShort + Direct + Direct + StoreDirect + Direct + Direct + StoreDirect + IndexStep + Branch;

    /// <summary><c>ZIRT</c>: <c>LDAB TOP</c>, then each unit, then <c>RTS</c>.</summary>
    private const int DelayStartCycles = Direct;

    /// <summary>The wait unit inside <c>ZIRT</c>: <c>LDAA #$2</c>, then <c>DECA</c>/<c>BNE</c> twice.</summary>
    private const int DelayUnitCycles = Immediate + (2 * (Inherent + Branch)) + Inherent + Branch;

    private const ushort FirstEnd = 0xFFE0;

    /// <summary><c>ZIREN</c>'s first length (<c>LDAA #$FF</c>), whose high byte is the delay count.</summary>
    private const byte FirstLengthHigh = 0xFF;

    private const byte FirstSlope = 0x20;

    /// <summary><c>ZIREN</c>'s first sweep (<c>LDX #$FEC0</c>): negative, so the count falls.</summary>
    private const ushort FirstSweep = 0xFEC0;

    /// <summary>
    ///     <c>ZIREN5</c> and the end of a sweep: <c>LDAA</c>, <c>ADDA</c>, <c>STAA</c>, <c>BCC</c>, (<c>INC</c> on a
    ///     carry), <c>LDX</c>, <c>CPX</c>, <c>BNE</c>.
    /// </summary>
    private const int GrowSweepCycles = Direct + Direct + StoreDirect + Branch + WordDirect + WordDirect + Branch;

    /// <summary>
    ///     <c>ZIRLP1</c>/<c>ZIRLP4</c> one level: <c>STAA SOUND</c> (counted by the write), <c>ADDA</c> or <c>SUBA</c>,
    ///     <c>BCC</c>.
    /// </summary>
    private const int LevelCycles = Immediate + Branch;

    /// <summary><c>ZIREN0</c> and <c>ZIREN1</c>: <c>STAA SLOPE</c>, <c>STX END2</c>, <c>LDX #$10</c>.</summary>
    private const int PassStartCycles = StoreDirect + WordStoreDirect + WordImmediate;

    /// <summary>The rounds of the triangle played at each sweep (<c>LDX #$10</c>).</summary>
    private const int RoundsPerSweep = 0x10;

    private const ushort SecondEnd = 0x0044;

    /// <summary><c>ZIREN</c> setting up the second pass: <c>LDAA</c>, <c>LDX</c>, then falling into <c>ZIREN0</c>.</summary>
    private const int SecondSetUpCycles = Immediate + WordImmediate;

    /// <summary>The second pass's slope and end (<c>LDAA #$1</c>, <c>LDX #$44</c>).</summary>
    private const byte SecondSlope = 0x01;

    /// <summary>
    ///     <c>ZIREN</c> setting up the first pass: <c>LDAA</c>, <c>STAA TOP</c>, <c>LDX</c>, <c>STX SWEEP</c>,
    ///     <c>LDAA</c>, <c>LDX</c>, <c>BSR</c>.
    /// </summary>
    private const int SetUpCycles = Immediate + StoreDirect + WordImmediate + WordStoreDirect + Immediate +
                                    WordImmediate + CallShort;

    private const int TriangleMiddleCycles = CallShort + Immediate;

    /// <summary><c>ZIRLOP</c>: <c>CLRA</c>, then <c>BSR ZIRT</c> and <c>LDAA #$E0</c> between the two halves.</summary>
    private const int TriangleStartCycles = Inherent;

    /// <summary>The step each level of the triangle moves by (<c>ADDA #$20</c>, <c>SUBA #$20</c>).</summary>
    private const int TriangleStep = 0x20;

    private readonly BoardOutput _boardOutput;
    private ushort _length = FirstLengthHigh << 8;
    private ushort _sweep = FirstSweep;

    /// <summary>Creates the sound on the board's output port.</summary>
    /// <param name="boardOutput">The board's output port.</param>
    private SirenSound(BoardOutput boardOutput)
    {
        _boardOutput = boardOutput;
    }

    /// <summary>Plays the air raid siren (sound <c>ZIREN</c>).</summary>
    /// <param name="boardOutput">The board's output port.</param>
    /// <returns>The sound's output changes.</returns>
    public static IEnumerable<OutputChange> Play(BoardOutput boardOutput)
    {
        return new SirenSound(boardOutput).Play();
    }

    private IEnumerable<OutputChange> Play()
    {
        _boardOutput.Wait(SetUpCycles);
        foreach (var change in PlayPass(FirstSlope, FirstEnd))
            yield return change;

        _boardOutput.Wait(Return);
        _boardOutput.Wait(SecondSetUpCycles);
        foreach (var change in PlayPass(SecondSlope, SecondEnd))
            yield return change;

        _boardOutput.Wait(Return);
    }

    /// <summary>Plays sweeps until the sweep reaches the end (<c>ZIREN0</c> to <c>ZIREN5</c>).</summary>
    /// <param name="slope">How much the sweep grows after each (<c>SLOPE</c>).</param>
    /// <param name="end">The sweep that ends the pass (<c>END2</c>).</param>
    /// <returns>The output changes.</returns>
    private IEnumerable<OutputChange> PlayPass(byte slope, ushort end)
    {
        _boardOutput.Wait(PassStartCycles);
        do
        {
            foreach (var change in PlaySweep())
                yield return change;

            GrowSweep(slope);
        } while (_sweep != end);
    }

    /// <summary>Plays the triangles of one sweep, each longer than the last by the sweep.</summary>
    /// <returns>The output changes.</returns>
    private IEnumerable<OutputChange> PlaySweep()
    {
        for (var round = 0; round < RoundsPerSweep; round++)
        {
            foreach (var change in PlayTriangle())
                yield return change;

            _boardOutput.Wait(AddSweepCycles);
            _length = (ushort)(_length + _sweep);
        }
    }

    /// <summary>Grows the sweep by the slope. It takes longer when the low byte carries into the high one.</summary>
    /// <param name="slope">How much the sweep grows (<c>SLOPE</c>).</param>
    private void GrowSweep(byte slope)
    {
        var carries = (_sweep & 0xFF) + slope > 0xFF;
        if (carries)
            _boardOutput.Wait(ModifyExtended);

        _boardOutput.Wait(GrowSweepCycles);
        _sweep = (ushort)(_sweep + slope);
        _boardOutput.Wait(WordImmediate);
    }

    /// <summary>One flat triangle: up in steps of $20, a wait, down in steps of $20, a wait (<c>ZIRLOP</c>).</summary>
    /// <returns>The output changes.</returns>
    private IEnumerable<OutputChange> PlayTriangle()
    {
        _boardOutput.Wait(TriangleStartCycles);
        for (var level = 0; level <= 0xFF; level += TriangleStep)
        {
            yield return _boardOutput.Store((byte)level);
            _boardOutput.Wait(LevelCycles);
        }

        _boardOutput.Wait(TriangleMiddleCycles);
        WaitOneLength();
        for (var level = 0xE0; level >= 0; level -= TriangleStep)
        {
            yield return _boardOutput.Store((byte)level);
            _boardOutput.Wait(LevelCycles);
        }

        WaitOneLength();
    }

    /// <summary>Waits for the length's high byte, in units of a few instructions (<c>ZIRT</c>).</summary>
    private void WaitOneLength()
    {
        var count = (byte)(_length >> 8);
        _boardOutput.Wait(DelayStartCycles + (CountdownLoop.Runs(count) * DelayUnitCycles) + Return);
    }
}
