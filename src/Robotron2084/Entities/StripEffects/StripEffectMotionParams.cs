namespace Robotron2084.Entities.StripEffects;

/// <summary>How a <see cref="StripEffect" /> moves: whether it explodes or appears, which way the sprite is cut, and how the strips lean.</summary>
public sealed record StripEffectMotionParams
{
    /// <summary>Makes the description of how an effect moves.</summary>
    /// <param name="kind">Whether it is an explosion or an appear.</param>
    /// <param name="axis">Which way the sprite is cut: into rows or into columns.</param>
    /// <param name="slope">How the strips lean: -1, 0 or +1.</param>
    /// <exception cref="ArgumentOutOfRangeException">The kind or the axis is not one of the defined ones, or the slope is not -1, 0 or +1.</exception>
    public StripEffectMotionParams(StripEffectKind kind, StripFanAxis axis, int slope)
    {
        if (!Enum.IsDefined(kind))
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "The kind is not defined.");

        if (!Enum.IsDefined(axis))
            throw new ArgumentOutOfRangeException(nameof(axis), axis, "The axis is not defined.");

        ArgumentOutOfRangeException.ThrowIfLessThan(slope, -1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(slope, 1);

        Kind = kind;
        Axis = axis;
        Slope = slope;
    }

    /// <summary>Which way the sprite is cut: into rows or into columns.</summary>
    public StripFanAxis Axis { get; }

    /// <summary>Whether it is an explosion or an appear.</summary>
    public StripEffectKind Kind { get; }

    /// <summary>How the strips lean: -1, 0 or +1.</summary>
    public int Slope { get; }
}
