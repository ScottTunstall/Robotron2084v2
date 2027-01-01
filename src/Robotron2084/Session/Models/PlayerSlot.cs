using Robotron2084.Input;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;

namespace Robotron2084.Session.Models;

/// <summary>
///     Everything the game remembers about one player between waves: their score, their lives, their wave, and what was
///     left on their field when they died.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             Original source: <c>RRF.ASM</c> <c>PLDATA</c> (player 1's block) and
///             <c>ZP2SCR</c> (player 2's), chosen by <c>PLINDX</c>
///         </item>
///         <item>Disassembly: the player 1 block starting at <c>p1_score</c> ($BDE4) and the player 2 block starting at <c>p2_score</c> ($BE20)</item>
///     </list>
///     <para>
///         In a two-player game each player keeps their
///         own score, lives and wave while the other plays. When a life is lost the turn passes to the other
///         player, unless they have no lives left, and they carry on from their own wave (<c>RRG23.ASM</c>
///         <c>PLE1B</c>).
///     </para>
/// </remarks>
/// <param name="Number">1 or 2. It is printed after "PLAYER " when two people play.</param>
/// <param name="PlayerInputSource">
///     This player's controls. Each player has their own, so a second player need not share the first
///     player's.
/// </param>
/// <param name="LivesCounter">
///     The player's count of lives, kept for the whole game. Each field the player plays on changes it; none has a
///     count of its own.
/// </param>
/// <param name="Wave">The wave the player is on. Only they move it on.</param>
/// <param name="ScoreBoard">
///     The player's score, kept for the whole game. Each field the player plays on adds to it; none has a score of
///     its own.
/// </param>
public sealed record PlayerSlot(int Number, IPlayerInputSource PlayerInputSource, LivesCounter LivesCounter, int Wave, ScoreBoard ScoreBoard)
{
    /// <summary>How many family members the wave started with, on the player's first life in it.</summary>
    private int _familyCountThisWave;

    /// <summary>How many family members have been rescued on the fields the player has been on this wave, on every life.</summary>
    private int _rescuedCountThisWave;

    /// <summary>
    ///     How many robots that can be killed the wave started with, on the player's first life in it. It is null until that life is
    ///     over.
    /// </summary>
    private int? _robotsThatCanBeKilledAtStartOfWave;

    /// <summary>The wave the player is on. Only they move it on.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRF.ASM</c> <c>PWAV</c>.</item>
    ///         <item>Disassembly: <c>p1_wave</c> ($BDED) and <c>p2_wave</c> ($BE29).</item>
    ///     </list>
    /// </remarks>
    public int Wave { get; set; } = Wave;

    /// <summary>The player's score so far.</summary>
    public int Score => ScoreBoard.Score;

    /// <summary>The lives the player has, counting the one in play.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRF.ASM</c> <c>PLAS</c>.</item>
    ///         <item>Disassembly: <c>p1_men</c> ($BDEC) and <c>p2_men</c> ($BE28).</item>
    ///     </list>
    /// </remarks>
    public int Lives => LivesCounter.Lives;

    /// <summary>
    ///     True when the player is a chicken: in the last wave they cleared, they left a family member alive on the field,
    ///     not rescued, or they rescued none of the family at all. It is false before their first wave, and is set again each
    ///     time they clear a wave (<see cref="RecordWaveCleared" />).
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Port only: the arcade does not keep it.</item>
    ///         <item>
    ///             A player who rescued at least one family member, and left none alive, is not a chicken, even if a hulk or
    ///             a brain got the others. A wave with no family in it leaves the player not a chicken.
    ///         </item>
    ///     </list>
    /// </remarks>
    public bool IsChicken { get; private set; }

    /// <summary>
    ///     What was left on the player's field when they last died, to start their next life with. It is null when their
    ///     wave has not started or has just been cleared.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRF.ASM</c> <c>PENEMY</c>, the list that <c>PLSAV</c> keeps and
    ///             <c>PLRES</c> brings back.
    ///         </item>
    ///         <item>Disassembly: the unlabelled routine at $2B69, which copies the wave into the player's own snapshot (called from <c>POST_PLAYER_DEATH_WAVE_ADJUST</c> at $3163), and <c>LOAD_SETTINGS_AND_OBJECT_COUNTS_FOR_CURRENT_PLAYER_WAVE</c> ($2B0B), which brings it back.</item>
    ///     </list>
    /// </remarks>
    public WaveParams? SavedWaveParams { get; set; }

    /// <summary>How the player is doing in this game.</summary>
    /// <remarks>Port only: the arcade does not keep it.</remarks>
    public PlayerStatistics Statistics { get; } = new();

    /// <summary>
    ///     Records the family on a field that is over, because the player died or cleared the wave. A wave can take a player
    ///     several fields, one for each life, and <see cref="RecordWaveCleared" /> looks at them all together.
    /// </summary>
    /// <param name="familyCount">How many family members the field started with.</param>
    /// <param name="rescuedCount">How many of them were rescued on it.</param>
    public void RecordFamilyOnField(int familyCount, int rescuedCount)
    {
        // A later life starts with only the family still left, so the first life's field has the most.
        _familyCountThisWave = Math.Max(_familyCountThisWave, familyCount);
        _rescuedCountThisWave += rescuedCount;
    }

