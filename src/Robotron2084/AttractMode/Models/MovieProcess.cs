using Robotron2084.Entities;

namespace Robotron2084.AttractMode.Models;

/// <summary>
///     One program running in the attract movie: it reads a character's script and moves, animates or changes that
///     character, one step at a time.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>Original source: <c>RRSCRIPT.ASM</c>, the object script reader <c>OSCAN</c> and its opcodes</item>
///         <item>Disassembly: the script reader that <c>INTRODUCE_GAME_CHARACTER_FROM_SCRIPT</c> ($7B0F) starts</item>
///     </list>
/// </remarks>
internal sealed record MovieProcess
{
    /// <summary>How many arcade frames the MONO action waits between its steps.</summary>
    private const int MonoWaitArcadeFrames = 3;

    /// <summary>How many times the RPROG action shakes the row up and down.</summary>
    private const int ReprogramShakeCount = 0x40;

    /// <summary>How many bytes one step takes in a walk table: the image, the x step and the y step.</summary>
    private const int WalkTableStepBytes = 3;

    /// <summary>How many bytes one walk takes in a walk table: four steps and the terminator that ends them.</summary>
    private const int WalkTableStride = 4 * WalkTableStepBytes + 1;

    /// <summary>The byte that ends a walk's steps in a walk table.</summary>
    private const byte WalkTableTerminator = 0xFF;

    /// <summary>The character this program moves and draws.</summary>
    public required MovieObject MovieObject { get; init; }

    /// <summary>Where the program has got to in <see cref="AttractMovieData.Scripts" />.</summary>
    /// <remarks>The scripts name places by the arcade's memory addresses, which are turned into this index.</remarks>
    public int ScriptIndex { get; set; }

    /// <summary>Whether the program is still running.</summary>
    public bool IsAlive { get; private set; } = true;

    /// <summary>How many arcade frames to wait before the next step.</summary>
    private int WaitArcadeFrames { get; set; }

    /// <summary>The action it is part way through, or <see cref="MovieAction.None" />.</summary>
    private MovieAction Action { get; set; }

    /// <summary>How many walking steps are left in the walk.</summary>
    private int StepsLeft { get; set; }

    /// <summary>Where it is in its walk table, or which way a brain is walking.</summary>
    private int WalkIndex { get; set; }

    /// <summary>Where a brain is in its four-frame walk cycle (<c>ANATAB</c>).</summary>
    private int WalkCycleIndex { get; set; }

    /// <summary>How many more animation frames <see cref="MovieAction.Cycle" /> will show.</summary>
    private int CycleAdvancesLeft { get; set; }

    /// <summary>How many arcade frames each animation frame of <see cref="MovieAction.Cycle" /> is shown for.</summary>
    private int CycleArcadeFrames { get; set; }

    /// <summary>How many more steps <see cref="MovieAction.Mono" /> lasts.</summary>
    private int MonoStepsLeft { get; set; }

    /// <summary>How many more shakes <see cref="MovieAction.ReprogramShake" /> makes.</summary>
    private int ReprogramShakesLeft { get; set; }

    /// <summary>Whether the next shake moves the character up.</summary>
    private bool IsShakingUp { get; set; }

    /// <summary>How many more times a <c>LOOPER</c> block runs.</summary>
    private int LoopPassesLeft { get; set; }

    /// <summary>One step of this process.</summary>
    public void Step(AttractObjectMachine attractObjectMachine)
    {
        if (WaitArcadeFrames > 0 && --WaitArcadeFrames > 0)
            return;

        if (Action != MovieAction.None)
            RunAction(attractObjectMachine);

        // When the action has finished, the ROM returns into the script loop with
        // `JMP [LEV2,U]`, i.e. the next opcode runs in this same pass.
        if (WaitArcadeFrames > 0 || Action != MovieAction.None)
            return;

        ReadScript(attractObjectMachine);
    }

    // ---- the arcade's object opcodes (notes §95.3, the R5 $7B58 table) -----

    /// <summary>Runs the script's opcodes one after another, until one makes the process wait or ends it.</summary>
    /// <param name="attractObjectMachine">The machine the process runs in.</param>
    private void ReadScript(AttractObjectMachine attractObjectMachine)
    {
        while (IsAlive)
        {
            if (!ReadOp(attractObjectMachine))
                return;
        }
    }

