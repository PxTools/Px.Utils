using Px.Utils.Models.Data.DataValue;

namespace Px.Utils.BinaryData.ValueConverters
{
    /// <summary>
    /// A binary value codec that also supports asynchronous stream output.
    /// </summary>
    public interface IAsyncBinaryValueCodec : IBinaryValueCodec
    {
        /// <summary>Encodes values and writes them asynchronously to the destination stream.</summary>
        /// <param name="input">The values to encode. The memory must remain valid until the operation completes.</param>
        /// <param name="output">The destination stream.</param>
        /// <param name="cancellationToken">A token that can cancel the write.</param>
        /// <returns>A task that completes when the input has been consumed and the bytes have been written.</returns>
        ValueTask WriteAsync(ReadOnlyMemory<DoubleDataValue> input, Stream output, CancellationToken cancellationToken = default);
    }
}
