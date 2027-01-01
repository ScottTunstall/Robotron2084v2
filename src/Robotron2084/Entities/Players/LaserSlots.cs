using System.Collections;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Collisions.Models;
using Robotron2084.Entities.Extensions;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Models;

namespace Robotron2084.Entities.Players;

/// <summary>Keeps track of the player's laser shots on screen, and stops there ever being more than four at once.</summary>
/// <remarks>
///     Going through the slots gives the lasers that are in flight, in slot order. An empty slot, or one whose laser has
///     gone, is passed over.
///     <list type="bullet">
///         <item>
///             Original source: <c>RRG23.ASM</c>, routine <c>LSPROC</c> (checks <c>LCNT</c> against the limit
///             before creating a new laser), drawn by <c>RRS22.ASM</c>'s <c>LASER</c>
///         </item>
///         <item>
///             Disassembly: <c>asm/robomame.asm</c> at <c>$31D5</c>-<c>$31E5</c> (<c>CMPB #$04 / BCC</c>: no
///             new laser when 4 are in flight)
///         </item>
///     </list>
/// </remarks>
public sealed class LaserSlots : IEnumerable<PlayerLaser>
{
    /// <summary>How many lasers the player can have in flight at once.</summary>
    public const int Capacity = 4;

    private readonly EntityParams _entityParams;
    private readonly PlayerLaser?[] _slots = new PlayerLaser?[Capacity];

    /// <summary>Makes the empty slots, and keeps the sprites that new lasers are drawn with.</summary>
    /// <param name="entityParams">What every laser it fires shares: the sprites, where it announces what happens to it, and how it tells whether it touches something.</param>
    /// <exception cref="ArgumentNullException"><paramref name="entityParams" /> is null.</exception>
    public LaserSlots(EntityParams entityParams)
    {
        ArgumentNullException.ThrowIfNull(entityParams);

        _entityParams = entityParams;
    }

    /// <summary>Moves every laser that is in flight on by one <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see>.</summary>
    /// <param name="gameTime">The game's own clock for this <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see>.</param>
    /// <param name="playField">The playfield.</param>
    public void Update(GameTime gameTime, PlayField playField)
    {
        for (var i = 0; i < Capacity; i++)
            if (_slots[i] is { } slot && slot.IsAlive())
                slot.Update(gameTime, playField);
    }

    /// <summary>Draws every laser that is in flight.</summary>
    /// <param name="spriteBatch">What the lasers are drawn with.</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        foreach (var laser in _slots)
            laser?.Draw(spriteBatch);
    }

    /// <summary>Fires a laser into the first empty slot. Call <see cref="HasFreeSlot" /> first.</summary>
    /// <param name="position">Where the laser appears.</param>
    /// <param name="direction">The way it flies.</param>
    /// <exception cref="InvalidOperationException">Every slot is in use.</exception>
    public void Fire(IntVector2 position, Direction8 direction)
    {
        for (var i = 0; i < Capacity; i++)
            if (_slots[i] is not { } existing || !existing.IsAlive())
            {
                _slots[i] = new PlayerLaser(_entityParams, position, direction);
                return;
            }

        throw new InvalidOperationException("Every laser slot is in use.");
    }

    /// <summary>Goes through the lasers that are in flight now. There are never more than <see cref="Capacity" />.</summary>
    [SuppressMessage("Minor Code Smell", "S3267:Loops should be simplified with LINQ expressions",
        Justification = "Asked on every tick: LINQ would make more iterators on every call.")]
    public IEnumerator<PlayerLaser> GetEnumerator()
    {
        // A loop over the slots, not OfType and Where: those make two iterators and a boxed enumerator for the array on
        // every call.
        foreach (var laser in _slots)
            if (laser is not null && laser.IsAlive())
                yield return laser;
    }

    /// <summary>Says whether a slot is free, so that <see cref="Fire" /> can put a laser into it.</summary>
    public bool HasFreeSlot()
    {
        for (var i = 0; i < Capacity; i++)
            if (_slots[i] is not { } existing || !existing.IsAlive())
                return true;

        return false;
    }

    /// <summary>
    ///     Finds each laser in flight that hits a player a brain is holding, laser by laser in slot order (port only, notes
    ///     §158).
    /// </summary>
    /// <param name="players">The players the lasers may hit: not the lasers' own player.</param>
    /// <returns>One hit for each laser that touches a held player, found one at a time.</returns>
    internal IEnumerable<LaserHitHeldPlayerResult> GetHeldPlayerHits(PlayerList players)
    {
        // The slots array directly, not this object's own enumerator: that would make a second iterator on every call.
        foreach (var laser in _slots)
            if (laser is not null && laser.IsAlive() && laser.GetHeldPlayerHit(players) is { } hit)
                yield return hit;
    }

    /// <summary>Finds what each laser in flight hits among the living enemies of one kind, laser by laser in slot order.</summary>
    /// <param name="enemyKindRow">The kind to look for.</param>
    /// <param name="playfieldEntities">The lists of enemies, one for each kind.</param>
    /// <returns>
    ///     One hit for each laser that touches an enemy of that kind, found one at a time. Each is responded to before the
    ///     next is looked for, so a laser spent on one enemy is not tried again.
    /// </returns>
    internal IEnumerable<LaserHitResult> GetHits(EnemyKindRow enemyKindRow, PlayfieldEntities playfieldEntities)
    {
        // The slots array directly, not this object's own enumerator: this is asked once for each kind of enemy on every
        // tick, and that would make a second iterator each time. A laser is checked for life as it is reached,
        // so one spent on an earlier hit is skipped.
        foreach (var laser in _slots)
            if (laser is not null && laser.IsAlive() && laser.GetHit(enemyKindRow, playfieldEntities) is { } hit)
                yield return hit;
    }

    /// <summary>The same as <see cref="GetEnumerator" />, for code that does not know what the slots hold.</summary>
    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
