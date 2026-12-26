using Robotron2084.Persistence.Models;

namespace Robotron2084.Persistence;

/// <summary>
///     The arcade's high score table (notes §98): the operator's "GOD" entry, the
///     ALL-TIME list (ROM <c>CMSCOR</c> — the 36 rows the screen shows, 12 per
///     column × 3 columns) and the "TODAY'S" list (ROM <c>TODAYS</c> — the 10 rows
///     the screen shows, 5 per column × 2 columns).
///     Both lists are seeded with the ROM's OWN factory tables, so the table is
///     never empty and no operator input is needed. The ALL-TIME list persists
///     (the arcade's battery-backed CMOS); TODAY'S is reloaded from the factory
///     table at every power-up — that is exactly what <c>CKHS</c> does
///     (`LDX #TODTAB / LDY #TODAYS / CMSMVV`).
///     Scores are offered by <see cref="Submit" /> with the initials their player typed on the CONG
///     screen (notes §116), which follows <c>EGSUB</c>: <c>GODCHK</c> (beat the top → the new top, the
///     old one drops into the all-time list) → else <c>TODCHK</c> AND <c>ALLCHK</c> (each list takes the
///     score when it beats that list's lowest entry). The all-time list additionally limits how many
///     entries may share one set of initials (<c>SETBOT</c>).
/// </summary>
public sealed class HighScoreTable
{
    /// <summary>
    ///     ROM `CMSCOR`: the screen shows 36 (12 per column × 3 columns). It is how many entries <see cref="_allTime" />
    ///     is filled to.
    /// </summary>
    public const int AllTimeCapacity = 36;

    /// <summary>ROM: three initials per entry (`NULSCR` is three spaces).</summary>
    public const int InitialsLength = 3;

    /// <summary>
    ///     ROM `SETBOT`'s maximum: the all-time list keeps at most this many entries sharing one set of
    ///     initials, and a score that beats the lowest of a full set replaces it (`ONLY5P` explains the
    ///     replacement). TODAY's list has no such maximum — it keeps the day's ten best.
    /// </summary>
    public const int MaxAllTimeInitials = 5;

    /// <summary>The biggest score an entry can hold: the port keeps a score in eight digits (notes §139).</summary>
    public const int MaxScore = 99_999_999;

    /// <summary>ROM `LDA #23` — the operator's GOD name's length (`GODSCR`).</summary>
    public const int TopNameLength = 23;

    /// <summary>ROM `SETBOT`'s `LDA #4` — the maximum when the initials are the top entry's own.</summary>
    private const int MaxAllTimeTopInitials = 4;

    /// <summary>
    ///     ROM `TODAYS`: the screen shows 10 (5 per column × 2 columns). It is how many entries <see cref="_today" /> is
    ///     filled to.
    /// </summary>
    private const int TodayCapacity = 10;

    private readonly List<HighScoreEntry> _allTime;
    private readonly List<HighScoreEntry> _today;

    private HighScoreTable(TopScoreEntry topScoreEntry, IEnumerable<HighScoreEntry> enteredToday,
        IEnumerable<HighScoreEntry> allTime)
    {
        TopScoreEntry = topScoreEntry;
        // Both lists are the ROM's FULL tables: an unused row holds NULSCR (three
        // spaces and 0) rather than being absent, which is what the screen draws and
        // what "does this score qualify?" is measured against.
        _today = [.. enteredToday];
        _allTime = [.. allTime];
        Fill(_today, TodayCapacity);
        Fill(_allTime, AllTimeCapacity);
    }

    /// <summary>
    ///     ROM `TODTAB` — today's list at power-up. Read out of the ROM byte for byte:
    ///     DRJ 52127, LED 50218, EPJ 41255, JER 41250, KID 31920, MLG 31919, SSR 26645,
    ///     UNA 26635, JRS 25250, CJM 24110.
    /// </summary>
    public static IReadOnlyList<HighScoreEntry> FactoryToday { get; } =
    [
        new("DRJ", 52127),
        new("LED", 50218),
        new("EPJ", 41255),
        new("JER", 41250),
        new("KID", 31920),
        new("MLG", 31919),
        new("SSR", 26645),
        new("UNA", 26635),
        new("JRS", 25250),
        new("CJM", 24110)
    ];

