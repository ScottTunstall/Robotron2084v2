using Robotron2084.Persistence;
using Robotron2084.Session.Models;
using Robotron2084.States.Menus.Models;

namespace Robotron2084.States.Menus;

/// <summary>
///     The logic of one settings page, with no MonoGame in it (notes §131) — the same split the DEFINITIONS page uses
///     (<see cref="DefineInputsMenu" />): the state draws and reads hardware, this decides what a keypress MEANS.
///     There are three pages (<see cref="SettingsPage" />):
///     <list type="bullet">
///         <item>
///             GAME ADJUSTMENT — the links to the two sub pages and the arcade's two action rows;
///         </item>
///         <item>
///             GAME SETTINGS — the arcade's own gameplay rows, in the arcade's order (its coin/pricing rows are not
///             built), then the port's BOZO MODE, BRAINS CHASE MIKEY BUG and TANK SHELL BUG, each switching one of the
///             arcade's own behaviours on or off, then the port's PLAYER PROG CHANCE;
///         </item>
///         <item>
///             SOUND SETTINGS — port only: the master volume, and the volumes of the game's effects, the Berzerk speech and the GORF speech, and
///             ATTRACT MODE SOUND.
///         </item>
///     </list>
///     Up/Down move the cursor round the rows and Enter edits the highlighted one: it switches an ON/OFF row over, moves
///     a number on to its next value (going round to the first after the last) and opens a sub page. Left/Right step a
///     row's value down or up; they are the only way to change a volume. On a volume, Enter asks for it to be heard. The two action rows take the arcade's own two
///     steps: Left/Right set them to NO or YES, then Enter performs them while they read YES
///     (<c>YES ADVANCE TO ACTIVATE</c>).
///     The descriptive words beside each value are the ROM's own option lists (the metadata at $6FD5 and the strings it
///     points at): "RECOMMENDED" is the stop the arcade's factory settings use.
/// </summary>
public sealed class SettingsMenu
{
    private static readonly SettingsRow[] GameAdjustmentRows =
    [
        SettingsRow.GameSettingsPage, SettingsRow.SoundSettingsPage, SettingsRow.RestoreFactory,
        SettingsRow.HighScoreReset
    ];

    private static readonly SettingsRow[] GameSettingsRows =
    [
        SettingsRow.ExtraLife, SettingsRow.Turns, SettingsRow.Difficulty, SettingsRow.BozoMode,
        SettingsRow.BrainsChaseMikeyBug, SettingsRow.TankShellBug, SettingsRow.PlayerProgChance
    ];

    private static readonly SettingsRow[] SoundSettingsRows =
    [
        SettingsRow.MasterVolume, SettingsRow.EffectsVolume, SettingsRow.BerzerkSpeechVolume,
        SettingsRow.GorfSpeechVolume, SettingsRow.GeneralSpeechVolume, SettingsRow.AttractSound
    ];

    /// <summary>The action rows that read YES.</summary>
    private readonly HashSet<SettingsRow> _armedRows = [];

    /// <summary>The rows of the page, top to bottom.</summary>
    private readonly SettingsRow[] _rows;

    /// <summary>Makes a page's menu with the cursor on its first row.</summary>
    /// <param name="page">The page.</param>
    public SettingsMenu(SettingsPage page = SettingsPage.GameAdjustment)
    {
        Page = page;
        _rows = page switch
        {
            SettingsPage.GameAdjustment => GameAdjustmentRows,
            SettingsPage.GameSettings => GameSettingsRows,
            SettingsPage.SoundSettings => SoundSettingsRows,
            _ => throw new ArgumentOutOfRangeException(nameof(page), page, null)
        };
    }

    /// <summary>The highlighted line, 0 to <see cref="GetLineCount" /> − 1.</summary>
    public int Line { get; private set; }

    /// <summary>The page this menu is for.</summary>
    public SettingsPage Page { get; }

