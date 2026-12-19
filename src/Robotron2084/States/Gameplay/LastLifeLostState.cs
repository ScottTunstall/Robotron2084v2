using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Graphics;
using Robotron2084.Hud;
using Robotron2084.Playfield;
using Robotron2084.Playfield.LastLifeLost;
using Robotron2084.Session;
using Robotron2084.Waves.Models;

namespace Robotron2084.States.Gameplay;

/// <summary>
///     The end of an EXTENDED game played one player at a time, from the moment the last life is lost (port only): the dead player lies
///     there, the robots and the family run off the screen, the wall goes, and a stretcher comes on and carries the dead
///     player away (<see cref="LastLifeLostSequence" />). Then the game goes on as it does after any player's last life:
///     the game is over if no one has a life left, and otherwise the player is out of the game and the other takes their
///     turn. The scores and the lives stay on the screen throughout, and the controls do nothing.
/// </summary>
public sealed class LastLifeLostState : IGameState
{
    private readonly GameSession _gameSession;
    private readonly LastLifeLostSequence _sequence;
    private readonly TextureSet _textureSet;
    private readonly WaveParams _waveParams;
    private readonly Action<GameStateManager> _whenOver;

    /// <summary>Starts the end on the field the last life was lost on.</summary>
    /// <param name="textureSet">The sprites.</param>
    /// <param name="gameSession">The game, for its scores and lives.</param>
    /// <param name="playField">The field the player has just died on.</param>
    /// <param name="whenOver">What the game does once the stretcher has gone: it handles the player's last life.</param>
    public LastLifeLostState(TextureSet textureSet, GameSession gameSession, PlayField playField, Action<GameStateManager> whenOver)
    {
        _textureSet = textureSet;
        _gameSession = gameSession;
        _whenOver = whenOver;
        _waveParams = playField.WaveParams;
        _sequence = new LastLifeLostSequence(playField, textureSet);
    }

    /// <summary>The sequence on the field (test hook).</summary>
    internal LastLifeLostSequence Sequence => _sequence;

    /// <inheritdoc />
    public void Draw(SpriteBatch spriteBatch, SpriteFont font)
    {
        _sequence.Draw(spriteBatch);
        ArcadeHud.DrawScoresAndLives(spriteBatch, _textureSet, _gameSession, PlayfieldLayout.GetInnerBounds());
        ArcadeHud.DrawWaveMessage(spriteBatch, _textureSet, _waveParams);
    }

    /// <inheritdoc />
    public void Update(GameTime gameTime, GameStateManager gameStateManager)
    {
        _sequence.Update(gameTime);
        if (_sequence.IsOver)
            _whenOver(gameStateManager);
    }
}
