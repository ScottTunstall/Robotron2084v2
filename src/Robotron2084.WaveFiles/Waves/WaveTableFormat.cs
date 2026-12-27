using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Robotron2084.Waves.Models;

namespace Robotron2084.Waves;

/// <summary>What a wave table's file has in it. The tables do not all say the same things: a game without bonus waves says nothing about them.</summary>
/// <remarks>
///     The names are those of the properties of <see cref="WaveTable" /> and <see cref="WaveTableRow" />. A name that a file does
///     not have is not written, and is an error when it is read.
/// </remarks>
public sealed class WaveTableFormat
{
    /// <summary>Everything a CLASSIC table has. The list is finished: nothing may be added to it, because that could change the arcade's game.</summary>
    /// <remarks>
    ///     It says what CLASSIC has, not what it lacks, so that a new property of <see cref="WaveTableRow" /> or
    ///     <see cref="WaveTable" /> is not in CLASSIC unless someone puts it here.
    /// </remarks>
    private static readonly ImmutableArray<string> ClassicNames =
    [
        nameof(WaveTable.RepeatedCount),
        nameof(WaveTable.Waves),
        nameof(WaveTableRow.WaveNumber),
        nameof(WaveTableRow.GruntCount),
        nameof(WaveTableRow.ElectrodeCount),
        nameof(WaveTableRow.MommyCount),
        nameof(WaveTableRow.DaddyCount),
        nameof(WaveTableRow.MikeyCount),
        nameof(WaveTableRow.HulkCount),
        nameof(WaveTableRow.BrainCount),
        nameof(WaveTableRow.SpheroidCount),
        nameof(WaveTableRow.QuarkCount),
        nameof(WaveTableRow.BerzerkRobotCount),
        nameof(WaveTableRow.GruntReserveCount),
        nameof(WaveTableRow.SpheroidReserveCount),
        nameof(WaveTableRow.QuarkReserveCount),
        nameof(WaveTableRow.BerzerkRobotReserveCount),
        nameof(WaveTableRow.Openings),
        nameof(WaveTableRow.BerzerkSpeak),
        nameof(WaveTableRow.GorfSpeak),
        nameof(WaveTableRow.EvilOttos),
        nameof(WaveTableRow.MaxDropsX2),
        nameof(WaveTableRow.GruntMoveDelay),
        nameof(WaveTableRow.GruntSpeedFloor),
        nameof(WaveTableRow.EnforcerFireDelay),
        nameof(WaveTableRow.SpheroidDropDelay),
        nameof(WaveTableRow.HulkBeatIntervalArcadeFrames),
        nameof(WaveTableRow.BrainFireDelay),
        nameof(WaveTableRow.BrainBeatWaitArcadeFrames),
        nameof(WaveTableRow.TankFireDelay),
        nameof(WaveTableRow.ShellSpeed),
        nameof(WaveTableRow.QuarkDropDelay),
        nameof(WaveTableRow.QuarkMaxSpeed),
        nameof(WaveTableRow.ElectrodeType),
        nameof(WaveTableRow.TimeLimitInSeconds)
    ];

    /// <summary>The file of a CLASSIC table, which only ever has <see cref="ClassicNames" />.</summary>
    public static readonly WaveTableFormat Classic = new(ClassicNames.Contains);

    /// <summary>The file of an EXTENDED table, which has everything.</summary>
    public static readonly WaveTableFormat Extended = new(_ => true);

    private readonly Func<string, bool> _hasName;

    /// <summary>Makes a format.</summary>
    /// <param name="hasName">Says whether the file has a name. Each one it does not have must be one with a default value.</param>
    private WaveTableFormat(Func<string, bool> hasName)
    {
        _hasName = hasName;
        SerializerOptions = new JsonSerializerOptions(JsonSerializerOptions.Strict)
        {
            Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
            TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { LeaveOutNames } },
            WriteIndented = true
        };
    }

    /// <summary>How the file is read and written: strictly, a line for each value, with the electrode types by name.</summary>
    internal JsonSerializerOptions SerializerOptions { get; }

    /// <summary>Gets the format of one of the game's files.</summary>
    /// <param name="fileName">The file's name, one of <see cref="WaveTableFileNames" />.</param>
    /// <exception cref="ArgumentException">There is no wave table's file with that name.</exception>
    public static WaveTableFormat Get(string fileName)
    {
        return fileName switch
        {
            WaveTableFileNames.Classic => Classic,
            WaveTableFileNames.Extended or WaveTableFileNames.TwoPlayerSimultaneousExtended => Extended,
            _ => throw new ArgumentException($"{fileName} is not a wave table's file.", nameof(fileName))
        };
    }

    /// <summary>Says whether the file has a value.</summary>
    /// <param name="name">The value's name.</param>
    public bool Has(string name)
    {
        return _hasName(name);
    }

    /// <summary>Has the values that are left out neither written nor read.</summary>
    /// <param name="jsonTypeInfo">The type that is about to be read or written.</param>
    private void LeaveOutNames(JsonTypeInfo jsonTypeInfo)
    {
        foreach (var property in jsonTypeInfo.Properties.Where(property => !Has(property.Name)))
        {
            var converterType = typeof(LeftOutValueConverter<>).MakeGenericType(property.PropertyType);
            property.CustomConverter = (JsonConverter)Activator.CreateInstance(converterType, property.Name)!;
            property.ShouldSerialize = (_, _) => false;
        }
    }
}
