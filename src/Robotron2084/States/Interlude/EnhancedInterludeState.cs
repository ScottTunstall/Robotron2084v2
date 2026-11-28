using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Audio;
using Robotron2084.Graphics;
using Robotron2084.Level;
using Robotron2084.Level.Models;
using Robotron2084.Persistence;
using Robotron2084.States.Gameplay;

namespace Robotron2084.States.Interlude;

/// <summary>Shows the family fleeing the brains after wave 3 in Extended mode.</summary>
internal sealed class EnhancedInterludeState : IClosableGameState
{
    private readonly GameSession _gameSession;
    private readonly HighScoreStore _highScoreStore;
    private readonly Random _random;
    private readonly InterludeScene _scene;
    private readonly TextureSet _textureSet;
    private bool _hasEntered;

    public EnhancedInterludeState(TextureSet textureSet, HighScoreStore highScoreStore, GameSession gameSession, Random random,
        TimeSpan? musicDuration = null)
    {
        _textureSet = textureSet;
        _highScoreStore = highScoreStore;
        _gameSession = gameSession;
        _random = random;

        // TODO: The simultaneous game itself is not implemented; this only depicts both players in the interlude.
        var playerCount = gameSession.GameMode == GameMode.TwoPlayerSimultaneous ? 2 : 1;
        var trackDuration = musicDuration ?? Sound.FamilyChaseMusicDuration;
        _scene = new InterludeScene(new InterludeSpriteFactory(textureSet), playerCount,
            (flightDistance, chaseDistance) => CreatePacer(trackDuration, flightDistance, chaseDistance));
    }

    internal bool IsBrainChasePhase => _scene.IsBrainChasePhase;
    internal int PlayerSpriteCount => _scene.PlayerSpriteBounds.Count;
    internal IReadOnlyList<Rectangle> FamilySpriteBounds => _scene.FamilySpriteBounds;
    internal IReadOnlyList<Rectangle> BrainSpriteBounds => _scene.BrainSpriteBounds;
    internal IReadOnlyList<Rectangle> PlayerSpriteBounds => _scene.PlayerSpriteBounds;

    public void Close()
    {
        Sound.StopFamilyChaseMusic();
    }

    /// <summary>Brings the family on screen and starts the music.</summary>
    internal void StartBeforeFirstDraw()
    {
        if (_hasEntered) return;

        _hasEntered = true;
        _scene.Enter();

        Sound.StopRobotronSounds();
        Speech.Stop();
        Sound.PlayFamilyChaseMusic();
    }

    public void Draw(SpriteBatch spriteBatch, SpriteFont font)
    {
        _scene.Draw(spriteBatch, _textureSet.BlitterDraw);
    }

    public void Update(GameTime gameTime, GameStateManager gameStateManager)
    {
        if (!_hasEntered)
        {
            StartBeforeFirstDraw();
            return;
        }

        // Leaving the state closes it, which stops the music.
        if (_scene.Update())
            gameStateManager.TransitionTo(new PlayingState(_textureSet, _highScoreStore, _gameSession, _random));
    }

    private static IInterludePacer CreatePacer(TimeSpan? musicDuration, int flightDistance, int chaseDistance)
    {
        return musicDuration is { } duration && duration > TimeSpan.Zero
            ? new MusicPacer(duration, flightDistance, chaseDistance)
            : new FixedSpeedPacer();
    }
}