    /// <summary>
    ///     Records how many robots that can be killed there were at the start of a field that is over, because the player died. Only
    ///     the first life's field in a wave counts: a later life starts with what is left.
    /// </summary>
    /// <param name="robotsAtStartOfField">How many the field started with.</param>
    public void RecordRobotsOnField(int robotsAtStartOfField)
    {
        _robotsThatCanBeKilledAtStartOfWave ??= robotsAtStartOfField;
    }

    /// <summary>
    ///     Says whether at least half of the robots that can be killed are gone, out of those the wave started with on the player's
    ///     first life in it.
    /// </summary>
    /// <param name="robotsAtStartOfField">How many the field being played started with.</param>
    /// <param name="robotsLeft">How many are still to be killed.</param>
    public bool IsHalfTheWaveKilled(int robotsAtStartOfField, int robotsLeft)
    {
        var robotsAtStartOfWave = _robotsThatCanBeKilledAtStartOfWave ?? robotsAtStartOfField;
        return robotsLeft * 2 <= robotsAtStartOfWave;
    }

    /// <summary>
    ///     Says whether the wave had a family and none of it has been rescued so far, on this field or on an earlier life's. With no
    ///     one left alive to rescue, the player is then sure to be a chicken when the wave ends (<see cref="IsChicken" />).
    /// </summary>
    /// <param name="familyCount">How many family members the field being played started with.</param>
    /// <param name="rescuedCount">How many of them have been rescued on it so far.</param>
    public bool IsNoOneRescuedSoFar(int familyCount, int rescuedCount)
    {
        var hadFamily = _familyCountThisWave > 0 || familyCount > 0;
        return hadFamily && _rescuedCountThisWave + rescuedCount == 0;
    }

    /// <summary>
    ///     Records the end of a wave the player cleared: they are a chicken if they left a family member alive on the field,
    ///     or if the wave had a family and none of it was rescued. It also brings
    ///     <see cref="Statistics" /> up to date. Call <see cref="RecordFamilyOnField" /> first.
    /// </summary>
    /// <param name="isFamilyMemberLeftAlive">True when at least one family member was still alive on the field.</param>
    public void RecordWaveCleared(bool isFamilyMemberLeftAlive)
    {
        var hadFamily = _familyCountThisWave > 0;
        var isNoOneRescued = hadFamily && _rescuedCountThisWave == 0;
        IsChicken = isFamilyMemberLeftAlive || isNoOneRescued;
        if (IsChicken)
            Statistics.TimesChicken++;

        RecordFamilyRescues(hadFamily && _rescuedCountThisWave == _familyCountThisWave);
        ForgetWaveCounts();
    }

    /// <summary>
    ///     Records the end of a special wave, such as a bonus room (port only). Nobody is a chicken after one, however few they
    ///     rescued, and it neither adds to nor breaks the count of whole families rescued in a row.
    /// </summary>
    public void RecordSpecialWaveOver()
    {
        IsChicken = false;
        ForgetWaveCounts();
    }

    /// <summary>True while the player can still be given a turn.</summary>
    public bool HasLives()
    {
        return Lives > 0;
    }

    /// <summary>
    ///     The spare lives: the lives the player has besides the one in play. With three lives, the player sees two spare ones
    ///     during their first.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRG23.ASM</c>, the count that <c>MANDSV</c> draws.</item>
    ///         <item>Disassembly: <c>p1_men</c> and <c>p2_men</c>.</item>
    ///     </list>
    /// </remarks>
    public int GetSpareLives()
    {
        return Math.Max(0, Lives - 1);
    }

    /// <summary>How many spare-life icons are drawn on the screen: the smaller of the spare lives and the room there is for icons.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRG23.ASM</c> <c>MANDSV</c>, which stops at <c>#$07</c>.</item>
    ///         <item>Disassembly: <c>DRAW_LIVES_REMAINING</c> ($34E0), which stops at 7 (the <c>CMPA #$07</c> at $34F8).</item>
    ///     </list>
    /// </remarks>
    public int GetDisplayedSpareLives()
    {
        return Math.Min(GetSpareLives(), HudLayout.HudMaxSpareLives);
    }

    /// <summary>Counts the waves in which the whole family was rescued, in all and in a row.</summary>
    /// <param name="isWholeFamilyRescued">True when this wave was one of them.</param>
    private void RecordFamilyRescues(bool isWholeFamilyRescued)
    {
        if (!isWholeFamilyRescued)
        {
            Statistics.WholeFamilyRescuesInARow = 0;
            return;
        }

        Statistics.WholeFamilyRescues++;
        Statistics.WholeFamilyRescuesInARow++;
    }

    /// <summary>Forgets what was counted on the wave that has just ended, so the next one starts from nothing.</summary>
    private void ForgetWaveCounts()
    {
        _familyCountThisWave = 0;
        _rescuedCountThisWave = 0;
        _robotsThatCanBeKilledAtStartOfWave = null;
    }
}
