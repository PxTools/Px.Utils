using Px.Utils.BinaryData.ValueConverters;
using Px.Utils.Models.Data;
using Px.Utils.Models.Data.DataValue;

namespace Px.Utils.UnitTests.BinaryData.ValueConverters
{
    [TestClass]
    public class BinaryValueCodecSentinelTests
    {
        [TestMethod]
        [DataRow(BinaryValueCodecType.Int16Codec, 2, 32761L)]
        [DataRow(BinaryValueCodecType.UInt16Codec, 2, 65529L)]
        [DataRow(BinaryValueCodecType.Int24Codec, 3, 8388601L)]
        [DataRow(BinaryValueCodecType.UInt24Codec, 3, 16777209L)]
        [DataRow(BinaryValueCodecType.Int32Codec, 4, 2147483641L)]
        [DataRow(BinaryValueCodecType.UInt32Codec, 4, 4294967289L)]
        [DataRow(BinaryValueCodecType.FloatCodec, 4, 1L)]
        [DataRow(BinaryValueCodecType.DoubleCodec, 8, 1L)]
        public void WriteReadAllSentinelsPreservesLittleEndianWireFormat(BinaryValueCodecType codecType, int byteCount, long sentinelStart)
        {
            IBinaryValueCodec codec = CreateCodec(codecType);
            DataValueType[] types =
            [
                DataValueType.Missing, DataValueType.CanNotRepresent, DataValueType.Confidential,
                DataValueType.NotAcquired, DataValueType.NotAsked, DataValueType.Empty, DataValueType.Nill
            ];
            DoubleDataValue[] input = [.. types.Select(type => new DoubleDataValue(0, type))];
            byte[] expected = new byte[types.Length * byteCount];
            for (int i = 0; i < types.Length; i++)
            {
                for (int j = 0; j < byteCount; j++)
                {
                    expected[i * byteCount + j] = (byte)((sentinelStart + i) >> (j * 8));
                }
            }

            using MemoryStream stream = new();
            codec.Write(input, stream);

            CollectionAssert.AreEqual(expected, stream.ToArray());
            DoubleDataValue[] doubles = new DoubleDataValue[types.Length];
            DecimalDataValue[] decimals = new DecimalDataValue[types.Length];
            codec.Read(expected, doubles);
            codec.Read(expected, decimals);
            for (int i = 0; i < types.Length; i++)
            {
                Assert.AreEqual(types[i], doubles[i].Type);
                Assert.AreEqual(types[i], decimals[i].Type);
            }
        }

        [TestMethod]
        [DataRow(BinaryValueCodecType.Int16Codec)]
        [DataRow(BinaryValueCodecType.UInt16Codec)]
        [DataRow(BinaryValueCodecType.Int24Codec)]
        [DataRow(BinaryValueCodecType.UInt24Codec)]
        [DataRow(BinaryValueCodecType.Int32Codec)]
        [DataRow(BinaryValueCodecType.UInt32Codec)]
        [DataRow(BinaryValueCodecType.FloatCodec)]
        [DataRow(BinaryValueCodecType.DoubleCodec)]
        public void WriteUnknownValueTypeThrowsArgumentOutOfRangeException(BinaryValueCodecType codecType)
        {
            IBinaryValueCodec codec = CreateCodec(codecType);
            DoubleDataValue[] input = [new(0, (DataValueType)255)];
            using MemoryStream stream = new();

            ArgumentOutOfRangeException exception = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => codec.Write(input, stream));

            Assert.AreEqual("type", exception.ParamName);
            Assert.AreEqual(0, stream.Length);
        }

        private static IBinaryValueCodec CreateCodec(BinaryValueCodecType codecType)
        {
            return codecType switch
            {
                BinaryValueCodecType.Int16Codec => new Int16Codec(),
                BinaryValueCodecType.UInt16Codec => new UInt16Codec(),
                BinaryValueCodecType.Int24Codec => new Int24Codec(),
                BinaryValueCodecType.UInt24Codec => new UInt24Codec(),
                BinaryValueCodecType.Int32Codec => new Int32Codec(),
                BinaryValueCodecType.UInt32Codec => new UInt32Codec(),
                BinaryValueCodecType.FloatCodec => new FloatCodec(),
                BinaryValueCodecType.DoubleCodec => new DoubleCodec(),
                _ => throw new ArgumentOutOfRangeException(nameof(codecType))
            };
        }
    }
}
