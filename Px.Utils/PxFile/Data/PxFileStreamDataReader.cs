using Px.Utils.BinaryData.ValueConverters;
using Px.Utils.Models.Data.DataValue;
using Px.Utils.Models.Metadata;
using Px.Utils.Models.Metadata.ExtensionMethods;

namespace Px.Utils.PxFile.Data
{
    /// <summary>
    /// Used to read the data section of a PX file from a stream.
    /// Stores the reader position to allow reading the data section in parts.
    /// Supports both seekable and forward-only (non-seekable) streams. The asynchronous methods use
    /// <see cref="Stream.ReadAsync(Memory{byte}, CancellationToken)"/> and do not block a thread while waiting for I/O.
    /// </summary>
    /// <remarks>
    /// On a seekable stream, the stream position is left directly after the value separator that follows the last read value.
    /// Reuse this reader to continue with the same maps; a new reader starts indexing from the first value in its stream position.
    /// On a non-seekable stream, the reader may buffer bytes beyond the last read value. Continue reading with the same reader instance.
    /// </remarks>
    public sealed class PxFileStreamDataReader : IPxFileStreamDataReader, IPxChunkedDataReader, IPxBinaryDataOutput, IDisposable
    {
        private const int DefaultReadBufferSize = 64 * 1024;
        private const int DefaultChunkSize = 2048;

        private readonly PxDataSectionInput _input;
        private bool _disposed; // default false
        private readonly PxFileConfiguration _conf;
        private long _readIndex;
        private bool _dataSectionEnded;

        #region Constructors

        /// <summary>
        /// Default constructor.
        /// If the stream is not seekable or its position is 0, the start of the data section is searched from the current position forward
        /// before the first read. A seekable stream at a non-zero position is assumed to be positioned at the first data value.
        /// </summary>
        /// <param name="stream">Px file stream</param>
        /// <param name="conf">Px file syntax configuration</param>
        /// <param name="readBufferSize">The size of the buffer used for reading from the stream, in bytes. Defaults to 64 KiB.</param>
        public PxFileStreamDataReader(Stream stream, PxFileConfiguration? conf = null, int readBufferSize = DefaultReadBufferSize)
        {
            ArgumentNullException.ThrowIfNull(stream);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(readBufferSize);
            _conf = conf ?? PxFileConfiguration.Default;
            _input = new PxDataSectionInput(stream, _conf, readBufferSize);
        }

        /// <summary>
        /// Constructor that allows specifying the position of the data section in the file.
        /// A seekable stream is positioned to <paramref name="dataStart"/> immediately.
        /// A non-seekable stream must be at its origin; <paramref name="dataStart"/> bytes are skipped before the first read.
        /// </summary>
        /// <param name="stream">Px file stream</param>
        /// <param name="dataStart">Absolute raw byte offset of the first non-whitespace data value after DATA=.</param>
        /// <param name="conf">Px file syntax configuration</param>
        /// <param name="readBufferSize">The size of the buffer used for reading from the stream, in bytes. Defaults to 64 KiB.</param>
        public PxFileStreamDataReader(Stream stream, long dataStart, PxFileConfiguration? conf = null, int readBufferSize = DefaultReadBufferSize)
        {
            ArgumentNullException.ThrowIfNull(stream);
            ArgumentOutOfRangeException.ThrowIfNegative(dataStart);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(readBufferSize);
            _conf = conf ?? PxFileConfiguration.Default;
            _input = new PxDataSectionInput(stream, _conf, readBufferSize, dataStart);
        }

        #endregion

        #region Sync methods

        /// <summary>
        /// Reads a specified set of data values from the data section of a PX file stream into a buffer. 
        /// The method uses a fast, but potentially unsafe, parser to convert the data from the stream into <see cref="double"/> values.
        /// It is important that the file has been validated before using this method.
        /// </summary>
        /// <param name="buffer">The buffer to store the read values.</param>
        /// <param name="offset">The starting index in the buffer to begin storing the read values.</param>
        /// <param name="target">Map defining the data to be read. Must be a submap of the <paramref name="complete"/> map.</param>
        /// <param name="complete">Map defining the complete data set.</param>
        /// <param name="missingValueEncodings">
        /// An array of <see cref="double"/> values that represent missing data in the PX file in the following order:
        /// [0] "-"
        /// [1] "."
        /// [2] ".."
        /// [3] "..."
        /// [4] "...."
        /// [5] "....."
        /// [6] "......"
        /// </param>
        /// <exception cref="ArgumentException">
        /// Thrown when the target map is not a submap of the complete map, the buffer cannot hold the requested values
        /// or the requested values are outside the data section.
        /// </exception>
        /// <exception cref="OverflowException">Thrown when the complete map or target selection exceeds <see cref="long.MaxValue"/> cells.</exception>
        public void ReadUnsafeDoubles(double[] buffer, int offset, IMatrixMap target, IMatrixMap complete, double[] missingValueEncodings)
        {
            ReadItems(buffer, offset, target, complete, new UnsafeDoubleParser(missingValueEncodings));
        }

