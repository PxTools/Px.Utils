using Px.Utils.Models.Metadata.Enums;
using Px.Utils.Serializers.Json;
using System.Text.Json.Serialization;

namespace Px.Utils.Models.Metadata.MetaProperties
{
    /// <summary>
    /// Class for representing a boolean property of a px-file.
    /// </summary>
    /// <param name="value">The Boolean value of the property.</param>
    [JsonConverter(typeof(MetaPropertyConverter))]
    public class BooleanProperty(bool value) : MetaProperty()
    {
        /// <summary>
        /// Gets the Boolean value of the property.
        /// </summary>
        public bool Value { get; private set; } = value;

        /// <summary>
        /// Gets the metadata property type.
        /// </summary>
        public override MetaPropertyType Type => MetaPropertyType.Boolean;
    }
}
