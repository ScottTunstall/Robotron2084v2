using System.Collections.Immutable;
using Robotron2084.Session.Models;

namespace Robotron2084.Persistence;

/// <summary>
///     The arcade's GAME ADJUSTMENT settings the port honours (notes §131) — the rows of the cabinet's
///     service-mode page that change how a game PLAYS.
///     The nine coin/pricing rows are deliberately absent (the port has no coin handling), as are the
///     rows that change only the attract presentation (FANCY ATTRACT MODE, AUTO CYCLE, the operator
///     message and the highest-score name). The rows that remain are:
///     <list type="bullet">
///         <item>
///             <b>EXTRA MAN EVERY</b> (ROM <c>extra_man_every</c> $CC00) — the score that earns a spare life,
///             one of the five stops the ROM's own list allows (<c>$71DB</c>: 0, 20, 25, 30, 50 thousand);
///         </item>
///         <item>
///             <b>TURNS PER PLAYER</b> (ROM <c>turns_per_player</c> $CC02) — the lives a player starts with
///             (ROM <c>NSHIP</c>, loaded into <c>PLAS</c> by <c>START1</c>);
///         </item>
///         <item>
///             <b>DIFFICULTY OF PLAY</b> (ROM <c>difficulty_of_play</c> $CC14) — 0-10, 5 "RECOMMENDED",
///             applied to the wave tables by <see cref="Waves.DifficultyTuning" />;
///         </item>
///         <item>
///             <b>ATTRACT MODE SOUND</b> — PORT-ONLY, with no arcade counterpart: the attract sequence
///             (the demo machine playing itself) keeps its sound or is silenced;
///         </item>
///         <item>
///             <b>TANK SHELL BUG</b>, <b>BRAINS CHASE MIKEY BUG</b> and <b>BOZO MODE</b> — PORT-ONLY switches for
///             three things the arcade always does. All three are on from the factory, which is the arcade as it shipped.
///         </item>
///         <item>
///             <b>MASTER VOLUME</b> — PORT-ONLY, from silent to full: how loud everything is. The other volumes are shares
///             of it;
///         </item>
///         <item>
///             <b>GAME EFFECTS VOLUME</b>, <b>BERZERK SPEECH VOLUME</b>, <b>GORF SPEECH VOLUME</b> and
///             <b>GENERAL SPEECH VOLUME</b> — PORT-ONLY, from silent to as loud as MASTER VOLUME.
///         </item>
///         <item>
///             <b>PLAYER PROG CHANCE</b> — PORT-ONLY: in a two-player simultaneous game, how likely it is that a brain
///             that touches a player turns them into a prog, from NEVER to ALWAYS (notes §158). NEVER from the factory.
///         </item>
///     </list>
///     It also keeps the game style chosen on the menu page (<see cref="GameStyle" />), and whether the NOT AI SLOP page has
///     had its one showing (<see cref="NeverShowNotAiSlopPageAgain" />). Neither is a GAME ADJUSTMENT row.
///     The ranges and the factory values are the ROM's (<c>GAME_ADJUSTMENT_SETTING_METADATA</c>, $6FD5;
///     the recommended stops are named in the option lists at $7041/$7079). The ROM packs each value into
///     two CMOS bytes as BCD digits; the port keeps plain integers and writes them beside the controls and
///     the high scores (<see cref="GameSettingsStore" />).
/// </summary>
public sealed class GameSettings
{
    /// <summary>
    ///     Factory BRAINS CHASE MIKEY BUG: on, as the arcade is. It is the starting value of
    ///     <see cref="BrainsChaseMikeyBugEnabled" />, and the value it is set back to when the settings are restored.
    /// </summary>
    public const bool FactoryBrainsChaseMikeyBugEnabled = true;

    /// <summary>The factory EXTRA MAN EVERY in points, as the game compares scores.</summary>
    public const int FactoryExtraLifeEveryPoints = FactoryExtraLifeEveryThousands * 1000;

    /// <summary>
    ///     Factory PLAYER PROG CHANCE: NEVER, so a brain's touch kills, as in the arcade. It is the starting value of <see cref="PlayerProgChance" />, and the value it
    ///     is set back to when the settings are restored.
    /// </summary>
    public const PlayerProgChance FactoryPlayerProgChance = PlayerProgChance.Never;

    /// <summary>
    ///     Factory TANK SHELL BUG: on, as the arcade is. It is the starting value of <see cref="TankShellBugEnabled" />,
    ///     and the value it is set back to when the settings are restored.
    /// </summary>
    public const bool FactoryTankShellBugEnabled = true;