        /// <summary>
        /// Reads a specified set of data values from the data section of a PX file stream into a buffer. 
        /// The method uses a fast, but potentially unsafe, parser to convert the data from the stream into <see cref="DoubleDataValue"/> instances.
        /// It is important that the file has been validated before using this method.
        /// </summary>
        /// <param name="buffer">The buffer to store the read values.</param>
        /// <param name="offset">The starting index in the buffer to begin storing the read values.</param>
        /// <param name="target">Map defining the data to be read. Must be a submap of the <paramref name="complete"/> map.</param>
        /// <param name="complete">Map defining the complete data set.</param>
        /// <exception cref="ArgumentException">
        /// Thrown when the target map is not a submap of the complete map, the buffer cannot hold the requested values
        /// or the requested values are outside the data section.
        /// </exception>
        /// <exception cref="OverflowException">Thrown when the complete map or target selection exceeds <see cref="long.MaxValue"/> cells.</exception>
        public void ReadDoubleDataValues(DoubleDataValue[] buffer, int offset, IMatrixMap target, IMatrixMap complete)
        {
            ReadItems(buffer, offset, target, complete, new DoubleDataValueParser());
        }

        /// <summary>
        /// Reads a specified set of data values from the data section of a PX file stream into a buffer.
        /// The method uses a fast, but potentially unsafe, parser to convert the data from the stream into <see cref="DecimalDataValue"/> instances.
        /// It is important that the file has been validated before using this method.
        /// </summary>
        /// <param name="buffer">The buffer to store the read values.</param>
        /// <param name="offset">The starting index in the buffer to begin storing the read values.</param>
        /// <param name="target">Map defining the data to be read. Must be a submap of the <paramref name="complete"/> map.</param>
        /// <param name="complete">Map defining the complete data set.</param>
        /// <exception cref="ArgumentException">
        /// Thrown when the target map is not a submap of the complete map, the buffer cannot hold the requested values
        /// or the requested values are outside the data section.
        /// </exception>
        /// <exception cref="OverflowException">Thrown when the complete map or target selection exceeds <see cref="long.MaxValue"/> cells.</exception>
        public void ReadDecimalDataValues(DecimalDataValue[] buffer, int offset, IMatrixMap target, IMatrixMap complete)
        {
            ReadItems(buffer, offset, target, complete, new DecimalDataValueParser());
        }

        #endregion

        #region Async methods

        /// <summary>
        /// Asynchronously reads a specified set of data values from the data section of a PX file stream into a buffer. 
        /// The method uses a fast, but potentially unsafe, parser to convert the data from the stream into <see cref="double"/> values.
        /// It is important that the file has been validated before using this method.
        /// </summary>
        /// <param name="buffer">The buffer to store the read values.</param>
        /// <param name="offset">The starting index in the buffer to begin storing the read values.</param>
        /// <param name="target">Map defining the data to be read. Must be a submap of the <paramref name="complete"/> map.</param>
        /// <param name="complete">Map defining the complete data set.</param>
        /// <param name="missingValueEncodings">
        /// An array of <see cref="double"/> values that represent missing data in the PX file in the following order:
        /// [0] "-"
        /// [1] "."
        /// [2] ".."
        /// [3] "..."
        /// [4] "...."
        /// [5] "....."
        /// [6] "......"
        /// </param>
        /// <exception cref="ArgumentException">
        /// Thrown when the target map is not a submap of the complete map, the buffer cannot hold the requested values
        /// or the requested values are outside the data section.
        /// </exception>
        /// <exception cref="OverflowException">Thrown when the complete map or target selection exceeds <see cref="long.MaxValue"/> cells.</exception>
        public Task ReadUnsafeDoublesAsync(double[] buffer, int offset, IMatrixMap target, IMatrixMap complete, double[] missingValueEncodings)
        {
            return ReadItemsAsync(buffer, offset, target, complete, new UnsafeDoubleParser(missingValueEncodings), CancellationToken.None);
        }

        /// <summary>
        /// Asynchronously reads a specified set of double values from the data section of a PX file stream into a buffer. 
        /// The method uses a fast, but potentially unsafe, parser to convert the data from the stream into <see cref="double"/> values.
        /// It is important that the file has been validated before using this method.
        /// This method supports cancellation through a <see cref="CancellationToken"/> .
        /// </summary>
        /// <param name="buffer">The buffer to store the read values.</param>
        /// <param name="offset">The starting index in the buffer to begin storing the read values.</param>
        /// <param name="target">Map defining the data to be read. Must be a submap of the <paramref name="complete"/> map.</param>
        /// <param name="complete">Map defining the complete data set.</param>
        /// <param name="missingValueEncodings">
        /// An array of <see cref="double"/> values that represent missing data in the PX file in the following order:
        /// [0] "-"
        /// [1] "."
        /// [2] ".."
        /// [3] "..."
        /// [4] "...."
        /// [5] "....."
        /// [6] "......"
        /// </param>
        /// <param name="cancellationToken">A <see cref="CancellationToken"/> to observe while waiting for the task to complete.</param>
        /// <exception cref="ArgumentException">
        /// Thrown when the target map is not a submap of the complete map, the buffer cannot hold the requested values
        /// or the requested values are outside the data section.
        /// </exception>
        /// <exception cref="OverflowException">Thrown when the complete map or target selection exceeds <see cref="long.MaxValue"/> cells.</exception>
        /// <exception cref="TaskCanceledException">Thrown when the operation is cancelled. The reader state is undefined afterwards.</exception>
        public Task ReadUnsafeDoublesAsync(double[] buffer, int offset, IMatrixMap target, IMatrixMap complete, double[] missingValueEncodings, CancellationToken cancellationToken)
        {
            return ReadItemsAsync(buffer, offset, target, complete, new UnsafeDoubleParser(missingValueEncodings), cancellationToken);
        }