    /// <summary>ROM `DEFHSR`/`DEFGOD` — the factory "GOD" score: "WILLY ELKTRIX", 151782.</summary>
    public static TopScoreEntry FactoryTopScoreEntry { get; } = new("WILLY ELKTRIX", 151782);

    /// <summary>ROM `CMSCOR` — the small-font list, ranks 2-37 (rank 1 is <see cref="TopScoreEntry" />).</summary>
    public IReadOnlyList<HighScoreEntry> AllTime => _allTime;

    /// <summary>ROM `TODAYS` — the large-font list, ranks 1-10.</summary>
    public IReadOnlyList<HighScoreEntry> Today => _today;

    /// <summary>The operator's top entry (shown on its own line, in its own colours).</summary>
    public TopScoreEntry TopScoreEntry { get; private set; }

    /// <summary>
    ///     ROM `DEFHSR` + `DEFSC2` — the factory all-time list, highest first (the
    ///     operator's GOD score is the rank-1 entry, so the list starts at rank 2).
    /// </summary>
    private static IReadOnlyList<HighScoreEntry> FactoryAllTime { get; } =
    [
        new("VID", 122145),
        new("KID", 122135),
        new("DON", 18280),
        new("VIV", 18280),
        new("GWW", 18105),
        new("CRB", 18055),
        new("MDR", 17565),
        new("BAC", 17256),
        new("W R", 17070),
        new("MPT", 16060),
        new("SUE", 15520),
        new("MOM", 14480),
        new("DAD", 14479),
        new("SFD", 14478),
        new("AKD", 14477),
        new("CWK", 13330),
        new("TMH", 13270),
        new("EJS", 13120),
        new("RAY", 13065),
        new("GAY", 12965),
        new("RKM", 12855),
        new("CNS", 12755)
    ];

    /// <summary>
    ///     Builds a table from what the store had: TODAY'S always comes from the
    ///     factory table (the ROM reloads it at power-up), the all-time list and the
    ///     top entry come from the saved data when there is any. A missing top entry is the factory one given, or the
    ///     arcade's (<see cref="FactoryTopScoreEntry" />) when none is given.
    /// </summary>
    /// <remarks>
    ///     The saved file can be edited by hand, so what it holds is made fit to use: an entry that is missing is left out,
    ///     initials are made three characters, a score is kept from 0 to <see cref="MaxScore" />, the top name is cut to
    ///     <see cref="TopNameLength" /> characters, and the all-time list is put in order, highest first.
    /// </remarks>
    /// <param name="topScoreEntry">The saved top entry, or null when there is none.</param>
    /// <param name="allTime">The saved all-time list, or null when there is none.</param>
    /// <param name="factoryTopScoreEntry">The top entry to use when none was saved; null for the arcade's.</param>
    public static HighScoreTable CreateFromSaved(TopScoreEntry? topScoreEntry, IReadOnlyList<HighScoreEntry>? allTime,
        TopScoreEntry? factoryTopScoreEntry = null)
    {
        var usableTopScoreEntry = topScoreEntry is null ? factoryTopScoreEntry ?? FactoryTopScoreEntry : MakeUsable(topScoreEntry);
        var usableAllTime = allTime?.Where(entry => entry is not null).Select(MakeUsable).OrderByDescending(entry => entry.Score).ToList();
        return new HighScoreTable(usableTopScoreEntry, FactoryToday, PadToCapacity(usableAllTime, AllTimeCapacity, FactoryAllTime));
    }

    /// <summary>The ROM's factory table: today's list, the all-time list and the top entry.</summary>
    public static HighScoreTable CreateWithFactoryScores()
    {
        return CreateWithFactoryScores(FactoryTopScoreEntry);
    }

    /// <summary>The ROM's factory today's and all-time lists, under a factory top entry of the caller's own.</summary>
    /// <param name="factoryTopScoreEntry">The top entry the table starts with.</param>
    /// <exception cref="ArgumentNullException"><paramref name="factoryTopScoreEntry" /> is null.</exception>
    public static HighScoreTable CreateWithFactoryScores(TopScoreEntry factoryTopScoreEntry)
    {
        ArgumentNullException.ThrowIfNull(factoryTopScoreEntry);

        return new HighScoreTable(MakeUsable(factoryTopScoreEntry), FactoryToday, FactoryAllTime);
    }