    /// <summary>Runs the opcode the script has reached.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             It gets true while the program should keep reading, and false when the opcode has put it to sleep or
    ///             ended it.
    ///         </item>
    ///         <item>
    ///             The arcade's table is a list of 28 jumps. Here the opcodes are split into the groups they already
    ///             belong to, so that no one method is a wall of cases.
    ///         </item>
    ///         <item>Original source: <c>RRSCRIPT.ASM</c> <c>SCTABL</c> and <c>JMP [LEV2,U]</c> (notes §95.3)</item>
    ///         <item>Disassembly: <c>INVOKE_ACTION_FROM_CHARACTER_INTRO_SCRIPT</c> ($7B39), whose <c>JMP [$0E,U]</c> at $7B55 is the <c>JMP [LEV2,U]</c></item>
    ///     </list>
    /// </remarks>
    private bool ReadOp(AttractObjectMachine attractObjectMachine)
    {
        int opcode = attractObjectMachine.Read(this);
        return opcode switch
        {
            <= 6 => ReadObjectOp(attractObjectMachine, opcode), // 0 NOP · 1 SETOB · 2 SETIM · 3-6 M*
            <= 9 => ReadPlacementOp(attractObjectMachine, opcode), // 7 SETPOS · 8 SETXV · 9 SETYV
            <= 13 => ReadLifetimeOp(attractObjectMachine, opcode), // 10 CYCLE · 11 REST · 12 DIE · 13 EXP
            <= 19 => ReadFlowOp(attractObjectMachine, opcode), // 14-17 JUMP/HIB/REBORN/FORK · 18-19 FIRE
            <= 21 => ReadLoopOp(attractObjectMachine, opcode), // 20 LOOPER · 21 GHOST
            <= 27 => ReadStateOp(attractObjectMachine, opcode), // 22-27 SETRP · GDIE · INCIM · MONO…
            _ => HaltOnUnknownOpcode()
        };
    }

    /// <summary>Family 0-6: what the object IS (descriptor, image) and its four walks.</summary>
    private bool ReadObjectOp(AttractObjectMachine attractObjectMachine, int opcode)
    {
        switch (opcode)
        {
            case 0: // The table's RTS entry — a NOP.
                return true;

            case 1: // SETOB
                MovieObject.Descriptor = MovieDescriptors.Resolve(attractObjectMachine.ReadWord(this));
                SetImage(0);
                return true;

            case 2: // SETIM
                SetImage(attractObjectMachine.Read(this));
                return true;

            case 3: // MLEFT
                return BeginWalk(attractObjectMachine.Read(this), WalkSequence.Left);

            case 4: // MRIGHT
                return BeginWalk(attractObjectMachine.Read(this), WalkSequence.Right);

            case 5: // MDOWN
                return BeginWalk(attractObjectMachine.Read(this), WalkSequence.Down);

            case 6: // MUP
                return BeginWalk(attractObjectMachine.Read(this), WalkSequence.Up);

            default:
                return HaltOnUnknownOpcode();
        }
    }

    /// <summary>Family 7-9: where the object is and how it drifts.</summary>
    private bool ReadPlacementOp(AttractObjectMachine attractObjectMachine, int opcode)
    {
        switch (opcode)
        {
            case 7: // SETPOS — column, row.
                {
                    int column = attractObjectMachine.Read(this);
                    int row = attractObjectMachine.Read(this);
                    MovieObject.XSubpixels = column << 8;
                    MovieObject.YSubpixels = row << 8;
                    return true;
                }

            case 8: // SETXV
                MovieObject.XVelocitySubpixels = attractObjectMachine.ReadSignedWord(this);
                return true;

            case 9: // SETYV
                MovieObject.YVelocitySubpixels = attractObjectMachine.ReadSignedWord(this);
                return true;

            default:
                return HaltOnUnknownOpcode();
        }
    }

    /// <summary>Family 10-13: how long the object lives and how its animation frame advances.</summary>
    private bool ReadLifetimeOp(AttractObjectMachine attractObjectMachine, int opcode)
    {
        switch (opcode)
        {
            case 10: // CYCLE — frames per image, number of advances.
                CycleArcadeFrames = attractObjectMachine.Read(this);
                CycleAdvancesLeft = attractObjectMachine.Read(this);
                Action = MovieAction.Cycle;
                AdvanceImage();
                WaitArcadeFrames = CycleArcadeFrames;
                return false;

            case 11: // REST
                WaitArcadeFrames = attractObjectMachine.Read(this);
                return false;

            case 12: // DIE
                KillObject();
                return false;

            case 13: // EXP — remove the object and explode where it stood.
                attractObjectMachine.AddExplosion(new MovieExplosion(
                    MovieObject.Descriptor?.Animation ?? MovieAnimation.Grunt,
                    MovieObject.AnimationFrameIndex,
                    MovieObject.GetColumn(),
                    AttractObjectMachine.ExplosionRow));
                KillObject();
                return false;

            default:
                return HaltOnUnknownOpcode();
        }
    }