        /// <summary>
        /// Asynchronously reads a specified set of double data values from the data section of a PX file stream into a buffer. 
        /// The method uses a parser to convert the data from the stream into <see cref="DoubleDataValue"/> instances.
        /// It is important that the file has been validated before using this method.
        /// </summary>
        /// <param name="buffer">The buffer to store the read values.</param>
        /// <param name="offset">The starting index in the buffer to begin storing the read values.</param>
        /// <param name="target">Map defining the data to be read. Must be a submap of the <paramref name="complete"/> map.</param>
        /// <param name="complete">Map defining the complete data set.</param>
        /// <exception cref="ArgumentException">
        /// Thrown when the target map is not a submap of the complete map, the buffer cannot hold the requested values
        /// or the requested values are outside the data section.
        /// </exception>
        /// <exception cref="OverflowException">Thrown when the complete map or target selection exceeds <see cref="long.MaxValue"/> cells.</exception>
        public Task ReadDoubleDataValuesAsync(DoubleDataValue[] buffer, int offset, IMatrixMap target, IMatrixMap complete)
        {
            return ReadItemsAsync(buffer, offset, target, complete, new DoubleDataValueParser(), CancellationToken.None);
        }

        /// <summary>
        /// Asynchronously reads a specified set of double data values from the data section of a PX file stream into a buffer. 
        /// The method uses a parser to convert the data from the stream into <see cref="DoubleDataValue"/> instances.
        /// It is important that the file has been validated before using this method.
        /// This method supports cancellation through a <see cref="CancellationToken"/>.
        /// </summary>
        /// <param name="buffer">The buffer to store the read values.</param>
        /// <param name="offset">The starting index in the buffer to begin storing the read values.</param>
        /// <param name="target">Map defining the data to be read. Must be a submap of the <paramref name="complete"/> map.</param>
        /// <param name="complete">Map defining the complete data set.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken"/> to observe while waiting for the task to complete.</param>
        /// <exception cref="ArgumentException">
        /// Thrown when the target map is not a submap of the complete map, the buffer cannot hold the requested values
        /// or the requested values are outside the data section.
        /// </exception>
        /// <exception cref="OverflowException">Thrown when the complete map or target selection exceeds <see cref="long.MaxValue"/> cells.</exception>
        /// <exception cref="TaskCanceledException">Thrown when the operation is cancelled. The reader state is undefined afterwards.</exception>
        public Task ReadDoubleDataValuesAsync(DoubleDataValue[] buffer, int offset, IMatrixMap target, IMatrixMap complete, CancellationToken cancellationToken)
        {
            return ReadItemsAsync(buffer, offset, target, complete, new DoubleDataValueParser(), cancellationToken);
        }

        /// <summary>
        /// Asynchronously reads a specified set of decimal data values from the data section of a PX file stream into a buffer. 
        /// The method uses a parser to convert the data from the stream into <see cref="DecimalDataValue"/> instances.
        /// It is important that the file has been validated before using this method.
        /// </summary>
        /// <param name="buffer">The buffer to store the read values.</param>
        /// <param name="offset">The starting index in the buffer to begin storing the read values.</param>
        /// <param name="target">Map defining the data to be read. Must be a submap of the <paramref name="complete"/> map.</param>
        /// <param name="complete">Map defining the complete data set.</param>
        /// <exception cref="ArgumentException">
        /// Thrown when the target map is not a submap of the complete map, the buffer cannot hold the requested values
        /// or the requested values are outside the data section.
        /// </exception>
        /// <exception cref="OverflowException">Thrown when the complete map or target selection exceeds <see cref="long.MaxValue"/> cells.</exception>
        public Task ReadDecimalDataValuesAsync(DecimalDataValue[] buffer, int offset, IMatrixMap target, IMatrixMap complete)
        {
            return ReadItemsAsync(buffer, offset, target, complete, new DecimalDataValueParser(), CancellationToken.None);
        }

