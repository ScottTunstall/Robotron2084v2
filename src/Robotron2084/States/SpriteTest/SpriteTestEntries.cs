using System.Collections.Immutable;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Extensions;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Enemies.BerzerkRobots;
using Robotron2084.Entities.Enemies.Brains;
using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Entities.Enemies.EvilOttos;
using Robotron2084.Entities.Enemies.Gorfs;
using Robotron2084.Entities.Enemies.Grunts;
using Robotron2084.Entities.Enemies.Hulks;
using Robotron2084.Entities.Enemies.HunterKillers;
using Robotron2084.Entities.Enemies.Progs;
using Robotron2084.Entities.Enemies.Spheroids;
using Robotron2084.Entities.Enemies.Tanks;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.FamilyMembers;
using Robotron2084.Entities.Players;
using Robotron2084.Graphics;
using Robotron2084.Session.Models;
using Robotron2084.States.SpriteTest.Models;
using Robotron2084.Tuning;
using Robotron2084.Waves;
using Robotron2084.Waves.Models;

namespace Robotron2084.States.SpriteTest;

/// <summary>Makes the SPRITE TEST page's list: every sprite in the game, each animated as the game animates it.</summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             Each sprite's frames and timings come from the entity that shows it. A speed that changes from wave to
///             wave is the one in the first wave that has the sprite, taken from the CLASSIC one-player wave table (<see cref="WaveTables" />).
///         </item>
///         <item>
///             A sprite that walks a different way for each way held shows that walk while the way is held, and stays on
///             its frame when none is.
///         </item>
///         <item>
///             A sprite that grows or shrivels shows its whole change, holds the end of it for
///             <see cref="EndHoldArcadeFrames" />, then starts again.
///         </item>
///         <item>A sprite that never animates in the game is shown still.</item>
///     </list>
/// </remarks>
public static class SpriteTestEntries
{
    /// <summary>
    ///     How long a sprite that grows or shrivels is held on its last frame before it starts again, in arcade frames:
    ///     one second. The game has no such wait; it is there so that the change can be seen again and again.
    /// </summary>
    private const int EndHoldArcadeFrames = ArcadeClock.ArcadeFramesPerSecond;

    /// <summary>The eight ways a steerable sprite can be walked.</summary>
    private static readonly ImmutableArray<Direction8> AllDirections = [.. Enum.GetValues<Direction8>()];