    /// <summary>Family 14-19: the script's own flow — jumps, forks and gunfire.</summary>
    private bool ReadFlowOp(AttractObjectMachine attractObjectMachine, int opcode)
    {
        switch (opcode)
        {
            case 14: // JUMP
                ScriptIndex = attractObjectMachine.ReadWord(this) - attractObjectMachine.MovieData.ScriptBase;
                return true;

            case 15: // HIB — off the object list (not drawn, not moved).
                MovieObject.IsOnList = false;
                return true;

            case 16: // REBORN — back onto it.
                MovieObject.IsOnList = true;
                return true;

            case 17: // FORK — a new object and process from that script.
                attractObjectMachine.StartScript(attractObjectMachine.ReadWord(this));
                return true;

            case 18: // LFIRE — bolt lifetime, then the frames this script waits.
                {
                    int lifetime = attractObjectMachine.Read(this);
                    attractObjectMachine.SpawnLaser(MovieObject, lifetime, false);
                    WaitArcadeFrames = attractObjectMachine.Read(this);
                    return false;
                }

            case 19: // RFIRE
                {
                    int lifetime = attractObjectMachine.Read(this);
                    attractObjectMachine.SpawnLaser(MovieObject, lifetime, true);
                    WaitArcadeFrames = attractObjectMachine.Read(this);
                    return false;
                }

            default:
                return HaltOnUnknownOpcode();
        }
    }

    /// <summary>Family 20-21: the LOOPER block and the GHOST second process.</summary>
    private bool ReadLoopOp(AttractObjectMachine attractObjectMachine, int opcode)
    {
        switch (opcode)
        {
            case 20: // LOOPER — `count` passes over the block from the label.
                {
                    int count = attractObjectMachine.Read(this);
                    var labelIndex = attractObjectMachine.ReadWord(this) - attractObjectMachine.MovieData.ScriptBase;
                    if (LoopPassesLeft == 0)
                        LoopPassesLeft = count;

                    if (--LoopPassesLeft != 0)
                        ScriptIndex = labelIndex;

                    return true;
                }

            case 21: // GHOST — another process on the SAME object.
                {
                    var scriptAddress = attractObjectMachine.ReadWord(this);
                    attractObjectMachine.AddProcess(new MovieProcess
                    {
                        MovieObject = MovieObject,
                        ScriptIndex = scriptAddress - attractObjectMachine.MovieData.ScriptBase
                    });
                    return true;
                }

            default:
                return HaltOnUnknownOpcode();
        }
    }

    /// <summary>Family 22-27: the object's own state — moves, the MONO box, the shakes.</summary>
    private bool ReadStateOp(AttractObjectMachine attractObjectMachine, int opcode)
    {
        switch (opcode)
        {
            case 22: // SETRP — a relative move in whole columns/rows, no animation.
                {
                    int dx = (sbyte)attractObjectMachine.Read(this);
                    int dy = (sbyte)attractObjectMachine.Read(this);
                    MovieObject.XSubpixels += dx << 8;
                    MovieObject.YSubpixels += dy << 8;
                    return true;
                }

            case 23: // GDIE — kill the process, keep the object.
                IsAlive = false;
                return false;

            case 24: // INCIM
                AdvanceImage();
                return true;

            case 25: // MONO — box colour, image colour, frames, special (brain in the box).
                {
                    // The colour operands are doubled-nibble palette values exactly
                    // like the page script's COLOR ($AA = palette index 10), so the palette index is the
                    // HIGH nibble — and 0 means "no box".
                    var boxPaletteIndex = attractObjectMachine.Read(this) >> 4;
                    var silhouettePaletteIndex = attractObjectMachine.Read(this) >> 4;
                    MonoStepsLeft = attractObjectMachine.Read(this);
                    var isBrainVisible = attractObjectMachine.Read(this) != 0;
                    AttractObjectMachine.BeginMono(MovieObject, boxPaletteIndex, silhouettePaletteIndex, isBrainVisible);
                    Action = MovieAction.Mono;
                    WaitArcadeFrames = MonoWaitArcadeFrames;
                    return false;
                }

            case 26: // RPROG — the 64-step vertical shake.
                // PSHAKE ($868C) is a ONE-BYTE script: RPROG owns the process
                // until it ends, so return false (stop reading).
                ReprogramShakesLeft = ReprogramShakeCount;
                IsShakingUp = false;
                Action = MovieAction.ReprogramShake;
                WaitArcadeFrames = 0;
                return false;

            case 27: // PDEAD — the score electrodes' retirement (notes §95.10).
                MovieObject.IsOnList = false;
                IsAlive = false;
                return false;

            default:
                return HaltOnUnknownOpcode();
        }
    }