        /// <summary>
        /// Asynchronously reads a specified set of decimal data values from the data section of a PX file stream into a buffer. 
        /// The method uses a parser to convert the data from the stream into <see cref="DecimalDataValue"/> instances.
        /// It is important that the file has been validated before using this method.
        /// This method supports cancellation through a <see cref="CancellationToken"/>.
        /// </summary>
        /// <param name="buffer">The buffer to store the read values.</param>
        /// <param name="offset">The starting index in the buffer to begin storing the read values.</param>
        /// <param name="target">Map defining the data to be read. Must be a submap of the <paramref name="complete"/> map.</param>
        /// <param name="complete">Map defining the complete data set.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken"/> to observe while waiting for the task to complete.</param>
        /// <exception cref="ArgumentException">
        /// Thrown when the target map is not a submap of the complete map, the buffer cannot hold the requested values
        /// or the requested values are outside the data section.
        /// </exception>
        /// <exception cref="OverflowException">Thrown when the complete map or target selection exceeds <see cref="long.MaxValue"/> cells.</exception>
        /// <exception cref="TaskCanceledException">Thrown when the operation is cancelled. The reader state is undefined afterwards.</exception>
        public Task ReadDecimalDataValuesAsync(DecimalDataValue[] buffer, int offset, IMatrixMap target, IMatrixMap complete, CancellationToken cancellationToken)
        {
            return ReadItemsAsync(buffer, offset, target, complete, new DecimalDataValueParser(), cancellationToken);
        }

        #endregion

        #region Binary stream output

        /// <summary>Reads selected PX values in file order and writes raw binary values using the supplied codec.</summary>
        /// <param name="destination">A writable stream distinct from the PX input. It is not flushed or disposed.</param>
        /// <param name="codec">The caller-selected codec. It must support the selected values.</param>
        /// <param name="target">The selection to read, in source order.</param>
        /// <param name="complete">The map describing the complete PX data section.</param>
        /// <param name="chunkSize">The maximum number of values passed to the codec per write.</param>
        /// <exception cref="ArgumentException">The destination is not writable or is the input stream, or the selection, chunk size, or data section is invalid.</exception>
        /// <exception cref="OverflowException">The complete map or target selection exceeds <see cref="long.MaxValue"/> cells.</exception>
        /// <remarks>No header is written. On failure, bytes already written are not rolled back; a codec or output failure leaves the reader state undefined.</remarks>
        public void ReadBinaryDataValues(Stream destination, IBinaryValueCodec codec, IMatrixMap target, IMatrixMap complete, int chunkSize = DefaultChunkSize)
        {
            ArgumentNullException.ThrowIfNull(codec);
            ValidateBinaryDestination(destination);
            ReadDoubleDataValuesInChunks(values => codec.Write(values.Span, destination), target, complete, chunkSize);
        }

        /// <summary>Reads selected PX values and asynchronously writes raw binary values using the supplied codec.</summary>
        /// <param name="destination">A writable stream distinct from the PX input. It is not flushed or disposed.</param>
        /// <param name="codec">The caller-selected async codec. It must support the selected values.</param>
        /// <param name="target">The selection to read, in source order.</param>
        /// <param name="complete">The map describing the complete PX data section.</param>
        /// <param name="chunkSize">The maximum number of values passed to the codec per write.</param>
        /// <param name="cancellationToken">A token that can cancel reading and writing.</param>
        /// <exception cref="ArgumentException">The destination is not writable or is the input stream, or the selection, chunk size, or data section is invalid.</exception>
        /// <exception cref="OverflowException">The complete map or target selection exceeds <see cref="long.MaxValue"/> cells.</exception>
        /// <exception cref="TaskCanceledException">The operation was cancelled.</exception>
        /// <remarks>No header is written. Each write is awaited before parsing resumes. On failure, bytes already
        /// written are not rolled back; cancellation or a codec or output failure leaves the reader state undefined.</remarks>
        public Task ReadBinaryDataValuesAsync(Stream destination, IAsyncBinaryValueCodec codec, IMatrixMap target, IMatrixMap complete, int chunkSize = DefaultChunkSize, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(codec);
            ValidateBinaryDestination(destination);
            return ReadDoubleDataValuesInChunksAsync((values, token) => codec.WriteAsync(values, destination, token), target, complete, chunkSize, cancellationToken);
        }

        #endregion

        #region Chunked methods

        /// <summary>
        /// Reads a specified set of data values as <see cref="double"/>s and passes them to <paramref name="consume"/> in chunks.
        /// The method uses a fast, but potentially unsafe, parser. It is important that the file has been validated before using this method.
        /// </summary>
        /// <param name="chunkSize">Maximum number of values per chunk. Must be positive. Defaults to 2048.</param>
        /// <param name="consume">
        /// Receives each chunk in file order. Chunks are never empty and only the last chunk can contain fewer than <paramref name="chunkSize"/> values.
        /// The chunk memory is reused after the callback returns, so copy any values that must be retained.
        /// Do not call another read method on this reader from the callback.
        /// </param>
        /// <param name="target">Map defining the data to be read. Must be a submap of the <paramref name="complete"/> map.</param>
        /// <param name="complete">Map defining the complete data set.</param>
        /// <param name="missingValueEncodings">
        /// An array of <see cref="double"/> values that represent missing data in the PX file, in the same order as in
        /// <see cref="ReadUnsafeDoubles(double[], int, IMatrixMap, IMatrixMap, double[])"/>.
        /// </param>
        /// <exception cref="ArgumentException">
        /// Thrown when the target map is not a submap of the complete map, any target dimension is empty,
        /// the chunk size is not positive,
        /// or the requested values are outside the data section. Chunks delivered before the exception are not rolled back.
        /// </exception>
        /// <exception cref="OverflowException">Thrown when the complete map or target selection exceeds <see cref="long.MaxValue"/> cells.</exception>
        /// <remarks>If <paramref name="consume"/> throws, the exception is propagated and the reader state is undefined afterwards.</remarks>
        public void ReadUnsafeDoublesInChunks(Action<ReadOnlyMemory<double>> consume, IMatrixMap target, IMatrixMap complete, double[] missingValueEncodings, int chunkSize = DefaultChunkSize)
        {
            ReadItemsInChunks(chunkSize, consume, target, complete, new UnsafeDoubleParser(missingValueEncodings));
        }

