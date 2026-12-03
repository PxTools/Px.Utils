using Px.Utils.Language;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Px.Utils.Serializers.Json
{
    /// <summary>
    /// Custom converter for <see cref="MultilanguageString"/> objects.
    /// </summary>
    public class MultilanguageStringConverter : JsonConverter<MultilanguageString>
    {
        /// <summary>
        /// Deserializes a JSON object of language-to-text pairs.
        /// </summary>
        /// <param name="reader">The JSON reader positioned at the translations object.</param>
        /// <param name="typeToConvert">The requested target type.</param>
        /// <param name="options">The serializer options to use.</param>
        /// <returns>The translated string, or <see langword="null"/> when the JSON value is null.</returns>
        public override MultilanguageString? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            Dictionary<string, string>? translations = JsonSerializer.Deserialize<Dictionary<string, string>?>(ref reader, options);
            return translations is not null ? new MultilanguageString(translations) : null;
        }

        /// <summary>
        /// Serializes a multilanguage string as language-to-text pairs.
        /// </summary>
        /// <param name="writer">The JSON writer to write to.</param>
        /// <param name="value">The multilanguage string to serialize.</param>
        /// <param name="options">The serializer options to use.</param>
        public override void Write(Utf8JsonWriter writer, MultilanguageString value, JsonSerializerOptions options)
        {
            Dictionary<string, string> translations = value.Languages.ToDictionary(l => l, l => value[l]);
            JsonSerializer.Serialize(writer, translations, options);
        }
    }
}
