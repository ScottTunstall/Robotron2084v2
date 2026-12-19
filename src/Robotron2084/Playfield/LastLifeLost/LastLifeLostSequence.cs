using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Entities;
using Robotron2084.Graphics;
using Robotron2084.Playfield.LastLifeLost.Models;
using Robotron2084.Tuning;

namespace Robotron2084.Playfield.LastLifeLost;

/// <summary>
///     What happens on the field when the last life of an EXTENDED game played one player at a time is lost (port only), from the moment
///     the player is hit until the screen is clear for GAME OVER. Each step is in <see cref="LastLifeLostPhase" />.
/// </summary>
/// <remarks>
///     The sequence runs the steps and tells the field what to do; the field passes the commands on to what is on it.
/// </remarks>
public sealed class LastLifeLostSequence
{
    private readonly PlayField _playField;
    private readonly int _deadPlayerNumber;
    private readonly TextureSet _textureSet;
    private int _ticksLyingStill;

    /// <summary>
    ///     Starts the sequence: the player is taken off the field and lies there dead, every shot goes, and the robots and
    ///     the family turn to look at the body.
    /// </summary>
    /// <param name="playField">The field the player has just died on.</param>
    /// <param name="textureSet">The sprites.</param>
    public LastLifeLostSequence(PlayField playField, TextureSet textureSet)
    {
        _playField = playField;
        _textureSet = textureSet;
        var player = playField.Player;
        _deadPlayerNumber = player.Number;
        DeadPlayer = new DeadPlayer(textureSet, _deadPlayerNumber, player.GetBounds());
        playField.BeginLastLifeLost();
        playField.TurnRunnersToFace(DeadPlayer.GetBounds().Center);
    }

    /// <summary>The dead player, lying where they fell until the stretcher picks them up.</summary>
    public DeadPlayer DeadPlayer { get; }

    /// <summary>The step the sequence is on.</summary>
    public LastLifeLostPhase Phase { get; private set; } = LastLifeLostPhase.LyingStill;

    /// <summary>The stretcher, or null until the field is clear and it comes on.</summary>
    public Stretcher? Stretcher { get; private set; }

    /// <summary>Says whether the sequence is over: the stretcher has carried the dead player off the screen.</summary>
    public bool IsOver => Phase == LastLifeLostPhase.Over;

    /// <summary>Draws the field, then the dead player, then the stretcher over them.</summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        _playField.Draw(spriteBatch);
        DeadPlayer.Draw(spriteBatch);
        Stretcher?.Draw(spriteBatch);
    }

    /// <summary>Moves the sequence on by one <see cref="ArcadeClock.PortTicksPerSecond">tick</see>.</summary>
    /// <param name="gameTime">The time for this tick.</param>
    public void Update(GameTime gameTime)
    {
        _playField.UpdateAfterLastLifeLost(gameTime);
        DeadPlayer.Update();
        Stretcher?.Update();

        Phase = Phase switch
        {
            LastLifeLostPhase.LyingStill => LieStill(),
            LastLifeLostPhase.RunningOff => WaitForRunnersToGo(),
            LastLifeLostPhase.StretcherComing => BringStretcherOn(Stretcher!),
            LastLifeLostPhase.StretcherGoing => CarryDeadPlayerOff(Stretcher!),
            LastLifeLostPhase.Over => LastLifeLostPhase.Over,
            _ => throw new InvalidOperationException($"The last-life-lost sequence has no step {Phase}.")
        };
    }

    /// <summary>
    ///     The stretcher walks on to the dead player. When the body on it is over the body on the ground, it picks the dead
    ///     player up.
    /// </summary>
    /// <param name="stretcher">The stretcher.</param>
    /// <returns>The step to go on with.</returns>
    private LastLifeLostPhase BringStretcherOn(Stretcher stretcher)
    {
        var pickUpX = Stretcher.GetPickUpX(DeadPlayer);
        if (stretcher.Position.X < pickUpX)
            return LastLifeLostPhase.StretcherComing;

        stretcher.PickUp(pickUpX);
        DeadPlayer.PickUp();
        return LastLifeLostPhase.StretcherGoing;
    }

    /// <summary>The stretcher carries the dead player off. The sequence is over when it has gone off the right of the screen.</summary>
    /// <param name="stretcher">The stretcher.</param>
    /// <returns>The step to go on with.</returns>
    private static LastLifeLostPhase CarryDeadPlayerOff(Stretcher stretcher)
    {
        return stretcher.Position.X >= ScreenSize.Width ? LastLifeLostPhase.Over : LastLifeLostPhase.StretcherGoing;
    }

    /// <summary>The robots and the family stand looking at the dead player for a while, then they are sent running off.</summary>
    /// <returns>The step to go on with.</returns>
    private LastLifeLostPhase LieStill()
    {
        if (++_ticksLyingStill < LastLifeLostTuning.WaitBeforeRunningOffTicks)
            return LastLifeLostPhase.LyingStill;

        _playField.SendRunnersOff();
        return LastLifeLostPhase.RunningOff;
    }

    /// <summary>When every runner is off the screen, the wall goes and the empty stretcher comes on from the left.</summary>
    /// <returns>The step to go on with.</returns>
    private LastLifeLostPhase WaitForRunnersToGo()
    {
        if (!_playField.AreRunnersOffScreen())
            return LastLifeLostPhase.RunningOff;

        _playField.RemoveWall();
        Stretcher = new Stretcher(_textureSet, _deadPlayerNumber, DeadPlayer.GetBounds().Bottom);
        return LastLifeLostPhase.StretcherComing;
    }
}