        /// <summary>
        /// Reads a specified set of data values as <see cref="DoubleDataValue"/> instances and passes them to <paramref name="consume"/> in chunks.
        /// The method uses a fast, but potentially unsafe, parser. It is important that the file has been validated before using this method.
        /// </summary>
        /// <param name="chunkSize">Maximum number of values per chunk. Must be positive. Defaults to 2048.</param>
        /// <param name="consume">
        /// Receives each chunk in file order. Chunks are never empty and only the last chunk can contain fewer than <paramref name="chunkSize"/> values.
        /// The chunk memory is reused after the callback returns, so copy any values that must be retained.
        /// Do not call another read method on this reader from the callback.
        /// </param>
        /// <param name="target">Map defining the data to be read. Must be a submap of the <paramref name="complete"/> map.</param>
        /// <param name="complete">Map defining the complete data set.</param>
        /// <exception cref="ArgumentException">
        /// Thrown when the target map is not a submap of the complete map, any target dimension is empty,
        /// the chunk size is not positive,
        /// or the requested values are outside the data section. Chunks delivered before the exception are not rolled back.
        /// </exception>
        /// <exception cref="OverflowException">Thrown when the complete map or target selection exceeds <see cref="long.MaxValue"/> cells.</exception>
        /// <remarks>If <paramref name="consume"/> throws, the exception is propagated and the reader state is undefined afterwards.</remarks>
        public void ReadDoubleDataValuesInChunks(Action<ReadOnlyMemory<DoubleDataValue>> consume, IMatrixMap target, IMatrixMap complete, int chunkSize = DefaultChunkSize)
        {
            ReadItemsInChunks(chunkSize, consume, target, complete, new DoubleDataValueParser());
        }

        /// <summary>
        /// Reads a specified set of data values as <see cref="DecimalDataValue"/> instances and passes them to <paramref name="consume"/> in chunks.
        /// The method uses a fast, but potentially unsafe, parser. It is important that the file has been validated before using this method.
        /// </summary>
        /// <param name="chunkSize">Maximum number of values per chunk. Must be positive. Defaults to 2048.</param>
        /// <param name="consume">
        /// Receives each chunk in file order. Chunks are never empty and only the last chunk can contain fewer than <paramref name="chunkSize"/> values.
        /// The chunk memory is reused after the callback returns, so copy any values that must be retained.
        /// Do not call another read method on this reader from the callback.
        /// </param>
        /// <param name="target">Map defining the data to be read. Must be a submap of the <paramref name="complete"/> map.</param>
        /// <param name="complete">Map defining the complete data set.</param>
        /// <exception cref="ArgumentException">
        /// Thrown when the target map is not a submap of the complete map, any target dimension is empty,
        /// the chunk size is not positive,
        /// or the requested values are outside the data section. Chunks delivered before the exception are not rolled back.
        /// </exception>
        /// <exception cref="OverflowException">Thrown when the complete map or target selection exceeds <see cref="long.MaxValue"/> cells.</exception>
        /// <remarks>If <paramref name="consume"/> throws, the exception is propagated and the reader state is undefined afterwards.</remarks>
        public void ReadDecimalDataValuesInChunks(Action<ReadOnlyMemory<DecimalDataValue>> consume, IMatrixMap target, IMatrixMap complete, int chunkSize = DefaultChunkSize)
        {
            ReadItemsInChunks(chunkSize, consume, target, complete, new DecimalDataValueParser());
        }

