using Px.Utils.Models.Metadata.Enums;
using Px.Utils.Serializers.Json;
using System.Text.Json.Serialization;

namespace Px.Utils.Models.Metadata.MetaProperties
{
    /// <summary>
    /// Class representing a numeric property of a px-file.
    /// </summary>
    /// <param name="value">The numeric value of the property.</param>
    [JsonConverter(typeof(MetaPropertyConverter))]
    public class NumericProperty(double value) : MetaProperty()
    {
        /// <summary>
        /// Gets the numeric value of the property.
        /// </summary>
        public double Value { get; private set; } = value;

        /// <summary>
        /// Gets the metadata property type.
        /// </summary>
        public override MetaPropertyType Type => MetaPropertyType.Numeric;
    }
}
