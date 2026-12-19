using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Level;
using Robotron2084.Session;
using Robotron2084.Session.Models;
using Robotron2084.States.Models;
using Robotron2084.Tuning;

namespace Robotron2084.States.ScoreEntry;

/// <summary>
///     The end of a game: the arcade's own screen for it (notes §98.1). RRG23's
///     <c>PLEND</c> — the last life gone — clears a block at (60, 126), prints string
///     40 (<c>GOMP</c> = "GAME OVER") in the LARGE font in colour <c>$AA</c> at
///     <c>CURSAB $3E,$80</c> = (62, 128), holds it for <c>NAP 120</c> = 2.4 s and then
///     runs <c>ENDPRC</c>, the high-score processing — with no key wait.
///     So this state no longer waits for fire and no longer draws its own XNA-font
///     text: it holds the ROM's message and hands over to <see cref="ScoreEntryCeremony" />,
///     which offers every player's final score to the table in turn — through the CONG
///     initials screen when a score qualifies (notes §116) — and ends on the table itself,
///     with the entries just posted highlighted.
/// </summary>
public sealed class GameOverState : IGameState
{
    private readonly GameStateParams _gameStateParams;
    private readonly int _holdTicks = ArcadeClock.ToPortTicksRoundedUp(ScreenTuning.GameOverMessageArcadeFrames);
    private readonly IReadOnlyList<FinalScore> _scores;
    private int _elapsedTicks;

    /// <summary>Builds the screen for a finished game's scores.</summary>
    /// <param name="gameStateParams">What every screen needs, which the screens that follow use too.</param>
    /// <param name="scores">Every player's final score, highest first — the ROM's <c>EGSUB</c> runs once per player.</param>
    public GameOverState(GameStateParams gameStateParams, IReadOnlyList<FinalScore> scores)
    {
        _gameStateParams = gameStateParams;
        _scores = scores;
    }

    /// <summary>Builds the screen from a session that has just ended.</summary>
    /// <param name="gameStateParams">What every screen needs.</param>
    /// <param name="gameSession">The finished game, which supplies the final scores.</param>
    public static GameOverState CreateFromSession(GameStateParams gameStateParams, GameSession gameSession)
    {
        return new GameOverState(gameStateParams, gameSession.GetFinalScoresHighestFirst());
    }

    public void Draw(SpriteBatch spriteBatch, SpriteFont font)
    {
        // ROM string 40 (GOMP): "GAME OVER" in the LARGE font, colour $AA, at (62, 128).
        _gameStateParams.TextureSet.ArcadeText.DrawLargeFontText(
            spriteBatch,
            "GAME OVER",
            HudLayout.ToPortColumnX(HudLayout.GameOverMessageColumn),
            HudLayout.ToPortY(HudLayout.GameOverMessageRow),
            ScreenTuning.GameOverTextPaletteIndex);
    }

    public void Update(GameTime gameTime, GameStateManager gameStateManager)
    {
        if (++_elapsedTicks <
            _holdTicks)
            return; // NAP 120: the message holds for 2.4 s, and the ROM waits for nothing here

        // ENDPRC → ENDGAM → GOV: the scores are offered to the table in turn, and the table itself is
        // the end of the ceremony (notes §98).
        gameStateManager.TransitionTo(new ScoreEntryCeremony(_gameStateParams, _scores).NextScreen());
    }
}