    /// <summary>
    ///     The factory TURNS PER PLAYER: 3, the ROM's "RECOMMENDED" (and the arcade's own default). It is the starting
    ///     value of <see cref="TurnsPerPlayer" />, and the value it is set back to when the settings are restored.
    /// </summary>
    public const int FactoryTurnsPerPlayer = 3;

    /// <summary>
    ///     Factory BERZERK SPEECH VOLUME: as loud as it goes, so the speech is louder than the game's sounds. It is the
    ///     starting value of <see cref="BerzerkSpeechVolume" />, and the value it is set back to when the settings are
    ///     restored.
    /// </summary>
    public const int FactoryBerzerkSpeechVolume = MaxVolume;

    /// <summary>
    ///     Factory GAME EFFECTS VOLUME: low enough that the speech at its factory volume is louder. It is the starting value
    ///     of <see cref="EffectsVolume" />, and the value it is set back to when the settings are restored.
    /// </summary>
    /// <remarks>
    ///     Port only. Measured (the square root of the mean of the squared samples): at 3 the player's laser is about 0.1
    ///     loud, the Berzerk words about 0.18 and the GORF lines about 0.14 at <see cref="MaxVolume" />.
    /// </remarks>
    public const int FactoryEffectsVolume = 3;

    /// <summary>
    ///     Factory GENERAL SPEECH VOLUME: as loud as it goes. It is the starting value of <see cref="GeneralSpeechVolume" />,
    ///     and the value it is set back to when the settings are restored.
    /// </summary>
    public const int FactoryGeneralSpeechVolume = MaxVolume;

    /// <summary>
    ///     Factory GORF SPEECH VOLUME: the same as the Berzerk speech. It is the starting value of
    ///     <see cref="GorfSpeechVolume" />, and the value it is set back to when the settings are restored.
    /// </summary>
    public const int FactoryGorfSpeechVolume = FactoryBerzerkSpeechVolume;

    /// <summary>
    ///     Factory MASTER VOLUME: as loud as it goes, so the other volumes are what they say. It is the starting value of
    ///     <see cref="MasterVolume" />, and the value it is set back to when the settings are restored.
    /// </summary>
    public const int FactoryMasterVolume = MaxVolume;

    /// <summary>The loudest a volume setting can be.</summary>
    public const int MaxVolume = 10;

    /// <summary>The quietest a volume setting can be: silent.</summary>
    public const int MinimumVolume = 0;

    /// <summary>
    ///     DIFFICULTY OF PLAY's ceiling — "EXTRA CONSERVATIVE" (ROM metadata $7079: 10). It is the biggest value
    ///     <see cref="Difficulty" /> may have.
    /// </summary>
    public const int MaxDifficulty = 10;

    /// <summary>
    ///     TURNS PER PLAYER's ceiling (ROM metadata $704C: 20). It is the biggest value <see cref="TurnsPerPlayer" /> may
    ///     have.
    /// </summary>
    public const int MaxTurnsPerPlayer = 20;

    /// <summary>
    ///     DIFFICULTY OF PLAY's floor — "EXTRA LIBERAL" (ROM metadata $7079: 00). It is the smallest value
    ///     <see cref="Difficulty" /> may have.
    /// </summary>
    public const int MinimumDifficulty = 0;

    /// <summary>
    ///     TURNS PER PLAYER's floor (ROM metadata $704C: 01). It is the smallest value <see cref="TurnsPerPlayer" /> may
    ///     have.
    /// </summary>
    public const int MinTurnsPerPlayer = 1;

    /// <summary>The recommended difficulty: 5 — no wave-table adjustment at all (the ROM's "RECOMMENDED").</summary>
    public const int RecommendedDifficulty = 5;

    /// <summary>
    ///     Factory ATTRACT MODE SOUND: on (notes §140). The arcade has no such setting. It is on the SOUND SETTINGS page.
    ///     It is the starting value of <see cref="AttractModeSoundEnabled" />, and the value it is set back to when the
    ///     settings are restored.
    /// </summary>
    private const bool FactoryAttractModeSoundEnabled = true;

    /// <summary>
    ///     Factory BOZO MODE: on, as the arcade's second release is. It is the starting value of
    ///     <see cref="BozoModeEnabled" />, and the value it is set back to when the settings are restored.
    /// </summary>
    private const bool FactoryBozoModeEnabled = true;

    /// <summary>
    ///     Factory DIFFICULTY OF PLAY: 3, the ROM's "LIBERAL", from its table of factory settings (<c>$6F53</c>). The value
    ///     its GAME ADJUSTMENT page recommends is 5 (<see cref="RecommendedDifficulty" />). It is the starting value of
    ///     <see cref="Difficulty" />, and the value it is set back to when the settings are restored.
    /// </summary>
    private const int FactoryDifficulty = 3;

