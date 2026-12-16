using Px.Utils.Models.Data;
using Px.Utils.Models.Data.DataValue;

namespace Px.Utils.BinaryData.ValueConverters
{
    /// <summary>
    /// Selects an efficient <see cref="IBinaryValueCodec"/> implementation for a sequence of
    /// <see cref="DoubleDataValue"/> samples. Values are analyzed for range, sign, integer-ness,
    /// and exact single-precision representability without sentinel collisions. Feed values via <see cref="Process(ReadOnlySpan{DoubleDataValue})"/>
    /// and create the codec with <see cref="CreateCodec()"/>.
    /// </summary>
    public sealed class BinaryValueCodecSelector
    {
        /// <summary>
        /// Absolute tolerance for deciding whether a double value is treated as an integer
        /// when selecting integer codecs.
        /// </summary>
        public const double IntegerThreshold = 1e-9;

        private const double Int24MinExactValue = -8388608.0; // -2^23

        private bool _allIntegers = true;
        private bool _allValuesFloatRepresentable = true;
        // Including zero in the range preserves integer codec selection and covers the empty case.
        private double _minValue;
        private double _maxValue;
        private bool _requireDouble;

        /// <summary>
        /// Processes a span of values and updates internal statistics used for codec selection.
        /// Values with <see cref="DataValueType.Exists"/> are considered; others are ignored.
        /// Once the processed values include a non-integer and are not all exactly representable as floats,
        /// later calls do not scan their input.
        /// </summary>
        /// <param name="input">The values to analyze.</param>
        public void Process(ReadOnlySpan<DoubleDataValue> input)
        {
            for (int i = 0; i < input.Length && !_requireDouble; i++)
            {
                DoubleDataValue dv = input[i];
                if (dv.Type == DataValueType.Exists)
                {
                    ProcessValue(dv.UnsafeValue);
                }
            }
        }

        /// <summary>
        /// Determines the <see cref="BinaryValueCodecType"/> required to represent all values
        /// processed so far via <see cref="Process(ReadOnlySpan{DoubleDataValue})"/>. Values less than
        /// <see cref="IntegerThreshold"/> away from an integer may be rounded when an integer codec is selected,
        /// and values colliding with reserved sentinel representations are encoded as
        /// <see cref="DataValueType.CanNotRepresent"/>.
        /// </summary>
        /// <returns>
        /// The selected <see cref="BinaryValueCodecType"/>. If no values were processed, returns
        /// <see cref="BinaryValueCodecType.UInt16Codec"/>.
        /// </returns>
        public BinaryValueCodecType GetCodecType()
        {
            if (_requireDouble)
            {
                return BinaryValueCodecType.DoubleCodec;
            }

            if (!_allIntegers)
            {
                return _allValuesFloatRepresentable
                    ? BinaryValueCodecType.FloatCodec
                    : BinaryValueCodecType.DoubleCodec;
            }

            return GetIntegerCodecType();
        }

        private BinaryValueCodecType GetIntegerCodecType()
        {
            if (_minValue >= 0)
            {
                return GetUnsignedIntegerCodecType();
            }

            if (_minValue >= short.MinValue && _maxValue < Int16Codec.SentinelStart)
            {
                return BinaryValueCodecType.Int16Codec;
            }

            if (_minValue >= Int24MinExactValue && _maxValue < Int24Codec.SentinelStart)
            {
                return BinaryValueCodecType.Int24Codec;
            }

            return _minValue >= int.MinValue && _maxValue < Int32Codec.SentinelStart
                ? BinaryValueCodecType.Int32Codec
                : BinaryValueCodecType.DoubleCodec;
        }

        private BinaryValueCodecType GetUnsignedIntegerCodecType()
        {
            if (_maxValue < UInt16Codec.SentinelStart)
            {
                return BinaryValueCodecType.UInt16Codec;
            }

            if (_maxValue < UInt24Codec.SentinelStart)
            {
                return BinaryValueCodecType.UInt24Codec;
            }

            return _maxValue < UInt32Codec.SentinelStart
                ? BinaryValueCodecType.UInt32Codec
                : BinaryValueCodecType.DoubleCodec;
        }

        /// <summary>
        /// Creates a codec for all previously processed values. Values less than
        /// <see cref="IntegerThreshold"/> away from an integer may be rounded when an integer codec is selected,
        /// and values colliding with reserved sentinel representations are encoded as
        /// <see cref="DataValueType.CanNotRepresent"/>.
        /// If no values were processed, a <see cref="UInt16Codec"/> is returned by default.
        /// </summary>
        /// <returns>The selected <see cref="IBinaryValueCodec"/> instance.</returns>
        public IBinaryValueCodec CreateCodec()
        {
            return GetCodecType() switch
            {
                BinaryValueCodecType.UInt16Codec => new UInt16Codec(),
                BinaryValueCodecType.Int16Codec => new Int16Codec(),
                BinaryValueCodecType.UInt24Codec => new UInt24Codec(),
                BinaryValueCodecType.Int24Codec => new Int24Codec(),
                BinaryValueCodecType.UInt32Codec => new UInt32Codec(),
                BinaryValueCodecType.Int32Codec => new Int32Codec(),
                BinaryValueCodecType.FloatCodec => new FloatCodec(),
                BinaryValueCodecType.DoubleCodec => new DoubleCodec(),
                _ => throw new InvalidOperationException("Unsupported codec type."),
            };
        }

        private static bool IsEffectivelyInteger(double value)
        {
            if (!double.IsFinite(value))
            {
                return false;
            }

            double rounded = Math.Round(value);
            return Math.Abs(value - rounded) < IntegerThreshold;
        }

        private static bool CanUseFloatCodec(double value)
        {
#pragma warning disable S1244 // Float conversion must preserve the value exactly.
            if (!double.IsFinite(value))
            {
                return false;
            }

            float floatValue = (float)value;
            return (double)floatValue == value
                && !FloatCodec.IsSentinelBits(BitConverter.SingleToInt32Bits(floatValue));
#pragma warning restore S1244
        }

        private void ProcessValue(double value)
        {
            if (_allValuesFloatRepresentable && !CanUseFloatCodec(value))
            {
                _allValuesFloatRepresentable = false;
            }

            if (!IsEffectivelyInteger(value))
            {
                _allIntegers = false;
            }

            if (!_allIntegers)
            {
                if (!_allValuesFloatRepresentable)
                {
                    _requireDouble = true;
                }

                return;
            }

            double integerValue = Math.Round(value);
            if (integerValue < _minValue) _minValue = integerValue;
            if (integerValue > _maxValue) _maxValue = integerValue;
        }
    }
}