        /// <summary>
        /// Asynchronously reads a specified set of data values as <see cref="double"/>s and passes them to <paramref name="consume"/> in chunks.
        /// The next chunk is not parsed until the task returned by <paramref name="consume"/> completes.
        /// The method uses a fast, but potentially unsafe, parser. It is important that the file has been validated before using this method.
        /// </summary>
        /// <param name="chunkSize">Maximum number of values per chunk. Must be positive. Defaults to 2048.</param>
        /// <param name="consume">
        /// Receives each chunk in file order. Chunks are never empty and only the last chunk can contain fewer than <paramref name="chunkSize"/> values.
        /// The chunk memory is reused after the returned task completes, so copy any values that must be retained.
        /// Do not call another read method on this reader from the callback.
        /// </param>
        /// <param name="target">Map defining the data to be read. Must be a submap of the <paramref name="complete"/> map.</param>
        /// <param name="complete">Map defining the complete data set.</param>
        /// <param name="missingValueEncodings">
        /// An array of <see cref="double"/> values that represent missing data in the PX file, in the same order as in
        /// <see cref="ReadUnsafeDoubles(double[], int, IMatrixMap, IMatrixMap, double[])"/>.
        /// </param>
        /// <param name="cancellationToken">A <see cref="CancellationToken"/> to observe while waiting for the task to complete.</param>
        /// <exception cref="ArgumentException">
        /// Thrown when the target map is not a submap of the complete map, any target dimension is empty,
        /// the chunk size is not positive,
        /// or the requested values are outside the data section. Chunks delivered before the exception are not rolled back.
        /// </exception>
        /// <exception cref="OverflowException">Thrown when the complete map or target selection exceeds <see cref="long.MaxValue"/> cells.</exception>
        /// <exception cref="TaskCanceledException">Thrown when the operation is cancelled. The reader state is undefined afterwards.</exception>
        /// <remarks>If <paramref name="consume"/> throws, the exception is propagated and the reader state is undefined afterwards.</remarks>
        public Task ReadUnsafeDoublesInChunksAsync(
            Func<ReadOnlyMemory<double>, CancellationToken, ValueTask> consume,
            IMatrixMap target,
            IMatrixMap complete,
            double[] missingValueEncodings,
            int chunkSize = DefaultChunkSize,
            CancellationToken cancellationToken = default)
        {
            return ReadItemsInChunksAsync(chunkSize, consume, target, complete, new UnsafeDoubleParser(missingValueEncodings), cancellationToken);
        }

        /// <summary>
        /// Asynchronously reads a specified set of data values as <see cref="DoubleDataValue"/> instances and passes them to <paramref name="consume"/> in chunks.
        /// The next chunk is not parsed until the task returned by <paramref name="consume"/> completes.
        /// The method uses a fast, but potentially unsafe, parser. It is important that the file has been validated before using this method.
        /// </summary>
        /// <param name="chunkSize">Maximum number of values per chunk. Must be positive. Defaults to 2048.</param>
        /// <param name="consume">
        /// Receives each chunk in file order. Chunks are never empty and only the last chunk can contain fewer than <paramref name="chunkSize"/> values.
        /// The chunk memory is reused after the returned task completes, so copy any values that must be retained.
        /// Do not call another read method on this reader from the callback.
        /// </param>
        /// <param name="target">Map defining the data to be read. Must be a submap of the <paramref name="complete"/> map.</param>
        /// <param name="complete">Map defining the complete data set.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken"/> to observe while waiting for the task to complete.</param>
        /// <exception cref="ArgumentException">
        /// Thrown when the target map is not a submap of the complete map, any target dimension is empty,
        /// the chunk size is not positive,
        /// or the requested values are outside the data section. Chunks delivered before the exception are not rolled back.
        /// </exception>
        /// <exception cref="OverflowException">Thrown when the complete map or target selection exceeds <see cref="long.MaxValue"/> cells.</exception>
        /// <exception cref="TaskCanceledException">Thrown when the operation is cancelled. The reader state is undefined afterwards.</exception>
        /// <remarks>If <paramref name="consume"/> throws, the exception is propagated and the reader state is undefined afterwards.</remarks>
        public Task ReadDoubleDataValuesInChunksAsync(
            Func<ReadOnlyMemory<DoubleDataValue>, CancellationToken, ValueTask> consume,
            IMatrixMap target,
            IMatrixMap complete,
            int chunkSize = DefaultChunkSize,
            CancellationToken cancellationToken = default)
        {
            return ReadItemsInChunksAsync(chunkSize, consume, target, complete, new DoubleDataValueParser(), cancellationToken);
        }

        /// <summary>
        /// Asynchronously reads a specified set of data values as <see cref="DecimalDataValue"/> instances and passes them to <paramref name="consume"/> in chunks.
        /// The next chunk is not parsed until the task returned by <paramref name="consume"/> completes.
        /// The method uses a fast, but potentially unsafe, parser. It is important that the file has been validated before using this method.
        /// </summary>
        /// <param name="chunkSize">Maximum number of values per chunk. Must be positive. Defaults to 2048.</param>
        /// <param name="consume">
        /// Receives each chunk in file order. Chunks are never empty and only the last chunk can contain fewer than <paramref name="chunkSize"/> values.
        /// The chunk memory is reused after the returned task completes, so copy any values that must be retained.
        /// Do not call another read method on this reader from the callback.
        /// </param>
        /// <param name="target">Map defining the data to be read. Must be a submap of the <paramref name="complete"/> map.</param>
        /// <param name="complete">Map defining the complete data set.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken"/> to observe while waiting for the task to complete.</param>
        /// <exception cref="ArgumentException">
        /// Thrown when the target map is not a submap of the complete map, any target dimension is empty,
        /// the chunk size is not positive,
        /// or the requested values are outside the data section. Chunks delivered before the exception are not rolled back.
        /// </exception>
        /// <exception cref="OverflowException">Thrown when the complete map or target selection exceeds <see cref="long.MaxValue"/> cells.</exception>
        /// <exception cref="TaskCanceledException">Thrown when the operation is cancelled. The reader state is undefined afterwards.</exception>
        /// <remarks>If <paramref name="consume"/> throws, the exception is propagated and the reader state is undefined afterwards.</remarks>
        public Task ReadDecimalDataValuesInChunksAsync(
            Func<ReadOnlyMemory<DecimalDataValue>, CancellationToken, ValueTask> consume,
            IMatrixMap target,
            IMatrixMap complete,
            int chunkSize = DefaultChunkSize,
            CancellationToken cancellationToken = default)
        {
            return ReadItemsInChunksAsync(chunkSize, consume, target, complete, new DecimalDataValueParser(), cancellationToken);
        }

