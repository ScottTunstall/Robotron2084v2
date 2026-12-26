using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.StripEffects;
using Robotron2084.Events.Models;
using Robotron2084.Graphics;

namespace Robotron2084.Playfield.WaveStart;

/// <summary>
///     Runs the start of the wave: it brings the robots and the players on to the playfield, then tells the robots when
///     the game goes live.
/// </summary>
/// <remarks>
///     The times come from <see cref="WaveStartSequence" />, and how the robots are brought on from
///     <see cref="WaveMaterialisation" />.
/// </remarks>
internal sealed class WaveStartPhase
{
    private readonly PlayField _playField;

    /// <summary>Brings the robots on to the playfield one at a time.</summary>
    private readonly WaveMaterialisation _waveMaterialisation;

    /// <summary>The times of the start of the wave.</summary>
    private readonly WaveStartSequence _waveStartSequence;

    /// <summary>True once it has been announced that the wave has started.</summary>
    private bool _hasRaisedWaveStarted;

    /// <summary>Gets ready to bring on the robots that are on the playfield now.</summary>
    /// <param name="playField">The playfield, with everything the wave starts with on it.</param>
    /// <param name="random">The playfield's random source.</param>
    public WaveStartPhase(PlayField playField, Random random)
    {
        _playField = playField;
        var isBrainWave = playField.WaveParams.BrainCount > 0;
        _waveMaterialisation = new WaveMaterialisation(random, isBrainWave);

        // The robots on the arcade's robot list are brought on in the order its appear loop meets them (ROM: RRG23.ASM APPEAR).
        IEntity[] robotsInAppearOrder = [.. GetRobotsInAppearOrder()];
        foreach (var robot in robotsInAppearOrder)
            _waveMaterialisation.Queue(robot);

        _waveStartSequence = new WaveStartSequence(robotsInAppearOrder.Length, isBrainWave);
    }

    /// <summary>Moves the time on by one tick, and announces on the first tick that the wave has started.</summary>
    public void Update()
    {
        RaiseWaveStartedOnce();
        _waveStartSequence.Update();
    }

    /// <summary>
    ///     Moves on the robots and the players that are appearing, after telling the robots the game is live if it has just
    ///     gone live.
    /// </summary>
    public void BringEveryoneOn()
    {
        if (_waveStartSequence.HasJustGoneLive())
            TellRobotsTheGameIsLive();

        var bounds = _playField.GetPlayfieldBounds();
        _waveMaterialisation.Advance(_playField.PlayfieldEntities, bounds);
        _playField.PlayfieldPlayers.UpdateAppear(_waveStartSequence, StripClip.CreateFromPortPixels(bounds));
    }

    /// <summary>Draws the robots being beamed in on a brain wave.</summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    /// <param name="textureSet">The texture set.</param>
    public void DrawTransport(SpriteBatch spriteBatch, TextureSet textureSet)
    {
        _waveMaterialisation.DrawTransport(spriteBatch, textureSet);
    }

    /// <summary>
    ///     Makes a robot's beat timer on the tick the game goes live, set so that the robot's first beat comes when the
    ///     arcade's would.
    /// </summary>
    /// <param name="pollArcadeFrames">
    ///     How many fiftieths of a second the robot sleeps between one look at whether the game is
    ///     live and the next.
    /// </param>
    /// <param name="napArcadeFrames">
    ///     How many fiftieths of a second the robot sleeps after the look that finds the game live,
    ///     before its first beat.
    /// </param>
    /// <param name="beatIntervalArcadeFrames">The time from one of the robot's beats to the next.</param>
    /// <returns>The robot's beat timer.</returns>
    public ArcadeFrameTimer CreateFirstBeatTimer(int pollArcadeFrames, int napArcadeFrames, int beatIntervalArcadeFrames)
    {
        return new ArcadeFrameTimer(ArcadeClock.ToClockUnits(beatIntervalArcadeFrames) -
                                    _waveStartSequence.GetClockUnitsToFirstBeat(pollArcadeFrames, napArcadeFrames));
    }