    /// <summary>Makes the list, in the order the page shows it.</summary>
    /// <param name="textureSet">The textures the sprites are drawn from.</param>
    public static IReadOnlyList<SpriteTestEntry> Create(TextureSet textureSet)
    {
        List<SpriteTestEntry> entries =
        [
            CreatePlayer("PLAYER 1", textureSet.PlayerAnimationFrameTextures),
            CreatePlayer("PLAYER 2", textureSet.Player2AnimationFrameTextures),
            SpriteTestEntry.CreateUnsteerable("PLAYER 1 DEAD", SpriteTestCycle.CreateFromArcadeFrames(
                textureSet.PlayerDeadAnimationFrameTextures, DeadPlayerTuning.FliesStepIntervalArcadeFrames)),
            SpriteTestEntry.CreateUnsteerable("PLAYER 2 DEAD", SpriteTestCycle.CreateFromArcadeFrames(
                textureSet.Player2DeadAnimationFrameTextures, DeadPlayerTuning.FliesStepIntervalArcadeFrames)),
            CreateStretcher("PLAYER 1 STRETCHER (ON)", textureSet.StretcherPlayer1OnAnimationFrameTextures),
            CreateStretcher("PLAYER 1 STRETCHER (OFF)", textureSet.StretcherPlayer1OffAnimationFrameTextures),
            CreateStretcher("PLAYER 2 STRETCHER (ON)", textureSet.StretcherPlayer2OnAnimationFrameTextures),
            CreateStretcher("PLAYER 2 STRETCHER (OFF)", textureSet.StretcherPlayer2OffAnimationFrameTextures),
            SpriteTestEntry.CreateUnsteerable("PLAYER 1 TAPPING", SpriteTestCycle.CreateFromArcadeFrames(
                textureSet.PlayerTappingAnimationFrameTextures, PlayerTuning.TapIntervalArcadeFrames)),
            SpriteTestEntry.CreateUnsteerable("PLAYER 2 TAPPING", SpriteTestCycle.CreateFromArcadeFrames(
                textureSet.Player2TappingAnimationFrameTextures, PlayerTuning.TapIntervalArcadeFrames)),
            CreateFamilyMember("MOMMY", textureSet.MommyAnimationFrameTextures),
            CreateFamilyMember("DADDY", textureSet.DaddyAnimationFrameTextures),
            CreateFamilyMember("MIKEY", textureSet.MikeyAnimationFrameTextures),
            CreateGrunt(textureSet),
            CreateHulk(textureSet),
            CreateBrain(textureSet),
            CreateProg("PROG MOMMY", FamilyMemberKind.Mommy.GetAnimationFrames(textureSet)),
            CreateProg("PROG DADDY", FamilyMemberKind.Daddy.GetAnimationFrames(textureSet)),
            CreateProg("PROG MIKEY", FamilyMemberKind.Mikey.GetAnimationFrames(textureSet)),
            SpriteTestEntry.CreateUnsteerable("SPHEROID",
                SpriteTestCycle.CreateFromArcadeFrames(textureSet.SpheroidAnimationFrameTextures.Take(Spheroid.SpinLastAnimationFrame + 1),
                    SpheroidTuning.BeatIntervalArcadeFrames)),
            SpriteTestEntry.CreateUnsteerable("ENFORCER", SpriteTestCycle.CreateStill(textureSet.EnforcerTexture)),
            SpriteTestEntry.CreateUnsteerable("ENFORCER GROWING", CreateGrowth(
                textureSet.EnforcerAnimationFrameTextures.Skip(1).Take(EnforcerTuning.GrowSteps), EnforcerTuning.GrowIntervalArcadeFrames,
                textureSet.EnforcerTexture)),
            SpriteTestEntry.CreateUnsteerable("ENFORCER SPARK",
                SpriteTestCycle.CreateFromArcadeFrames(textureSet.SparkAnimationFrameTextures, SparkTuning.BeatIntervalArcadeFrames)),
            SpriteTestEntry.CreateUnsteerable("QUARK",
                SpriteTestCycle.CreateFromArcadeFrames(textureSet.QuarkAnimationFrameTextures.Take(QuarkTuning.TravelAnimationFrames),
                    QuarkTuning.BeatIntervalArcadeFrames)),
            CreateTank(textureSet),
            SpriteTestEntry.CreateUnsteerable("TANK GROWING", CreateGrowth(
                textureSet.TankGrowAnimationFrameTextures, TankTuning.GrowIntervalArcadeFrames, textureSet.TankAnimationFrameTextures[0])),
            SpriteTestEntry.CreateUnsteerable("TANK SHELL", SpriteTestCycle.CreateStill(textureSet.TankShellTexture)),
            .. CreateElectrodes(textureSet),
            SpriteTestEntry.CreateUnsteerable("SKULL", SpriteTestCycle.CreateStill(textureSet.SkullTexture)),
            .. textureSet.RescueBonusAnimationFrameTextures.Select((texture, index) =>
                SpriteTestEntry.CreateUnsteerable($"RESCUE BONUS {index + 1}", SpriteTestCycle.CreateStill(texture))),
            SpriteTestEntry.CreateUnsteerable("PROG BURST", SpriteTestCycle.CreateStill(textureSet.ProgBurstTexture)),
            SpriteTestEntry.CreateUnsteerable("SPARE LIFE", SpriteTestCycle.CreateStill(textureSet.SpareLifeTexture)),
            SpriteTestEntry.CreateUnsteerable("STORY CRUISE", SpriteTestCycle.CreateStill(textureSet.AttractCruiseTexture)),
            .. textureSet.AttractElectrodeAnimationFrameTextures.Select((texture, index) =>
                SpriteTestEntry.CreateUnsteerable($"STORY ELECTRODE {index + 1}", SpriteTestCycle.CreateStill(texture))),

            // The author's own robots, which the arcade does not have, come last.
            CreateBerzerkRobot(textureSet),
            SpriteTestEntry.CreateUnsteerable("GORF",
                SpriteTestCycle.CreateFromArcadeFrames(textureSet.GorfAnimationFrameTextures, GorfTuning.AnimationIntervalArcadeFrames)) with
            {
                WalkOn = new SpriteTestWalkOn([GorfTuning.StepPixels], ArcadeClock.ToClockUnits(GorfTuning.BeatIntervalArcadeFrames),
                    Gorf.GetHopRisePixels)
            },
            SpriteTestEntry.CreateUnsteerable("EVIL OTTO",
                SpriteTestCycle.CreateFromArcadeFrames(textureSet.EvilOttoAnimationFrameTextures, EvilOttoTuning.AnimationIntervalArcadeFrames)) with
            {
                WalkOn = new SpriteTestWalkOn([EvilOttoTuning.StepPixels], ArcadeClock.ToClockUnits(EvilOttoTuning.BeatIntervalArcadeFrames),
                    EvilOtto.GetHopRisePixels),
                DrawStyle = SpriteTestDrawStyle.Solid,
                ShapeColour = EvilOtto.DefaultColour
            },
            CreateHunterKiller(textureSet),
            CreateTerminator(textureSet)
        ];
        return entries;
    }

