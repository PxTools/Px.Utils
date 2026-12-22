using Px.Utils.Models.Data.DataValue;
using System.Buffers;

namespace Px.Utils.BinaryData.ValueConverters
{
    /// <summary>
    /// Base class for binary value codecs with shared write logic.
    /// </summary>
    /// <param name="byteCount">The size in bytes of each encoded element.</param>
    /// <param name="bufferBytes">The buffer size in bytes.</param>
    public abstract class BinaryValueCodecBase(int byteCount, int bufferBytes)
    {
        private readonly int _bufferBytes = Math.Max(byteCount, bufferBytes);
        private const int MinElementsPerChunk = 1;

        /// <summary>
        /// Writes a span of <see cref="DoubleDataValue"/> values to the output stream using the codec's encoding.
        /// </summary>
        /// <param name="input">Input values to encode.</param>
        /// <param name="output">Destination stream to write to.</param>
        public void Write(ReadOnlySpan<DoubleDataValue> input, Stream output)
        {
            ArgumentNullException.ThrowIfNull(output);

            byte[] buffer = ArrayPool<byte>.Shared.Rent(_bufferBytes);
            try
            {
                int maxElems = Math.Max(MinElementsPerChunk, buffer.Length / byteCount);
                int i = 0;
                int count = input.Length;
                while (i < count)
                {
                    int elements = Math.Min(count - i, maxElems);
                    int totalBytes = elements * byteCount;
                    Encode(input.Slice(i, elements), buffer.AsSpan(0, totalBytes));
                    output.Write(buffer, 0, totalBytes);
                    i += elements;
                }
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer);
            }
        }

        /// <summary>Encodes values and writes them asynchronously to the destination stream.</summary>
        /// <param name="input">The values to encode.</param>
        /// <param name="output">The destination stream.</param>
        /// <param name="cancellationToken">A token that can cancel the write.</param>
        public async ValueTask WriteAsync(ReadOnlyMemory<DoubleDataValue> input, Stream output, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(output);
            cancellationToken.ThrowIfCancellationRequested();
            if (input.IsEmpty) return;

            byte[] buffer = ArrayPool<byte>.Shared.Rent(_bufferBytes);
            try
            {
                int maxElements = buffer.Length / byteCount;
                while (!input.IsEmpty)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    int elements = Math.Min(input.Length, maxElements);
                    Memory<byte> encoded = buffer.AsMemory(0, elements * byteCount);
                    Encode(input.Span[..elements], encoded.Span);
                    await output.WriteAsync(encoded, cancellationToken).ConfigureAwait(false);
                    input = input[elements..];
                }
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer);
            }
        }

        private void Encode(ReadOnlySpan<DoubleDataValue> input, Span<byte> output)
        {
            for (int i = 0; i < input.Length; i++)
            {
                WriteEncodedValue(output, i * byteCount, input[i]);
            }
        }

        /// <summary>
        /// Encodes and writes the value to the buffer at the specified offset.
        /// </summary>
        /// <param name="buffer">The buffer to write to.</param>
        /// <param name="offset">The offset in the buffer.</param>
        /// <param name="value">The value to encode and write.</param>
        protected abstract void WriteEncodedValue(Span<byte> buffer, int offset, DoubleDataValue value);
    }
}
