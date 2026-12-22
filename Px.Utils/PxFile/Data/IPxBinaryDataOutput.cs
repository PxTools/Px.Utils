using Px.Utils.BinaryData.ValueConverters;
using Px.Utils.Models.Metadata;

namespace Px.Utils.PxFile.Data
{
    /// <summary>
    /// Writes selected PX data values to a binary stream using a caller-supplied codec.
    /// </summary>
    public interface IPxBinaryDataOutput
    {
        /// <summary>Reads selected PX values and writes raw binary values using the supplied codec.</summary>
        /// <param name="destination">A writable stream distinct from the PX input. The reader does not flush or dispose it.</param>
        /// <param name="codec">The caller-selected codec.</param>
        /// <param name="target">The selection to read.</param>
        /// <param name="complete">The map describing the complete PX data section.</param>
        /// <param name="chunkSize">The maximum number of values passed to the codec per write.</param>
        /// <remarks>No header is written. If reading, encoding, or writing fails, already-written bytes are not rolled back and the destination may contain partial output.</remarks>
        void ReadBinaryDataValues(Stream destination, IBinaryValueCodec codec, IMatrixMap target, IMatrixMap complete, int chunkSize = 2048);

        /// <summary>Asynchronously reads selected PX values and writes raw binary values using the supplied codec.</summary>
        /// <param name="destination">A writable stream distinct from the PX input. The reader does not flush or dispose it.</param>
        /// <param name="codec">The caller-selected asynchronous codec.</param>
        /// <param name="target">The selection to read.</param>
        /// <param name="complete">The map describing the complete PX data section.</param>
        /// <param name="chunkSize">The maximum number of values passed to the codec per write.</param>
        /// <param name="cancellationToken">A token that can cancel reading and writing.</param>
        /// <remarks>No header is written. If reading, encoding, writing, or cancellation fails, already-written bytes are not rolled back and the destination may contain partial output.</remarks>
        Task ReadBinaryDataValuesAsync(
            Stream destination,
            IAsyncBinaryValueCodec codec,
            IMatrixMap target,
            IMatrixMap complete,
            int chunkSize = 2048,
            CancellationToken cancellationToken = default);
    }
}