    /// <summary>The row's name, in the arcade's own words (the port's rows are named in the same way).</summary>
    public static string GetLabel(SettingsRow row)
    {
        return row switch
        {
            SettingsRow.ExtraLife => "EXTRA MAN EVERY",
            SettingsRow.Turns => "TURNS PER PLAYER",
            SettingsRow.Difficulty => "DIFFICULTY OF PLAY",
            SettingsRow.AttractSound => "ATTRACT MODE SOUND",
            SettingsRow.GameSettingsPage => "GAME SETTINGS",
            SettingsRow.SoundSettingsPage => "SOUND SETTINGS",
            SettingsRow.RestoreFactory => "RESTORE FACTORY SETTINGS",
            SettingsRow.HighScoreReset => "HIGH SCORE TABLE RESET",
            SettingsRow.BozoMode => "BOZO MODE",
            SettingsRow.BrainsChaseMikeyBug => "BRAINS CHASE MIKEY BUG",
            SettingsRow.TankShellBug => "TANK SHELL BUG",
            SettingsRow.MasterVolume => "MASTER VOLUME",
            SettingsRow.EffectsVolume => "GAME EFFECTS VOLUME",
            SettingsRow.BerzerkSpeechVolume => "BERZERK SPEECH VOLUME",
            SettingsRow.GorfSpeechVolume => "GORF SPEECH VOLUME",
            SettingsRow.GeneralSpeechVolume => "GENERAL SPEECH VOLUME",
            SettingsRow.PlayerProgChance => "PLAYER PROG CHANCE",
            _ => throw new ArgumentOutOfRangeException(nameof(row), row, null)
        };
    }

    /// <summary>
    ///     The descriptive word beside a value — the ROM's own option lists at $7041 (EXTRA MAN EVERY),
    ///     $704C (TURNS PER PLAYER) and $7079 (DIFFICULTY OF PLAY). Empty where the arcade prints nothing.
    ///     The port's bug and Bozo rows borrow "RECOMMENDED" for ON, which is the arcade as it shipped.
    /// </summary>
    public static string GetNote(GameSettings gameSettings, SettingsRow row)
    {
        return row switch
        {
            SettingsRow.ExtraLife => GetExtraLifeNote(gameSettings.ExtraLifeEvery),
            SettingsRow.Turns => GetTurnsNote(gameSettings.TurnsPerPlayer),
            SettingsRow.Difficulty => GetDifficultyNote(gameSettings.Difficulty),
            SettingsRow.TankShellBug => GetArcadeNote(gameSettings.TankShellBugEnabled),
            SettingsRow.BrainsChaseMikeyBug => GetArcadeNote(gameSettings.BrainsChaseMikeyBugEnabled),
            SettingsRow.BozoMode => GetArcadeNote(gameSettings.BozoModeEnabled),
            SettingsRow.PlayerProgChance => "SIMULTANEOUS ONLY",
            _ => string.Empty
        };
    }

    /// <summary>True for the rows that perform something rather than hold a value.</summary>
    public static bool IsActionRow(SettingsRow row)
    {
        return row is SettingsRow.RestoreFactory or SettingsRow.HighScoreReset;
    }

    /// <summary>True for the rows that set a volume.</summary>
    public static bool IsVolumeRow(SettingsRow row)
    {
        return row is SettingsRow.MasterVolume or SettingsRow.EffectsVolume or SettingsRow.BerzerkSpeechVolume
            or SettingsRow.GorfSpeechVolume or SettingsRow.GeneralSpeechVolume;
    }

    /// <summary>
    ///     Left (<paramref name="direction" /> −1) or right (+1) on the highlighted row: a value row steps to the next
    ///     stop, an action row is set to NO (left) or YES (right), and a link to a sub page stays as it is.
    /// </summary>
    public void Change(GameSettings gameSettings, int direction)
    {
        var row = GetRow(Line);
        switch (row)
        {
            case SettingsRow.ExtraLife:
                gameSettings.BumpExtraLifeEvery(direction);
                break;

            case SettingsRow.Turns:
                gameSettings.BumpTurnsPerPlayer(direction);
                break;

            case SettingsRow.Difficulty:
                gameSettings.BumpDifficulty(direction);
                break;

            case SettingsRow.PlayerProgChance:
                gameSettings.BumpPlayerProgChance(direction);
                break;

            case SettingsRow.RestoreFactory:
            case SettingsRow.HighScoreReset:
                SetArmed(row, direction > 0);
                break;

            default:
                ChangeValueRow(gameSettings, row, direction);
                break;
        }
    }

