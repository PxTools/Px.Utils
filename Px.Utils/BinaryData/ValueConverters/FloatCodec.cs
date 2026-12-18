using Px.Utils.Models.Data.DataValue;
using Px.Utils.Models.Data;
using System.Buffers.Binary;
using System.Runtime.CompilerServices;

namespace Px.Utils.BinaryData.ValueConverters
{
    /// <summary>
    /// Codec for reading and writing 32-bit floating point values with sentinel-based <see cref="DataValueType"/> mapping.
    /// </summary>
    /// <param name="bufferBytes">The size of the internal write buffer in bytes. The minimum effective size is <c>sizeof(float)</c>.</param>
    public sealed class FloatCodec(int bufferBytes = 64 * 1024) : BinaryValueCodecBase(ByteCount, bufferBytes), IAsyncBinaryValueCodec
    {
        /// <summary>
        /// The number of bytes per encoded value for this codec.
        /// </summary>
        public const int ByteCount = sizeof(float);
        static int IBinaryValueCodec.ByteCount => ByteCount;

        private const int MissingSentinelBits = 0x00000001;
        private const int NillSentinelBits = MissingSentinelBits + 6;

        /// <summary>
        /// Reads a single 32-bit little-endian encoded float value into a <see cref="DoubleDataValue"/>.
        /// </summary>
        /// <param name="bytes">A span containing at least 4 bytes (little-endian) representing a float.</param>
        /// <returns>The decoded <see cref="DoubleDataValue"/>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DoubleDataValue ReadOne(ReadOnlySpan<byte> bytes)
        {
            int bits = BinaryPrimitives.ReadInt32LittleEndian(bytes);
            float value = BitConverter.Int32BitsToSingle(bits);
            DataValueType type = MapFrom(value);
            return type == DataValueType.Exists
                ? new DoubleDataValue(value, DataValueType.Exists)
                : new DoubleDataValue(0, type);
        }

        /// <summary>
        /// Reads a single 32-bit little-endian encoded float value into a <see cref="DecimalDataValue"/>.
        /// </summary>
        /// <param name="bytes">A span containing at least 4 bytes (little-endian) representing a float.</param>
        /// <returns>The decoded <see cref="DecimalDataValue"/>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DecimalDataValue ReadOneAsDecimal(ReadOnlySpan<byte> bytes)
        {
            int bits = BinaryPrimitives.ReadInt32LittleEndian(bytes);
            float value = BitConverter.Int32BitsToSingle(bits);
            DataValueType type = MapFrom(value);
            return type == DataValueType.Exists
                ? new DecimalDataValue((decimal)value, DataValueType.Exists)
                : new DecimalDataValue(0, type);
        }

        /// <summary>
        /// Reads 32-bit little-endian encoded float values from input bytes into a span of <see cref="DoubleDataValue"/>.
        /// </summary>
        /// <param name="input">Source bytes to decode.</param>
        /// <param name="output">Destination span for decoded values.</param>
        public void Read(ReadOnlySpan<byte> input, Span<DoubleDataValue> output)
        {
            int count = Math.Min(input.Length / ByteCount, output.Length);
            for (int i = 0; i < count; i++)
            {
                output[i] = ReadOne(input.Slice(i * ByteCount, ByteCount));
            }
        }

        /// <summary>
        /// Reads 32-bit little-endian encoded float values from input bytes into a span of <see cref="DecimalDataValue"/>.
        /// </summary>
        /// <param name="input">Source bytes to decode.</param>
        /// <param name="output">Destination span for decoded values.</param>
        public void Read(ReadOnlySpan<byte> input, Span<DecimalDataValue> output)
        {
            int count = Math.Min(input.Length / ByteCount, output.Length);
            for (int i = 0; i < count; i++)
            {
                output[i] = ReadOneAsDecimal(input.Slice(i * ByteCount, ByteCount));
            }
        }

        /// <summary>
        /// Encodes and writes a <see cref="DoubleDataValue"/> to the buffer at the specified offset using 32-bit little-endian encoding.
        /// If the value type is <see cref="DataValueType.Exists"/>, it is cast and encoded as a 32-bit float, unless it collides with the sentinel range,
        /// in which case it is mapped to <see cref="DataValueType.CanNotRepresent"/>. Otherwise, the value is mapped to its corresponding sentinel.
        /// </summary>
        /// <param name="buffer">The buffer to write to.</param>
        /// <param name="offset">The offset in the buffer.</param>
        /// <param name="value">The value to encode and write.</param>
        protected override void WriteEncodedValue(Span<byte> buffer, int offset, DoubleDataValue value)
        {
            int bits;
            if (value.Type == DataValueType.Exists)
            {
                bits = BitConverter.SingleToInt32Bits((float)value.UnsafeValue);
                if (IsSentinelBits(bits))
                {
                    bits = BitConverter.SingleToInt32Bits(MapTo(DataValueType.CanNotRepresent));
                }
            }
            else
            {
                bits = BitConverter.SingleToInt32Bits(MapTo(value.Type));
            }

            BinaryPrimitives.WriteInt32LittleEndian(buffer.Slice(offset, ByteCount), bits);
        }

        internal static bool IsSentinelBits(int bits)
        {
            return bits >= MissingSentinelBits && bits <= NillSentinelBits;
        }

        /// <summary>
        /// Maps a <see cref="DataValueType"/> to its corresponding sentinel value for this codec.
        /// </summary>
        /// <param name="type">The <see cref="DataValueType"/> to map.</param>
        /// <returns>The corresponding sentinel value as a <see cref="float"/>.</returns>
        private static float MapTo(DataValueType type)
        {
            return BitConverter.Int32BitsToSingle(MissingSentinelBits + SentinelValueMapping.GetOffset(type));
        }

        /// <summary>
        /// Maps a sentinel value to its corresponding <see cref="DataValueType"/> for this codec.
        /// </summary>
        /// <param name="value">The sentinel value to map.</param>
        /// <returns>The corresponding <see cref="DataValueType"/>.</returns>
        private static DataValueType MapFrom(float value)
        {
            int bits = BitConverter.SingleToInt32Bits(value);
            if (IsSentinelBits(bits))
            {
                return SentinelValueMapping.GetType(bits - MissingSentinelBits);
            }
            return DataValueType.Exists;
        }
    }
}