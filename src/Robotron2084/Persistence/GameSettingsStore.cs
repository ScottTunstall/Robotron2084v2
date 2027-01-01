using System.Collections.Frozen;
using System.Text;

namespace Robotron2084.Persistence;

/// <summary>
///     Persists the port's game settings (notes §131) in a plain INI file beside the controls and the
///     high score table: <c>%LocalAppData%\Robotron2084\gameSettings.ini</c>. The INI form is deliberate, as
///     for <see cref="ControlSettingsStore" />: the file can be read and hand-edited, and every value uses
///     the same words the GAME ADJUSTMENT page shows.
///     <code>
/// [game]
/// extramanevery=25
/// turnsperplayer=3
/// difficulty=3
/// attractsound=1
/// tankshellbug=1
/// brainschasemikeybug=1
/// bozomode=1
/// mastervolume=10
/// effectsvolume=3
/// berzerkvolume=10
/// gorfvolume=10
/// generalvolume=10
/// gamestyle=0
/// playerprogchance=0
/// nevershownotaisloppageagain=0
/// </code>
///     A missing file yields the factory settings — the same "a fresh cabinet comes up with its
///     defaults" rule the other stores follow. A value outside the arcade's own range (or, for
///     EXTRA MAN EVERY, off its five-stop list) is ignored, so a hand edit cannot put the game
///     into a state the cabinet could not reach. A file that EXISTS but cannot be opened (locked,
///     access denied), or that has settings in it of which not one is a setting the store knows (a
///     damaged file, or one with the wrong section name), throws a <see cref="PersistenceException" />
///     naming it (ERR-1): silently falling back would let the next save overwrite the user's settings.
/// </summary>
public sealed class GameSettingsStore
{
    private const string Section = "game";


    /// <summary>The names of the settings the file holds, as <see cref="Write" /> writes them.</summary>
    private static readonly FrozenSet<string> KnownSettingNames = FrozenSet.ToFrozenSet(
    [
        "extramanevery", "turnsperplayer", "difficulty", "attractsound", "tankshellbug", "brainschasemikeybug", "bozomode",
        "mastervolume", "effectsvolume", "berzerkvolume", "gorfvolume", "generalvolume",
        "gamestyle", "playerprogchance", "nevershownotaisloppageagain"
    ]);

    /// <summary>The file the settings are kept in.</summary>
    private readonly string _filePath = AppDataPaths.GetFilePath("gameSettings.ini");

