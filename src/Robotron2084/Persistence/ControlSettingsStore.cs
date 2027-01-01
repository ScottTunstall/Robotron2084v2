using System.Text;
using Robotron2084.Input;
using Robotron2084.Input.Models;

namespace Robotron2084.Persistence;

/// <summary>
///     Persists the port's control definitions (notes §101) in a plain INI file beside the
///     high score table: <c>%LocalAppData%\Robotron2084\controls.ini</c>. The INI form is
///     deliberate: the file can be read and hand-edited, and every value uses exactly the
///     vocabulary the DEFINE INPUTS page shows ("W", "P1 LEFT STICK UP"), so the file and the
///     page describe the same thing in the same words.
///     <code>
/// [player1]
/// moveup.key=W
/// moveup.pad=P1 LEFT STICK UP
/// ...
///
/// [player2]
/// ...
///
/// [pause]
/// input=P
/// </code>
///     A missing file yields the factory scheme — the same "a fresh cabinet comes up with its
///     defaults" rule <see cref="HighScoreStore" /> follows. Unknown sections, names and values
///     are ignored, so a file written by a later build still loads. A file that EXISTS but cannot
///     be opened (locked, access denied) throws a <see cref="PersistenceException" /> naming it
///     (ERR-1): silently falling back would let the next save overwrite the user's scheme.
/// </summary>
public sealed class ControlSettingsStore
{
    /// <summary>The file the definitions are kept in.</summary>
    private readonly string _filePath = AppDataPaths.GetFilePath("controls.ini");

    /// <summary>Loads from a given file — the seam the tests use.</summary>
    public static ControlSettings Load(string path)
    {
        if (!File.Exists(path))
            return ControlSettings.CreateDefaults();

        try
        {
            return Parse(File.ReadAllLines(path));
        }
        catch (FileNotFoundException)
        {
            return ControlSettings.CreateDefaults(); // removed between the check and the read
        }
        catch (IOException exception)
        {
            throw new PersistenceException(
                $"The control definitions file {path} could not be read: {exception.Message}", exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw new PersistenceException(
                $"The control definitions file {path} could not be opened: {exception.Message}", exception);
        }
    }

    /// <summary>Parses the file's text; anything missing or unreadable keeps the factory value.</summary>
    public static ControlSettings Parse(IEnumerable<string> lines)
    {
        var controlSettings = ControlSettings.CreateDefaults();
        foreach (var (section, name, value) in IniFile.GetEntries(lines))
        {
            // An unrecognised value leaves that slot at its default.
            if (InputBinding.TryParse(value, out var binding))
                Apply(controlSettings, section, name, binding);
        }

        return controlSettings;
    }

    /// <summary>Saves to a given file — the seam the tests use.</summary>
    public static void Save(string path, ControlSettings controlSettings)
    {
        AtomicFile.WriteAllText(path, Write(controlSettings), new UTF8Encoding(false));
    }

    /// <summary>Builds the file's text (also the tests' seam).</summary>
    public static string Write(ControlSettings controlSettings)
    {
        var text = new StringBuilder();
        text.AppendLine("; Robotron 2084 (port) control definitions - see notes section 101.");
        text.AppendLine("; Edit by hand, or press F10 and choose DEFINE INPUTS.");
        text.AppendLine("; A value is what the page shows: a key name (W, UP, INSERT), or");
        text.AppendLine("; P<n> <BUTTON> / P<n> LS <DIR> / P<n> RS <DIR>. NONE means unbound.");
        text.AppendLine("; (Colons or dashes are accepted in place of the spaces when reading.)");

        for (var playerIndex = 0; playerIndex < ControlSettings.PlayerCount; playerIndex++)
        {
            text.AppendLine();
            text.AppendLine($"[player{playerIndex + 1}]");
            foreach (var action in InputActions.All)
            {
                var binding = controlSettings[playerIndex][action];
                text.AppendLine($"{GetName(action)}.key={binding.KeyBinding.GetDisplayName()}");
                text.AppendLine($"{GetName(action)}.pad={binding.PadBinding.GetDisplayName()}");
            }
        }

        text.AppendLine();
        text.AppendLine("[pause]");
        text.AppendLine($"input={controlSettings.Pause.GetDisplayName()}");
        return text.ToString();
    }

    /// <summary>Loads the saved definitions, or the factory scheme when there are none.</summary>
    public ControlSettings Load()
    {
        return Load(_filePath);
    }

    /// <summary>Saves the definitions.</summary>
    public void Save(ControlSettings controlSettings)
    {
        Save(_filePath, controlSettings);
    }

    private static void Apply(ControlSettings controlSettings, string section, string name, InputBinding binding)
    {
        if (section == "pause")
        {
            ApplyPause(controlSettings, name, binding);
            return;
        }

        var isPadSlot = name.EndsWith(".pad", StringComparison.Ordinal);
        if (!isPadSlot && !name.EndsWith(".key", StringComparison.Ordinal))
            return;

        var key = name[..name.LastIndexOf('.')];
        if (GetPlayerNumber(section) is not { } number || FindAction(key) is not { } action)
            return;

        var controls = controlSettings[number - 1];
        controls[action] = AssignSlot(controls[action], isPadSlot, binding);
    }

    private static void ApplyPause(ControlSettings controlSettings, string name, InputBinding binding)
    {
        // PAUSE is a single binding with no dot in its name, so any of these names,
        // old or new, sets the whole line.
        if (name is "input" or "key" or "pad")
            controlSettings.Pause = binding;
    }

    /// <summary>Gets the player that a section such as "player1" is about.</summary>
    /// <param name="section">The section's name, in lower case.</param>
    /// <returns>The player's number, counting from 1, or null when the section is not about a player.</returns>
    private static int? GetPlayerNumber(string section)
    {
        if (!section.StartsWith("player", StringComparison.Ordinal) || !int.TryParse(section["player".Length..], out var number))
            return null;

        return number is >= 1 and <= ControlSettings.PlayerCount ? number : null;
    }

    /// <summary>Sets ONE device slot of a line — which is why <c>key=-</c> cannot wipe the pad.</summary>
    private static ActionBinding AssignSlot(ActionBinding line, bool isPadSlot, InputBinding binding)
    {
        return isPadSlot ? line with { PadBinding = binding } : line with { KeyBinding = binding };
    }

    private static InputAction? FindAction(string name)
    {
        foreach (var action in InputActions.All)
            if (string.Equals(GetName(action), name, StringComparison.OrdinalIgnoreCase))
                return action;

        return null;
    }

    /// <summary>The INI name of an action: "moveup", "shootright", …</summary>
    private static string GetName(InputAction action)
    {
        return action.ToString().ToLowerInvariant();
    }
}
