namespace Robotron2084.Entities.Enemies.Electrodes.Models;

/// <summary>What one type of indestructible electrode looks like: a row of <see cref="IndestructibleElectrodeTypes" />. Port only.</summary>
/// <param name="ElectrodeType">The type.</param>
/// <param name="DisplayName">What the sprite test page calls it, without the word electrode.</param>
/// <param name="TextureName">The content name of its sprite, which is drawn in its own colours.</param>
/// <param name="CollisionSize">How big it is, in arcade pixels. It is the size of the sprite.</param>
public sealed record IndestructibleElectrodeTypeRow(
    ExtendedElectrodeType ElectrodeType,
    string DisplayName,
    string TextureName,
    (int Width, int Height) CollisionSize);
