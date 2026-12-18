using Px.Utils.BinaryData.ValueConverters;
using Px.Utils.Models.Data;
using Px.Utils.Models.Data.DataValue;

namespace Px.Utils.UnitTests.BinaryData.ValueConverters
{
    [TestClass]
    public class BinaryValueCodecSelectorTests
    {
        [TestMethod]
        public void CreateBestCodecNoInputReturnsUInt16()
        {
            BinaryValueCodecSelector selector = new();
            IBinaryValueCodec codec = selector.CreateCodec();
            Assert.IsInstanceOfType<UInt16Codec>(codec);
        }

        [TestMethod]
        public void CreateBestCodecIntegersNonNegativeWithinUInt16ReturnsUInt16()
        {
            BinaryValueCodecSelector selector = new();
            DoubleDataValue[] chunk =
            [
                new DoubleDataValue(0, DataValueType.Exists),
                new DoubleDataValue(123, DataValueType.Exists),
                new DoubleDataValue(10000, DataValueType.Exists),
                new DoubleDataValue(65527, DataValueType.Exists) // strictly below UInt16 Missing sentinel (65529)
            ];
            selector.Process(chunk);
            IBinaryValueCodec codec = selector.CreateCodec();
            Assert.IsInstanceOfType<UInt16Codec>(codec);
        }

        [TestMethod]
        public void CreateBestCodecNonNegativeAtUInt16MissingReturnsUInt24()
        {
            BinaryValueCodecSelector selector = new();
            DoubleDataValue[] chunk =
            [
                new DoubleDataValue(UInt16Codec.SentinelStart, DataValueType.Exists)
            ];
            selector.Process(chunk);
            IBinaryValueCodec codec = selector.CreateCodec();
            Assert.IsInstanceOfType<UInt24Codec>(codec);
        }

        [TestMethod]
        public void CreateBestCodecNonNegativeAtUInt24MissingReturnsUInt32()
        {
            BinaryValueCodecSelector selector = new();
            DoubleDataValue[] chunk =
            [
                new DoubleDataValue(UInt24Codec.SentinelStart, DataValueType.Exists)
            ];
            selector.Process(chunk);
            IBinaryValueCodec codec = selector.CreateCodec();
            Assert.IsInstanceOfType<UInt32Codec>(codec);
        }

        [TestMethod]
        public void CreateBestCodecIntegersWithNegativesWithinInt16ReturnsInt16()
        {
            BinaryValueCodecSelector selector = new();
            DoubleDataValue[] chunk =
            [
                new DoubleDataValue(-10, DataValueType.Exists),
                new DoubleDataValue(0, DataValueType.Exists),
                new DoubleDataValue(100, DataValueType.Exists)
            ];
            selector.Process(chunk);
            IBinaryValueCodec codec = selector.CreateCodec();
            Assert.IsInstanceOfType<Int16Codec>(codec);
        }

        [TestMethod]
        public void CreateBestCodecNegativeWithMaxAtInt16MissingReturnsInt24()
        {
            BinaryValueCodecSelector selector = new();
            DoubleDataValue[] chunk =
            [
                new DoubleDataValue(-1, DataValueType.Exists),
                new DoubleDataValue(Int16Codec.SentinelStart, DataValueType.Exists)
            ];
            selector.Process(chunk);
            IBinaryValueCodec codec = selector.CreateCodec();
            Assert.IsInstanceOfType<Int24Codec>(codec);
        }

        [TestMethod]
        public void CreateBestCodecIntegersNonNegativeWithinUInt24ReturnsUInt24()
        {
            BinaryValueCodecSelector selector = new();
            DoubleDataValue[] chunk =
            [
                new DoubleDataValue(10000000, DataValueType.Exists), // 10,000,000 < 16,777,209 (Missing sentinel)
                new DoubleDataValue(1, DataValueType.Exists)
            ];
            selector.Process(chunk);
            IBinaryValueCodec codec = selector.CreateCodec();
            Assert.IsInstanceOfType<UInt24Codec>(codec);
        }

        [TestMethod]
        public void CreateBestCodecIntegersWithNegativesWithinInt24ReturnsInt24()
        {
            BinaryValueCodecSelector selector = new();
            DoubleDataValue[] chunk =
            [
                new DoubleDataValue(-100, DataValueType.Exists),
                new DoubleDataValue(32766, DataValueType.Exists)
            ];
            selector.Process(chunk);
            IBinaryValueCodec codec = selector.CreateCodec();
            Assert.IsInstanceOfType<Int24Codec>(codec);
        }

