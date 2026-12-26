namespace Robotron2084.Events.Models;

/// <summary>The kinds of thing that happen on the field that the rest of the game may want to react to.</summary>
/// <remarks>
///     A kind says what happened, never what should be done about it. Port only: the arcade has no such list.
/// </remarks>
public enum GameEventKind
{
    /// <summary>The player has been killed and has lost a life.</summary>
    PlayerKilled = 0,

    /// <summary>The player has been given one more life.</summary>
    ExtraLifeAwarded = 1,

    /// <summary>The player has saved a family member.</summary>
    FamilyMemberRescued = 2,

    /// <summary>A family member has been killed.</summary>
    FamilyMemberKilled = 3,

    /// <summary>A brain has caught a family member and started to reprogram them.</summary>
    FamilyMemberReprogrammingBegan = 4,

    /// <summary>A brain has finished reprogramming a family member, who is now a prog.</summary>
    FamilyMemberReprogrammed = 5,

    /// <summary>
    ///     An enemy has been killed: a robot, an electrode or an enemy shot. <see cref="GameEvent.Enemy" /> says which kind.
    ///     Gorf has no <see cref="Entities.EnemyKind" />: see <see cref="GorfKilled" />.
    /// </summary>
    EnemyKilled = 6,

    /// <summary>A wave has begun: the field has had its first tick.</summary>
    WaveStarted = 7,

    /// <summary>A wave has been cleared and the game is moving on from it.</summary>
    WaveCompleted = 8,

    /// <summary>A hulk has been hit by a laser and shoved. It is not hurt.</summary>
    HulkKnockedBack = 9,

    /// <summary>Gorf has been killed. Gorf leaving at the end of its path is not a kill. Port only.</summary>
    GorfKilled = 10,

    /// <summary>One of the player's lasers has been used up: it hit something or reached the wall.</summary>
    PlayerLaserDestroyed = 11,

    /// <summary>
    ///     A hulk has killed a family member. It comes straight after that family member's <see cref="FamilyMemberKilled" />, which is
    ///     for every killer.
    /// </summary>
    HulkKilledFamilyMember = 12,

    /// <summary>The EvilOttos have come in through a door. It is announced once, however many came. Port only.</summary>
    EvilOttosArrived = 13,

    /// <summary>
    ///     A player has killed an enemy, with a laser or by touching it while invincible. It comes after that enemy's
    ///     <see cref="EnemyKilled" />, which is for every killer. <see cref="GameEvent.Enemy" /> says which kind it was. Port only.
    /// </summary>
    PlayerKilledEnemy = 14,

    /// <summary>A second of a wave's time limit has begun. <see cref="GameEvent.SecondsLeft" /> says how many are left, counting it. Port only.</summary>
    TimeLimitSecondStarted = 15,

    /// <summary>A wave that is announced as a bonus wave has started. It comes just after its <see cref="WaveStarted" />. Port only.</summary>
    BonusWaveStarted = 16,

    /// <summary>
    ///     A player has rescued a family member that another player was going for too. It comes just before that family member's
    ///     <see cref="FamilyMemberRescued" />. Port only.
    /// </summary>
    RescueDenied = 17
}
