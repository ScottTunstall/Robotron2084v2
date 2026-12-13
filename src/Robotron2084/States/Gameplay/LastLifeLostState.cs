using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Hud;
using Robotron2084.Level;
using Robotron2084.States.Models;
using Robotron2084.States.ScoreEntry;

namespace Robotron2084.States.Gameplay;

/// <summary>
///     The end of a one-player EXTENDED game, from the moment the last life is lost (port only): the dead player lies
///     there, the robots and the family run off the screen, the wall goes, and a stretcher comes on and carries the dead
///     player away (<see cref="LastLifeLostSequence" />). Then the game is over, as it is for any other game
///     (<see cref="GameOverState" />). The scores and the lives stay on the screen throughout, and the controls do nothing.
/// </summary>
public sealed class LastLifeLostState : IGameState
{
    private readonly GameStateParams _gameOverParams;
    private readonly GameSession _gameSession;
    private readonly LastLifeLostSequence _sequence;

    /// <summary>Starts the end on the field the last life was lost on.</summary>
    /// <param name="gameOverParams">What the game over screens that follow need.</param>
    /// <param name="gameSession">The game that has just ended, for its scores.</param>
    /// <param name="playField">The field the player has just died on.</param>
    public LastLifeLostState(GameStateParams gameOverParams, GameSession gameSession, PlayField playField)
    {
        _gameOverParams = gameOverParams;
        _gameSession = gameSession;
        _sequence = new LastLifeLostSequence(playField, gameOverParams.TextureSet);
    }

    /// <summary>The sequence on the field (test hook).</summary>
    internal LastLifeLostSequence Sequence => _sequence;

    /// <inheritdoc />
    public void Draw(SpriteBatch spriteBatch, SpriteFont font)
    {
        var textureSet = _gameOverParams.TextureSet;
        _sequence.Draw(spriteBatch);
        ArcadeHud.DrawScoresAndLives(spriteBatch, textureSet, _gameSession, PlayfieldLayout.GetInnerBounds());
        ArcadeHud.DrawWaveMessage(spriteBatch, textureSet, _gameSession.GetCurrent().Wave);
    }

    /// <inheritdoc />
    public void Update(GameTime gameTime, GameStateManager gameStateManager)
    {
        _sequence.Update(gameTime);
        if (_sequence.IsOver)
            gameStateManager.TransitionTo(GameOverState.CreateFromSession(_gameOverParams, _gameSession));
    }
}
