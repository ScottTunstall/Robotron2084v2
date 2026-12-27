using System.Globalization;
using System.Reflection;
using Robotron2084.Audio;
using Robotron2084.Audio.Models;

namespace Robotron2084.SoundPlayer;

/// <summary>
///     Everything the player can play: each of the game's sound tables, the transporter's hum, and each of
///     the board's sound numbers on its own. The tables are read from <see cref="SoundTables" /> itself, so a
///     table added there shows up here without a change.
/// </summary>
internal sealed class SoundCatalog
{
    /// <summary>How many sound numbers the board has: six sound lines (<c>RRF.ASM</c>: "B0-B5 SOUND").</summary>
    private const int SoundNumberCount = 64;

    /// <summary>Creates the catalog.</summary>
    public SoundCatalog()
    {
        GameSounds = [.. ReadSoundTables(), new TransporterCommand()];
        SoundNumbers = [.. Enumerable.Range(0, SoundNumberCount).Select(number => new SoundNumberCommand(number))];
    }

    /// <summary>The sounds the game asks for, by name.</summary>
    public IReadOnlyList<ISoundCommand> GameSounds { get; }

    /// <summary>Every sound number the board can be sent, in order.</summary>
    public IReadOnlyList<ISoundCommand> SoundNumbers { get; }

    /// <summary>
    ///     Finds what the user asked for: a game sound's name (any case), a game sound's place in the
    ///     list (from 1), or a sound number written as <c>$0E</c>, <c>0x0E</c> or <c>#14</c>.
    /// </summary>
    /// <param name="choice">What the user typed.</param>
    /// <returns>The sound, or null when nothing matches.</returns>
    public ISoundCommand? Find(string choice)
    {
        var trimmed = choice.Trim();
        var byName = GameSounds.FirstOrDefault(sound => sound.Name.Equals(trimmed, StringComparison.OrdinalIgnoreCase));
        if (byName is not null)
            return byName;

        var soundNumber = ParseSoundNumber(trimmed);
        if (soundNumber is not null)
            return SoundNumbers[soundNumber.Value];

        var isPlace = int.TryParse(trimmed, NumberStyles.None, CultureInfo.InvariantCulture, out var place);
        return isPlace && place >= 1 && place <= GameSounds.Count ? GameSounds[place - 1] : null;
    }

    /// <summary>Reads a sound number written as <c>$0E</c>, <c>0x0E</c> or <c>#14</c>.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The sound number, or null when the text is not one or it is out of range.</returns>
    private static int? ParseSoundNumber(string text)
    {
        var value = ParseWithPrefix(text, "$", NumberStyles.HexNumber)
                    ?? ParseWithPrefix(text, "0x", NumberStyles.HexNumber)
                    ?? ParseWithPrefix(text, "#", NumberStyles.None);
        return value is >= 0 and < SoundNumberCount ? value : null;
    }

    /// <summary>Reads a number that follows a prefix.</summary>
    /// <param name="text">The text.</param>
    /// <param name="prefix">The prefix that must start it.</param>
    /// <param name="style">How the digits are written.</param>
    /// <returns>The number, or null when the text does not start with the prefix or the digits do not read.</returns>
    private static int? ParseWithPrefix(string text, string prefix, NumberStyles style)
    {
        if (!text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            return null;

        var isNumber = int.TryParse(text.AsSpan(prefix.Length), style, CultureInfo.InvariantCulture, out var value);
        return isNumber ? value : null;
    }

    /// <summary>Reads every table in <see cref="SoundTables" />, in name order, then the eight coin tables (Coin1 to Coin8).</summary>
    private static IEnumerable<ISoundCommand> ReadSoundTables()
    {
        return typeof(SoundTables)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(playField => playField.FieldType == typeof(SoundSequence))
            .OrderBy(playField => playField.Name, StringComparer.Ordinal)
            .Select(playField => new SoundTableCommand(playField.Name, (SoundSequence)playField.GetValue(null)!))
            .Concat(SoundTables.Coin.Select((table, index) => new SoundTableCommand($"Coin{index + 1}", table)));
    }
}