        [TestMethod]
        public void CreateBestCodecIntegersLargeNonNegativeReturnsUInt32()
        {
            BinaryValueCodecSelector selector = new();
            DoubleDataValue[] chunk =
            [
                new DoubleDataValue(20000000, DataValueType.Exists), // > UInt24 Missing sentinel
                new DoubleDataValue(0, DataValueType.Exists)
            ];
            selector.Process(chunk);
            IBinaryValueCodec codec = selector.CreateCodec();
            Assert.IsInstanceOfType<UInt32Codec>(codec);
        }

        [TestMethod]
        public void CreateBestCodecIntegersWithLargeNegativeReturnsInt32()
        {
            BinaryValueCodecSelector selector = new();
            DoubleDataValue[] chunk =
            [
                new DoubleDataValue(-9000000, DataValueType.Exists), // < -8,388,608
                new DoubleDataValue(123, DataValueType.Exists)
            ];
            selector.Process(chunk);
            IBinaryValueCodec codec = selector.CreateCodec();
            Assert.IsInstanceOfType<Int32Codec>(codec);
        }

        [TestMethod]
        public void CreateBestCodecNonIntegersFloatExactReturnsFloat()
        {
            BinaryValueCodecSelector selector = new();
            DoubleDataValue[] chunk =
            [
                new DoubleDataValue(1.5, DataValueType.Exists),
                new DoubleDataValue(2.25, DataValueType.Exists)
            ];
            selector.Process(chunk);
            IBinaryValueCodec codec = selector.CreateCodec();
            Assert.IsInstanceOfType<FloatCodec>(codec);
        }

        [TestMethod]
        public void CreateBestCodecNonIntegersNotFloatExactReturnsDouble()
        {
            BinaryValueCodecSelector selector = new();
            DoubleDataValue[] chunk =
            [
                new DoubleDataValue(Math.PI, DataValueType.Exists)
            ];
            selector.Process(chunk);
            IBinaryValueCodec codec = selector.CreateCodec();
            Assert.IsInstanceOfType<DoubleCodec>(codec);
        }

        [TestMethod]
        public void CreateBestCodecValueAdjacentToFloatValueReturnsDouble()
        {
            BinaryValueCodecSelector selector = new();
            DoubleDataValue[] values = [new(Math.BitIncrement(1.5), DataValueType.Exists)];

            selector.Process(values);

            Assert.AreEqual(BinaryValueCodecType.DoubleCodec, selector.GetCodecType());
        }

        [TestMethod]
        public void ProcessTinyNonIntegerIsConsideredInteger()
        {
            BinaryValueCodecSelector selector = new();
            DoubleDataValue[] chunk =
            [
                new DoubleDataValue(5.0 * float.Epsilon, DataValueType.Exists)
            ];
            selector.Process(chunk);
            IBinaryValueCodec codec = selector.CreateCodec();
            Assert.IsInstanceOfType<UInt16Codec>(codec); // non-negative tiny is treated as integer and falls to UInt16 by default
        }

        [TestMethod]
        public void CreateBestCodecMultipleSpansAccumulateReturnsFloat()
        {
            BinaryValueCodecSelector selector = new();
            DoubleDataValue[] chunk1 =
            [
                new DoubleDataValue(1, DataValueType.Exists),
                new DoubleDataValue(2, DataValueType.Exists)
            ];
            DoubleDataValue[] chunk2 =
            [
                new DoubleDataValue(3.5, DataValueType.Exists)
            ];
            selector.Process(chunk1);
            selector.Process(chunk2);
            IBinaryValueCodec codec = selector.CreateCodec();
            Assert.IsInstanceOfType<FloatCodec>(codec);
        }

        [TestMethod]
        public void CreateBestCodecNaNForcesDouble()
        {
            BinaryValueCodecSelector selector = new();
            DoubleDataValue[] chunk =
            [
                new DoubleDataValue(double.NaN, DataValueType.Exists)
            ];
            selector.Process(chunk);
            IBinaryValueCodec codec = selector.CreateCodec();
            Assert.IsInstanceOfType<DoubleCodec>(codec);
        }