    /// <summary>
    ///     The factory EXTRA MAN EVERY: 25 (25000 points), the ROM's "RECOMMENDED" stop. It is the starting value of
    ///     <see cref="ExtraLifeEvery" />, and the value it is set back to when the settings are restored.
    /// </summary>
    private const int FactoryExtraLifeEveryThousands = 25;

    /// <summary>
    ///     Factory game style: <see cref="Session.Models.GameStyle.Classic" />, the arcade's game. It is the starting value of
    ///     <see cref="GameStyle" />. Restoring the factory settings leaves the game style alone, as it is not a GAME
    ///     ADJUSTMENT row.
    /// </summary>
    private const GameStyle FactoryGameStyle = GameStyle.Classic;

    /// <summary>The EXTRA MAN EVERY stops the ROM allows (its <c>$71DB</c> list), in thousands of points.</summary>
    private static readonly ImmutableArray<int> ExtraLifeEveryValues = [0, 20, 25, 30, 50];

    /// <summary>
    ///     Whether the attract sequence plays its sounds (port-only; the arcade has no such row). Off
    ///     silences the demo machine playing itself, while a real game still has sound.
    /// </summary>
    public bool AttractModeSoundEnabled { get; set; } = FactoryAttractModeSoundEnabled;

    /// <summary>How loud the Berzerk speech plays (port only), from <see cref="MinimumVolume" /> to <see cref="MaxVolume" />.</summary>
    public int BerzerkSpeechVolume { get; set; } = FactoryBerzerkSpeechVolume;

    /// <summary>
    ///     How loud the game's sound effects and music play (port only), from <see cref="MinimumVolume" /> to
    ///     <see cref="MaxVolume" />.
    /// </summary>
    public int EffectsVolume { get; set; } = FactoryEffectsVolume;

    /// <summary>
    ///     How loud the general speech, the game's own, plays (port only), from <see cref="MinimumVolume" /> to
    ///     <see cref="MaxVolume" />.
    /// </summary>
    public int GeneralSpeechVolume { get; set; } = FactoryGeneralSpeechVolume;

    /// <summary>How loud the GORF speech plays (port only), from <see cref="MinimumVolume" /> to <see cref="MaxVolume" />.</summary>
    public int GorfSpeechVolume { get; set; } = FactoryGorfSpeechVolume;

    /// <summary>
    ///     How loud everything plays (port only), from <see cref="MinimumVolume" /> to <see cref="MaxVolume" />. Each of the
    ///     other volumes is a share of it: at 7, the Berzerk speech is 70% as loud as this.
    /// </summary>
    public int MasterVolume { get; set; } = FactoryMasterVolume;

    /// <summary>
    ///     Whether the arcade's mercy for a player losing lives early is given (port-only switch; see
    ///     <see cref="Waves.BozoMode" />).
    /// </summary>
    public bool BozoModeEnabled { get; set; } = FactoryBozoModeEnabled;

    /// <summary>
    ///     Whether the arcade's "all the brains chase Mikey" bug is kept (port-only switch). On, every brain starts the
    ///     wave chasing the first Mikey. Off, each brain starts by chasing the family member nearest to it.
    /// </summary>
    /// <remarks>
    ///     Original source: <c>RRB10.ASM</c> <c>BRNSTV</c>, which calls <c>GETHTG</c> before the family is made (notes
    ///     §18.8).
    /// </remarks>
    public bool BrainsChaseMikeyBugEnabled { get; set; } = FactoryBrainsChaseMikeyBugEnabled;

    /// <summary>DIFFICULTY OF PLAY, 0-10 (5 is the ROM's "RECOMMENDED").</summary>
    public int Difficulty { get; set; } = FactoryDifficulty;

    /// <summary>
    ///     The score that earns a spare life, in thousands — 0 turns extra lives off. One of
    ///     <see cref="ExtraLifeEveryValues" />; 25 by default, the arcade's factory "RECOMMENDED".
    /// </summary>
    public int ExtraLifeEvery { get; set; } = FactoryExtraLifeEveryThousands;

    /// <summary>
    ///     How likely it is that a brain touching a player in a two-player simultaneous game takes them to turn into a prog,
    ///     instead of killing them (port only, notes §158). NEVER keeps the arcade's kill.
    /// </summary>
    public PlayerProgChance PlayerProgChance { get; set; } = FactoryPlayerProgChance;

