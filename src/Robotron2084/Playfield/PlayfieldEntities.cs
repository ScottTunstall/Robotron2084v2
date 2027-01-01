using System.Collections.Immutable;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Collections;
using Robotron2084.Entities.Collisions;
using Robotron2084.Entities.Enemies.BerzerkRobots;
using Robotron2084.Entities.Enemies.Brains;
using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Entities.Enemies.Enforcers;
using Robotron2084.Entities.Enemies.EvilOttos;
using Robotron2084.Entities.Enemies.Gorfs;
using Robotron2084.Entities.Enemies.Grunts;
using Robotron2084.Entities.Enemies.Hulks;
using Robotron2084.Entities.Enemies.Progs;
using Robotron2084.Entities.Enemies.Quarks;
using Robotron2084.Entities.Enemies.Spheroids;
using Robotron2084.Entities.Enemies.Tanks;
using Robotron2084.Entities.FamilyMembers;
using Robotron2084.Entities.Missiles.CruiseMissiles;
using Robotron2084.Entities.Missiles.Sparks;
using Robotron2084.Entities.Missiles.TankShells;
using Robotron2084.Entities.ScoreBursts;
using Robotron2084.Entities.SkullMarkers;
using Robotron2084.Entities.StripEffects;
using Robotron2084.Playfield.Models;
using Robotron2084.Waves.Models;

namespace Robotron2084.Playfield;

/// <summary>
///     Everything on the field apart from the player: one list for each kind of thing, and the orders they are moved
///     and drawn in.
/// </summary>
/// <remarks>
///     The arcade keeps a separate linked list for each kind of object and walks them in a fixed order. A new kind joins
///     the field's passes by having a list here and a place in the three orders.
/// </remarks>
public sealed class PlayfieldEntities
{
    private readonly ImmutableArray<IEntityList<IEntity>> _drawOrderBehindShots;
    private readonly ImmutableArray<IEntityList<IEntity>> _drawOrderInFrontOfShots;

    /// <summary>The lists of the enemies who must die to clear the wave (<see cref="AreEnemiesWhoMustDieGone" />).</summary>
    private readonly ImmutableArray<IEntityList<IEntity>> _listsOfEnemiesWhoMustDie;

    /// <summary>The lists of the robots that can be killed (<see cref="CountAliveRobotsThatCanBeKilled" />).</summary>
    private readonly ImmutableArray<IEntityList<IEntity>> _listsOfRobotsThatCanBeKilled;

    private readonly IEntityUpdateAndDraw _entityUpdateAndDraw;

    /// <summary>What an electrode or a grunt may not be put on top of as the wave is set up.</summary>
    private readonly ImmutableArray<IEntityList<IEntity>> _listsInTheWayAtWaveStart;

    /// <summary>The lists that move on even when the robots miss a tick (<see cref="UpdateAllThatAreNeverSlowed" />).</summary>
    private readonly ImmutableArray<IEntityList<IEntity>> _listsNeverSlowed;

    private readonly ImmutableArray<IEntityList<IEntity>> _updateOrder;

    /// <summary>Makes the empty lists and sets the orders they are walked in.</summary>
    /// <param name="entityUpdateAndDraw">What moves on and draws each entity, or holds back one that may not move or be seen yet.</param>
    /// <exception cref="ArgumentNullException"><paramref name="entityUpdateAndDraw" /> is null.</exception>
    public PlayfieldEntities(IEntityUpdateAndDraw entityUpdateAndDraw)
    {
        ArgumentNullException.ThrowIfNull(entityUpdateAndDraw);

        _entityUpdateAndDraw = entityUpdateAndDraw;
        _updateOrder =
        [
            Electrodes, Grunts, Hulks, Spheroids, Enforcers, Quarks, Tanks, Brains, Progs, BerzerkRobots, Gorfs, EvilOttos,
            Sparks, TankShells, CruiseMissiles, FamilyList, Skulls, RescueBonusMarkers, Explosions, ScoreBursts, IndestructibleElectrodes
        ];

        _listsNeverSlowed = [Electrodes, IndestructibleElectrodes, Skulls, RescueBonusMarkers, Explosions, ScoreBursts];

        _drawOrderBehindShots =
        [
            Electrodes, IndestructibleElectrodes, Skulls, RescueBonusMarkers, FamilyList, Grunts, BerzerkRobots, Gorfs, Hulks, Spheroids, Enforcers,
            Quarks, Tanks, Brains, Progs, EvilOttos
        ];

        _drawOrderInFrontOfShots =
        [
            Sparks, TankShells, CruiseMissiles, Explosions, ScoreBursts
        ];
        
        _listsOfEnemiesWhoMustDie = [Grunts, BerzerkRobots, Gorfs, Spheroids, Enforcers, Quarks, Tanks, Brains];
        _listsOfRobotsThatCanBeKilled = [.. _listsOfEnemiesWhoMustDie, Progs];
        _listsInTheWayAtWaveStart = [Hulks, Brains, Tanks, FamilyList, Electrodes, IndestructibleElectrodes, Grunts, BerzerkRobots];
    }