    /// <summary>Steps an ON/OFF row or a volume row. Any other row is left as it is.</summary>
    private static void ChangeValueRow(GameSettings gameSettings, SettingsRow row, int direction)
    {
        switch (row)
        {
            case SettingsRow.AttractSound:
                gameSettings.BumpAttractModeSound(direction);
                break;

            case SettingsRow.TankShellBug:
                gameSettings.BumpTankShellBug(direction);
                break;

            case SettingsRow.BrainsChaseMikeyBug:
                gameSettings.BumpBrainsChaseMikeyBug(direction);
                break;

            case SettingsRow.BozoMode:
                gameSettings.BumpBozoModeEnabled(direction);
                break;

            case SettingsRow.MasterVolume:
                gameSettings.BumpMasterVolume(direction);
                break;

            case SettingsRow.EffectsVolume:
                gameSettings.BumpEffectsVolume(direction);
                break;

            case SettingsRow.BerzerkSpeechVolume:
                gameSettings.BumpBerzerkSpeechVolume(direction);
                break;

            case SettingsRow.GorfSpeechVolume:
                gameSettings.BumpGorfSpeechVolume(direction);
                break;

            case SettingsRow.GeneralSpeechVolume:
                gameSettings.BumpGeneralSpeechVolume(direction);
                break;
        }
    }

    /// <summary>
    ///     Enter on the highlighted row: edits its value, asks for a sub page to be opened, or performs an action row
    ///     that reads YES (the arcade's "advance to activate"). It changes no volume: on a
    ///     volume row it asks for the volume to be heard.
    /// </summary>
    /// <returns>What the screen is to do.</returns>
    public SettingsAction Edit(GameSettings gameSettings)
    {
        var row = GetRow(Line);
        if (IsVolumeRow(row))
            return SettingsAction.PreviewVolume;

        return row switch
        {
            SettingsRow.GameSettingsPage => SettingsAction.OpenGameSettings,
            SettingsRow.SoundSettingsPage => SettingsAction.OpenSoundSettings,
            SettingsRow.RestoreFactory or SettingsRow.HighScoreReset => Activate(gameSettings),
            _ => EditValue(gameSettings)
        };
    }

    /// <summary>The hint beside an action row once it has been set to YES.</summary>
    public string GetActionHint(SettingsRow row)
    {
        if (IsArmed(row))
            return "PRESS ENTER";

        return string.Empty;
    }

    /// <summary>The number of rows on the page.</summary>
    public int GetLineCount()
    {
        return _rows.Length;
    }

    /// <summary>The row on a line of the page.</summary>
    /// <param name="line">The line, from 0.</param>
    public SettingsRow GetRow(int line)
    {
        return _rows[line];
    }

    /// <summary>
    ///     The row's value: the setting itself, ON/OFF for a switch, NO/YES on an action row, and nothing on a link to a
    ///     sub page.
    /// </summary>
    public string GetValue(GameSettings gameSettings, SettingsRow row)
    {
        return row switch
        {
            SettingsRow.ExtraLife => gameSettings.GetExtraLifeEveryPoints().ToString(),
            SettingsRow.Turns => gameSettings.TurnsPerPlayer.ToString(),
            SettingsRow.Difficulty => gameSettings.Difficulty.ToString(),
            SettingsRow.AttractSound => GetOnOff(gameSettings.AttractModeSoundEnabled),
            SettingsRow.TankShellBug => GetOnOff(gameSettings.TankShellBugEnabled),
            SettingsRow.BrainsChaseMikeyBug => GetOnOff(gameSettings.BrainsChaseMikeyBugEnabled),
            SettingsRow.BozoMode => GetOnOff(gameSettings.BozoModeEnabled),
            SettingsRow.MasterVolume => gameSettings.MasterVolume.ToString(),
            SettingsRow.EffectsVolume => gameSettings.EffectsVolume.ToString(),
            SettingsRow.BerzerkSpeechVolume => gameSettings.BerzerkSpeechVolume.ToString(),
            SettingsRow.GorfSpeechVolume => gameSettings.GorfSpeechVolume.ToString(),
            SettingsRow.GeneralSpeechVolume => gameSettings.GeneralSpeechVolume.ToString(),
            SettingsRow.PlayerProgChance => GetPlayerProgChanceWords(gameSettings.PlayerProgChance),
            SettingsRow.RestoreFactory or SettingsRow.HighScoreReset => GetYesNo(IsArmed(row)),
            _ => string.Empty
        };
    }

    /// <summary>True once an action row has been set to YES (Enter will perform it).</summary>
    public bool IsArmed(SettingsRow row)
    {
        return _armedRows.Contains(row);
    }

    /// <summary>Scrolls the highlight down one line, wrapping round the page.</summary>
    public void MoveDown()
    {
        Line = (Line + 1) % _rows.Length;
    }

    /// <summary>Puts the highlight on a row of this page.</summary>
    /// <param name="row">The row.</param>
    /// <exception cref="ArgumentException">The row is not on this page.</exception>
    public void MoveTo(SettingsRow row)
    {
        var line = Array.IndexOf(_rows, row);
        if (line < 0)
            throw new ArgumentException($"The row {row} is not on the page {Page}.", nameof(row));

        Line = line;
    }

