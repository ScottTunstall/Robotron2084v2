using System.Text.Json;
using System.Text.Json.Serialization;

namespace Robotron2084.Waves;

/// <summary>Refuses a value that a wave table's file does not have (<see cref="WaveTableFormat" />), whatever the value is.</summary>
/// <typeparam name="T">The value's type.</typeparam>
/// <param name="name">The value's name.</param>
internal sealed class LeftOutValueConverter<T>(string name) : JsonConverter<T>
{
    /// <summary>True, so that <c>null</c> is refused as well.</summary>
    public override bool HandleNull => true;

    /// <inheritdoc />
    public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        throw new JsonException($"{name} is not something this wave table has. Take it out.");
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
    {
        throw new NotSupportedException($"{name} is left out of the file, so it is never written.");
    }
}
