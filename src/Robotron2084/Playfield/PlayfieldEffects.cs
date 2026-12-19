using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.FamilyMembers;
using Robotron2084.Entities.ScoreBursts;
using Robotron2084.Entities.SkullMarkers;
using Robotron2084.Entities.StripEffects;

namespace Robotron2084.Playfield;

/// <summary>What a death or a rescue leaves to be seen on the playfield: an explosion, a burst, a skull or a bonus.</summary>
internal sealed class PlayfieldEffects
{
    private readonly PlayField _playField;

    /// <summary>Makes the effects for one playfield.</summary>
    /// <param name="playField">The playfield the effects are seen on.</param>
    public PlayfieldEffects(PlayField playField)
    {
        _playField = playField;
    }

    /// <summary>The death of a robot that plays its OWN burst instead of the strip explosion (notes §64).</summary>
    /// <param name="targetEntity">The robot being killed.</param>
    /// <param name="scoreBurst">The burst its kind's row built from it.</param>
    public void KillWithScoreBurst(IEntity targetEntity, ScoreBurst scoreBurst)
    {
        targetEntity.GetAs<IRemovable>().Kill();
        _playField.PlayfieldEntities.ScoreBursts.Add(scoreBurst);
    }

    /// <summary>Kills a robot and shatters its sprite into strips. Each kind's row calls this, and each row has its own sound.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRDX2.ASM</c> <c>NWCENT</c>, which puts the explosion at the sprite's
    ///             middle (notes §73).
    ///         </item>
    ///         <item>Disassembly: <c>MAKE_ENEMY_EXPLODE</c> ($5C1F).</item>
    ///     </list>
    /// </remarks>
    /// <param name="targetEntity">The robot being killed.</param>
    /// <param name="direction">The laser's direction, which picks the explosion's axis and lean.</param>
    public void KillWithStripExplosion(IEntity targetEntity, Direction8 direction)
    {
        targetEntity.GetAs<IRemovable>().Kill();
        if (targetEntity is IExplodable explodable)
            SpawnExplosion(explodable, direction);
    }

    /// <summary>
    ///     Starts an explosion for something that has died. If the strip routine that would run it has no record free
    ///     there is no explosion, but the thing is still dead.
    /// </summary>
    /// <param name="deadExplodable">The thing that died.</param>
    /// <param name="direction">The way the laser that killed it was going, or null when it was not a laser.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>GETBLK</c> in <c>RRX7.ASM</c>, <c>RRHX4.ASM</c> and <c>RRDX2.ASM</c>. Each
    ///             of the three strip routines has its own records, which its explosions and its appear effects
    ///             share (<see cref="StripEffectTuning.GetPoolSize" />).
    ///         </item>
    ///         <item>Disassembly: <c>$5B6C</c>, <c>$F03A</c> and <c>$46B2</c>.</item>
    ///     </list>
    /// </remarks>
    public void SpawnExplosion(IExplodable deadExplodable, Direction8? direction)
    {
        var clip = StripClip.CreateFromPortPixels(_playField.GetPlayfieldBounds());
        var explosion = StripEffect.CreateExplosion(deadExplodable, direction, clip);
        var explosions = _playField.PlayfieldEntities.Explosions;
        if (!explosions.HasRoomFor(explosion.GetEngine()))
            return; // ROM: no record free → no explosion

        explosions.Add(explosion);
    }

    /// <summary>Leaves a skull where a family member, or a player a brain was holding, has been killed.</summary>
    /// <param name="position">Where they stood.</param>
    public void LeaveSkull(IntVector2 position)
    {
        _playField.PlayfieldEntities.Skulls.Add(new SkullMarker(_playField.TextureSet, position));
    }

    /// <summary>Shows the bonus for the latest rescue where the family member stood.</summary>
    /// <param name="position">Where the family member stood.</param>
    /// <param name="rescues">How many family members the rescuer has now rescued this life, which picks the bonus.</param>
    public void ShowRescueBonus(IntVector2 position, int rescues)
    {
        _playField.PlayfieldEntities.RescueBonusMarkers.Add(new RescueBonusMarker(_playField.TextureSet, position, rescues));
    }
}
