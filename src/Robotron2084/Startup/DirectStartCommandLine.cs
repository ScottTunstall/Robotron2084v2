using System.Collections.Frozen;
using System.Globalization;
using Robotron2084.Session;
using Robotron2084.Session.Models;
using Robotron2084.Startup.Models;

namespace Robotron2084.Startup;

/// <summary>
///     Reads the options the program was started with, which start a game at any wave without going through the menu and the
///     waves before it. They are for whoever tests the game, an AI above all. Port only.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item><c>--wave 8</c>: the wave to start at. The other options need it.</item>
///         <item><c>--style classic</c> or <c>extended</c>: the game style. Without it, the one chosen on the menu page.</item>
///         <item>
///             <c>--players one</c>, <c>alternate</c> or <c>simultaneous</c>: the player mode. Without it, one player.
///             <c>simultaneous</c> needs <c>--style extended</c>.
///         </item>
///         <item><c>--invincible</c>: the players cannot be killed. Without it they can, until the Tab key is pressed.</item>
///     </list>
/// </remarks>
public static class DirectStartCommandLine
{
    /// <summary>How the options are used, for a message about a mistake in them.</summary>
    public const string Usage =
        "Usage: Robotron2084 --wave <1-255> [--style classic|extended] [--players one|alternate|simultaneous] [--invincible]";

    /// <summary>The highest wave a game can be started at. It is the highest the arcade's one-byte wave number can hold.</summary>
    private const int MaxWave = byte.MaxValue;

    private static readonly FrozenDictionary<string, GameMode> GameModes = new Dictionary<string, GameMode>
    {
        ["one"] = GameMode.OnePlayer,
        ["alternate"] = GameMode.TwoPlayerAlternate,
        ["simultaneous"] = GameMode.TwoPlayerSimultaneous
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    private static readonly FrozenDictionary<string, GameStyle> GameStyles = new Dictionary<string, GameStyle>
    {
        ["classic"] = GameStyle.Classic,
        ["extended"] = GameStyle.Extended
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    /// <summary>Reads the options.</summary>
    /// <param name="arguments">What the program was started with, one word each.</param>
    /// <returns>The game to start, or null when there are no options, so the program starts at the title page.</returns>
    /// <exception cref="FormatException">An option is not known, has no value or a wrong one, or there is no wave.</exception>
    public static DirectStart? Parse(IReadOnlyList<string> arguments)
    {
        if (arguments.Count == 0)
            return null;

        int? wave = null;
        var gameMode = GameMode.OnePlayer;
        GameStyle? gameStyle = null;
        var isInvincible = false;
        var place = 0;
        while (place < arguments.Count)
        {
            var option = arguments[place];
            place++;
            switch (option)
            {
                case "--wave":
                    wave = ParseWave(GetValue(arguments, place));
                    place++;
                    break;
                case "--players":
                    gameMode = ParseWord(GameModes, GetValue(arguments, place));
                    place++;
                    break;
                case "--style":
                    gameStyle = ParseWord(GameStyles, GetValue(arguments, place));
                    place++;
                    break;
                case "--invincible":
                    isInvincible = true;
                    break;
                default:
                    throw new FormatException($"\"{option}\" is not an option. {Usage}");
            }
        }

        CheckIsPlayable(gameStyle, gameMode);
        return new DirectStart(wave ?? throw new FormatException($"There is no --wave. {Usage}"), gameMode, gameStyle, isInvincible);
    }

    /// <summary>Checks that the game style has the player mode.</summary>
    /// <param name="gameStyle">The game style, or null when there was no <c>--style</c>.</param>
    /// <param name="gameMode">The player mode.</param>
    /// <exception cref="FormatException">The style does not have the mode, or was not given and might not have it.</exception>
    /// <remarks>The style chosen on the menu page is not known here, so a mode that only one style has needs that style to be given.</remarks>
    private static void CheckIsPlayable(GameStyle? gameStyle, GameMode gameMode)
    {
        if (!PlayableGameModes.IsPlayable(gameStyle ?? GameStyle.Classic, gameMode))
            throw new FormatException($"--players simultaneous needs --style extended. {Usage}");
    }

    /// <summary>Gets the word after an option.</summary>
    /// <param name="arguments">What the program was started with.</param>
    /// <param name="place">The place of the word.</param>
    private static string GetValue(IReadOnlyList<string> arguments, int place)
    {
        return place < arguments.Count ? arguments[place] : throw new FormatException($"{arguments[place - 1]} needs a value. {Usage}");
    }

    /// <summary>Reads a wave number.</summary>
    /// <param name="value">The number as it was typed.</param>
    private static int ParseWave(string value)
    {
        return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var wave) && wave is >= 1 and <= MaxWave
            ? wave
            : throw new FormatException($"\"{value}\" is not a wave from 1 to {MaxWave}. {Usage}");
    }

    /// <summary>Finds what a word stands for.</summary>
    /// <param name="meanings">The words an option takes, and what each stands for.</param>
    /// <param name="word">The word as it was typed.</param>
    private static T ParseWord<T>(FrozenDictionary<string, T> meanings, string word)
    {
        return meanings.TryGetValue(word, out var meaning) ? meaning : throw new FormatException($"\"{word}\" is not known. {Usage}");
    }
}