        #endregion

        /// <summary>
        /// Disposes the stream reader.
        /// </summary>
        public void Dispose()
        {
            if(!_disposed)
            {
                _input.Dispose();
                _disposed = true;
            }
        }

        #region Private methods

        private void ReadItems<T, TParser>(T[] buffer, int offset, IMatrixMap target, IMatrixMap complete, TParser valueParser)
            where TParser : struct, IDataValueParser<T>
        {
            DataSectionParser<T, TParser> parser = CreateParser<T, TParser>(buffer, offset, target, complete, valueParser);
            ThrowIfDataSectionEnded();
            _input.EnsureDataStart();

            int dataLength = (int)parser.DataLength;
            int written = 0;
            while (!parser.IsFinished)
            {
                if (!_input.HasBufferedData && (parser.IsAtEntryTerminator || !_input.FillBuffer()))
                {
                    _dataSectionEnded = true;
                    written += parser.Complete(buffer.AsSpan(offset + written));
                    break;
                }
                written += ParseBuffered(parser, buffer.AsSpan(offset + written, dataLength - written));
            }

            CompleteRead(parser, written);
        }

        private async Task ReadItemsAsync<T, TParser>(T[] buffer, int offset, IMatrixMap target, IMatrixMap complete, TParser valueParser, CancellationToken cancellationToken)
            where TParser : struct, IDataValueParser<T>
        {
            PxDataSectionInput.ThrowIfCancellationRequested(cancellationToken);
            DataSectionParser<T, TParser> parser = CreateParser<T, TParser>(buffer, offset, target, complete, valueParser);
            ThrowIfDataSectionEnded();
            try
            {
                await _input.EnsureDataStartAsync(cancellationToken).ConfigureAwait(false);

                int dataLength = (int)parser.DataLength;
                int written = 0;
                while (!parser.IsFinished)
                {
                    if (!_input.HasBufferedData)
                    {
                        PxDataSectionInput.ThrowIfCancellationRequested(cancellationToken);
                        if (parser.IsAtEntryTerminator || !await _input.FillBufferAsync(cancellationToken).ConfigureAwait(false))
                        {
                            _dataSectionEnded = true;
                            written += parser.Complete(buffer.AsSpan(offset + written));
                            break;
                        }
                    }
                    written += ParseBuffered(parser, buffer.AsSpan(offset + written, dataLength - written));
                }

                CompleteRead(parser, written);
            }
            catch (OperationCanceledException exception) when (exception is not TaskCanceledException && cancellationToken.IsCancellationRequested)
            {
                throw new TaskCanceledException(exception.Message, exception, cancellationToken);
            }
        }

        private void ReadItemsInChunks<T, TParser>(int chunkSize, Action<ReadOnlyMemory<T>> consume, IMatrixMap target, IMatrixMap complete, TParser valueParser)
            where TParser : struct, IDataValueParser<T>
        {
            DataSectionParser<T, TParser> parser = CreateChunkParser<T, TParser>(chunkSize, consume, target, complete, valueParser);
            ThrowIfDataSectionEnded();
            T[] chunkBuffer = CreateChunkBuffer<T>(chunkSize, parser.DataLength);
            _input.EnsureDataStart();

            long delivered = 0;
            int filled = 0;
            while (!parser.IsFinished)
            {
                if (!_input.HasBufferedData && (parser.IsAtEntryTerminator || !_input.FillBuffer()))
                {
                    _dataSectionEnded = true;
                    filled += parser.Complete(chunkBuffer.AsSpan(filled));
                    break;
                }
                filled += ParseBuffered(parser, chunkBuffer.AsSpan(filled));
                if (filled == chunkBuffer.Length)
                {
                    consume(chunkBuffer.AsMemory());
                    delivered += filled;
                    filled = 0;
                }
            }

            if (filled > 0)
            {
                consume(chunkBuffer.AsMemory(0, filled));
                delivered += filled;
            }

            CompleteRead(parser, delivered);
        }

