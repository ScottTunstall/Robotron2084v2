using Microsoft.Xna.Framework;
using Robotron2084.Audio;
using Robotron2084.Core.Extensions;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Collisions.Models;
using Robotron2084.Entities.Enemies.Brains;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.Players;
using Robotron2084.Events.Models;
using Robotron2084.Playfield.Models;
using Robotron2084.Session;

namespace Robotron2084.Playfield;

/// <summary>Works out what the field does about each thing a collision check reports.</summary>
/// <remarks>
///     The checks only say what touched what. What that means for the game is decided here, on the field's behalf, so it
///     can
///     change without a check changing. Each response is the arcade's own; the original source and the disassembly are
///     named on it.
/// </remarks>
internal sealed class CollisionResponder
{
    private readonly PlayField _playField;
    private readonly Dictionary<Type, Action<CollisionResult>> _responses;

    /// <summary>Makes a responder for one field.</summary>
    /// <param name="playField">The field that responds.</param>
    public CollisionResponder(PlayField playField)
    {
        _playField = playField;
        _responses = new Dictionary<Type, Action<CollisionResult>>
        {
            [typeof(LaserHitResult)] = collisionResult => RespondToLaserHit((LaserHitResult)collisionResult),
            [typeof(GruntHitElectrodeResult)] = collisionResult => RespondToGruntHittingElectrode((GruntHitElectrodeResult)collisionResult),
            [typeof(BerzerkRobotHitElectrodeResult)] = collisionResult => RespondToBerzerkRobotHittingElectrode((BerzerkRobotHitElectrodeResult)collisionResult),
            [typeof(HulkHitElectrodeResult)] = collisionResult => RespondToHulkHittingElectrode((HulkHitElectrodeResult)collisionResult),
            [typeof(PlayerHitElectrodeResult)] = collisionResult => RespondToPlayerHittingElectrode((PlayerHitElectrodeResult)collisionResult),
            [typeof(LaserHitHeldPlayerResult)] = collisionResult => RespondToLaserHittingHeldPlayer((LaserHitHeldPlayerResult)collisionResult),
            [typeof(PlayerTouchedDeadThingResult)] = collisionResult => RespondToPlayerTouchingDeadThing((PlayerTouchedDeadThingResult)collisionResult),
            [typeof(BrainLostVictimResult)] = collisionResult => RespondToBrainLosingVictim((BrainLostVictimResult)collisionResult),
            [typeof(BrainCaughtFamilyMemberResult)] = collisionResult => RespondToBrainCatchingFamilyMember((BrainCaughtFamilyMemberResult)collisionResult),
            [typeof(HulkKilledFamilyMemberResult)] = collisionResult => RespondToHulkKillingFamilyMember((HulkKilledFamilyMemberResult)collisionResult),
            [typeof(PlayerRescuedFamilyMemberResult)] = collisionResult => RespondToPlayerRescuingFamilyMember((PlayerRescuedFamilyMemberResult)collisionResult),
            [typeof(EnemyTouchedInvinciblePlayerResult)] = collisionResult =>
                RespondToEnemyTouchingInvinciblePlayer((EnemyTouchedInvinciblePlayerResult)collisionResult),
            [typeof(EvilOttoTouchedEnemyResult)] = collisionResult => RespondToEvilOttoTouchingEnemy((EvilOttoTouchedEnemyResult)collisionResult)
        };
    }

    /// <summary>Does what the field does when a collision check reports a result.</summary>
    /// <param name="collisionResult">What the check found.</param>
    /// <exception cref="ArgumentNullException">The result is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     The result is one the field has no response for. A new result needs a
    ///     response in the constructor.
    /// </exception>
    public void Respond(CollisionResult collisionResult)
    {
        ArgumentNullException.ThrowIfNull(collisionResult);

        if (!_responses.TryGetValue(collisionResult.GetType(), out var respond))
            throw new ArgumentOutOfRangeException(nameof(collisionResult), collisionResult, "The field has no response for this result.");

        respond(collisionResult);
    }

    /// <summary>Port only. The BerzerkRobot and the electrode both die, as a grunt's do, but the other robots do not speed up.</summary>
    /// <param name="berzerkRobotHitElectrodeResult">The hit.</param>
    private void RespondToBerzerkRobotHittingElectrode(BerzerkRobotHitElectrodeResult berzerkRobotHitElectrodeResult)
    {
        berzerkRobotHitElectrodeResult.BerzerkRobot.Kill();
        _playField.PlayfieldEffects.SpawnExplosion(berzerkRobotHitElectrodeResult.BerzerkRobot, null);
        berzerkRobotHitElectrodeResult.Electrode.Kill();
        _playField.PlaySoundFrom(SoundTables.PostKill, berzerkRobotHitElectrodeResult.Electrode.GetBounds());
        _playField.PlaySoundFrom(SoundTables.RobotHit, berzerkRobotHitElectrodeResult.BerzerkRobot.GetBounds());
    }