    /// <summary>Which game is played: the arcade's, or the one with the author's changes (port only).</summary>
    public GameStyle GameStyle { get; set; } = FactoryGameStyle;

    /// <summary>Whether the program starts without the NOT AI SLOP page, because it has been shown already (port only).</summary>
    /// <remarks>Restoring the factory settings leaves it alone, as it is not a GAME ADJUSTMENT row.</remarks>
    public bool NeverShowNotAiSlopPageAgain { get; set; }

    /// <summary>
    ///     Whether the arcade's tank shell bug is kept (port-only switch). On, a shell that fizzles out is never taken
    ///     off the wave's shell count, so the tanks stop firing once the count is used up. Off, only the shells on
    ///     the field count.
    /// </summary>
    /// <remarks>Original source: <c>RRTK4.ASM</c> <c>SHELL</c>, which has no <c>DEC SHLCNT</c>.</remarks>
    public bool TankShellBugEnabled { get; set; } = FactoryTankShellBugEnabled;

    /// <summary>How many lives a player starts with (ROM <c>NSHIP</c>/<c>PLAS</c>), 1-20.</summary>
    public int TurnsPerPlayer { get; set; } = FactoryTurnsPerPlayer;

    /// <summary>A fresh cabinet's settings.</summary>
    public static GameSettings CreateFactoryDefaults()
    {
        return new GameSettings();
    }

    /// <summary>True for one of the five EXTRA MAN EVERY stops (ROM <c>$71DB</c>).</summary>
    public static bool IsExtraLifeEveryValue(int value)
    {
        return ExtraLifeEveryValues.Contains(value);
    }

    /// <summary>Turns ATTRACT MODE SOUND on (right) or off (left).</summary>
    public void BumpAttractModeSound(int direction)
    {
        AttractModeSoundEnabled = direction > 0;
    }

    /// <summary>Moves BERZERK SPEECH VOLUME one step, clamped to its range.</summary>
    public void BumpBerzerkSpeechVolume(int direction)
    {
        BerzerkSpeechVolume = GetSteppedVolume(BerzerkSpeechVolume, direction);
    }

    /// <summary>Turns BOZO MODE on (right) or off (left).</summary>
    public void BumpBozoModeEnabled(int direction)
    {
        BozoModeEnabled = direction > 0;
    }

    /// <summary>Turns BRAINS CHASE MIKEY BUG on (right) or off (left).</summary>
    public void BumpBrainsChaseMikeyBug(int direction)
    {
        BrainsChaseMikeyBugEnabled = direction > 0;
    }

    /// <summary>Moves DIFFICULTY OF PLAY one step, clamped to the ROM's 0-10 range.</summary>
    public void BumpDifficulty(int direction)
    {
        Difficulty = Math.Clamp(Difficulty + direction, MinimumDifficulty, MaxDifficulty);
    }

    /// <summary>Moves GAME EFFECTS VOLUME one step, clamped to its range.</summary>
    public void BumpEffectsVolume(int direction)
    {
        EffectsVolume = GetSteppedVolume(EffectsVolume, direction);
    }

    /// <summary>
    ///     Moves EXTRA MAN EVERY up (<paramref name="direction" /> 1) or down (-1) one stop of the ROM's
    ///     five-stop progression (0 → 20000 → 25000 → 30000 → 50000), stopping at the ends.
    /// </summary>
    public void BumpExtraLifeEvery(int direction)
    {
        var index = ExtraLifeEveryValues.IndexOf(ExtraLifeEvery);
        if (index < 0)
            index = ExtraLifeEveryValues.IndexOf(FactoryExtraLifeEveryThousands);

        ExtraLifeEvery = ExtraLifeEveryValues[Math.Clamp(index + direction, 0, ExtraLifeEveryValues.Length - 1)];
    }

    /// <summary>Moves GENERAL SPEECH VOLUME one step, clamped to its range.</summary>
    public void BumpGeneralSpeechVolume(int direction)
    {
        GeneralSpeechVolume = GetSteppedVolume(GeneralSpeechVolume, direction);
    }

    /// <summary>Moves GORF SPEECH VOLUME one step, clamped to its range.</summary>
    public void BumpGorfSpeechVolume(int direction)
    {
        GorfSpeechVolume = GetSteppedVolume(GorfSpeechVolume, direction);
    }

    /// <summary>Moves MASTER VOLUME one stop, from silent to full.</summary>
    public void BumpMasterVolume(int direction)
    {
        MasterVolume = GetSteppedVolume(MasterVolume, direction);
    }

