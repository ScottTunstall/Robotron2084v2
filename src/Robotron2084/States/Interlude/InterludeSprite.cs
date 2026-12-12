using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Robotron2084.States.Interlude;

/// <summary>One walking figure in the interlude: where it is, and which frame of its walk it shows.</summary>
internal sealed class InterludeSprite(Texture2D[] frames, Point size, int animationIntervalTicks)
{
    private int _animationStep;
    private int _animationTicks;
    private Texture2D[] _frames = frames;

    /// <summary>The box the sprite is drawn in, in port pixels.</summary>
    public Rectangle Bounds { get; private set; } = new(Point.Zero, size);

    /// <summary>The frame the sprite shows now.</summary>
    public Texture2D Frame => _frames[_animationStep];

    /// <summary>Puts the sprite's top-left corner at a point.</summary>
    public void MoveTo(int x, int y)
    {
        Bounds = Bounds with { X = x, Y = y };
    }

    /// <summary>Starts the walk again from its first frame.</summary>
    public void RestartWalk()
    {
        _animationStep = 0;
        _animationTicks = 0;
    }

    /// <summary>Starts a different walk from its first frame.</summary>
    public void RestartWalk(Texture2D[] newFrames)
    {
        _frames = newFrames;
        RestartWalk();
    }

    /// <summary>Moves the sprite sideways and gives its walk one tick.</summary>
    public void Walk(int dx)
    {
        Bounds = Bounds with { X = Bounds.X + dx };
        _animationTicks++;
        if (_animationTicks < animationIntervalTicks)
            return;

        _animationTicks = 0;
        _animationStep = (_animationStep + 1) % _frames.Length;
    }
}