    /// <summary>
    ///     Makes the Berzerk robot: it plays its waiting animation until it walks, then walks the way held, one small step
    ///     every <see cref="BerzerkRobot.StepIntervalBeats" /> beats, with no random wait.
    /// </summary>
    private static SpriteTestEntry CreateBerzerkRobot(TextureSet textureSet)
    {
        var idle = SpriteTestCycle.CreateFromArcadeFrames(textureSet.BerzerkRobotIdleAnimationFrameTextures,
            BerzerkRobot.BeatIntervalArcadeFrames);

        // Four steps is a whole walk whichever way it goes: a sideways walk has two frames, and an up or down walk four.
        const int stepsInAWholeWalk = 4;
        return CreateSteerable("BERZERK ROBOT",
            direction => BerzerkRobot.GetWalkSequenceTowards(IntVector2.Zero, direction.ToIntVector()),
            walkSequence => SpriteTestCycle.CreateFromArcadeFrames(
                Enumerable.Range(0, stepsInAWholeWalk).Select(step =>
                    BerzerkRobot.GetWalkFrames(textureSet, walkSequence)[BerzerkRobot.GetWalkFrameIndex(walkSequence, step)]),
                BerzerkRobot.StepIntervalBeats * BerzerkRobot.BeatIntervalArcadeFrames),
            idle) with
        {
            // It takes the robot's own step (BerzerkRobot.GetNextPosition), and is drawn in its own colour, as in the game.
            WalkOn = new SpriteTestWalkOn([BerzerkRobot.StepPixels]),
            DrawStyle = SpriteTestDrawStyle.Solid,
            ShapeColour = BerzerkRobot.DefaultColour
        };
    }

    private static SpriteTestEntry CreateBrain(TextureSet textureSet)
    {
        var waveParams = GetFirstWaveWith(waveTableRow => waveTableRow.BrainCount);
        return CreateSteerable("BRAIN", direction => Brain.GetWalkSequence(direction.ToIntVector()), walkSequence =>
            SpriteTestCycle.CreateFromArcadeFrames(
                Enumerable.Range(0, Brain.WalkCycleLength)
                    .Select(step => textureSet.BrainAnimationFrameTextures[Brain.GetWalkAnimationFrameIndex(walkSequence, step)]),
                waveParams.BrainBeatWaitArcadeFrames)) with
        {
            WalkOn = new SpriteTestWalkOn([Brain.StepXPixels])
        };
    }