    /// <summary>Moves PLAYER PROG CHANCE one stop, from NEVER up to ALWAYS, stopping at the ends.</summary>
    public void BumpPlayerProgChance(int direction)
    {
        PlayerProgChance = (PlayerProgChance)Math.Clamp((int)PlayerProgChance + direction,
            (int)PlayerProgChance.Never, (int)PlayerProgChance.Always);
    }

    /// <summary>Turns TANK SHELL BUG on (right) or off (left).</summary>
    public void BumpTankShellBug(int direction)
    {
        TankShellBugEnabled = direction > 0;
    }

    /// <summary>Moves TURNS PER PLAYER one step, clamped to the ROM's 1-20 range.</summary>
    public void BumpTurnsPerPlayer(int direction)
    {
        TurnsPerPlayer = Math.Clamp(TurnsPerPlayer + direction, MinTurnsPerPlayer, MaxTurnsPerPlayer);
    }

    /// <summary>How loud the Berzerk speech is set to play, from 0 to 1: BERZERK SPEECH VOLUME's share of MASTER VOLUME.</summary>
    public float GetBerzerkSpeechVolumeShare()
    {
        return GetVolumeShare(BerzerkSpeechVolume);
    }

    /// <summary>How loud the sound effects and music are set to play, from 0 to 1: GAME EFFECTS VOLUME's share of MASTER VOLUME.</summary>
    public float GetEffectsVolumeShare()
    {
        return GetVolumeShare(EffectsVolume);
    }

    /// <summary>How loud the general speech is set to play, from 0 to 1: GENERAL SPEECH VOLUME's share of MASTER VOLUME.</summary>
    public float GetGeneralSpeechVolumeShare()
    {
        return GetVolumeShare(GeneralSpeechVolume);
    }

    /// <summary>How loud the GORF speech is set to play, from 0 to 1: GORF SPEECH VOLUME's share of MASTER VOLUME.</summary>
    public float GetGorfSpeechVolumeShare()
    {
        return GetVolumeShare(GorfSpeechVolume);
    }

    /// <summary>The EXTRA MAN EVERY score in points, as the game compares scores (<c>0</c> = never).</summary>
    public int GetExtraLifeEveryPoints()
    {
        return ExtraLifeEvery * 1000;
    }

    /// <summary>
    ///     Whether the attract sequence should be silent (notes §131): true while an attract screen is
    ///     showing and ATTRACT MODE SOUND is off. The shell hands this to <c>Sound.AttractMuted</c>.
    /// </summary>
    /// <param name="isAttractVisible">True while an attract screen is on screen.</param>
    public bool IsAttractSilent(bool isAttractVisible)
    {
        return isAttractVisible && !AttractModeSoundEnabled;
    }

    /// <summary>Restores every GAME ADJUSTMENT setting to its factory value.</summary>
    public void ResetToFactory()
    {
        ExtraLifeEvery = FactoryExtraLifeEveryThousands;
        TurnsPerPlayer = FactoryTurnsPerPlayer;
        Difficulty = FactoryDifficulty;
        AttractModeSoundEnabled = FactoryAttractModeSoundEnabled;
        TankShellBugEnabled = FactoryTankShellBugEnabled;
        BrainsChaseMikeyBugEnabled = FactoryBrainsChaseMikeyBugEnabled;
        BozoModeEnabled = FactoryBozoModeEnabled;
        MasterVolume = FactoryMasterVolume;
        EffectsVolume = FactoryEffectsVolume;
        BerzerkSpeechVolume = FactoryBerzerkSpeechVolume;
        GorfSpeechVolume = FactoryGorfSpeechVolume;
        GeneralSpeechVolume = FactoryGeneralSpeechVolume;
        PlayerProgChance = FactoryPlayerProgChance;
    }

    /// <summary>Switches the game style from CLASSIC to EXTENDED, or back.</summary>
    public void ToggleGameStyle()
    {
        var isClassic = GameStyle == GameStyle.Classic;
        GameStyle = isClassic ? GameStyle.Extended : GameStyle.Classic;
    }

    /// <summary>Moves a volume one stop in a direction, stopping at the quietest and the loudest.</summary>
    private static int GetSteppedVolume(int volume, int direction)
    {
        return Math.Clamp(volume + direction, MinimumVolume, MaxVolume);
    }

    /// <summary>Gets how loud something is set to play, from 0 to 1: its own volume's share of <see cref="MasterVolume" />.</summary>
    /// <param name="volume">The thing's own volume setting.</param>
    private float GetVolumeShare(int volume)
    {
        // Multiplied as whole numbers first, so that a volume of 10 under a master volume of 10 is exactly 1.
        return (float)(MasterVolume * volume) / (MaxVolume * MaxVolume);
    }
}
