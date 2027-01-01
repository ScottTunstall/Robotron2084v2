using Robotron2084.Entities.Enemies.Hulks;
using Robotron2084.Entities.FamilyMembers;

namespace Robotron2084.Entities.Collisions.Models;

/// <summary>A hulk walked onto a family member.</summary>
/// <param name="Hulk">The hulk.</param>
/// <param name="FamilyMember">The family member it walked onto.</param>
internal sealed record HulkKilledFamilyMemberResult(Hulk Hulk, FamilyMember FamilyMember) : ICollisionResult;
