using Robotron2084.Entities;

namespace Robotron2084.Level.Collisions.Models;

/// <summary>A player touched a family member.</summary>
/// <param name="FamilyMember">The family member the player touched.</param>
/// <param name="Player">The player who touched them, and is credited with the rescue.</param>
internal sealed record PlayerRescuedFamilyMemberResult(FamilyMember FamilyMember, Player Player) : CollisionResult;