    /// <summary>The brain starts reprogramming the family member it caught.</summary>
    /// <param name="brainCaughtFamilyMemberResult">The catch.</param>
    private void RespondToBrainCatchingFamilyMember(BrainCaughtFamilyMemberResult brainCaughtFamilyMemberResult)
    {
        brainCaughtFamilyMemberResult.Brain.BeginReprogramming(brainCaughtFamilyMemberResult.FamilyMember, _playField.GetPlayfieldBounds());
    }

    /// <summary>
    ///     The conversion never finishes: the family member is lost, no prog appears, and a skull is left where they stood.
    ///     A player the brain was holding is lost the same way, with no death animation (port only, notes §158).
    /// </summary>
    /// <param name="brainLostVictimResult">The dead brain.</param>
    private void RespondToBrainLosingVictim(BrainLostVictimResult brainLostVictimResult)
    {
        var victim = brainLostVictimResult.Brain.GetVictim();
        brainLostVictimResult.Brain.ReleaseVictim();
        if (victim is not null)
            _playField.PlayfieldEffects.LeaveSkull(victim.Position);
    }

    /// <summary>
    ///     The grunt and the electrode both die, the surviving grunts speed up, and the electrode's sound is kept over
    ///     the grunt's.
    /// </summary>
    /// <param name="gruntHitElectrodeResult">The hit.</param>
    /// <remarks>
    ///     Original source: <c>RRP8.ASM</c> <c>PSTKIL</c>, which asks for <c>PSKSND</c>, then <c>ROBKIL</c> for
    ///     <c>RBSND</c> in the same frame; the voice keeps the first.
    /// </remarks>
    private void RespondToGruntHittingElectrode(GruntHitElectrodeResult gruntHitElectrodeResult)
    {
        gruntHitElectrodeResult.Grunt.Kill();
        _playField.PlayfieldEffects.SpawnExplosion(gruntHitElectrodeResult.Grunt, null);
        gruntHitElectrodeResult.Electrode.Kill();
        _playField.SpeedUpGrunts();
        _playField.PlaySoundFrom(SoundTables.PostKill, gruntHitElectrodeResult.Electrode.GetBounds());
        _playField.PlaySoundFrom(SoundTables.RobotHit, gruntHitElectrodeResult.Grunt.GetBounds());
    }

    /// <summary>The electrode is destroyed. The hulk is not harmed.</summary>
    /// <param name="hulkHitElectrodeResult">The hit.</param>
    private void RespondToHulkHittingElectrode(HulkHitElectrodeResult hulkHitElectrodeResult)
    {
        hulkHitElectrodeResult.Electrode.Kill();
        _playField.PlaySoundFrom(SoundTables.PostKill, hulkHitElectrodeResult.Electrode.GetBounds());
    }

    /// <summary>The family member dies at once and leaves a skull, and the field announces that a hulk killed them.</summary>
    /// <param name="hulkKilledFamilyMemberResult">The kill.</param>
    private void RespondToHulkKillingFamilyMember(HulkKilledFamilyMemberResult hulkKilledFamilyMemberResult)
    {
        hulkKilledFamilyMemberResult.FamilyMember.Kill();
        _playField.PlayfieldEffects.LeaveSkull(hulkKilledFamilyMemberResult.FamilyMember.Position);
        _playField.PlaySoundFrom(SoundTables.KillAHuman, hulkKilledFamilyMemberResult.FamilyMember.GetBounds());
        _playField.GameEvents.Raise(new GameEvent(GameEventKind.HulkKilledFamilyMember, hulkKilledFamilyMemberResult.FamilyMember.Position));
    }

    /// <summary>
    ///     A laser is used up by the robot it hits: the robot's kind says what happens to it and what sound it makes, and
    ///     the kill is scored to the player who fired the laser.
    /// </summary>
    /// <param name="laserHitResult">The hit.</param>
    /// <remarks>
    ///     Original source: <c>RRS22.ASM</c> <c>KILROB</c>/<c>KILLOF</c> only free the object. The explosion, the burst
    ///     and the score are made by the killer's own calls, as here (notes §61, §64).
    /// </remarks>
    private void RespondToLaserHit(LaserHitResult laserHitResult)
    {
        var hitBounds = laserHitResult.TargetEntity.GetBounds();
        var shooter = _playField.PlayfieldPlayers.GetLaserOwner(laserHitResult.PlayerLaser);
        laserHitResult.EnemyKindRow.LaserHit(_playField, laserHitResult.TargetEntity, laserHitResult.PlayerLaser.Direction);
        PlayHitSound(laserHitResult.TargetEntity, laserHitResult.EnemyKindRow, hitBounds);
        AwardScore(shooter, GetPointsForHit(laserHitResult.TargetEntity, laserHitResult.EnemyKindRow));
        AnnounceIfPlayerKilled(laserHitResult.TargetEntity, laserHitResult.EnemyKindRow.Kind);
        laserHitResult.PlayerLaser.Kill();
    }

