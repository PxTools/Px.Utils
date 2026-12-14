using Px.Utils.Models.Metadata.Dimensions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Px.Utils.Serializers.Json
{
    /// <summary>
    /// Custom converter for the <see cref="ContentValueList"/> class.
    /// </summary>
    public class ContentValueListConverter : JsonConverter<ContentValueList>
    {
        /// <summary>
        /// Deserializes a JSON array into a content-value list.
        /// </summary>
        /// <param name="reader">The JSON reader positioned at the value to deserialize.</param>
        /// <param name="typeToConvert">The requested target type.</param>
        /// <param name="options">The serializer options to use.</param>
        /// <returns>The deserialized list, or <see langword="null"/> when the JSON value is null.</returns>
        public override ContentValueList? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            List<ContentDimensionValue>? dimensions = JsonSerializer.Deserialize<List<ContentDimensionValue>>(ref reader, options);
            return dimensions is null ? null : new ContentValueList(dimensions);
        }

        /// <summary>
        /// Serializes a content-value list as a JSON array.
        /// </summary>
        /// <param name="writer">The JSON writer to write to.</param>
        /// <param name="value">The content-value list to serialize.</param>
        /// <param name="options">The serializer options to use.</param>
        public override void Write(Utf8JsonWriter writer, ContentValueList value, JsonSerializerOptions options)
        {
            List<ContentDimensionValue> dimensions = value.Map(d => d).ToList();
            JsonSerializer.Serialize(writer, dimensions, options);
        }
    }
}
