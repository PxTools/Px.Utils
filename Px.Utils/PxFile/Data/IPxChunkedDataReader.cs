using Px.Utils.Models.Data.DataValue;
using Px.Utils.Models.Metadata;

namespace Px.Utils.PxFile.Data
{
    /// <summary>
    /// Reads selected PX data values in bounded chunks.
    /// </summary>
    /// <remarks>
    /// Chunk memory is owned by the reader and may be reused as soon as the callback returns or, for async callbacks,
    /// its returned <see cref="ValueTask"/> completes. Copy values that must be retained. Do not start another read on
    /// the same reader from a callback.
    /// </remarks>
    public interface IPxChunkedDataReader
    {
        /// <summary>Reads selected values as doubles and delivers them in chunks.</summary>
        void ReadUnsafeDoublesInChunks(
            Action<ReadOnlyMemory<double>> consume,
            IMatrixMap target,
            IMatrixMap complete,
            double[] missingValueEncodings,
            int chunkSize = 2048);

        /// <summary>Reads selected values as typed doubles and delivers them in chunks.</summary>
        void ReadDoubleDataValuesInChunks(
            Action<ReadOnlyMemory<DoubleDataValue>> consume,
            IMatrixMap target,
            IMatrixMap complete,
            int chunkSize = 2048);

        /// <summary>Reads selected values as decimals and delivers them in chunks.</summary>
        void ReadDecimalDataValuesInChunks(
            Action<ReadOnlyMemory<DecimalDataValue>> consume,
            IMatrixMap target,
            IMatrixMap complete,
            int chunkSize = 2048);

        /// <summary>Asynchronously reads selected values as doubles and delivers them in chunks.</summary>
        Task ReadUnsafeDoublesInChunksAsync(
            Func<ReadOnlyMemory<double>, CancellationToken, ValueTask> consume,
            IMatrixMap target,
            IMatrixMap complete,
            double[] missingValueEncodings,
            int chunkSize = 2048,
            CancellationToken cancellationToken = default);

        /// <summary>Asynchronously reads selected values as typed doubles and delivers them in chunks.</summary>
        Task ReadDoubleDataValuesInChunksAsync(
            Func<ReadOnlyMemory<DoubleDataValue>, CancellationToken, ValueTask> consume,
            IMatrixMap target,
            IMatrixMap complete,
            int chunkSize = 2048,
            CancellationToken cancellationToken = default);

        /// <summary>Asynchronously reads selected values as decimals and delivers them in chunks.</summary>
        Task ReadDecimalDataValuesInChunksAsync(
            Func<ReadOnlyMemory<DecimalDataValue>, CancellationToken, ValueTask> consume,
            IMatrixMap target,
            IMatrixMap complete,
            int chunkSize = 2048,
            CancellationToken cancellationToken = default);
    }
}