    /// <summary>
    ///     The player a brain was holding is lost where they stood, leaving a skull, and the laser's player scores for it
    ///     (port only, notes §158).
    /// </summary>
    /// <param name="laserHitHeldPlayerResult">The hit.</param>
    private void RespondToLaserHittingHeldPlayer(LaserHitHeldPlayerResult laserHitHeldPlayerResult)
    {
        var shooter = _playField.PlayfieldPlayers.GetLaserOwner(laserHitHeldPlayerResult.PlayerLaser);
        KillHeldPlayer(laserHitHeldPlayerResult.Player);
        AwardScore(shooter, ScoreValues.HeldPlayer);
        laserHitHeldPlayerResult.PlayerLaser.Kill();
    }

    /// <summary>
    ///     The player dies. Port only: in a two-player simultaneous game, a brain may take the player instead, to turn
    ///     them into a prog (notes §158).
    /// </summary>
    /// <param name="playerTouchedDeadThingResult">The touch.</param>
    private void RespondToPlayerTouchingDeadThing(PlayerTouchedDeadThingResult playerTouchedDeadThingResult)
    {
        var player = playerTouchedDeadThingResult.Player;
        if (playerTouchedDeadThingResult.DeadEntity is Brain brain && _playField.PlayfieldPlayers.TryLetBrainTakePlayer(brain, player))
            return;

        player.Kill();
    }

    /// <summary>The player and the electrode both die.</summary>
    /// <param name="playerHitElectrodeResult">The hit.</param>
    private void RespondToPlayerHittingElectrode(PlayerHitElectrodeResult playerHitElectrodeResult)
    {
        playerHitElectrodeResult.Player.Kill();
        playerHitElectrodeResult.Electrode.Kill();
    }

    /// <summary>
    ///     The family member is saved, the rescue is counted and shown, and the bonus is scored, all for the player who
    ///     made it.
    /// </summary>
    /// <param name="playerRescuedFamilyMemberResult">The rescue.</param>
    private void RespondToPlayerRescuingFamilyMember(PlayerRescuedFamilyMemberResult playerRescuedFamilyMemberResult)
    {
        var rescuer = playerRescuedFamilyMemberResult.Player;
        playerRescuedFamilyMemberResult.FamilyMember.Rescue();
        var rescues = _playField.PlayfieldPlayers.GetState(rescuer).CountRescuedFamilyMembers();
        _playField.PlayfieldEffects.ShowRescueBonus(playerRescuedFamilyMemberResult.FamilyMember.Position, rescues);
        _playField.PlaySoundFrom(SoundTables.SaveAHuman, playerRescuedFamilyMemberResult.FamilyMember.GetBounds());
        AwardRescueBonus(rescuer, rescues);
    }

    /// <summary>The way from a player to something that touched them, or the way the player faces when they overlap exactly.</summary>
    /// <param name="player">The player.</param>
    /// <param name="entity">What touched them.</param>
    private static Direction8 GetDirectionAwayFrom(Player player, IEntity entity)
    {
        return GetDirectionBetween(player, entity) ?? player.FacingDirection;
    }

    /// <summary>The way from the middle of one entity to the middle of another, or null when they overlap exactly.</summary>
    /// <param name="from">The entity the way starts at.</param>
    /// <param name="to">The entity it leads to.</param>
    private static Direction8? GetDirectionBetween(IEntity from, IEntity to)
    {
        var fromCentre = from.GetBounds().Center;
        var toCentre = to.GetBounds().Center;
        return Direction8Extensions.CreateFromDelta(new IntVector2(toCentre.X - fromCentre.X, toCentre.Y - fromCentre.Y));
    }

    /// <summary>The enemy dies with its own sound, blown away from the EvilOtto. Nobody scores for it, so no points are shown.</summary>
    /// <param name="evilOttoTouchedEnemyResult">The contact.</param>
    /// <remarks>Port only.</remarks>
    private void RespondToEvilOttoTouchingEnemy(EvilOttoTouchedEnemyResult evilOttoTouchedEnemyResult)
    {
        var enemy = evilOttoTouchedEnemyResult.Enemy;
        var enemyKindRow = evilOttoTouchedEnemyResult.EnemyKindRow;
        var enemyBounds = enemy.GetBounds();
        var direction = GetDirectionBetween(evilOttoTouchedEnemyResult.EvilOtto, enemy) ?? Direction8.Down;

        enemyKindRow.KillUnscored(_playField, enemy, direction);
        _playField.PlaySoundFrom(enemyKindRow.LaserHitSound, enemyBounds);
    }

