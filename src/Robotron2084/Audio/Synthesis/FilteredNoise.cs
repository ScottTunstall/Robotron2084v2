using Robotron2084.Audio.Synthesis.Models;

using static Robotron2084.Audio.Synthesis.InstructionCycles;

namespace Robotron2084.Audio.Synthesis;

/// <summary>
///     Smoothed noise: the level slides up or down towards a random target, as fast as a limit allows, then
///     jumps to the next target. The limit shrinks every so often, so the noise grows duller and dies away.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             Original source: <c>VSNDRM3.SRC</c>, routines <c>CANNON</c>, <c>HBOMB</c>, <c>FNLOAD</c> and <c>FNOISE</c>
///             ("FILTERED NOISE ROUTINE"), with the settings in <c>CANTB</c> ("DEFENDER SND #$17") and <c>HBMBTB</c>.
///         </item>
///         <item>Disassembly: none in this repo; ROM <c>$F780</c> (<c>CANNON</c>, from the jump table <c>JMPTBL</c>).</item>
///     </list>
///     The cannon, the hyperspace bomb, the thrust and the first background sound share this routine; their tables
///     (<c>CANTB</c>, <c>HBMBTB</c>, <c>THTB</c>, <c>BG1TB</c>) differ in the numbers in <see cref="FilteredNoiseParams" />. The
///     thrust and the background neither distort nor shrink, so they play until another sound number arrives.
/// </remarks>
internal sealed class FilteredNoise
{
    private const byte Background1FirstLimit = 1;

    /// <summary><c>HBMBTB</c>'s numbers: <c>FMAX</c> $40, <c>SAMPC</c> $1000, <c>LOFRQ</c> 1.</summary>
    private const byte BombFirstLimit = 0x40;

    private const ushort BombLevelsPerShrink = 0x1000;

    private const byte BombSmallestSlope = 1;

    /// <summary>
    ///     The bits of a byte. It is used to shift <see cref="_limit" />, both to set its starting value and to read its
    ///     top byte.
    /// </summary>
    private const int ByteBits = 8;

    /// <summary><c>CANTB</c>'s numbers: <c>FMAX</c> $FF, <c>SAMPC</c> $03E8, <c>LOFRQ</c> 0.</summary>
    private const byte CannonFirstLimit = 0xFF;

    private const ushort CannonLevelsPerShrink = 0x03E8;

    /// <summary>
    ///     <c>CANNON</c> and <c>FNLOAD</c> loading <c>CANTB</c> (<c>LDX</c>, <c>BRA</c>, <c>LDAA</c>, <c>STAA</c>,
    ///     <c>LDAA</c>, <c>STAA</c>, <c>LDAA</c>, <c>LDAB</c>, <c>LDX 4,X</c>), then <c>FNOISE</c> keeping it
    ///     (<c>STAA</c>, <c>STAB</c>, <c>STX</c>, <c>CLR FLO</c>).
    /// </summary>
    private const int CannonSetUpCycles =
        WordImmediate + Branch + Indexed + StoreDirect + Indexed + StoreDirect + Indexed + Indexed + WordIndexed
        + StoreDirect + StoreDirect + WordStoreDirect + ModifyExtended;

    private const byte CannonSmallestSlope = 0;

    /// <summary>Checking whether the target is reached: <c>CMPA LO</c> and a branch.</summary>
    private const int CheckTargetCycles = Direct + Branch;

    /// <summary>
    ///     Choosing this slide's slope: <c>LDAB FMAX</c>, <c>TST DSFLG</c>, <c>BEQ</c>, <c>ANDB HI</c>,
    ///     <c>ADDB LOFRQ</c>, then <c>STAB FHI</c>, <c>LDAB FLO</c>, <c>CMPA LO</c>, <c>BHI</c>.
    /// </summary>
    private const int ChooseSlopeCycles =
        Direct + ModifyExtended + Branch + Direct + Direct + StoreDirect + Direct + Direct + Branch;

    /// <summary>Counting a level: <c>DEX</c>, <c>BEQ</c>.</summary>
    private const int CountLevelCycles = IndexStep + Branch;

    /// <summary>
    ///     The low byte of the limit at which the sound ends, once the high byte is 0 (<c>CMPB #7</c>). The low byte of
    ///     <see cref="_limit" /> is compared with this to tell whether the limit has finished shrinking.
    /// </summary>
    private const byte FinalLimitLow = 7;

    /// <summary>
    ///     <c>FNOIS6</c> shrinking the limit by an eighth: <c>LDAB FDFLG</c>, <c>BEQ</c>, <c>LDAA</c>, <c>LDAB</c>,
    ///     three <c>LSRA</c>/<c>RORB</c>, <c>COMA</c>, <c>NEGB</c>, <c>SBCA</c>, <c>ADDB</c>, <c>ADCA</c>,
    ///     <c>STAB</c>, <c>STAA</c>, <c>BNE</c>.
    /// </summary>
    private const int ShrinkCycles =
        Direct + Branch + Direct + Direct + (ShrinkShift * 2 * Inherent) + Inherent + Inherent + Immediate
        + Direct + Direct + StoreDirect + StoreDirect + Branch;