    /// <summary>Loads from a given file — the seam the tests use.</summary>
    /// <exception cref="PersistenceException">
    ///     The file exists but cannot be read, or it has settings in it and not one of them is a setting this store knows.
    /// </exception>
    public static GameSettings Load(string path)
    {
        if (!File.Exists(path))
            return GameSettings.CreateFactoryDefaults();

        try
        {
            var lines = File.ReadAllLines(path);
            var entries = ReadEntries(lines);
            var hasNoKnownSetting = entries.Count > 0 && !entries.Any(IsKnownSetting);
            if (hasNoKnownSetting)
                throw new PersistenceException($"The game settings file {path} has no setting the game knows. Correct it or delete it.");

            return Parse(lines);
        }
        catch (FileNotFoundException)
        {
            return GameSettings.CreateFactoryDefaults(); // removed between the check and the read
        }
        catch (IOException exception)
        {
            throw new PersistenceException($"The game settings file {path} could not be read: {exception.Message}",
                exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw new PersistenceException($"The game settings file {path} could not be opened: {exception.Message}",
                exception);
        }
    }

    /// <summary>Parses the file's text; anything missing or out of range keeps the factory value.</summary>
    public static GameSettings Parse(IEnumerable<string> lines)
    {
        var gameSettings = GameSettings.CreateFactoryDefaults();
        foreach (var (section, name, text) in ReadEntries(lines))
        {
            if (section != Section || !int.TryParse(text, out var value))
                continue;

            Apply(gameSettings, name, value);
        }

        return gameSettings;
    }

    /// <summary>Saves to a given file — the seam the tests use.</summary>
    public static void Save(string path, GameSettings gameSettings)
    {
        AtomicFile.WriteAllText(path, Write(gameSettings), new UTF8Encoding(false));
    }

    /// <summary>Builds the file's text (also the tests' seam).</summary>
    public static string Write(GameSettings gameSettings)
    {
        var text = new StringBuilder();
        text.AppendLine("; Robotron 2084 (port) game settings - see notes section 131.");
        text.AppendLine("; Edit by hand, or choose SETTINGS on the menu page and use the GAME ADJUSTMENT pages.");
        text.AppendLine("; Difficulty 0-10 (5 recommended), turns per player 1-20 (3 recommended), and");
        text.AppendLine("; extramanevery in thousands of points: 0, 20, 25, 30 or 50. attractsound is 1 or 0.");
        text.AppendLine("; tankshellbug, brainschasemikeybug and bozomode are 1 (as the arcade) or 0.");
        text.AppendLine("; gamestyle is 0 for CLASSIC (the arcade's game) or 1 for EXTENDED, as chosen on the menu page.");
        text.AppendLine("; mastervolume, effectsvolume, berzerkvolume, gorfvolume and generalvolume are 0 (silent) to 10.");
        text.AppendLine("; mastervolume is how loud everything is. The other four are tenths of it.");
        text.AppendLine("; playerprogchance is how likely a brain is to turn a player into a prog in a two-player simultaneous game:");
        text.AppendLine("; 0 never, 1 unlikely, 2 fifty-fifty, 3 likely, 4 always.");
        text.AppendLine("; nevershownotaisloppageagain is 1 once the NOT AI SLOP page has been shown. Make it 0 to see the page once more.");
        text.AppendLine();
        text.AppendLine($"[{Section}]");
        text.AppendLine($"extramanevery={gameSettings.ExtraLifeEvery}");
        text.AppendLine($"turnsperplayer={gameSettings.TurnsPerPlayer}");
        text.AppendLine($"difficulty={gameSettings.Difficulty}");
        text.AppendLine($"attractsound={GetFlag(gameSettings.AttractModeSoundEnabled)}");
        text.AppendLine($"tankshellbug={GetFlag(gameSettings.TankShellBugEnabled)}");
        text.AppendLine($"brainschasemikeybug={GetFlag(gameSettings.BrainsChaseMikeyBugEnabled)}");
        text.AppendLine($"bozomode={GetFlag(gameSettings.BozoModeEnabled)}");
        text.AppendLine($"mastervolume={gameSettings.MasterVolume}");
        text.AppendLine($"effectsvolume={gameSettings.EffectsVolume}");
        text.AppendLine($"berzerkvolume={gameSettings.BerzerkSpeechVolume}");
        text.AppendLine($"gorfvolume={gameSettings.GorfSpeechVolume}");
        text.AppendLine($"generalvolume={gameSettings.GeneralSpeechVolume}");
        text.AppendLine($"gamestyle={(int)gameSettings.GameStyle}");
        text.AppendLine($"playerprogchance={(int)gameSettings.PlayerProgChance}");
        text.AppendLine($"nevershownotaisloppageagain={GetFlag(gameSettings.NeverShowNotAiSlopPageAgain)}");
        return text.ToString();
    }

    /// <summary>Loads the saved settings, or the factory settings when there are none.</summary>
    public GameSettings Load()
    {
        return Load(_filePath);
    }

    /// <summary>Saves the settings.</summary>
    public void Save(GameSettings gameSettings)
    {
        Save(_filePath, gameSettings);
    }

    /// <summary>Gets every <c>name=value</c> line of the file, with the section it is in. Blank lines and comments are left out.</summary>
    /// <param name="lines">The file's lines.</param>
    /// <returns>Each entry's section and name in lower case, and its value as written, trimmed.</returns>
    private static List<(string Section, string Name, string Value)> ReadEntries(IEnumerable<string> lines)
    {
        var entries = new List<(string Section, string Name, string Value)>();
        var section = string.Empty;
        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (line.Length == 0 || line[0] is ';' or '#')
                continue;

            if (line[0] == '[' && line[^1] == ']')
            {
                section = line[1..^1].Trim().ToLowerInvariant();
                continue;
            }

            var separator = line.IndexOf('=');
            if (separator <= 0)
                continue;

            var name = line[..separator].Trim().ToLowerInvariant();
            var value = line[(separator + 1)..].Trim();
            entries.Add((section, name, value));
        }

        return entries;
    }