    /// <summary>Gets how much of this tick the game has been live for, in clock units.</summary>
    public int GetLiveClockUnitsThisTick()
    {
        return _waveStartSequence.GetLiveClockUnitsThisTick();
    }

    /// <summary>Says whether the start of the wave is over.</summary>
    public bool IsLive()
    {
        return _waveStartSequence.IsLive();
    }

    /// <summary>
    ///     Says whether an entity is still assembling at the start of the wave. It does not act and is not drawn; its
    ///     appear effect is.
    /// </summary>
    /// <param name="entity">The entity to test.</param>
    public bool IsMaterialising(IEntity entity)
    {
        return _waveMaterialisation.IsAssembling(entity);
    }

    /// <summary>Gets how many fiftieths of a second after the wave is set up the game goes live (test hook).</summary>
    internal int GetLiveArcadeFrames()
    {
        return _waveStartSequence.LiveArcadeFrames;
    }

    /// <summary>How many robots are still waiting for their turn to appear (test hook).</summary>
    internal int GetPendingAppearCount()
    {
        return _waveMaterialisation.GetPendingCount();
    }

    /// <summary>Gets how many fiftieths of a second after the wave is set up the player appears (test hook).</summary>
    internal int GetPlayerAppearArcadeFrames()
    {
        return _waveStartSequence.PlayerAppearArcadeFrames;
    }

    /// <summary>
    ///     Says whether the player has started to appear, so that the strips of their appear effect are on the screen (test
    ///     hook).
    /// </summary>
    internal bool HasPlayerAppeared()
    {
        return _waveStartSequence.HasPlayerAppeared();
    }

    /// <summary>Makes the game live at once (test hook).</summary>
    internal void SkipToLive()
    {
        _waveStartSequence.SkipToLive();
    }

    /// <summary>
    ///     Lists the robots that the arcade keeps on its robot list, in the order its appear loop meets them. The arcade
    ///     puts each new robot at the head of the list, so the loop meets the kind that was set up last first, and within a
    ///     kind the robot that was made last first.
    /// </summary>
    /// <returns>The robots, from the first the loop meets to the last.</returns>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRS22.ASM</c> <c>GETRBV</c> (<c>LDD RPTR / STX RPTR</c>), and
    ///             <c>RRG23.ASM</c> <c>APPEAR</c>, which walks <c>RPTR</c>.
    ///         </item>
    ///         <item>Disassembly: the list at <c>$9821</c>.</item>
    ///     </list>
    /// </remarks>
    private IEnumerable<IEntity> GetRobotsInAppearOrder()
    {
        return EnemyKinds.KindsOnRobotListInAppearOrder.SelectMany(kind => _playField.PlayfieldEntities.GetEntitiesLastFirst(kind.Kind));
    }

    /// <summary>Announces that the wave has started, and that it is a bonus wave if it is one to announce, on the first tick and never again.</summary>
    private void RaiseWaveStartedOnce()
    {
        if (_hasRaisedWaveStarted)
            return;

        _hasRaisedWaveStarted = true;
        _playField.GameEvents.Raise(new GameEvent(GameEventKind.WaveStarted, IntVector2.Zero));
        if (_playField.WaveParams.SayBonusWave)
            _playField.GameEvents.Raise(new GameEvent(GameEventKind.BonusWaveStarted, IntVector2.Zero));
    }

    /// <summary>
    ///     Tells every robot that was on the playfield at the start of the wave that the game has gone live, so that each
    ///     sets the time of its first move.
    /// </summary>
    private void TellRobotsTheGameIsLive()
    {
        foreach (var robot in GetRobotsInAppearOrder().OfType<IWaveStartRobot>())
            robot.BeginPlay(_playField);
    }
}