    /// <summary>The electrodes.</summary>
    public ElectrodeList Electrodes { get; } = [];

    /// <summary>The electrodes that nothing can destroy. Port only.</summary>
    public IndestructibleElectrodeList IndestructibleElectrodes { get; } = [];

    /// <summary>The grunts.</summary>
    public GruntList Grunts { get; } = [];

    /// <summary>The hulks.</summary>
    public HulkList Hulks { get; } = [];

    /// <summary>The spheroids.</summary>
    public SpheroidList Spheroids { get; } = [];

    /// <summary>The enforcers the spheroids have dropped.</summary>
    public EnforcerList Enforcers { get; } = [];

    /// <summary>The quarks.</summary>
    public QuarkList Quarks { get; } = [];

    /// <summary>The tanks the quarks have dropped.</summary>
    public TankList Tanks { get; } = [];

    /// <summary>The brains.</summary>
    public BrainList Brains { get; } = [];

    /// <summary>The progs: family members the brains have reprogrammed.</summary>
    public ProgList Progs { get; } = [];

    /// <summary>The BerzerkRobots.</summary>
    public BerzerkRobotList BerzerkRobots { get; } = [];

    /// <summary>The Gorfs.</summary>
    public GorfList Gorfs { get; } = [];

    /// <summary>The EvilOttos, who hurry the players up. Port only.</summary>
    public EvilOttoList EvilOttos { get; } = [];

    /// <summary>The sparks the enforcers have fired.</summary>
    public SparkList Sparks { get; } = [];

    /// <summary>The shells the tanks have fired.</summary>
    public TankShellList TankShells { get; } = [];

    /// <summary>The cruise missiles the brains have fired.</summary>
    public CruiseMissileList CruiseMissiles { get; } = [];

    /// <summary>The family: who is on the field and the places the brains and hulks pick them by.</summary>
    public FamilyList FamilyList { get; } = [];

    /// <summary>The skulls left where family members were killed.</summary>
    public SkullMarkerList Skulls { get; } = [];

    /// <summary>The bonus scores shown where family members were rescued.</summary>
    public RescueBonusMarkerList RescueBonusMarkers { get; } = [];

    /// <summary>The strip explosions and the wave-start appear effects, which share one pool in the arcade.</summary>
    public StripEffectList Explosions { get; } = [];

    /// <summary>The bursts a spheroid or a quark leaves when it dies, in place of a strip explosion.</summary>
    /// <remarks>
    ///     Original source: <c>CIRKP</c> and <c>CIRKV</c>. They take a free object, not one of the ten shared explosion
    ///     records, so there is no limit on them (notes §64).
    /// </remarks>
    public ScoreBurstList ScoreBursts { get; } = [];

    /// <summary>Every list the field moves on and clears of the dead, in the order the arcade does them.</summary>
    public ImmutableArray<IEntityList<IEntity>> UpdateOrder => _updateOrder;

    /// <summary>
    ///     The lists drawn behind the player's lasers, in order: the electrodes, the family and their markers, then the
    ///     robots.
    /// </summary>
    public ImmutableArray<IEntityList<IEntity>> DrawOrderBehindShots => _drawOrderBehindShots;

    /// <summary>The lists drawn in front of the player's lasers, in order: the enemy shots, the explosions, then the bursts.</summary>
    public ImmutableArray<IEntityList<IEntity>> DrawOrderInFrontOfShots => _drawOrderInFrontOfShots;