    /// <summary>
    ///     How far the limit is shifted to get the eighth it shrinks by (three <c>LSRA</c>/<c>RORB</c> pairs).
    ///     <see cref="_limit" /> is shifted down by this many bits, and the result is subtracted from <see cref="_limit" />,
    ///     so the limit shrinks.
    /// </summary>
    private const int ShrinkShift = 3;

    /// <summary>Sliding one step: <c>ADDB</c>/<c>SUBB FLO</c>, <c>ADCA</c>/<c>SBCA FHI</c>, <c>BCS</c>.</summary>
    private const int SlideCycles = Direct + Direct + Branch;

    /// <summary><c>FNOIS0</c> starting a stretch: <c>LDX SAMPC</c>, <c>LDAA SOUND</c>.</summary>
    private const int StartStretchCycles = WordDirect + Extended;

    /// <summary><c>THTB</c>'s <c>FMAX</c>, 3, and <c>BG1TB</c>'s, 1: the other numbers are all 0.</summary>
    private const byte ThrustFirstLimit = 3;

    /// <summary>The bits of a 16-bit sum that stay in it.</summary>
    private const int WordMask = 0xFFFF;

    private readonly BoardMemory _boardMemory;
    private readonly BoardOutput _boardOutput;
    private readonly FilteredNoiseParams _noiseParams;
    private byte _level;
    private ushort _levelsLeft;
    private ushort _limit;
    private int _slidePosition;

    /// <summary>Creates the sound on the board's memory and output port.</summary>
    /// <param name="boardMemory">The board's lasting variables, for the random numbers.</param>
    /// <param name="boardOutput">The board's output port.</param>
    /// <param name="noiseParams">The settings table's numbers.</param>
    private FilteredNoise(BoardMemory boardMemory, BoardOutput boardOutput, FilteredNoiseParams noiseParams)
    {
        _boardMemory = boardMemory;
        _boardOutput = boardOutput;
        _noiseParams = noiseParams;
        _limit = (ushort)(noiseParams.FirstLimit << ByteBits);
    }

    /// <summary>
    ///     Plays the first background sound (sound <c>BG1</c>, settings <c>BG1TB</c>), which goes on until another sound
    ///     number arrives.
    /// </summary>
    /// <param name="boardMemory">The board's lasting variables, for the random numbers.</param>
    /// <param name="boardOutput">The board's output port.</param>
    /// <returns>The sound's output changes.</returns>
    public static IEnumerable<OutputChange> PlayBackground1(BoardMemory boardMemory, BoardOutput boardOutput)
    {
        return Start(boardMemory, boardOutput,
            new FilteredNoiseParams(Background1FirstLimit, 0, 0, Immediate + StoreDirect + CannonSetUpCycles, false, false));
    }

    /// <summary>Plays the hyperspace bomb sound (sound <c>HBOMB</c>, settings <c>HBMBTB</c>).</summary>
    /// <param name="boardMemory">The board's lasting variables, for the random numbers.</param>
    /// <param name="boardOutput">The board's output port.</param>
    /// <returns>The sound's output changes.</returns>
    public static IEnumerable<OutputChange> PlayBomb(BoardMemory boardMemory, BoardOutput boardOutput)
    {
        return Start(boardMemory, boardOutput,
            new FilteredNoiseParams(BombFirstLimit, BombLevelsPerShrink, BombSmallestSlope, CannonSetUpCycles - Branch));
    }

    /// <summary>Plays the cannon sound (sound <c>CANNON</c>).</summary>
    /// <param name="boardMemory">The board's lasting variables, for the random numbers.</param>
    /// <param name="boardOutput">The board's output port.</param>
    /// <returns>The sound's output changes.</returns>
    public static IEnumerable<OutputChange> PlayCannon(BoardMemory boardMemory, BoardOutput boardOutput)
    {
        return Start(boardMemory, boardOutput,
            new FilteredNoiseParams(CannonFirstLimit, CannonLevelsPerShrink, CannonSmallestSlope, CannonSetUpCycles));
    }

    /// <summary>
    ///     Plays the thrust sound (sound <c>THRUST</c>, settings <c>THTB</c>), which goes on until another sound number
    ///     arrives.
    /// </summary>
    /// <param name="boardMemory">The board's lasting variables, for the random numbers.</param>
    /// <param name="boardOutput">The board's output port.</param>
    /// <returns>The sound's output changes.</returns>
    public static IEnumerable<OutputChange> PlayThrust(BoardMemory boardMemory, BoardOutput boardOutput)
    {
        return Start(boardMemory, boardOutput, new FilteredNoiseParams(ThrustFirstLimit, 0, 0, CannonSetUpCycles, false, false));
    }

    private static IEnumerable<OutputChange> Start(BoardMemory boardMemory, BoardOutput boardOutput, FilteredNoiseParams noiseParams)
    {
        boardOutput.Wait(noiseParams.SetUpCycles);
        return new FilteredNoise(boardMemory, boardOutput, noiseParams).Play();
    }

