using Px.Utils.Language;
using Px.Utils.Models.Metadata.Enums;
using Px.Utils.Models.Metadata.MetaProperties;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Px.Utils.Serializers.Json
{
    /// <summary>
    /// Custom polymorphic converter for all <see cref="MetaProperty"/> objects.
    /// Deserialization produces the correct subtype of <see cref="MetaProperty"/>.
    /// </summary>
    public class MetaPropertyConverter : JsonConverter<MetaProperty>
    {
        /// <summary>
        /// Determines whether the converter can handle the specified type.
        /// </summary>
        /// <param name="typeToConvert">The type to inspect.</param>
        /// <returns><see langword="true"/> when the type derives from <see cref="MetaProperty"/>.</returns>
        public override bool CanConvert(Type typeToConvert)
        {
            return typeToConvert.IsAssignableTo(typeof(MetaProperty));
        }

        private const string VALUE_PROPERTY_NAME = "Value";

        /// <summary>
        /// Deserializes a JSON object into the metadata property subtype indicated by its type.
        /// </summary>
        /// <param name="reader">The JSON reader positioned at the property object.</param>
        /// <param name="typeToConvert">The requested target type.</param>
        /// <param name="options">The serializer options to use.</param>
        /// <returns>The deserialized metadata property.</returns>
        public override MetaProperty? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.StartObject)
            {
                throw new JsonException("Expected StartObject token");
            }

            using JsonDocument doc = JsonDocument.ParseValue(ref reader);
            JsonElement root = doc.RootElement;

            string typeName = options.PropertyNamingPolicy?.ConvertName(nameof(MetaProperty.Type)) ?? nameof(MetaProperty.Type);
            MetaPropertyType type = root.GetProperty(typeName, options).Deserialize<MetaPropertyType>(options);

            string valuePropertyName = options.PropertyNamingPolicy?.ConvertName(VALUE_PROPERTY_NAME) ?? VALUE_PROPERTY_NAME;

            switch (type)
            {
                case MetaPropertyType.Text:
                    string stringValue = root.GetProperty(valuePropertyName, options).GetString()
                        ?? throw new JsonException("Error reading string property, property named value not found.");
                    return new StringProperty(stringValue);
                case MetaPropertyType.MultilanguageText:
                    MultilanguageString multilanguageString = root.GetProperty(valuePropertyName, options)
                        .Deserialize<MultilanguageString>(options)
                        ?? throw new JsonException("Error reading multilanguage string property, property named value not found.");
                    return new MultilanguageStringProperty(multilanguageString);
                case MetaPropertyType.Numeric:
                    double numericValue = root.GetProperty(valuePropertyName, options).GetDouble();
                    return new NumericProperty(numericValue);
                case MetaPropertyType.Boolean:
                    bool booleanValue = root.GetProperty(valuePropertyName, options).GetBoolean();
                    return new BooleanProperty(booleanValue);
                case MetaPropertyType.DateTime:
                    DateTime dateTimeValue = root.GetProperty(valuePropertyName, options).GetDateTime();
                    return new DateTimeProperty(dateTimeValue);
                case MetaPropertyType.TextArray:
                    List<string> strings = root.GetProperty(valuePropertyName, options)
                        .Deserialize<List<string>>(options) ?? throw new JsonException("Error reading string list property, property named value not found.");
                    return new StringListProperty(strings);
                case MetaPropertyType.MultilanguageTextArray:
                    List<MultilanguageString> multilanguageStrings = root.GetProperty(valuePropertyName, options)
                        .Deserialize<List<MultilanguageString>>(options)
                        ?? throw new JsonException("Error reading multilanguage string list property, property named value not found.");
                    return new MultilanguageStringListProperty(multilanguageStrings);
                default:
                    throw new NotSupportedException($"MetaProperty of type {type} is not supported.");
            }
        }

        /// <summary>
        /// Serializes a metadata property with its type and value.
        /// </summary>
        /// <param name="writer">The JSON writer to write to.</param>
        /// <param name="value">The metadata property to serialize.</param>
        /// <param name="options">The serializer options to use.</param>
        public override void Write(Utf8JsonWriter writer, MetaProperty value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            string propertyName = options.PropertyNamingPolicy?.ConvertName(nameof(value.Type)) ?? nameof(value.Type);
            writer.WritePropertyName(propertyName);
            writer.WriteStringValue(value.Type.ToString());
            string valuePropertyName = options.PropertyNamingPolicy?.ConvertName(VALUE_PROPERTY_NAME) ?? VALUE_PROPERTY_NAME;
            writer.WritePropertyName(valuePropertyName);

            switch (value)
            {
                case StringProperty stringProperty:
                    JsonSerializer.Serialize(writer, stringProperty.Value, options);
                    break;
                case MultilanguageStringProperty mlsProperty:
                    JsonSerializer.Serialize(writer, mlsProperty.Value, options);
                    break;
                case StringListProperty stringListProperty:
                    JsonSerializer.Serialize(writer, stringListProperty.Value, options);
                    break;
                case MultilanguageStringListProperty mlsListProperty:
                    JsonSerializer.Serialize(writer, mlsListProperty.Value, options);
                    break;
                case NumericProperty numericProperty:
                    JsonSerializer.Serialize(writer, numericProperty.Value, options);
                    break;
                case BooleanProperty booleanProperty:
                    JsonSerializer.Serialize(writer, booleanProperty.Value, options);
                    break;
                case DateTimeProperty dateTimeProperty:
                    JsonSerializer.Serialize(writer, dateTimeProperty.Value, options);
                    break;
                default:
                    throw new NotSupportedException($"MetaProperty of type {value.Type} is not supported.");
            }

            writer.WriteEndObject();
        }
    }
}
