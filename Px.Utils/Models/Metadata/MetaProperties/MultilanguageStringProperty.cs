using Px.Utils.Language;
using Px.Utils.Models.Metadata.Enums;
using Px.Utils.Serializers.Json;
using System.Text.Json.Serialization;

namespace Px.Utils.Models.Metadata.MetaProperties
{
    /// <summary>
    /// Class for px-file properties that are strings with translations in multiple languages.
    /// </summary>
    /// <param name="value">All translations.</param>
    [JsonConverter(typeof(MetaPropertyConverter))]
    public class MultilanguageStringProperty(MultilanguageString value) : MetaProperty()
    {
        /// <summary>
        /// Gets the property's translated string value.
        /// </summary>
        public MultilanguageString Value { get; private set; } = value;

        /// <summary>
        /// Gets the metadata property type.
        /// </summary>
        public override MetaPropertyType Type => MetaPropertyType.MultilanguageText;
    }
}