    /// <summary>Plays stretches of slides, shrinking the limit after each, until it reaches its end (<c>FNOIS0</c>).</summary>
    /// <returns>The output changes.</returns>
    private IEnumerable<OutputChange> Play()
    {
        StartStretch();
        do
        {
            foreach (var change in SlideToTarget())
                yield return change;
        } while (_levelsLeft != 0 || StartNextStretch());
    }

    /// <summary>Starts a stretch of slides from the level on the port (<c>FNOIS0</c>).</summary>
    private void StartStretch()
    {
        _boardOutput.Wait(StartStretchCycles);
        _levelsLeft = _noiseParams.LevelsPerShrink;
        _level = _boardOutput.Level;
    }

    /// <summary>Shrinks the limit and, unless it has reached its end, goes on to the next stretch. A noise that does not shrink carries on as it was.</summary>
    /// <returns>True when there is another stretch to play.</returns>
    private bool StartNextStretch()
    {
        if (!ShrinkLimit())
            return false;

        if (_noiseParams.Shrinks)
            StartStretch();

        return true;
    }

    /// <summary>Takes an eighth off the slope limit (<c>FNOIS6</c>).</summary>
    /// <returns>True to play another stretch; false once the limit has shrunk to its end.</returns>
    private bool ShrinkLimit()
    {
        if (!_noiseParams.Shrinks)
        {
            _boardOutput.Wait(Direct + Branch);
            return true;
        }

        _boardOutput.Wait(ShrinkCycles);
        _limit = (ushort)(_limit - (_limit >> ShrinkShift));
        if (_limit >> ByteBits != 0)
            return true;

        _boardOutput.Wait(Immediate + Branch);
        return (byte)_limit != FinalLimitLow;
    }

    /// <summary>
    ///     Picks a random target and slides the level towards it one step per level, then jumps to it
    ///     (<c>FNOIS1</c> to <c>FNOIS5</c>); stops early when the stretch runs out of levels.
    /// </summary>
    /// <returns>The output changes.</returns>
    private IEnumerable<OutputChange> SlideToTarget()
    {
        foreach (var change in RandomStep.Run(_boardMemory, _boardOutput, _level, RandomStep.MixLevelCycles))
            yield return change;

        var slopeHigh = ChooseSlopeHigh();
        var slope = (slopeHigh << ByteBits) | (byte)_limit;
        _slidePosition = (_level << ByteBits) | (byte)_limit;
        var isFalling = _level > _boardMemory.RandomLow;
        do
        {
            _boardOutput.Wait(CountLevelCycles);
            _levelsLeft--;
            if (_levelsLeft == 0)
                yield break;

            yield return _boardOutput.Store(_level);
            _boardOutput.Wait(SlideCycles);
        } while (SlideLevel(slope, isFalling));

        _boardOutput.Wait(Direct);
        _level = _boardMemory.RandomLow;
        yield return _boardOutput.Store(_level);
        _boardOutput.Wait(Branch);
    }

    /// <summary>
    ///     The slope's high byte: the limit's own, or, when distorted, the limit masked by the random high byte plus the
    ///     smallest slope.
    /// </summary>
    /// <returns>The byte (<c>FHI</c>).</returns>
    private byte ChooseSlopeHigh()
    {
        var limitHigh = (byte)(_limit >> ByteBits);
        if (!_noiseParams.IsDistorted)
        {
            _boardOutput.Wait(ChooseSlopeCycles - (2 * Direct));
            return limitHigh;
        }

        _boardOutput.Wait(ChooseSlopeCycles);
        return (byte)((limitHigh & _boardMemory.RandomHigh) + _noiseParams.SmallestSlope);
    }

    /// <summary>Moves the level one slope towards the target, unless that would take it past the end of its range.</summary>
    /// <param name="slope">How far the level moves, in 256ths of a level.</param>
    /// <param name="isFalling">True when the target is below the level.</param>
    /// <returns>True while the level has not reached the target.</returns>
    private bool SlideLevel(int slope, bool isFalling)
    {
        var next = GetNextSlidePosition(slope, isFalling);
        if (next is < 0 or > WordMask)
            return false;

        _slidePosition = next;
        _level = (byte)(next >> ByteBits);
        _boardOutput.Wait(CheckTargetCycles);
        if (isFalling == (_level > _boardMemory.RandomLow))
            return true;

        if (!isFalling)
            _boardOutput.Wait(Branch);

        return false;
    }

    /// <summary>Gets where the level would be after one more slope.</summary>
    /// <param name="slope">How far the level moves, in 256ths of a level.</param>
    /// <param name="isFalling">True when the level falls.</param>
    /// <returns>The place, in 256ths of a level. It may be outside the range a level can have.</returns>
    private int GetNextSlidePosition(int slope, bool isFalling)
    {
        return isFalling ? _slidePosition - slope : _slidePosition + slope;
    }
}
