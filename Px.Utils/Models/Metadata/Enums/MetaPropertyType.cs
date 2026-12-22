using System.Text.Json.Serialization;

namespace Px.Utils.Models.Metadata.Enums
{
    /// <summary>
    /// Identifies the value representation used by a metadata property.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum MetaPropertyType
    {
        /// <summary>A single string.</summary>
        Text,
        /// <summary>A string translated into multiple languages.</summary>
        MultilanguageText,
        /// <summary>A numeric value.</summary>
        Numeric,
        /// <summary>A Boolean value.</summary>
        Boolean,
        /// <summary>A list of strings without language information.</summary>
        TextArray,
        /// <summary>A list of strings translated into multiple languages.</summary>
        MultilanguageTextArray,
        /// <summary>A date and time value.</summary>
        DateTime,
    }
}
