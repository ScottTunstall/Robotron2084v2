using Robotron2084.Persistence;
using Robotron2084.Persistence.Models;
using Robotron2084.Session.Models;
using Robotron2084.States.Attract;
using Robotron2084.States.Attract.Models;
using Robotron2084.States.Models;

namespace Robotron2084.States.ScoreEntry;

/// <summary>
///     The end-game score ceremony (notes §98/§116) — ROM RRTESTC's <c>ENDGAM</c>: every player's final
///     score is offered to the high score table in turn. A score that qualifies gets the CONG initials
///     screen and is written into the table under the initials its player typed (the arcade's CMOS
///     write); the next score follows, and when none is left the table itself comes up with the session's
///     scores highlighted. A score that no longer qualifies by the time its turn comes is passed over,
///     which is the ROM's own re-check (<c>GET333</c>).
///     Port only: the scores go into the table of the game style the game was played in (<see cref="HighScorePages" />),
///     and that table alone is shown before the title page. When the game put a score into the table, the page celebrates
///     it (<see cref="HighScorePageParams.CreateCelebrationBackground" />).
/// </summary>
public sealed class ScoreEntryCeremony
{
    private readonly GameStateParams _gameStateParams;
    private readonly HighScorePageParams _highScorePageParams;
    private readonly HighScoreStore _highScoreStore;
    private readonly HighScoreTable _highScoreTable;
    private readonly Queue<FinalScore> _pendingScores;
    private readonly int[] _sessionScores;
    private bool _hasEnteredScore;

    /// <summary>Builds the ceremony for a finished game, loading the table the scores are offered to.</summary>
    /// <param name="gameStateParams">
    ///     The attract screens' bundle: sprites, the high score tables, the controls, player 1's input and the game
    ///     settings, whose game style picks the table.
    /// </param>
    /// <param name="scoresHighestFirst">The game's final scores with their player numbers.</param>
    public ScoreEntryCeremony(GameStateParams gameStateParams, IReadOnlyList<FinalScore> scoresHighestFirst)
    {
        _gameStateParams = gameStateParams;
        _highScorePageParams = gameStateParams.HighScorePages.Get(gameStateParams.GameSettings.GameStyle);
        _highScoreStore = _highScorePageParams.HighScoreStore;
        _highScoreTable = _highScoreStore.Load();
        _pendingScores = new Queue<FinalScore>(scoresHighestFirst);
        _sessionScores = [.. scoresHighestFirst.Select(score => score.Score)];
    }

    /// <summary>Whether a finished score beats the table's top entry as the table stands now (ROM `GODCHK`).</summary>
    /// <param name="score">The score about to be entered.</param>
    public bool BeatsTopScore(FinalScore score)
    {
        return _highScoreTable.BeatsTopScore(score.Score);
    }

    /// <summary>
    ///     The next screen: the next score's initials screen while one still qualifies, otherwise the high score table, which
    ///     hands on to the title page.
    /// </summary>
    public IGameState NextScreen()
    {
        while (_pendingScores.Count > 0)
        {
            var score = _pendingScores.Dequeue();
            if (_highScoreTable.Qualifies(score.Score))
                return new InitialsEntryState(_gameStateParams, this, score);
        }

        return new HighScoreTableState(_gameStateParams, _highScorePageParams, () => new TitleScreenState(_gameStateParams), _sessionScores,
            _highScoreTable, _hasEnteredScore);
    }

    /// <summary>
    ///     Writes one finished score into the table under the initials its player typed and saves it (ROM `EGSUB`'s
    ///     insertion and CMOS write).
    /// </summary>
    /// <param name="score">The score the initials screen has just collected a name for.</param>
    /// <param name="initials">The initials the player entered.</param>
    /// <returns>What the table did with the score, which decides whether the ONLY5P page follows.</returns>
    public SubmitResult Submit(FinalScore score, string initials)
    {
        var result = _highScoreTable.Submit(score.Score, initials);
        _highScoreStore.Save(_highScoreTable);
        _hasEnteredScore = true;
        return result;
    }
}
