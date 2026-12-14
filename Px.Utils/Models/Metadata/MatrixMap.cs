namespace Px.Utils.Models.Metadata
{
    /// <summary>
    /// Minimal representation of a matrix.
    /// Can be used to map a matrix from one structure to another.
    /// </summary>
    /// <param name="dimensionMaps">Maps for each dimension in the matrix</param>
    public class MatrixMap(List<IDimensionMap> dimensionMaps) : IMatrixMap
    {
        /// <summary>
        /// Gets the ordered dimension maps that define this matrix shape.
        /// </summary>
        public List<DimensionMap> DimensionMaps { get; } = [.. dimensionMaps.Select(dm => new DimensionMap(dm))];

        IReadOnlyList<IDimensionMap> IMatrixMap.DimensionMaps => DimensionMaps;
    }

    /// <summary>
    /// Minimal representation of a dimension.
    /// Can be used to map a dimension from one matrix to another.
    /// </summary>
    public class DimensionMap : IDimensionMap
    {
        /// <summary>
        /// Gets the dimension's unique code.
        /// </summary>
        public string Code { get; }

        /// <summary>
        /// Gets the value codes included in this dimension map, in order.
        /// </summary>
        public IReadOnlyList<string> ValueCodes { get; }

        /// <summary>
        /// Initializes a dimension map from a dimension code and ordered value codes.
        /// </summary>
        /// <param name="code">The dimension's unique code.</param>
        /// <param name="valueCodes">The value codes to include, in order.</param>
        public DimensionMap(string code, List<string> valueCodes)
        {
            Code = code;
            ValueCodes = valueCodes;
        }

        /// <summary>
        /// Initializes a copy of an existing dimension map.
        /// </summary>
        /// <param name="dimensionMap">The dimension map to copy.</param>
        public DimensionMap(IDimensionMap dimensionMap)
        {
            Code = dimensionMap.Code;
            ValueCodes = [.. dimensionMap.ValueCodes];
        }
    }
}