    /// <summary>Scrolls the highlight up one line, wrapping round the page.</summary>
    public void MoveUp()
    {
        Line = (Line + _rows.Length - 1) % _rows.Length;
    }

    /// <summary>The arcade's word for a value of EXTRA MAN EVERY.</summary>
    private static string GetExtraLifeNote(int extraLifeEvery)
    {
        return extraLifeEvery switch
        {
            < 20 => "NO EXTRA MEN",
            < 25 => "LIBERAL",
            < 30 => "RECOMMENDED",
            < 50 => "CONSERVATIVE",
            _ => "EXTRA CONSERVATIVE"
        };
    }

    /// <summary>The arcade's word for a value of TURNS PER PLAYER.</summary>
    private static string GetTurnsNote(int turnsPerPlayer)
    {
        return turnsPerPlayer switch
        {
            < 2 => string.Empty,
            < 3 => "HIGH VOLUME ARCADES",
            < 4 => "RECOMMENDED",
            < 5 => "FOR WEAKER PLAYERS",
            _ => string.Empty
        };
    }

    /// <summary>The arcade's word for a value of DIFFICULTY OF PLAY.</summary>
    private static string GetDifficultyNote(int difficulty)
    {
        return difficulty switch
        {
            < 3 => "EXTRA LIBERAL",
            < 5 => "LIBERAL",
            < 6 => "RECOMMENDED",
            < 8 => "CONSERVATIVE",
            _ => "EXTRA CONSERVATIVE"
        };
    }

    /// <summary>The word beside a row that is ON in the arcade: "RECOMMENDED" while it is on.</summary>
    private static string GetArcadeNote(bool isOn)
    {
        return isOn ? "RECOMMENDED" : string.Empty;
    }

    /// <summary>
    ///     The words for a PLAYER PROG CHANCE. The small font has no hyphen, so FIFTY-FIFTY is shown with a space.
    /// </summary>
    private static string GetPlayerProgChanceWords(PlayerProgChance playerProgChance)
    {
        return playerProgChance switch
        {
            PlayerProgChance.Never => "NEVER",
            PlayerProgChance.Unlikely => "UNLIKELY",
            PlayerProgChance.FiftyFifty => "FIFTY FIFTY",
            PlayerProgChance.Likely => "LIKELY",
            PlayerProgChance.Always => "ALWAYS",
            _ => throw new ArgumentOutOfRangeException(nameof(playerProgChance), playerProgChance, null)
        };
    }

    /// <summary>The word for an ON/OFF row's value.</summary>
    private static string GetOnOff(bool isOn)
    {
        return isOn ? "ON" : "OFF";
    }

    /// <summary>The word for a YES/NO row's value.</summary>
    private static string GetYesNo(bool isYes)
    {
        return isYes ? "YES" : "NO";
    }

    /// <summary>Performs the highlighted action row if it reads YES, and does nothing otherwise.</summary>
    private SettingsAction Activate(GameSettings gameSettings)
    {
        var row = GetRow(Line);
        if (!_armedRows.Remove(row))
            return SettingsAction.None;

        if (row == SettingsRow.HighScoreReset)
            return SettingsAction.ResetHighScores;

        gameSettings.ResetToFactory();
        return SettingsAction.RestoreFactorySettings;
    }

    /// <summary>
    ///     Moves the highlighted value on one stop. A value that cannot go any higher goes back to its lowest, which
    ///     for an ON/OFF row means that it switches over.
    /// </summary>
    private SettingsAction EditValue(GameSettings gameSettings)
    {
        var row = GetRow(Line);
        var valueBefore = GetValue(gameSettings, row);
        Change(gameSettings, 1);
        if (GetValue(gameSettings, row) == valueBefore)
            StepToLowest(gameSettings, row);

        return SettingsAction.SettingChanged;
    }

    /// <summary>Arms or disarms an action row, so it reads YES or NO.</summary>
    private void SetArmed(SettingsRow row, bool isArmed)
    {
        if (isArmed)
            _armedRows.Add(row);
        else
            _armedRows.Remove(row);
    }

    /// <summary>Steps the highlighted row down until it stops changing.</summary>
    private void StepToLowest(GameSettings gameSettings, SettingsRow row)
    {
        string valueBefore;
        do
        {
            valueBefore = GetValue(gameSettings, row);
            Change(gameSettings, -1);
        } while (GetValue(gameSettings, row) != valueBefore);
    }
}
