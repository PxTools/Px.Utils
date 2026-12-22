using Px.Utils.Models.Metadata.Enums;
using Px.Utils.Serializers.Json;
using System.Text.Json.Serialization;

namespace Px.Utils.Models.Metadata.MetaProperties
{
    /// <summary>
    /// Class representing a date and time property of a px-file.
    /// </summary>
    /// <param name="value">The date and time value of the property.</param>
    [JsonConverter(typeof(MetaPropertyConverter))]
    public class DateTimeProperty(DateTime value) : MetaProperty()
    {
        /// <summary>
        /// Gets the date and time value of the property.
        /// </summary>
        public DateTime Value { get; private set; } = value;

        /// <summary>
        /// Gets the metadata property type.
        /// </summary>
        public override MetaPropertyType Type => MetaPropertyType.DateTime;
    }
}
