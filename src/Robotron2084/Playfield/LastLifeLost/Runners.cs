using Microsoft.Xna.Framework;
using Robotron2084.Core;

namespace Robotron2084.Playfield.LastLifeLost;

/// <summary>The robots and the family left on the playfield when the last life is lost, who run off the screen (port only).</summary>
internal sealed class Runners
{
    private readonly PlayField _playField;

    /// <summary>Takes charge of every robot and family member on a playfield.</summary>
    /// <param name="playField">The playfield.</param>
    public Runners(PlayField playField)
    {
        _playField = playField;
    }

    /// <summary>Moves every runner on by one <see cref="ArcadeClock.PortTicksPerSecond">tick</see>. They stand still until they have been sent off.</summary>
    public void Update()
    {
        foreach (var runner in _playField.PlayfieldEntities.GetAliveRunners())
            runner.UpdateRunningOff();
    }

    /// <summary>Says whether every runner has run right off the screen.</summary>
    public bool AreOffScreen()
    {
        var screen = new Rectangle(0, 0, ScreenSize.Width, ScreenSize.Height);
        return _playField.PlayfieldEntities.GetAliveRunners().All(runner => !runner.GetBounds().Intersects(screen));
    }

    /// <summary>Tells every runner to run off the screen, each the way <see cref="RunOffWay" /> picks for it.</summary>
    public void SendOff()
    {
        foreach (var runner in _playField.PlayfieldEntities.GetAliveRunners())
            runner.RunOff(RunOffWay.Get(runner.GetBounds(), _playField.GetPlayfieldBounds()));
    }

    /// <summary>Turns every runner to look at a point, each the way <see cref="LookWay" /> picks for it.</summary>
    /// <param name="point">What they look at: the dead player.</param>
    public void TurnToFace(Point point)
    {
        foreach (var runner in _playField.PlayfieldEntities.GetAliveRunners())
            runner.Face(LookWay.Get(runner.GetBounds().Center, point));
    }
}