    /// <summary>
    ///     Makes one entry for each shape of electrode, in the colour of the first wave that has it. Each stands, then
    ///     shrivels as it does when it is shot. The Christmas ones and the
    ///     ones that cannot be destroyed come after them, in their own colours.
    /// </summary>
    private static IEnumerable<SpriteTestEntry> CreateElectrodes(TextureSet textureSet)
    {
        var variantCount = textureSet.ElectrodeAnimationFrameTextures.Length / WavePaletteTables.ElectrodeAnimationFramesPerVariant;
        for (var variant = 0; variant < variantCount; variant++)
        {
            var wave = GetFirstWaveWithElectrodeVariant(variant);
            var baseFrame = variant * WavePaletteTables.ElectrodeAnimationFramesPerVariant;
            var animationFrameTextures = textureSet.ElectrodeAnimationFrameTextures[baseFrame..(baseFrame + WavePaletteTables.ElectrodeAnimationFramesPerVariant)];
            yield return SpriteTestEntry.CreateUnsteerable($"ELECTRODE {variant + 1}", CreateShrivelCycle(animationFrameTextures)) with
            {
                DrawStyle = SpriteTestDrawStyle.Solid,
                ShapePaletteIndex = WavePaletteTables.GetElectrodePaletteIndex(wave)
            };
        }

        yield return SpriteTestEntry.CreateUnsteerable("XMAS TREE ELECTRODE", CreateShrivelCycle(textureSet.XmasTreeElectrodeAnimationFrameTextures));
        yield return SpriteTestEntry.CreateUnsteerable("XMAS PRESENT ELECTRODE", CreateShrivelCycle(textureSet.XmasPresentElectrodeAnimationFrameTextures));

        foreach (var row in IndestructibleElectrodeTypes.All)
        {
            var texture = textureSet.IndestructibleElectrodeTextures[row.ElectrodeType];
            yield return SpriteTestEntry.CreateUnsteerable($"{row.DisplayName} ELECTRODE", SpriteTestCycle.CreateStill(texture));
        }
    }

    /// <summary>Makes the cycle of an electrode that stands, then shrivels.</summary>
    /// <param name="animationFrameTextures">The electrode's full shape, then the smaller ones.</param>
    private static SpriteTestCycle CreateShrivelCycle(Texture2D[] animationFrameTextures)
    {
        var frames = Electrode.ShrivelIntervalArcadeFrames.Select((holdArcadeFrames, shrivelStep) =>
        {
            // The standing frame is also the first shrivel frame, so the stand is added to its hold.
            var standArcadeFrames = shrivelStep == 0 ? EndHoldArcadeFrames : 0;
            return new SpriteTestFrame(animationFrameTextures[shrivelStep], ArcadeClock.ToClockUnits(standArcadeFrames + holdArcadeFrames));
        });
        return new SpriteTestCycle([.. frames]);
    }

    /// <summary>
    ///     Makes the Terminator: it has a walk for each of left, right, down and up, laid out as the player's are.
    ///     It has no walk on, as it is not in the game yet and so has no speed.
    /// </summary>
    private static SpriteTestEntry CreateTerminator(TextureSet textureSet)
    {
        return CreateSteerable("TERMINATOR", Player.GetWalkSequence, walkSequence => SpriteTestCycle.CreateFromArcadeFrames(
            Enumerable.Range(0, Player.WalkCycleLength)
                .Select(step => textureSet.TerminatorAnimationFrameTextures[Player.GetWalkAnimationFrameIndex(walkSequence, step)]),
            TerminatorTuning.WalkAnimationIntervalArcadeFrames));
    }

    private static SpriteTestEntry CreateFamilyMember(string name, Texture2D[] animationFrameTextures)
    {
        return CreateSteerable(name, FamilyMember.GetDirectionBlock, directionBlock => SpriteTestCycle.CreateFromArcadeFrames(
            Enumerable.Range(0, FamilyMember.SubStepsPerDirection)
                .Select(subStep => animationFrameTextures[FamilyMember.GetWalkAnimationFrameIndex(directionBlock, subStep)]),
            FamilyMember.BeatIntervalArcadeFrames)) with
        {
            WalkOn = new SpriteTestWalkOn([
                .. Enumerable.Range(0, FamilyMember.SubStepsPerDirection).Select(subStep => ScreenSize.ToPortPixelsFromArcadePixels(
                    -FamilyMember.GetSidewaysStepArcadePixels(FamilyMember.GetDirectionBlock(Direction8.Left), subStep)))
            ])
        };
    }

    /// <summary>Makes a cycle that grows through its frames, then holds the grown frame for <see cref="EndHoldArcadeFrames" />.</summary>
    private static SpriteTestCycle CreateGrowth(IEnumerable<Texture2D> growTextures, int growIntervalArcadeFrames, Texture2D grownTexture)
    {
        var growClockUnits = ArcadeClock.ToClockUnits(growIntervalArcadeFrames);
        return new SpriteTestCycle(
        [
            .. growTextures.Select(texture => new SpriteTestFrame(texture, growClockUnits)),
            new SpriteTestFrame(grownTexture, ArcadeClock.ToClockUnits(EndHoldArcadeFrames))
        ]);
    }