    /// <summary>Ends the program, because it has reached something that is not an opcode.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Stopping is better than running off the end of the script block. It is the same end as GDIE and PDEAD.</item>
    ///         <item>The arcade's table has no such opcode.</item>
    ///     </list>
    /// </remarks>
    private bool HaltOnUnknownOpcode()
    {
        IsAlive = false;
        return false;
    }

    /// <summary>Starts a walk of <paramref name="steps" /> steps in the direction of <paramref name="walkSequence" />.</summary>
    /// <returns>True when there is nothing to walk, so the script goes on reading; false when the walk has begun.</returns>
    private bool BeginWalk(int steps, WalkSequence walkSequence)
    {
        if (MovieObject.Descriptor is not { } descriptor || steps <= 0)
            return true;

        StepsLeft = steps;
        Action = MovieAction.Walk;
        if (descriptor.Walk == MovieWalk.BrainStep)
        {
            WalkIndex = (int)walkSequence;
            WalkCycleIndex = 0;
            WaitArcadeFrames = descriptor.StepNap;
        }
        else
        {
            WalkIndex = (int)walkSequence * WalkTableStride;
            WaitArcadeFrames = AttractObjectMachine.WalkStepArcadeFrames;
        }

        return false;
    }

    /// <summary>Does one step of the action the program is part way through.</summary>
    private void RunAction(AttractObjectMachine attractObjectMachine)
    {
        switch (Action)
        {
            case MovieAction.Walk:
                StepWalk(attractObjectMachine);
                break;

            case MovieAction.Cycle:
                if (--CycleAdvancesLeft <= 0)
                {
                    Action = MovieAction.None;
                    break;
                }

                AdvanceImage();
                WaitArcadeFrames = CycleArcadeFrames;
                break;

            case MovieAction.Mono:
                StepMono();
                break;

            case MovieAction.ReprogramShake:
                StepReprogramShake(attractObjectMachine);
                break;
        }
    }

    /// <summary>ANA2 / BANA2: one walk step, ending the action after the last one.</summary>
    private void StepWalk(AttractObjectMachine attractObjectMachine)
    {
        // Only the WALK actions need the descriptor (its walk table and
        // animation frame count); MONO and RPROG drive any object. A descriptor-less
        // walk must STOP the action: carrying on would read the next
        // script's opcodes as its own (notes §97.4).
        if (MovieObject.Descriptor is not { } descriptor)
        {
            Action = MovieAction.None;
            return;
        }

        // Move, DEC the step count, and only SLEEP again while steps remain — the
        // LAST step falls straight through to the script (`JMP [LEV2,U]`). Sleeping
        // once more after it would put every walk a step period behind and drag the
        // whole script's later phases with it (notes §96.10).
        TakeWalkStep(descriptor, attractObjectMachine.MovieData);
        StepsLeft--;
        WaitArcadeFrames = 0;
        if (StepsLeft > 0)
        {
            WaitArcadeFrames = GetWalkStepArcadeFrames(descriptor);
            return;
        }

        Action = MovieAction.None;
    }

    /// <summary>Takes one step of the object's own walk: a brain's, or one from the walk tables.</summary>
    /// <param name="descriptor">The object's descriptor, which says how it walks.</param>
    /// <param name="movieData">The ROM data that holds the walk tables.</param>
    private void TakeWalkStep(MovieDescriptor descriptor, AttractMovieData movieData)
    {
        if (descriptor.Walk == MovieWalk.BrainStep)
        {
            BrainStep(descriptor, movieData);
            return;
        }

        TableStep(descriptor.Walk, movieData);
    }

    /// <summary>Gets how long the object waits between two steps of its walk.</summary>
    /// <param name="descriptor">The object's descriptor, which says how it walks.</param>
    /// <returns>The wait, in arcade frames.</returns>
    private static int GetWalkStepArcadeFrames(MovieDescriptor descriptor)
    {
        return descriptor.Walk == MovieWalk.BrainStep ? descriptor.StepNap : AttractObjectMachine.WalkStepArcadeFrames;
    }