    /// <summary>Says whether a box touches nothing that has been put down so far as the wave is set up.</summary>
    /// <param name="bounds">The box, in port pixels.</param>
    /// <remarks>
    ///     The electrodes and the grunts are only put where there is nothing. The arcade looks at the pixels in the box; this looks at
    ///     the other things' boxes. Disassembly: <c>TEST_FOR_PIXELS_WITHIN_RECTANGLE</c> (<c>$DE0F</c>).
    /// </remarks>
    public bool IsClearAtWaveStart(Rectangle bounds)
    {
        for (var i = 0; i < _listsInTheWayAtWaveStart.Length; i++)
        {
            if (IsAnyTouching(_listsInTheWayAtWaveStart[i], bounds))
                return false;
        }

        return true;
    }

    /// <summary>Moves every list on by one tick, in the order the arcade does them.</summary>
    /// <param name="gameTime">The time for this tick.</param>
    public void UpdateAll(GameTime gameTime)
    {
        // By index, not foreach: the lists are held as interfaces, so a foreach would box each list's enumerator on every
        // tick.
        foreach (var list in _updateOrder)
            UpdateList(list, gameTime);
    }

    /// <summary>
    ///     Moves on only what stays put or is there for show: the electrodes, the markers, the explosions and the bursts. It
    ///     is for a tick the robots miss.
    /// </summary>
    /// <param name="gameTime">The time for this tick.</param>
    public void UpdateAllThatAreNeverSlowed(GameTime gameTime)
    {
        foreach (var list in _listsNeverSlowed)
            UpdateList(list, gameTime);
    }

    /// <summary>Draws the lists that go behind the player's lasers.</summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    public void DrawBehindShots(SpriteBatch spriteBatch)
    {
        DrawAll(_drawOrderBehindShots, spriteBatch);
    }

    /// <summary>Draws the lists that go in front of the player's lasers.</summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    public void DrawInFrontOfShots(SpriteBatch spriteBatch)
    {
        DrawAll(_drawOrderInFrontOfShots, spriteBatch);
    }

    /// <summary>
    ///     Gets every robot and family member that is alive: the ones that run off the screen when the last life of an EXTENDED game
    ///     played one player at a time is lost.
    /// </summary>
    public IReadOnlyList<IRunsOff> GetAliveRunners()
    {
        return
        [
            .. Grunts.GetAlive(), .. BerzerkRobots.GetAlive(), .. Gorfs.GetAlive(), .. Hulks.GetAlive(), .. Spheroids.GetAlive(),
            .. Enforcers.GetAlive(), .. Quarks.GetAlive(), .. Tanks.GetAlive(), .. Brains.GetAlive(), .. Progs.GetAlive(),
            .. EvilOttos.GetAlive(), .. FamilyList.GetAlive()
        ];
    }

    /// <summary>Takes every enemy shot, skull and rescue bonus marker off the field at once.</summary>
    public void RemoveShotsAndMarkers()
    {
        Sparks.Clear();
        TankShells.Clear();
        CruiseMissiles.Clear();
        Skulls.Clear();
        RescueBonusMarkers.Clear();
    }

    /// <summary>Moves on the explosions and the score bursts only, so that the ones going finish while nothing else moves.</summary>
    /// <param name="gameTime">The time for this <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see>.</param>
    public void UpdateExplosionsAndBursts(GameTime gameTime)
    {
        for (var i = 0; i < Explosions.Count; i++)
            _entityUpdateAndDraw.UpdateEntity(Explosions[i], gameTime);

        for (var i = 0; i < ScoreBursts.Count; i++)
            _entityUpdateAndDraw.UpdateEntity(ScoreBursts[i], gameTime);
    }

    /// <summary>Takes the dead out of every list.</summary>
    public void PruneDead()
    {
        foreach (var list in _updateOrder)
            list.PruneDead();
    }

    /// <summary>Says whether every enemy who must die to clear the wave is gone.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Hulks cannot be killed and electrodes are obstacles, so neither counts. Nor do progs and the enemy
    ///             shots: the arcade only counts the grunts, spheroids, enforcers, brains, tanks and quarks, and clears
    ///             away anything else when the wave ends. The port-only Berzerk robots and Gorfs count too. Original
    ///             source: <c>RRG23.ASM</c> <c>WVCHEK</c>.
    ///         </item>
    ///         <item>Disassembly: <c>COUNT_ENEMIES_ON_SCREEN</c> (<c>$2A73</c>).</item>
    ///     </list>
    /// </remarks>
    public bool AreEnemiesWhoMustDieGone()
    {
        return _listsOfEnemiesWhoMustDie.All(list => list.AreAllDead());
    }