    /// <summary>Whether a finished score beats the top entry, so that it would take its place (ROM `GODCHK`).</summary>
    public bool BeatsTopScore(int score)
    {
        return score > TopScoreEntry.Score;
    }

    /// <summary>Whether a finished score earns an initials screen at all (ROM `EGSUB1`: `TODCHK`, then `ALLCHK`).</summary>
    public bool Qualifies(int score)
    {
        return QualifiesForToday(score) || QualifiesForAllTime(score);
    }

    /// <summary>Whether a finished score beats the top entry or any all-time entry (ROM `GODCHK` and `ALLCHK`).</summary>
    public bool QualifiesForAllTime(int score)
    {
        return BeatsTopScore(score) || Beats(_allTime, score);
    }

    /// <summary>Whether a finished score beats any of TODAY's ten entries (ROM `TODCHK`).</summary>
    public bool QualifiesForToday(int score)
    {
        return Beats(_today, score);
    }

    /// <summary>
    ///     Offers a finished score under the initials its player entered (ROM `EGSUB`). A score that
    ///     beats the top becomes the new top, the old top dropping into the all-time list's rank 1, and
    ///     is then offered to TODAY's list as well; any other score is offered to BOTH lists, and each
    ///     takes it when it beats that list's lowest entry.
    /// </summary>
    /// <param name="score">The score to offer.</param>
    /// <param name="initials">
    ///     The name to enter it under — <see cref="InitialsLength" /> characters, as the CONG screen's
    ///     entry produces. Longer initials are cut to that length and shorter ones padded with spaces, as
    ///     the entries read from the saved file are.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="initials" /> is null.</exception>
    public SubmitResult Submit(int score, string initials)
    {
        ArgumentNullException.ThrowIfNull(initials);

        initials = GetInitialsOf(initials);
        score = Math.Min(score, MaxScore);
        if (BeatsTopScore(score))
        {
            TakeTopEntry(score, initials);
            var topEnteredToday = Insert(_today, new HighScoreEntry(initials, score), TodayCapacity);
            return new SubmitResult(
                true,
                topEnteredToday,
                false,
                EnforceMaxAllTimeInitials(initials));
        }

        var maxInitials = MaxAllTimeInitials;
        if (TopCarriesInitials(initials))
            maxInitials = MaxAllTimeTopInitials;

        var enteredToday = Insert(_today, new HighScoreEntry(initials, score), TodayCapacity);
        var (enteredAllTime, reachedMaximum) = InsertAllTime(score, initials, maxInitials);
        return new SubmitResult(
            false,
            enteredToday,
            enteredAllTime,
            reachedMaximum);
    }

    /// <summary>Whether a score beats a full list's lowest entry — the ROM's `TODCK1`/`ALCK1` walk to the bottom.</summary>
    private static bool Beats(List<HighScoreEntry> list, int score)
    {
        return score > list[^1].Score;
    }

    /// <summary>How many of a list's entries carry these initials.</summary>
    private static int CountInitials(List<HighScoreEntry> list, string initials)
    {
        var count = 0;
        foreach (var highScoreEntry in list)
            if (highScoreEntry.Initials == initials)
                count++;

        return count;
    }

    /// <summary>Pads a list out to the ROM's full table with its blank entry (`NULSCR`).</summary>
    private static void Fill(List<HighScoreEntry> list, int capacity)
    {
        while (list.Count < capacity)
            list.Add(HighScoreEntry.BlankHighScoreEntry);

        if (list.Count > capacity)
            list.RemoveRange(capacity, list.Count - capacity);
    }

    /// <summary>The index of the list's lowest-scoring entry carrying these initials — the fifth `SETBOT` finds.</summary>
    private static int FindLowestInitialsIndex(List<HighScoreEntry> list, string initials)
    {
        return list.FindLastIndex(highScoreEntry => highScoreEntry.Initials == initials);
    }

    /// <summary>Makes an entry read from the saved file fit to use: its initials three characters and its score from 0 to <see cref="MaxScore" />.</summary>
    /// <param name="entry">The entry as it was saved.</param>
    private static HighScoreEntry MakeUsable(HighScoreEntry entry)
    {
        return new HighScoreEntry(GetInitialsOf(entry.Initials ?? string.Empty), Math.Clamp(entry.Score, 0, MaxScore));
    }

