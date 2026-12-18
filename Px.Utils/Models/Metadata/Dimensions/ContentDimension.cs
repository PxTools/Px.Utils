using Px.Utils.Language;
using Px.Utils.Models.Metadata.Enums;
using Px.Utils.Models.Metadata.MetaProperties;
using Px.Utils.Serializers.Json;
using System.Text.Json.Serialization;

namespace Px.Utils.Models.Metadata.Dimensions
{
    /// <summary>
    /// Class representing a content dimension.
    /// </summary>
    [JsonConverter(typeof(DimensionConverter))]
    public class ContentDimension : Dimension
    {
        /// <summary>
        /// List of editable dimension values that define the structure of the dimension.
        /// </summary>
        public override ContentValueList Values { get; }

        /// <summary>
        /// Initializes a content dimension from a list of content values.
        /// </summary>
        /// <param name="code">Unique code among the dimensions of the metadata matrix</param>
        /// <param name="name">Multilanguage name of the dimension</param>
        /// <param name="additionalProperties">Properties of the dimension, excluding the required properties</param>
        /// <param name="values">Ordered list of dimension values that define the structure of the dimension</param>
        [JsonConstructor]
        public ContentDimension(
            string code,
            MultilanguageString name,
            Dictionary<string, MetaProperty> additionalProperties,
            ContentValueList values
        ) : base(code, name, additionalProperties, values, DimensionType.Content)
        {
            Values = values;
        }

        /// <summary>
        /// Initializes a content dimension from an ordered list of content dimension values.
        /// </summary>
        /// <param name="code">Unique code among the dimensions of the metadata matrix</param>
        /// <param name="name">Multilanguage name of the dimension</param>
        /// <param name="additionalProperties">Properties of the dimension, excluding the required properties</param>
        /// <param name="values">Ordered list of dimension values that define the structure of the dimension</param>
        public ContentDimension(
            string code,
            MultilanguageString name,
            Dictionary<string, MetaProperty> additionalProperties,
            IReadOnlyList<ContentDimensionValue> values
        ) : base(code, name, additionalProperties, values, DimensionType.Content)
        {
            Values = new(values);
        }

        /// <summary>
        /// Creates a content dimension containing values in the order specified by a dimension map.
        /// </summary>
        /// <param name="map">The map that selects and orders dimension values.</param>
        /// <returns>A transformed content dimension.</returns>
        /// <exception cref="ArgumentException">A mapped value code is not present in this dimension.</exception>
        public override ContentDimension GetTransform(IDimensionMap map)
        {
            ContentValueList newValues = new(map.ValueCodes.Select(code =>
            {
                if (Values.OfType<ContentDimensionValue>().First(value => value.Code == code) is ContentDimensionValue value) return value;
                else throw new ArgumentException($"Value with code {code} not found in dimension");
            }));

            return new ContentDimension(Code, Name, AdditionalProperties, newValues);
        }
    }
}