    /// <summary>
    ///     Counts the enemies who must die to clear the wave that are still alive: the same kinds as
    ///     <see cref="AreEnemiesWhoMustDieGone" />, so no hulks or electrodes. One that has begun to die is not counted.
    /// </summary>
    public int CountAliveEnemiesWhoMustDie()
    {
        // A loop, not LINQ: Sum would box the immutable array and make an enumerator on every call, and this is asked on
        // every tick.
        var aliveEnemiesWhoMustDie = 0;
        foreach (var list in _listsOfEnemiesWhoMustDie)
            aliveEnemiesWhoMustDie += list.CountAlive();

        return aliveEnemiesWhoMustDie;
    }

    /// <summary>
    ///     Counts the living robots that can be killed: the enemies who must die and the progs, but not the hulks or the EvilOttos.
    ///     The electrodes and the enemy shots are not robots.
    /// </summary>
    public int CountAliveRobotsThatCanBeKilled()
    {
        // A loop, not LINQ: Sum would box the immutable array and make an enumerator on every call.
        var aliveRobots = 0;
        foreach (var list in _listsOfRobotsThatCanBeKilled)
            aliveRobots += list.CountAlive();

        return aliveRobots;
    }

    /// <summary>Gets a wave's parameters with only what is still on the playfield, for the next life to start with.</summary>
    /// <param name="waveParams">The wave.</param>
    /// <remarks>
    ///     What is left is counted as the arcade counts it: a thing that has begun to die is already off the count, and a
    ///     family member in a brain's hold has already gone. Enforcers do not carry over; they turn back into spheroids. The
    ///     shortest move delay goes back to the wave's own, and the grunts keep the move delay they had reached, raised to
    ///     that one if it is lower (notes §134).
    /// </remarks>
    public WaveParams GetWaveParamsForSurvivors(WaveParams waveParams)
    {
        var gruntMoveInterval = Grunts.GetFastestMoveInterval(waveParams.GruntMoveDelay);

        return waveParams with
        {
            GruntCount = Grunts.CountAlive(),
            BerzerkRobotCount = BerzerkRobots.CountAlive(),
            ElectrodeCount = Electrodes.CountAlive() + IndestructibleElectrodes.CountAlive(),
            MikeyCount = FamilyList.CountGraspable(FamilyMemberKind.Mikey),
            MommyCount = FamilyList.CountGraspable(FamilyMemberKind.Mommy),
            DaddyCount = FamilyList.CountGraspable(FamilyMemberKind.Daddy),
            HulkCount = Hulks.CountAlive(),
            BrainCount = Brains.CountAlive(),
            SpheroidCount = Spheroids.CountForNextLife(Enforcers.CountAlive(), waveParams.SpheroidCount),
            QuarkCount = Quarks.CountAlive(),
            TankCount = Tanks.CountAlive(),
            GruntMoveDelay = Math.Max(gruntMoveInterval, waveParams.ShortestGruntMoveDelay)
        };
    }

    /// <summary>Finds the first entity of a kind that is alive and touches another one.</summary>
    /// <param name="kind">The kind of enemy to look at.</param>
    /// <param name="toucher">The entity doing the touching, such as a laser or a player.</param>
    /// <param name="contactTestStrategy">How to tell whether two entities touch.</param>
    /// <returns>The entity, or null when no living one touches <paramref name="toucher" />.</returns>
    public IEntity? GetFirstAliveTouching(EnemyKind kind, IEntity toucher, IContactTestStrategy contactTestStrategy)
    {
        return GetEntities(kind).GetFirstAliveTouching(toucher, contactTestStrategy);
    }

    /// <summary>Lists the entities of a kind that are alive and touch another one, in list order.</summary>
    /// <param name="kind">The kind of enemy to look at.</param>
    /// <param name="toucher">The entity doing the touching, such as a player.</param>
    /// <param name="contactTestStrategy">How to tell whether two entities touch.</param>
    public IReadOnlyList<IEntity> GetAliveTouching(EnemyKind kind, IEntity toucher, IContactTestStrategy contactTestStrategy)
    {
        return GetEntities(kind).GetAliveTouching(toucher, contactTestStrategy);
    }