    /// <summary>Makes the top entry read from the saved file fit to use: its name at most <see cref="TopNameLength" /> characters and its score from 0 to <see cref="MaxScore" />.</summary>
    /// <param name="entry">The entry as it was saved.</param>
    private static TopScoreEntry MakeUsable(TopScoreEntry entry)
    {
        var name = entry.Name ?? string.Empty;
        return new TopScoreEntry(name.Length > TopNameLength ? name[..TopNameLength] : name, Math.Clamp(entry.Score, 0, MaxScore));
    }

    /// <summary>The three initials a name starts with (the ROM's `GODINT`, three CMOS characters).</summary>
    private static string GetInitialsOf(string name)
    {
        if (name.Length >= InitialsLength)
            return name[..InitialsLength];

        return name.PadRight(InitialsLength);
    }

    /// <summary>
    ///     Inserts in descending order when the score beats the list's lowest entry
    ///     (or the list has room), then truncates — the ROM's "bubble down, drop the
    ///     bottom" rule (`BUBDN` + `SCTRNS`).
    /// </summary>
    private static bool Insert(List<HighScoreEntry> list, HighScoreEntry highScoreEntry, int capacity)
    {
        Fill(list, capacity);
        if (list.Count >= capacity && highScoreEntry.Score <= list[^1].Score)
            return false;

        var insertIndex = list.FindIndex(e => highScoreEntry.Score > e.Score);
        var isLowestScore = insertIndex < 0;
        if (isLowestScore)
            insertIndex = list.Count;

        list.Insert(insertIndex, highScoreEntry);
        if (list.Count > capacity)
            list.RemoveAt(list.Count - 1);

        return true;
    }

    private static List<HighScoreEntry> PadToCapacity(IReadOnlyList<HighScoreEntry>? entries, int capacity,
        IReadOnlyList<HighScoreEntry> fallback)
    {
        List<HighScoreEntry> source = [.. fallback];
        if (entries is { Count: > 0 })
            source = [.. entries];

        Fill(source, capacity);
        return source;
    }

    /// <summary>
    ///     ROM `GETHM3`'s top-entry branch (`LDA #5 / BSR SETBZZ`): the initials a score has just put on
    ///     the top entry are limited in the list beneath it, and the fifth match is removed.
    /// </summary>
    private bool EnforceMaxAllTimeInitials(string initials)
    {
        if (CountInitials(_allTime, initials) < MaxAllTimeInitials)
            return false;

        _allTime.RemoveAt(FindLowestInitialsIndex(_allTime, initials));
        Fill(_allTime, AllTimeCapacity);
        return true;
    }

    /// <summary>
    ///     ROM `ALLCHK` → `SETBOT` → `SCTRNS`: inserts when the score beats the list's lowest entry,
    ///     having first applied the per-initials maximum — a full set of initials can only be beaten from
    ///     inside, by outscoring the lowest of them, which is the entry the score replaces.
    /// </summary>
    private (bool Entered, bool Maximum) InsertAllTime(int score, string initials, int maxInitials)
    {
        if (!Beats(_allTime, score))
            return (false, false);

        var isAtMaxInitials = CountInitials(_allTime, initials) >= maxInitials;
        if (isAtMaxInitials)
        {
            var lowest = FindLowestInitialsIndex(_allTime, initials);
            if (score <= _allTime[lowest].Score)
                return (false, true);

            _allTime.RemoveAt(lowest);
        }

        return (Insert(_allTime, new HighScoreEntry(initials, score), AllTimeCapacity), isAtMaxInitials);
    }

    /// <summary>
    ///     ROM `GODCHK`: the old top's initials and score move into the all-time list's rank 1 (the list's
    ///     last entry drops off) and the new score takes the top under the initials just entered.
    /// </summary>
    private void TakeTopEntry(int score, string initials)
    {
        _allTime.Insert(0, new HighScoreEntry(GetInitialsOf(TopScoreEntry.Name), TopScoreEntry.Score));
        Fill(_allTime, AllTimeCapacity);
        TopScoreEntry = new TopScoreEntry(initials, score);
    }

    /// <summary>ROM `SETBOT`'s first test: whether the entered initials are the top entry's own.</summary>
    private bool TopCarriesInitials(string initials)
    {
        return GetInitialsOf(TopScoreEntry.Name) == initials;
    }
}