        [TestMethod]
        public void CreateBestCodecInfinityForcesDouble()
        {
            BinaryValueCodecSelector selector = new();
            DoubleDataValue[] chunk =
            [
                new DoubleDataValue(double.PositiveInfinity, DataValueType.Exists)
            ];
            selector.Process(chunk);
            IBinaryValueCodec codec = selector.CreateCodec();
            Assert.IsInstanceOfType<DoubleCodec>(codec);
        }

        [TestMethod]
        public void CreateBestCodecNegativeAtInt24MissingReturnsInt32()
        {
            BinaryValueCodecSelector selector = new();
            DoubleDataValue[] chunk =
            [
                new DoubleDataValue(-1, DataValueType.Exists),
                new DoubleDataValue(Int24Codec.SentinelStart, DataValueType.Exists)
            ];
            selector.Process(chunk);
            IBinaryValueCodec codec = selector.CreateCodec();
            Assert.IsInstanceOfType<Int32Codec>(codec);
        }

        [TestMethod]
        public void CreateBestCodecOnlySentinelsReturnsDefaultUInt16()
        {
            BinaryValueCodecSelector selector = new();
            DoubleDataValue[] chunk =
            [
                new DoubleDataValue(0, DataValueType.Missing),
                new DoubleDataValue(0, DataValueType.CanNotRepresent),
                new DoubleDataValue(0, DataValueType.Confidential)
            ];
            selector.Process(chunk);
            IBinaryValueCodec codec = selector.CreateCodec();
            Assert.IsInstanceOfType<UInt16Codec>(codec);
        }

        [TestMethod]
        public void CreateBestCodecDoubleSelectionIsStickyAcrossFurtherProcessCalls()
        {
            BinaryValueCodecSelector selector = new();
            DoubleDataValue[] chunk1 =
            [
                new DoubleDataValue(Math.PI, DataValueType.Exists)
            ];
            DoubleDataValue[] chunk2 =
            [
                new DoubleDataValue(1, DataValueType.Exists),
                new DoubleDataValue(2, DataValueType.Exists)
            ];
            selector.Process(chunk1);
            selector.Process(chunk2);
            IBinaryValueCodec codec = selector.CreateCodec();
            Assert.IsInstanceOfType<DoubleCodec>(codec);
        }

        [TestMethod]
        public void CreateBestCodecNonFloatExactIntegerThenFractionReturnsDouble()
        {
            BinaryValueCodecSelector selector = new();
            DoubleDataValue[] integer = [new(16_777_217, DataValueType.Exists)];
            DoubleDataValue[] fraction = [new(0.5, DataValueType.Exists)];

            selector.Process(integer);
            selector.Process(fraction);

            Assert.AreEqual(BinaryValueCodecType.DoubleCodec, selector.GetCodecType());
        }

        [TestMethod]
        public void CreateBestCodecFractionThenNonFloatExactIntegerReturnsDouble()
        {
            BinaryValueCodecSelector selector = new();
            DoubleDataValue[] fraction = [new(0.5, DataValueType.Exists)];
            DoubleDataValue[] integer = [new(16_777_217, DataValueType.Exists)];

            selector.Process(fraction);
            selector.Process(integer);

            Assert.AreEqual(BinaryValueCodecType.DoubleCodec, selector.GetCodecType());
        }

        [TestMethod]
        public void CreateBestCodecNonFloatExactIntegerAloneReturnsUInt32()
        {
            BinaryValueCodecSelector selector = new();
            DoubleDataValue[] integer = [new(16_777_217, DataValueType.Exists)];

            selector.Process(integer);

            Assert.AreEqual(BinaryValueCodecType.UInt32Codec, selector.GetCodecType());
        }

        [TestMethod]
        public void FloatSentinelValuesSelectDoubleToPreserveValues()
        {
            BinaryValueCodecSelector selector = new();
            DoubleDataValue[] input =
            [
                new(float.Epsilon, DataValueType.Exists),
                new(2 * (double)float.Epsilon, DataValueType.Exists),
                new(7 * (double)float.Epsilon, DataValueType.Exists),
                new(0.5, DataValueType.Exists)
            ];

            selector.Process(input);

            Assert.AreEqual(BinaryValueCodecType.DoubleCodec, selector.GetCodecType());
            IBinaryValueCodec codec = selector.CreateCodec();
            using MemoryStream stream = new();
            codec.Write(input, stream);

            DoubleDataValue[] output = new DoubleDataValue[input.Length];
            codec.Read(stream.ToArray(), output);

            for (int i = 0; i < input.Length; i++)
            {
                Assert.AreEqual(DataValueType.Exists, output[i].Type);
                Assert.AreEqual(input[i].UnsafeValue, output[i].UnsafeValue);
            }
        }