    /// <summary>Makes the grunt: it walks the same whichever way it goes, and steps after a random number of beats.</summary>
    private static SpriteTestEntry CreateGrunt(TextureSet textureSet)
    {
        var waveParams = GetFirstWaveWith(waveTableRow => waveTableRow.GruntCount);
        return SpriteTestEntry.CreateUnsteerable("GRUNT", SpriteTestCycle.CreateFromArcadeFrames(
            Enumerable.Range(1, Grunt.WalkAnimationFrameCount)
                .Select(arcadeAnimationFrameNumber => textureSet.GruntAnimationFrameTextures[Grunt.GetAnimationFrameIndex(arcadeAnimationFrameNumber)]),
            Grunt.BeatIntervalArcadeFrames, waveParams.GruntMoveDelay)) with
        {
            WalkOn = new SpriteTestWalkOn([GruntChaseStep.StepXPixels])
        };
    }

    private static SpriteTestEntry CreateHulk(TextureSet textureSet)
    {
        var waveParams = GetFirstWaveWith(waveTableRow => waveTableRow.HulkCount);
        return CreateSteerable("HULK", direction => direction, direction => SpriteTestCycle.CreateFromArcadeFrames(
            Hulk.GetFrames(direction).Select(frame => textureSet.HulkAnimationFrameTextures[frame]),
            waveParams.HulkBeatIntervalArcadeFrames)) with
        {
            WalkOn = new SpriteTestWalkOn([
                .. Enumerable.Range(0, Hulk.GetFrames(Direction8.Left).Length)
                    .Select(step => ScreenSize.ToPortPixelsFromArcadePixels(Hulk.GetSidewaysStepArcadePixels(step)))
            ])
        };
    }

    /// <summary>
    ///     Makes the hunter killer: it has one frame for each of up, down, left and right, and shows the left or right one
    ///     when it goes diagonally. It has no walk on, as it is not in the game yet and so has no speed. Its
    ///     flames burn whether or not a way is held.
    /// </summary>
    private static SpriteTestEntry CreateHunterKiller(TextureSet textureSet)
    {
        return CreateSteerable("HUNTER KILLER", Player.GetWalkSequence, walkSequence => SpriteTestCycle.CreateStill(walkSequence switch
        {
            WalkSequence.Left => textureSet.HunterKillerLeftTexture,
            WalkSequence.Right => textureSet.HunterKillerRightTexture,
            WalkSequence.Up => textureSet.HunterKillerUpTexture,
            _ => textureSet.HunterKillerDownTexture
        })) with
        {
            HunterKillerFlames = new HunterKillerFlames(textureSet)
        };
    }

    /// <summary>Makes a player: player 1, or player 2, who walks the same with recoloured frames.</summary>
    /// <param name="name">The name shown in the list.</param>
    /// <param name="animationFrameTextures">The player's twelve walk frames.</param>
    private static SpriteTestEntry CreatePlayer(string name, Texture2D[] animationFrameTextures)
    {
        return CreateSteerable(name, Player.GetWalkSequence, walkSequence => SpriteTestCycle.CreateFromTicks(
            Enumerable.Range(0, Player.WalkCycleLength)
                .Select(step => animationFrameTextures[Player.GetWalkAnimationFrameIndex(walkSequence, step)]),
            Player.WalkAnimationIntervalTicks)) with
        {
            WalkOn = new SpriteTestWalkOn([PlayerTuning.PlayerStepPixels], ArcadeClock.UnitsPerPortTick)
        };
    }

    private static SpriteTestEntry CreateProg(string name, Texture2D[] animationFrameTextures)
    {
        return CreateSteerable(name, Prog.GetWalkSequence, walkSequence => SpriteTestCycle.CreateFromArcadeFrames(
                Enumerable.Range(0, Prog.WalkCycleLength)
                    .Select(step => animationFrameTextures[Prog.GetWalkAnimationFrameIndex(walkSequence, step)]),
                Prog.BeatIntervalArcadeFrames)) with
        {
            DrawStyle = SpriteTestDrawStyle.SolidWithBackground,
            ShapePaletteIndex = ProgTuning.ShapePaletteIndex,
            BackgroundPaletteIndex = ProgTuning.BackgroundPaletteIndex,
            WalkOn = new SpriteTestWalkOn([ScreenSize.ToPortPixelsFromColumns(Prog.StepXColumns)])
        };
    }