    /// <summary>
    ///     The enemy dies as if the protected player had lasered it, blown away from the player, and the kill
    ///     is scored to that player.
    /// </summary>
    /// <param name="enemyTouchedInvinciblePlayerResult">The contact.</param>
    /// <remarks>Port only.</remarks>
    private void RespondToEnemyTouchingInvinciblePlayer(EnemyTouchedInvinciblePlayerResult enemyTouchedInvinciblePlayerResult)
    {
        var enemy = enemyTouchedInvinciblePlayerResult.Enemy;
        var player = enemyTouchedInvinciblePlayerResult.Player;
        var enemyKindRow = enemyTouchedInvinciblePlayerResult.EnemyKindRow;
        var enemyBounds = enemy.GetBounds();

        enemyKindRow.LaserHit(_playField, enemy, GetDirectionAwayFrom(player, enemy));
        PlayHitSound(enemy, enemyKindRow, enemyBounds);
        AwardScore(player, GetPointsForHit(enemy, enemyKindRow));
        AnnounceIfPlayerKilled(enemy, enemyKindRow.Kind);
    }

    /// <summary>Gets the points for hitting an enemy: its score if the hit killed it, and nothing if it takes more hits than that.</summary>
    /// <param name="enemy">The enemy, after the hit.</param>
    /// <param name="enemyKindRow">Its kind.</param>
    private static int GetPointsForHit(IEntity enemy, EnemyKindRow enemyKindRow)
    {
        return enemy.IsAlive() ? 0 : enemyKindRow.Score;
    }

    /// <summary>Plays the sound of an enemy being hit, which can be another sound when the hit did not kill it.</summary>
    /// <param name="enemy">The enemy, after the hit.</param>
    /// <param name="enemyKindRow">Its kind.</param>
    /// <param name="enemyBounds">Where it was hit.</param>
    private void PlayHitSound(IEntity enemy, EnemyKindRow enemyKindRow, Rectangle enemyBounds)
    {
        var sound = enemyKindRow.LaserHitSound;
        if (enemy.IsAlive() && enemyKindRow.WoundSound is { } woundSound)
            sound = woundSound;

        _playField.PlaySoundFrom(sound, enemyBounds);
    }

    /// <summary>Announces that a player has killed an enemy, if what they did killed it. A laser does not kill a hulk or an EvilOtto.</summary>
    /// <param name="enemy">The enemy the player hit or touched.</param>
    /// <param name="enemyKind">Which kind of enemy it is.</param>
    private void AnnounceIfPlayerKilled(IEntity enemy, EnemyKind enemyKind)
    {
        if (!enemy.IsAlive())
            _playField.GameEvents.Raise(new GameEvent(GameEventKind.PlayerKilledEnemy, enemy.Position, enemyKind));
    }

    /// <summary>Adds to a player's score, and gives them a spare life with its sound if the score has earned one.</summary>
    /// <param name="player">The player who scored.</param>
    /// <param name="value">The points to add.</param>
    /// <remarks>Disassembly: the score routine at <c>$DBF9</c>.</remarks>
    private void AwardScore(Player player, int value)
    {
        _playField.GruntSpeedProgression.NoteScore();
        _playField.PlayfieldPlayers.GetState(player).AwardScore(value);
    }

    /// <summary>Adds a rescue's bonus to a player's score, and gives them a spare life if it earns one.</summary>
    /// <param name="player">The player who made the rescue.</param>
    /// <param name="rescues">How many family members they have now rescued this life.</param>
    private void AwardRescueBonus(Player player, int rescues)
    {
        _playField.GruntSpeedProgression.NoteScore();
        _playField.PlayfieldPlayers.GetState(player).AwardRescueBonus(rescues);
    }

    /// <summary>
    ///     The other player has shot a player a brain was holding: the brain lets go, and the player is lost where they
    ///     stood, leaving a skull. They play no death animation.
    /// </summary>
    /// <param name="player">The player the brain held.</param>
    private void KillHeldPlayer(Player player)
    {
        _playField.PlayfieldEntities.Brains.FindHolding(player)?.ReleaseVictim();
        player.FinishReprogramming();
        _playField.PlayfieldEffects.LeaveSkull(player.Position);
        _playField.PlaySoundFrom(SoundTables.KillAHuman, player.GetBounds());
    }
}