    /// <summary>Moves the boxed object along, and redraws its box.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>The object is already off the object list (HIB), so nothing else moves it.</item>
    ///         <item>
    ///             It moves by whole columns, every third frame: <c>ADDA OXV,X</c> adds the high byte of the speed to the
    ///             packed column and row address.
    ///         </item>
    ///         <item>After the number of passes the opcode asked for, the object is REBORN.</item>
    ///         <item>Original source: <c>RRSCRIPT.ASM</c> <c>MONOP</c></item>
    ///         <item>Disassembly: the <c>MONO</c> opcode routine at $7B90</item>
    ///     </list>
    /// </remarks>
    private void StepMono()
    {
        MovieObject.XSubpixels += MovieObject.XVelocitySubpixels & ~0xFF;
        MovieObject.YSubpixels += MovieObject.YVelocitySubpixels & ~0xFF;

        if (--MonoStepsLeft <= 0)
        {
            MovieObject.IsMonoActive = false;
            MovieObject.IsOnList = true;
            Action = MovieAction.None;
            return;
        }

        WaitArcadeFrames = MonoWaitArcadeFrames;
    }

    /// <summary>RPROGP: bounce the row by ±(random 0..7) a frame apart, 64 times, then die.</summary>
    private void StepReprogramShake(AttractObjectMachine attractObjectMachine)
    {
        var magnitude = attractObjectMachine.GetRandomBelow(8);
        if (IsShakingUp)
        {
            MovieObject.ShakeRowOffset = -magnitude;
            if (--ReprogramShakesLeft <= 0)
            {
                MovieObject.ShakeRowOffset = 0;
                IsAlive = false;
                return;
            }
        }
        else
        {
            MovieObject.ShakeRowOffset = magnitude;
        }

        IsShakingUp = !IsShakingUp;
        WaitArcadeFrames = 1;
    }

    /// <summary>Takes one walking step from the family member's or the hulk's walk table.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRSCRIPT.ASM</c> <c>ANA1</c> to <c>ANASUB</c>, with <c>RRF.ASM</c> <c>HUMANA</c> and <c>HLKANA</c> (notes §95.7)</item>
    ///         <item>Disassembly: the unlabelled family and hulk walker at $7E00 to $7E40, with the tables at $03CF and $01CC</item>
    ///     </list>
    /// </remarks>
    private void TableStep(MovieWalk walk, AttractMovieData movieData)
    {
        var table = movieData.WalkFamilyMember;
        if (walk == MovieWalk.Hulk)
            table = movieData.WalkHulk;

        SetImage(table[WalkIndex] >> 2);
        ApplyStep((sbyte)table[WalkIndex + 1], (sbyte)table[WalkIndex + 2]);

        WalkIndex += WalkTableStepBytes;
        if (table[WalkIndex] == WalkTableTerminator)
            WalkIndex -= WalkTableStride - 1;
    }

    /// <summary>BR* — the descriptor's own step size, cycling the 4-entry ANATAB.</summary>
    private void BrainStep(MovieDescriptor descriptor, AttractMovieData movieData)
    {
        var walkSequence = (WalkSequence)WalkIndex;
        var dx = walkSequence switch
        {
            WalkSequence.Left => -descriptor.StepSize,
            WalkSequence.Right => descriptor.StepSize,
            _ => 0
        };
        var dy = walkSequence switch
        {
            WalkSequence.Down => descriptor.StepSize,
            WalkSequence.Up => -descriptor.StepSize,
            _ => 0
        };
        ApplyStep(dx, dy);

        SetImage(((int)walkSequence * 3) + movieData.AnimationFrameCycleTable[WalkCycleIndex]);
        WalkCycleIndex = (WalkCycleIndex + 1) % movieData.AnimationFrameCycleTable.Length;
    }

    /// <summary>Moves the object one step. The sideways distance is in arcade pixels, and a column is two of them.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRSCRIPT.ASM</c> <c>DYDX</c></item>
    ///         <item>Disassembly: the unlabelled routine at $7DDF</item>
    ///     </list>
    /// </remarks>
    private void ApplyStep(int dx, int dy)
    {
        MovieObject.XSubpixels += dx * 128;
        MovieObject.YSubpixels += dy << 8;
    }

    /// <summary>Shows the next image of the character's animation, wrapping at the last.</summary>
    private void AdvanceImage()
    {
        var count = MovieObject.Descriptor?.AnimationFrameCount ?? 1;
        if (count > 1)
            SetImage((MovieObject.AnimationFrameIndex + 1) % count);
    }

    /// <summary>Shows the image at <paramref name="index" /> of the character's animation.</summary>
    private void SetImage(int index)
    {
        MovieObject.AnimationFrameIndex = index;
    }

    /// <summary>Ends the character and this program with it.</summary>
    private void KillObject()
    {
        MovieObject.IsDead = true;
        IsAlive = false;
    }
}