    /// <summary>Makes an entry whose walk depends on the way held, with one cycle made up front for each walk.</summary>
    /// <typeparam name="TWalk">What tells the walks apart, such as a <see cref="WalkSequence" />.</typeparam>
    /// <param name="name">The name shown in the list.</param>
    /// <param name="getWalk">Gets the walk for a way, by the entity's own rule.</param>
    /// <param name="createCycle">Makes the cycle for a walk.</param>
    /// <param name="cycleWhenNoneHeld">The cycle shown when no way is held, or null to stay on the frame showing.</param>
    private static SpriteTestEntry CreateSteerable<TWalk>(string name, Func<Direction8, TWalk> getWalk,
        Func<TWalk, SpriteTestCycle> createCycle, SpriteTestCycle? cycleWhenNoneHeld = null)
        where TWalk : notnull
    {
        Dictionary<TWalk, SpriteTestCycle> cyclesByWalk = [];
        Dictionary<Direction8, SpriteTestCycle> cyclesByDirection = [];
        foreach (var direction in AllDirections)
        {
            var walk = getWalk(direction);
            if (!cyclesByWalk.TryGetValue(walk, out var cycle))
            {
                cycle = createCycle(walk);
                cyclesByWalk[walk] = cycle;
            }

            cyclesByDirection[direction] = cycle;
        }

        return new SpriteTestEntry(name, direction => direction is { } held ? cyclesByDirection[held] : cycleWhenNoneHeld, true);
    }

    /// <summary>
    ///     Makes a dead player's stretcher, with the player on it or not yet: its carriers walk on the spot, whichever way is held. It has no walk on, as the
    ///     page walks sprites on to the left and the carriers face right.
    /// </summary>
    /// <param name="name">The name shown in the list.</param>
    /// <param name="animationFrameTextures">The stretcher's two walk frames.</param>
    private static SpriteTestEntry CreateStretcher(string name, Texture2D[] animationFrameTextures)
    {
        return SpriteTestEntry.CreateUnsteerable(name,
            SpriteTestCycle.CreateFromArcadeFrames(animationFrameTextures, StretcherTuning.AnimationIntervalArcadeFrames));
    }

    /// <summary>Makes the tank: its treads run backwards while it goes left, and forwards otherwise, even when no way is held.</summary>
    private static SpriteTestEntry CreateTank(TextureSet textureSet)
    {
        var treadFrames = textureSet.TankAnimationFrameTextures;
        SpriteTestCycle CreateTreads(bool isGoingLeft)
        {
            return SpriteTestCycle.CreateFromArcadeFrames(
                Enumerable.Range(0, treadFrames.Length)
                    .Select(counter => treadFrames[Tank.GetTreadFrameIndex(counter, treadFrames.Length, isGoingLeft)]),
                TankTuning.BeatIntervalArcadeFrames);
        }

        var forwards = CreateTreads(false);
        var backwards = CreateTreads(true);
        return new SpriteTestEntry("TANK", direction => direction?.ToIntVector().X < 0 ? backwards : forwards, true);
    }

    /// <summary>Gets the parameters of the first CLASSIC wave that has a robot, or of wave 1 when none has.</summary>
    /// <param name="getCount">Gets how many of the robot a wave has.</param>
    private static WaveParams GetFirstWaveWith(Func<WaveTableRow, int> getCount)
    {
        var waves = WaveTables.Get(GameStyle.Classic, GameMode.OnePlayer).Waves;
        var firstWave = waves.FirstOrDefault(waveTableRow => getCount(waveTableRow) > 0) ?? waves[0];
        return WaveParams.CreateFromWave(firstWave.WaveNumber, firstWave);
    }

    /// <summary>Gets the first wave that shows an electrode shape.</summary>
    /// <param name="variant">The shape.</param>
    /// <exception cref="ArgumentOutOfRangeException">No wave shows the shape.</exception>
    private static int GetFirstWaveWithElectrodeVariant(int variant)
    {
        var wavesBeforeTheShapesRepeat = WavePaletteTables.ElectrodeVariantByWaveMod10.Count;
        for (var wave = 1; wave <= wavesBeforeTheShapesRepeat; wave++)
            if (WavePaletteTables.GetElectrodeVariant(wave) == variant)
                return wave;

        throw new ArgumentOutOfRangeException(nameof(variant), variant, "No wave shows this electrode shape.");
    }
}
