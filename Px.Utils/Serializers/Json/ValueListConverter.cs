using Px.Utils.Models.Metadata.Dimensions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Px.Utils.Serializers.Json
{
    /// <summary>
    /// Custom converter for the <see cref="ValueList"/> class.
    /// Note that the conversion of <see cref="ContentDimensionValue"/> collection <see cref="ContentValueList"/> is handled by <see cref="ContentValueListConverter"/>.
    /// </summary>
    public class ValueListConverter : JsonConverter<ValueList>
    {
        /// <summary>
        /// Deserializes a JSON array into a value list.
        /// </summary>
        /// <param name="reader">The JSON reader positioned at the value array.</param>
        /// <param name="typeToConvert">The requested target type.</param>
        /// <param name="options">The serializer options to use.</param>
        /// <returns>The deserialized list, or <see langword="null"/> when the JSON value is null.</returns>
        public override ValueList? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            List<DimensionValue>? values = JsonSerializer.Deserialize<List<DimensionValue>>(ref reader, options);
            return values is not null ? new ValueList(values) : null;
        }

        /// <summary>
        /// Serializes a value list as a JSON array.
        /// </summary>
        /// <param name="writer">The JSON writer to write to.</param>
        /// <param name="value">The value list to serialize.</param>
        /// <param name="options">The serializer options to use.</param>
        public override void Write(Utf8JsonWriter writer, ValueList value, JsonSerializerOptions options)
            => JsonSerializer.Serialize(writer, value as IReadOnlyList<IReadOnlyDimensionValue>, options);
    }
}