        private async Task ReadItemsInChunksAsync<T, TParser>(
            int chunkSize,
            Func<ReadOnlyMemory<T>, CancellationToken, ValueTask> consume,
            IMatrixMap target,
            IMatrixMap complete,
            TParser valueParser,
            CancellationToken cancellationToken)
            where TParser : struct, IDataValueParser<T>
        {
            PxDataSectionInput.ThrowIfCancellationRequested(cancellationToken);
            DataSectionParser<T, TParser> parser = CreateChunkParser<T, TParser>(chunkSize, consume, target, complete, valueParser);
            ThrowIfDataSectionEnded();
            T[] chunkBuffer = CreateChunkBuffer<T>(chunkSize, parser.DataLength);
            try
            {
                await _input.EnsureDataStartAsync(cancellationToken).ConfigureAwait(false);

                long delivered = 0;
                int filled = 0;
                while (!parser.IsFinished)
                {
                    if (!_input.HasBufferedData)
                    {
                        PxDataSectionInput.ThrowIfCancellationRequested(cancellationToken);
                        if (parser.IsAtEntryTerminator || !await _input.FillBufferAsync(cancellationToken).ConfigureAwait(false))
                        {
                            _dataSectionEnded = true;
                            filled += parser.Complete(chunkBuffer.AsSpan(filled));
                            break;
                        }
                    }
                    filled += ParseBuffered(parser, chunkBuffer.AsSpan(filled));
                    if (filled == chunkBuffer.Length)
                    {
                        PxDataSectionInput.ThrowIfCancellationRequested(cancellationToken);
                        await consume(chunkBuffer.AsMemory(), cancellationToken).ConfigureAwait(false);
                        delivered += filled;
                        filled = 0;
                    }
                }

                if (filled > 0)
                {
                    PxDataSectionInput.ThrowIfCancellationRequested(cancellationToken);
                    await consume(chunkBuffer.AsMemory(0, filled), cancellationToken).ConfigureAwait(false);
                    delivered += filled;
                }

                CompleteRead(parser, delivered);
            }
            catch (OperationCanceledException exception) when (exception is not TaskCanceledException && cancellationToken.IsCancellationRequested)
            {
                throw new TaskCanceledException(exception.Message, exception, cancellationToken);
            }
        }

        private void ValidateBinaryDestination(Stream destination)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(destination);
            if (!destination.CanWrite || _input.IsSource(destination))
            {
                throw new ArgumentException("The binary destination must be writable and distinct from the PX input stream.", nameof(destination));
            }
        }

        private DataSectionParser<T, TParser> CreateParser<T, TParser>(T[] buffer, int offset, IMatrixMap target, IMatrixMap complete, TParser valueParser)
            where TParser : struct, IDataValueParser<T>
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(buffer);
            DataSectionParser<T, TParser> parser = CreateParser<T, TParser>(target, complete, valueParser);
            if (offset < 0 || offset > buffer.Length || buffer.Length - offset < parser.DataLength)
            {
                throw new ArgumentException($"The {nameof(buffer)} cannot hold {parser.DataLength} values starting from index {offset}.", nameof(buffer));
            }
            return parser;
        }

        private DataSectionParser<T, TParser> CreateChunkParser<T, TParser>(int chunkSize, Delegate consume, IMatrixMap target, IMatrixMap complete, TParser valueParser)
            where TParser : struct, IDataValueParser<T>
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(consume);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(chunkSize);
            if (target.DimensionMaps.Any(dimension => dimension.ValueCodes.Count == 0))
            {
                throw new ArgumentException("Target dimensions must contain at least one value.", nameof(target));
            }

            return CreateParser<T, TParser>(target, complete, valueParser);
        }

        // A read never needs more buffer space than the values it selects.
        private static T[] CreateChunkBuffer<T>(int chunkSize, long dataLength) => new T[(int)Math.Max(1, Math.Min(chunkSize, dataLength))];

        private DataSectionParser<T, TParser> CreateParser<T, TParser>(IMatrixMap target, IMatrixMap complete, TParser valueParser)
            where TParser : struct, IDataValueParser<T>
        {
            if (!target.IsSubmapOf(complete)) throw new ArgumentException($"The {nameof(target)} map is not a submap of the {nameof(complete)} map.");
            return new(complete, target, valueParser, _readIndex, _conf.Symbols.EntrySeparator);
        }

        private int ParseBuffered<T, TParser>(DataSectionParser<T, TParser> parser, Span<T> output)
            where TParser : struct, IDataValueParser<T>
        {
            int consumed = parser.Parse(_input.BufferedBytes, output, out int produced);
            _input.Consume(consumed);
            return produced;
        }

        private void CompleteRead<T, TParser>(DataSectionParser<T, TParser> parser, long written)
            where TParser : struct, IDataValueParser<T>
        {
            _readIndex = parser.ReadIndex;
            _dataSectionEnded |= parser.HasReachedEntryTerminator || parser.ReadIndex >= parser.CompleteDataLength;
            _input.ReturnUnreadBytesToSeekableStream();

            if (written < parser.DataLength) throw OutsideDataSection();
        }

        private void ThrowIfDataSectionEnded()
        {
            if (_dataSectionEnded) throw OutsideDataSection();
        }

        private static ArgumentException OutsideDataSection()
        {
            return new ArgumentException("Some of the requested values were outside the data section.");
        }

        #endregion
    }
}
