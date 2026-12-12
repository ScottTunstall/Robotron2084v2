using System.Text;

namespace Robotron2084.Persistence;

/// <summary>
///     Persists the port's game settings (notes §131) in a plain INI file beside the controls and the
///     high score table: <c>%LocalAppData%\Robotron2084\settings.ini</c>. The INI form is deliberate, as
///     for <see cref="ControlSettingsStore" />: the file can be read and hand-edited, and every value uses
///     the same words the GAME ADJUSTMENT page shows.
///     <code>
/// [game]
/// extramanevery=25
/// turnsperplayer=3
/// difficulty=5
/// attractsound=0
/// tankshellbug=1
/// brainschasemikeybug=1
/// bozomode=1
/// effectsvolume=3
/// berzerkvolume=10
/// gorfvolume=10
/// playerprogchance=0
/// </code>
///     A missing file yields the factory settings — the same "a fresh cabinet comes up with its
///     defaults" rule the other stores follow. A value outside the arcade's own range (or, for
///     EXTRA MAN EVERY, off its five-stop list) is ignored, so a hand edit cannot put the game
///     into a state the cabinet could not reach. A file that EXISTS but cannot be opened (locked,
///     access denied) throws a <see cref="PersistenceException" /> naming it (ERR-1): silently
///     falling back would let the next save overwrite the user's settings.
/// </summary>
public sealed class GameSettingsStore
{
    private const string Section = "game";

    private static readonly string FilePath = AppDataPaths.GetFilePath("gameSettings.ini");

    /// <summary>Loads from a given file — the seam the tests use.</summary>
    public static GameSettings Load(string path)
    {
        if (!File.Exists(path))
            return GameSettings.CreateFactoryDefaults();

        try
        {
            return Parse(File.ReadAllLines(path));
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
            if (separator <= 0 || section != Section)
                continue;

            var name = line[..separator].Trim().ToLowerInvariant();
            if (!int.TryParse(line[(separator + 1)..].Trim(), out var value))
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
        text.AppendLine("; Robotron 2084 (port) game gameSettings - see notes section 131.");
        text.AppendLine("; Edit by hand, or choose SETTINGS on the menu page and use the GAME ADJUSTMENT pages.");
        text.AppendLine("; Difficulty 0-10 (5 recommended), turns per player 1-20 (3 recommended), and");
        text.AppendLine("; extramanevery in thousands of points: 0, 20, 25, 30 or 50. attractsound is 1 or 0.");
        text.AppendLine("; tankshellbug, brainschasemikeybug and bozomode are 1 (as the arcade) or 0.");
        text.AppendLine("; gamestyle is 0 for CLASSIC (the arcade's game) or 1 for EXTENDED, as chosen on the menu page.");
        text.AppendLine("; effectsvolume, berzerkvolume and gorfvolume are 0 (silent) to 10.");
        text.AppendLine("; playerprogchance is how likely a brain is to turn a player into a prog in a two-player simultaneous game:");
        text.AppendLine("; 0 never, 1 unlikely, 2 fifty-fifty, 3 likely, 4 always.");
        text.AppendLine();
        text.AppendLine($"[{Section}]");
        text.AppendLine($"extramanevery={gameSettings.ExtraLifeEvery}");
        text.AppendLine($"turnsperplayer={gameSettings.TurnsPerPlayer}");
        text.AppendLine($"difficulty={gameSettings.Difficulty}");
        text.AppendLine($"attractsound={GetFlag(gameSettings.AttractModeSoundEnabled)}");
        text.AppendLine($"tankshellbug={GetFlag(gameSettings.TankShellBugEnabled)}");
        text.AppendLine($"brainschasemikeybug={GetFlag(gameSettings.BrainsChaseMikeyBugEnabled)}");
        text.AppendLine($"bozomode={GetFlag(gameSettings.BozoModeEnabled)}");
        text.AppendLine($"effectsvolume={gameSettings.EffectsVolume}");
        text.AppendLine($"berzerkvolume={gameSettings.BerzerkSpeechVolume}");
        text.AppendLine($"gorfvolume={gameSettings.GorfSpeechVolume}");
        text.AppendLine($"gamestyle={(int)gameSettings.GameStyle}");
        text.AppendLine($"playerprogchance={(int)gameSettings.PlayerProgChance}");
        return text.ToString();
    }

    /// <summary>Loads the saved settings, or the factory settings when there are none.</summary>
    public GameSettings Load()
    {
        return Load(FilePath);
    }

    /// <summary>Saves the settings.</summary>
    public void Save(GameSettings gameSettings)
    {
        Save(FilePath, gameSettings);
    }

    /// <summary>Applies one key when the value is one the cabinet could hold, ignoring it otherwise.</summary>
    private static void Apply(GameSettings gameSettings, string name, int value)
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

            case "attractsound" when value is 0 or 1:
                gameSettings.AttractModeSoundEnabled = value == 1;
                break;

            case "tankshellbug" when value is 0 or 1:
                gameSettings.TankShellBugEnabled = value == 1;
                break;

            case "brainschasemikeybug" when value is 0 or 1:
                gameSettings.BrainsChaseMikeyBugEnabled = value == 1;
                break;

            case "gamestyle" when Enum.IsDefined((Level.Models.GameStyle)value):
                gameSettings.GameStyle = (Level.Models.GameStyle)value;
                break;

            case "bozomode" when value is 0 or 1:
                gameSettings.BozoModeEnabled = value == 1;
                break;

            default:
                ApplyPlayerProgChance(gameSettings, name, value);
                ApplyVolume(gameSettings, name, value);
                break;
        }
    }

    /// <summary>Applies the PLAYER PROG CHANCE key when the value is one of its stops, ignoring it otherwise.</summary>
    private static void ApplyPlayerProgChance(GameSettings gameSettings, string name, int value)
    {
        if (name == "playerprogchance" && Enum.IsDefined((Level.Models.PlayerProgChance)value))
            gameSettings.PlayerProgChance = (Level.Models.PlayerProgChance)value;
    }

    /// <summary>Applies a volume key when the value is a volume, ignoring it otherwise.</summary>
    private static void ApplyVolume(GameSettings gameSettings, string name, int value)
    {
        if (value is < GameSettings.MinimumVolume or > GameSettings.MaxVolume)
            return;

        switch (name)
        {
            case "effectsvolume":
                gameSettings.EffectsVolume = value;
                break;

            case "berzerkvolume":
                gameSettings.BerzerkSpeechVolume = value;
                break;

            case "gorfvolume":
                gameSettings.GorfSpeechVolume = value;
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