        [TestMethod]
        public void DoubleCodecMapsExistingValueInSentinelRangeToCanNotRepresent()
        {
            DoubleDataValue[] input =
            [
                new(double.Epsilon, DataValueType.Exists),
                new(7 * double.Epsilon, DataValueType.Exists),
                new(8 * double.Epsilon, DataValueType.Exists),
                new(16_777_217, DataValueType.Exists),
                new(0.5, DataValueType.Exists),
                new(0, DataValueType.Missing)
            ];
            BinaryValueCodecSelector selector = new();
            selector.Process(input);
            Assert.AreEqual(BinaryValueCodecType.DoubleCodec, selector.GetCodecType());

            IBinaryValueCodec codec = selector.CreateCodec();
            using MemoryStream stream = new();
            codec.Write(input, stream);

            DoubleDataValue[] output = new DoubleDataValue[input.Length];
            codec.Read(stream.ToArray(), output);

            Assert.AreEqual(DataValueType.CanNotRepresent, output[0].Type);
            Assert.AreEqual(DataValueType.CanNotRepresent, output[1].Type);
            Assert.AreEqual(DataValueType.Exists, output[2].Type);
            Assert.AreEqual(input[2].UnsafeValue, output[2].UnsafeValue);
            Assert.AreEqual(DataValueType.Exists, output[3].Type);
            Assert.AreEqual(input[3].UnsafeValue, output[3].UnsafeValue);
            Assert.AreEqual(DataValueType.Exists, output[4].Type);
            Assert.AreEqual(input[4].UnsafeValue, output[4].UnsafeValue);
            Assert.AreEqual(DataValueType.Missing, output[5].Type);
        }

        [TestMethod]
        public void SelectedCodecsRoundTripValuesAndDataValueTypes()
        {
            (BinaryValueCodecType CodecType, double[] Values)[] cases =
            [
                (BinaryValueCodecType.UInt16Codec, [0, UInt16Codec.SentinelStart - 1]),
                (BinaryValueCodecType.Int16Codec, [short.MinValue, -1, Int16Codec.SentinelStart - 1]),
                (BinaryValueCodecType.UInt24Codec, [UInt16Codec.SentinelStart, UInt24Codec.SentinelStart - 1]),
                (BinaryValueCodecType.Int24Codec, [-8388608, -1, Int24Codec.SentinelStart - 1]),
                (BinaryValueCodecType.UInt32Codec, [20_000_000, UInt32Codec.SentinelStart - 1]),
                (BinaryValueCodecType.Int32Codec, [-9_000_000, Int32Codec.SentinelStart - 1]),
                (BinaryValueCodecType.FloatCodec, [0.5, 2.25]),
                (BinaryValueCodecType.DoubleCodec, [Math.PI])
            ];

            foreach ((BinaryValueCodecType codecType, double[] values) in cases)
            {
                AssertSelectedCodecRoundTrips(codecType, values);
            }
        }

        [TestMethod]
        public void ValueThatRoundsIntoUInt16SentinelPromotesToUInt24()
        {
            AssertSelectedCodecRoundTrips(
                BinaryValueCodecType.UInt24Codec,
                [Math.BitDecrement((double)UInt16Codec.SentinelStart)]);
        }

        [TestMethod]
        public void UInt32LastOrdinaryValueSelectsUInt32()
        {
            AssertSelectedCodecRoundTrips(
                BinaryValueCodecType.UInt32Codec,
                [UInt32Codec.SentinelStart - 1]);
        }

        [TestMethod]
        public void UInt32FirstReservedValueSelectsDouble()
        {
            AssertSelectedCodecRoundTrips(
                BinaryValueCodecType.DoubleCodec,
                [UInt32Codec.SentinelStart]);
        }

        [TestMethod]
        public void Int32MinimumValueSelectsInt32()
        {
            AssertSelectedCodecRoundTrips(
                BinaryValueCodecType.Int32Codec,
                [int.MinValue, -1]);
        }

