using Px.Utils.Models.Data;

namespace Px.Utils.Models.Data.DataValue
{
    /// <summary>
    /// Structure representing one data point from a px file as a <see cref="double"/> value and its type.
    /// </summary>
    public readonly record struct DoubleDataValue : IDataValue<DoubleDataValue>
    {
        /// <summary>
        /// Numeric value of the data point when the type is <see cref="DataValueType.Exists"/>.
        /// Otherwise the value is undefined and using it will cause undefined behavior.
        /// </summary>
        public readonly double UnsafeValue { get; }

        /// <summary>
        /// Defines if the data point has a numeric value or if it is a missing value.
        /// </summary>
        public readonly DataValueType Type { get; }

        /// <summary>
        /// Initializes a data value with a double payload and its value type.
        /// </summary>
        /// <param name="value">The numeric payload.</param>
        /// <param name="type">The type of the data value.</param>
        public DoubleDataValue(double value, DataValueType type)
        {
            UnsafeValue = value;
            Type = type;
        }

        /// <summary>
        /// Gets the additive identity for an existing double data value.
        /// </summary>
        public static DoubleDataValue AdditiveIdentity => new(0, DataValueType.Exists);

        /// <summary>
        /// Gets the multiplicative identity for an existing double data value.
        /// </summary>
        public static DoubleDataValue MultiplicativeIdentity => new(1, DataValueType.Exists);

        /// <summary>
        /// Returns the unary plus of a data value, preserving non-existing value types.
        /// </summary>
        /// <param name="value">The value to return.</param>
        /// <returns>The unchanged value.</returns>
        public static DoubleDataValue operator +(DoubleDataValue value)
        {
            if (value.Type != DataValueType.Exists) return value;
            return new(+value.UnsafeValue, DataValueType.Exists);
        }

        /// <summary>
        /// Adds two data values, propagating missing-value types when either operand is not numeric.
        /// </summary>
        /// <param name="left">The first value.</param>
        /// <param name="right">The second value.</param>
        /// <returns>The sum, or the propagated missing-value type.</returns>
        public static DoubleDataValue operator +(DoubleDataValue left, DoubleDataValue right)
        {
            if (left.Type != DataValueType.Exists || right.Type != DataValueType.Exists)
            {
                if (left.Type == right.Type) return new(0, left.Type);
                return new(0, DataValueType.Missing);
            }
            return new(left.UnsafeValue + right.UnsafeValue, DataValueType.Exists);
        }

        /// <summary>
        /// Negates a data value, preserving non-existing value types.
        /// </summary>
        /// <param name="value">The value to negate.</param>
        /// <returns>The negated value.</returns>
        public static DoubleDataValue operator -(DoubleDataValue value)
        {
            if (value.Type != DataValueType.Exists) return value;
            return new(-value.UnsafeValue, DataValueType.Exists);
        }

        /// <summary>
        /// Subtracts two data values, propagating missing-value types when either operand is not numeric.
        /// </summary>
        /// <param name="left">The value to subtract from.</param>
        /// <param name="right">The value to subtract.</param>
        /// <returns>The difference, or the propagated missing-value type.</returns>
        public static DoubleDataValue operator -(DoubleDataValue left, DoubleDataValue right)
        {
            if (left.Type != DataValueType.Exists || right.Type != DataValueType.Exists)
            {
                if (left.Type == right.Type) return new(0, left.Type);
                return new(0, DataValueType.Missing);
            }
            return new(left.UnsafeValue - right.UnsafeValue, DataValueType.Exists);
        }

        /// <summary>
        /// Multiplies two data values, propagating missing-value types when either operand is not numeric.
        /// </summary>
        /// <param name="left">The first value.</param>
        /// <param name="right">The second value.</param>
        /// <returns>The product, or the propagated missing-value type.</returns>
        public static DoubleDataValue operator *(DoubleDataValue left, DoubleDataValue right)
        {
            if (left.Type != DataValueType.Exists || right.Type != DataValueType.Exists)
            {
                if (left.Type == right.Type) return new(0, left.Type);
                return new(0, DataValueType.Missing);
            }
            return new(left.UnsafeValue * right.UnsafeValue, DataValueType.Exists);
        }

        /// <summary>
        /// Divides two data values, propagating missing-value types when either operand is not numeric.
        /// </summary>
        /// <param name="left">The dividend.</param>
        /// <param name="right">The divisor.</param>
        /// <returns>The quotient, or the propagated missing-value type.</returns>
        public static DoubleDataValue operator /(DoubleDataValue left, DoubleDataValue right)
        {
            if (left.Type != DataValueType.Exists || right.Type != DataValueType.Exists)
            {
                if (left.Type == right.Type) return new(0, left.Type);
                return new(0, DataValueType.Missing);
            }
            if(Math.Abs(right.UnsafeValue) < Double.Epsilon) throw new DivideByZeroException();
            return new(left.UnsafeValue / right.UnsafeValue, DataValueType.Exists);
        }
    }
}