    /// <summary>
    ///     Says whether an entry is a setting this store knows: one of its names, in its section, with a whole number for a
    ///     value. The value need not be in range.
    /// </summary>
    /// <param name="entry">The entry.</param>
    private static bool IsKnownSetting((string Section, string Name, string Value) entry)
    {
        var isKnownName = KnownSettingNames.Contains(entry.Name);
        var isWholeNumber = int.TryParse(entry.Value, out _);
        return entry.Section == Section && isKnownName && isWholeNumber;
    }

    /// <summary>Applies one key when the value is one the cabinet could hold, ignoring it otherwise.</summary>
    /// <remarks>Each kind of setting is offered the key, and ignores a name that is not one of its own.</remarks>
    private static void Apply(GameSettings gameSettings, string name, int value)
    {
        ApplyNumber(gameSettings, name, value);
        ApplySwitch(gameSettings, name, value);
        ApplyChoice(gameSettings, name, value);
        ApplyVolume(gameSettings, name, value);
    }

    /// <summary>Applies the key of a setting that is a number with limits of its own, ignoring a value outside them.</summary>
    private static void ApplyNumber(GameSettings gameSettings, string name, int value)
    {
        switch (name)
        {
            case "extramanevery" when GameSettings.IsExtraLifeEveryValue(value):
                gameSettings.ExtraLifeEvery = value;
                break;

            case "turnsperplayer"
                when value is >= GameSettings.MinTurnsPerPlayer and <= GameSettings.MaxTurnsPerPlayer:
                gameSettings.TurnsPerPlayer = value;
                break;

            case "difficulty" when value is >= GameSettings.MinimumDifficulty and <= GameSettings.MaxDifficulty:
                gameSettings.Difficulty = value;
                break;
        }
    }

    /// <summary>Applies the key of a setting that is on or off, ignoring a value that is not 1 or 0.</summary>
    private static void ApplySwitch(GameSettings gameSettings, string name, int value)
    {
        if (value is not (0 or 1))
            return;

        var isOn = value == 1;
        switch (name)
        {
            case "attractsound":
                gameSettings.AttractModeSoundEnabled = isOn;
                break;

            case "tankshellbug":
                gameSettings.TankShellBugEnabled = isOn;
                break;

            case "brainschasemikeybug":
                gameSettings.BrainsChaseMikeyBugEnabled = isOn;
                break;

            case "bozomode":
                gameSettings.BozoModeEnabled = isOn;
                break;

            case "nevershownotaisloppageagain":
                gameSettings.NeverShowNotAiSlopPageAgain = isOn;
                break;
        }
    }

    /// <summary>Applies the key of a setting that is one of a list of choices, ignoring a value that is not on the list.</summary>
    private static void ApplyChoice(GameSettings gameSettings, string name, int value)
    {
        switch (name)
        {
            case "gamestyle" when Enum.IsDefined((Session.Models.GameStyle)value):
                gameSettings.GameStyle = (Session.Models.GameStyle)value;
                break;

            case "playerprogchance" when Enum.IsDefined((Session.Models.PlayerProgChance)value):
                gameSettings.PlayerProgChance = (Session.Models.PlayerProgChance)value;
                break;
        }
    }

    /// <summary>Applies a volume key when the value is a volume, ignoring it otherwise.</summary>
    private static void ApplyVolume(GameSettings gameSettings, string name, int value)
    {
        if (value is < GameSettings.MinimumVolume or > GameSettings.MaxVolume)
            return;

        switch (name)
        {
            case "mastervolume":
                gameSettings.MasterVolume = value;
                break;

            case "effectsvolume":
                gameSettings.EffectsVolume = value;
                break;

            case "berzerkvolume":
                gameSettings.BerzerkSpeechVolume = value;
                break;

            case "gorfvolume":
                gameSettings.GorfSpeechVolume = value;
                break;

            case "generalvolume":
                gameSettings.GeneralSpeechVolume = value;
                break;
        }
    }

    /// <summary>Gets the number the file uses for an on-off setting: 1 for on, 0 for off.</summary>
    /// <param name="isOn">Whether the setting is on.</param>
    private static int GetFlag(bool isOn)
    {
        if (isOn)
            return 1;

        return 0;
    }
}