        [TestMethod]
        public void ValueBelowInt32MinimumSelectsDouble()
        {
            AssertSelectedCodecRoundTrips(
                BinaryValueCodecType.DoubleCodec,
                [-2_147_483_649, -1]);
        }

        [TestMethod]
        public void Int32FirstReservedValueWithNegativeValueSelectsDouble()
        {
            AssertSelectedCodecRoundTrips(
                BinaryValueCodecType.DoubleCodec,
                [-1, Int32Codec.SentinelStart]);
        }

        [TestMethod]
        public void MixedSignValuesBeyondInt32RangeSelectDouble()
        {
            AssertSelectedCodecRoundTrips(BinaryValueCodecType.DoubleCodec, [-1, 3_000_000_000]);
        }

        [TestMethod]
        public void CodecSelectionIsConsistentAcrossProcessBatchSplits()
        {
            (BinaryValueCodecType CodecType, double[] Values)[] cases =
            [
                (BinaryValueCodecType.DoubleCodec, [0.5, 16_777_217]),
                (BinaryValueCodecType.DoubleCodec, [-1, 3_000_000_000]),
                (BinaryValueCodecType.UInt24Codec, [Math.BitDecrement((double)UInt16Codec.SentinelStart)]),
                (BinaryValueCodecType.FloatCodec, [1, 2, 3.5])
            ];
            DoubleDataValue[] missingOnly = [new(0, DataValueType.Missing)];

            foreach ((BinaryValueCodecType expected, double[] values) in cases)
            {
                DoubleDataValue[] input = values
                    .Select(value => new DoubleDataValue(value, DataValueType.Exists))
                    .ToArray();

                BinaryValueCodecSelector singleBatch = new();
                singleBatch.Process(input);
                Assert.AreEqual(expected, singleBatch.GetCodecType());

                for (int split = 0; split <= input.Length; split++)
                {
                    BinaryValueCodecSelector splitBatches = new();
                    splitBatches.Process(ReadOnlySpan<DoubleDataValue>.Empty);
                    splitBatches.Process(missingOnly);
                    splitBatches.Process(input.AsSpan(0, split));
                    splitBatches.Process(ReadOnlySpan<DoubleDataValue>.Empty);
                    splitBatches.Process(input.AsSpan(split));

                    Assert.AreEqual(expected, splitBatches.GetCodecType());
                }
            }
        }

        private static void AssertSelectedCodecRoundTrips(BinaryValueCodecType expectedCodecType, double[] values)
        {
            DoubleDataValue[] input = new DoubleDataValue[values.Length + 2];
            for (int i = 0; i < values.Length; i++)
            {
                input[i] = new DoubleDataValue(values[i], DataValueType.Exists);
            }
            input[^2] = new DoubleDataValue(0, DataValueType.Missing);
            input[^1] = new DoubleDataValue(0, DataValueType.Confidential);

            BinaryValueCodecSelector selector = new();
            selector.Process(input);
            Assert.AreEqual(expectedCodecType, selector.GetCodecType());

            IBinaryValueCodec codec = selector.CreateCodec();
            using MemoryStream stream = new();
            codec.Write(input, stream);

            DoubleDataValue[] output = new DoubleDataValue[input.Length];
            codec.Read(stream.ToArray(), output);

            for (int i = 0; i < input.Length; i++)
            {
                Assert.AreEqual(input[i].Type, output[i].Type, $"Data value type at index {i}");
                if (input[i].Type != DataValueType.Exists)
                {
                    continue;
                }

                double expectedValue = input[i].UnsafeValue;
                if (IsIntegerCodec(expectedCodecType))
                {
                    expectedValue = Math.Round(expectedValue);
                    Assert.IsTrue(
                        Math.Abs(input[i].UnsafeValue - expectedValue) < BinaryValueCodecSelector.IntegerThreshold,
                        $"Input at index {i} must be within the integer threshold to allow rounding.");
                }

                Assert.AreEqual(expectedValue, output[i].UnsafeValue, $"Value at index {i}");
            }
        }

        private static bool IsIntegerCodec(BinaryValueCodecType codecType)
        {
            return codecType is BinaryValueCodecType.UInt16Codec
                or BinaryValueCodecType.Int16Codec
                or BinaryValueCodecType.UInt24Codec
                or BinaryValueCodecType.Int24Codec
                or BinaryValueCodecType.UInt32Codec
                or BinaryValueCodecType.Int32Codec;
        }
    }
}
