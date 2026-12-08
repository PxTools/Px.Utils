using System.Text.Json.Serialization;

namespace Px.Utils.Models.Metadata.Enums
{
    /// <summary>
    /// Enum for the period between two time dimension values
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum TimeDimensionInterval
    {
        /// <summary>One-year intervals.</summary>
        Year,
        /// <summary>Half-year intervals.</summary>
        HalfYear,
        /// <summary>Quarter-year intervals.</summary>
        Quarter,
        /// <summary>Monthly intervals.</summary>
        Month,
        /// <summary>Weekly intervals.</summary>
        Week,
        /// <summary>A regular interval not represented by another value.</summary>
        Other,
        /// <summary>Intervals that do not follow a regular schedule.</summary>
        Irregular
    }
}
