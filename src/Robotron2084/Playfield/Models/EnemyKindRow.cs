using Robotron2084.Audio.Models;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Playfield.Spawning;
using Robotron2084.Playfield.WaveStart;
using Robotron2084.Session;
using Robotron2084.Waves.Models;

namespace Robotron2084.Playfield.Models;

/// <summary>
///     Everything the playfield needs to know about one kind of enemy: how many a wave has, what it is worth, how it
///     is put on the field, what a laser does to it and whether touching it kills the player.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             Original source: each kind's own routines, such as <c>RRP8.ASM</c> for
///             the grunt and <c>RRH11.ASM</c> for the hulk; this record gathers what they decide
///         </item>
///         <item>Disassembly: no address in the disassembly: this record is the port's own gathering of them</item>
///     </list>
///     <para>
///         The wave counts come from <see cref="WaveParams" />, the scores from <see cref="ScoreValues" />
///         (notes §11.3), and <see cref="LaserHit" /> from the part of each kind's routine that handles a
///         laser (notes §61, §64).
///     </para>
/// </remarks>
/// <param name="Kind">Which kind this row describes.</param>
/// <param name="WaveCount">How many of them the wave table brings; null when only another robot makes them.</param>
/// <param name="Score">The points a laser kill is worth. A hit that does not kill scores nothing. It is nothing for a robot that cannot be killed.</param>
/// <param name="LaserHit">What one laser does to one of them, from the kill to the burst it leaves.</param>
/// <param name="LaserHitSound">The sound made when a laser hits one.</param>
/// <param name="KillsPlayerOnContact">True when touching it kills the player.</param>
/// <param name="Spawn">How the wave's own are put on the field; null when only another robot makes them.</param>
/// <param name="IsChasedByDemoPlayer">
///     True when the player in the attract demo steers towards it. It is false for the
///     electrodes and the shots that the demo player dodges.
/// </param>
/// <param name="RobotListSetUpOrder">
///     Where this kind comes in the order the arcade sets the robots on its robot list up in at the start of a wave: the
///     kind with the lowest number is set up first.
///     It is null for a kind the arcade does not keep on that list. The robot list is the one the arcade's appear loop
///     walks (<c>GETROB</c>), and each robot is put at its head,
///     so the loop meets the robots in the opposite order to the one they were set up in (
///     <see cref="WaveMaterialisation" />). The number of robots on the list sets when the player appears and the game
///     goes live (<see cref="WaveStartSequence" />).
/// </param>
/// <param name="DiesTouchingInvinciblePlayer">
///     True when one of them dies, as if a laser had hit it, on touching a player who is protected after a death.
///     Port only: it is every kind apart from the hulk and the enemy shots.
/// </param>
/// <param name="DiesTouchingEvilOtto">
///     True when one of them dies on touching an EvilOtto, and nobody scores for it. Port only: it is the electrodes and every
///     robot apart from the hulk and the EvilOtto.
/// </param>
/// <param name="UnscoredKill">
///     What killing one of them does when nobody scores for it, for a kind whose <paramref name="LaserHit" /> shows the points. Null for
///     a kind that dies the same way whether it is scored or not.
/// </param>
/// <param name="WoundSound">
///     The sound made when a laser hits one and does not destroy it, for a kind that takes more than one hit. Null for a kind whose
///     <paramref name="LaserHitSound" /> does for every hit.
/// </param>
/// <param name="WaveStartSpawnOrder">
///     Where this kind comes in the order things are put on the field as a wave is set up: the lowest number is first. Null for a kind
///     with no <paramref name="Spawn" />. The family goes on between the tanks and the electrodes.
///     Disassembly: <c>$2831</c> to <c>$2858</c>.
/// </param>
public sealed record EnemyKindRow(
    EnemyKind Kind,
    Func<WaveParams, int>? WaveCount,
    int Score,
    Action<PlayField, IEntity, Direction8> LaserHit,
    SoundSequence LaserHitSound,
    bool KillsPlayerOnContact = false,
    IWaveStartSpawnStrategy? Spawn = null,
    bool IsChasedByDemoPlayer = true,
    int? RobotListSetUpOrder = null,
    bool DiesTouchingInvinciblePlayer = false,
    bool DiesTouchingEvilOtto = false,
    Action<PlayField, IEntity, Direction8>? UnscoredKill = null,
    int? WaveStartSpawnOrder = null,
    SoundSequence? WoundSound = null)
{
    /// <summary>Kills one of them without showing any points.</summary>
    /// <param name="playField">The playfield it is on.</param>
    /// <param name="targetEntity">The one to kill.</param>
    /// <param name="direction">The way it is blown.</param>
    public void KillUnscored(PlayField playField, IEntity targetEntity, Direction8 direction)
    {
        var kill = UnscoredKill ?? LaserHit;
        kill(playField, targetEntity, direction);
    }

    /// <summary>
    ///     Says whether the arcade keeps this kind on its robot list, which is the list its appear loop walks at the
    ///     start of a wave.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRS22.ASM</c> <c>GETRBV</c>, which links a new robot in at the head of
    ///             <c>RPTR</c>.
    ///         </item>
    ///         <item>Disassembly: the list at <c>$9821</c>.</item>
    ///     </list>
    /// </remarks>
    public bool IsOnRobotList()
    {
        return RobotListSetUpOrder is not null;
    }
}