    /// <summary>Lists the entities of a kind from the last one added to the first.</summary>
    /// <param name="kind">The kind of enemy.</param>
    public IEnumerable<IEntity> GetEntitiesLastFirst(EnemyKind kind)
    {
        return GetEntities(kind).GetEntitiesLastFirst();
    }

    /// <summary>Finds where the nearest living robot to a point is, for the attract demo's player to steer by.</summary>
    /// <param name="from">The point to measure from.</param>
    /// <returns>The robot's position, or null when there is none.</returns>
    /// <remarks>
    ///     Only the kinds the demo's player chases are looked at (<see cref="EnemyKindRow.IsChasedByDemoPlayer" />).
    ///     The distance is <see cref="IntVector2.GetManhattanDistance" /> (notes §94).
    /// </remarks>
    public IntVector2? GetNearestLivingRobotPosition(IntVector2 from)
    {
        IEntity? nearest = null;
        // A loop, not LINQ: Select's lambda calls GetList on this object, so a new delegate would be made on every call.
        foreach (var kind in EnemyKinds.KindsChasedByDemoPlayer)
        {
            var entity = GetEntities(kind.Kind).FindNearestAlive(from);
            nearest = GetNearer(entity, nearest, from);
        }

        return nearest?.Position;
    }

    /// <summary>Finds the list a kind of enemy lives in. This is the one link from the kinds to the lists.</summary>
    /// <param name="kind">The kind to look up.</param>
    /// <exception cref="ArgumentOutOfRangeException">The kind has no list. A new kind needs one here.</exception>
    public IEntityList<IEntity> GetEntities(EnemyKind kind)
    {
        return kind switch
        {
            EnemyKind.Electrode => Electrodes,
            EnemyKind.Grunt => Grunts,
            EnemyKind.BerzerkRobot => BerzerkRobots,
            EnemyKind.EvilOtto => EvilOttos,
            EnemyKind.IndestructibleElectrode => IndestructibleElectrodes,
            EnemyKind.Hulk => Hulks,
            EnemyKind.Spheroid => Spheroids,
            EnemyKind.Enforcer => Enforcers,
            EnemyKind.Quark => Quarks,
            EnemyKind.Tank => Tanks,
            EnemyKind.Brain => Brains,
            EnemyKind.Prog => Progs,
            EnemyKind.Spark => Sparks,
            EnemyKind.TankShell => TankShells,
            EnemyKind.CruiseMissile => CruiseMissiles,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "No list holds this enemy kind.")
        };
    }

    /// <summary>Says whether anything in a list touches a box.</summary>
    /// <param name="list">The list.</param>
    /// <param name="bounds">The box.</param>
    private static bool IsAnyTouching(IEntityList<IEntity> list, Rectangle bounds)
    {
        for (var i = 0; i < list.Count; i++)
        {
            if (list[i].GetBounds().Intersects(bounds))
                return true;
        }

        return false;
    }

    /// <summary>Gets whichever of two things is nearer a point. The one found first wins a tie.</summary>
    /// <param name="entity">A thing just found, or null.</param>
    /// <param name="nearest">The nearest so far, or null.</param>
    /// <param name="from">The point to measure from.</param>
    /// <returns>The nearer one, or null when there is neither.</returns>
    private static IEntity? GetNearer(IEntity? entity, IEntity? nearest, IntVector2 from)
    {
        if (entity is null || nearest is null)
            return entity ?? nearest;

        return entity.Position.GetManhattanDistance(from) < nearest.Position.GetManhattanDistance(from) ? entity : nearest;
    }

    /// <summary>Draws some lists in order.</summary>
    /// <param name="lists">The lists to draw.</param>
    /// <param name="spriteBatch">The batch to draw into.</param>
    private void DrawAll(ImmutableArray<IEntityList<IEntity>> lists, SpriteBatch spriteBatch)
    {
        // By index, not foreach: the lists are held as interfaces, so a foreach would box each list's enumerator on every
        // frame.
        foreach (var list in lists)
            for (var i = 0; i < list.Count; i++)
                _entityUpdateAndDraw.DrawEntity(list[i], spriteBatch);
    }

    /// <summary>Moves every entity on one list on by one tick.</summary>
    /// <param name="list">The list.</param>
    /// <param name="gameTime">The time for this tick.</param>
    private void UpdateList(IEntityList<IEntity> list, GameTime gameTime)
    {
        for (var i = 0; i < list.Count; i++)
            _entityUpdateAndDraw.UpdateEntity(list[i], gameTime);
    }
}
