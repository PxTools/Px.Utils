# Architecture — Readers & Binary Data

> Metadata reading, data reading, and binary data codecs.

## Metadata Reading

| Interface | Implementation | File |
|---|---|---|
| `IPxFileMetadataReader` | `PxFileMetadataReader` | `PxFile/Metadata/PxFileMetadataReader.cs` |

```
IEnumerable<KeyValuePair<string, string>> ReadMetadata(Stream, Encoding, int bufferSize = 4096)
Encoding GetEncoding(Stream)
Task<Encoding> GetEncodingAsync(Stream, CancellationToken)
IAsyncEnumerable<KeyValuePair<string, string>> ReadMetadataAsync(Stream, Encoding, int bufferSize = 4096)
```

Depends on: `PxFileConfiguration`.

## Data Reading

| Interface | Implementation | File |
|---|---|---|
| `IPxFileStreamDataReader` | `PxFileStreamDataReader` | `PxFile/Data/PxFileStreamDataReader.cs` |
| `IPxChunkedDataReader` | `PxFileStreamDataReader` | `PxFile/Data/IPxChunkedDataReader.cs` |
| `IPxBinaryDataOutput` | `PxFileStreamDataReader` | `PxFile/Data/IPxBinaryDataOutput.cs` |

```
void ReadUnsafeDoubles(double[] buffer, int offset, IMatrixMap target, IMatrixMap complete, double[] missingValueEncodings)
void ReadDoubleDataValues(DoubleDataValue[] buffer, int offset, IMatrixMap target, IMatrixMap complete)
void ReadDecimalDataValues(DecimalDataValue[] buffer, int offset, IMatrixMap target, IMatrixMap complete)
```

Async variants available. Implements `IDisposable`.  
Depends on: `PxFileConfiguration`.

`IPxChunkedDataReader` exposes `ReadUnsafeDoublesInChunks`, `ReadDoubleDataValuesInChunks`, `ReadDecimalDataValuesInChunks` and their `*Async` variants for consumers that need to mock or depend only on chunked reads. They use one `DataSectionParser` for the whole selection and allocate one reusable internal chunk buffer per read, capped at the selection size. The optional positive `chunkSize` parameter is measured in values and defaults to 2048, keeping the default buffer below the large-object-heap threshold for all supported value types. Each target dimension must select at least one value; an empty target dimension is rejected before reading. Full chunks and one final partial chunk go to an `Action<ReadOnlyMemory<T>>` or `Func<ReadOnlyMemory<T>, CancellationToken, ValueTask>` consumer; the consumer is called between parse calls, never inside the hot loop. The chunk memory is reused after the callback returns or, for async callbacks, its `ValueTask` completes; copy values that must be retained. The async variants await the consumer before parsing further (backpressure) and check cancellation at input refills and chunk boundaries. Consumers must not start another read on the same reader while this read is in progress. Output memory is bounded by the chunk buffer, not the selection size.

The indexer computes strides and cell counts with checked 64-bit arithmetic during setup; reader methods throw `OverflowException` if the complete map or target selection exceeds `long.MaxValue` cells. It requires target dimensions to map one-to-one to source dimensions, resolves value codes with ordinal comparisons (a linear scan for selections of up to four values, and, for larger selections, an ordinal lookup table keyed by the selected codes only, filled by one backward source scan that stops once every selected code is found, so lookup memory scales with the selection rather than the source dimension; duplicate source codes resolve to the last match), and advances indexes using precomputed coordinate deltas. Chunked methods use 64-bit selection and delivery counts, while array reads validate that the selection fits the caller's array before using 32-bit span lengths. The public `DataIndexer.DataLength` remains an `int` and throws `OverflowException` if the selection does not fit.

Both constructors default to a 64 KiB stream read buffer for sync and async reads. This reduces refill overhead on large reads, especially for async I/O. Pass `readBufferSize` to override it.

When constructed at stream position `0`, `PxFileStreamDataReader` uses an internal trusted-input locator to find the first non-whitespace value following the top-level `DATA=` entry. This path retains quote-aware top-level matching but assumes that the PX syntax was validated before reading. The overload that accepts `dataStart` requires that value's absolute raw byte offset and avoids a metadata rescan; use a validated `SyntaxValidationResult.DataStartStreamPosition` when one is available.

The reader is forward-only and never seeks backwards to find data. Its pipeline is shared by the sync and async methods:

- `PxDataSectionInput` (`PxFile/Data/PxDataSectionInput.cs`, internal) owns the stream buffer and cursor, resolves the data start lazily on the first read, and restores unread bytes to seekable streams after a selection. It uses the shared `StreamUtilities` search state machine (`StreamUtilities.TryFindDataStartPosition`); bytes read past the start stay buffered for parsing.
- `DataSectionParser<T, TParser>` (`PxFile/Data/DataSectionParser.cs`, internal) is a resumable span parser. It consumes arbitrary byte chunks, carries split values between chunks and writes the selected values to a `Span<T>`. Value conversion goes through struct `IDataValueParser<T>` implementations that wrap `DataValueParsers`, so the call inlines into the hot loop. `DataIndexer.Next()` is also fully inlined; any remaining call inside the byte loop makes the JIT spill loop locals to the stack and measurably slows down skipping unselected values.
- `PxFileStreamDataReader` coordinates map validation, parser state, and sync/async reads; stream buffering and data-start handling stay in `PxDataSectionInput`.
- The async methods await `Stream.ReadAsync` for I/O and parse each chunk synchronously. They don't use `Task.Factory.StartNew`. A pre-cancelled or cancelled token results in `TaskCanceledException`. Stream-level `OperationCanceledException` is normalized when the supplied token is cancelled; the original exception is retained as the inner exception and the supplied token is preserved.

Stream handling:

- **Non-seekable streams:** supported. With the `dataStart` overload, the stream must be at its origin, and the reader discards `dataStart` bytes before parsing. Bytes read past the last requested value stay buffered in the reader, so continue with the same instance.
- **Seekable streams:** after each read, the reader returns unparsed bytes to the stream. The position then lies directly after the value separator that follows the last requested value.

Each read validates that the buffer can hold the requested values from `offset`. It throws `ArgumentException` when fewer values than requested exist in the data section.
The reader checks for a pending configured `DATA` entry separator before refilling the buffer, so it does not need to read to stream EOF after the data ends. Value parsing assumes validated input.
When locating data from a stream origin, seekable or not, an initial UTF-8 BOM is recognized incrementally by the `DATA=` start search itself, including when its bytes are split across short reads.

### Helpers

| File | Purpose |
|---|---|
| `DataIndexer.cs` | Index mapping between source and target `IMatrixMap` |
| `DataValueParsers.cs` | Parse raw data values from byte spans |
| `StreamUtilities.cs` | Public `FindDataStartPosition` and async equivalent are validation-aware: they search from origin, return the first value after top-level `DATA=` as an absolute raw byte offset, and restore the original position of a seekable stream. `FindKeywordPosition` and async equivalent locate quote-aware top-level entry keywords from the current position and leave the stream advanced. |

## Binary Data

`IPxBinaryDataOutput` exposes `ReadBinaryDataValues` and `ReadBinaryDataValuesAsync` for callers that need to mock or depend only on encoded stream output. The methods forward selected `DoubleDataValue` chunks directly to a caller-supplied codec. They write raw codec bytes without a header, do not flush or close the writable destination, and do not roll back bytes already written if reading, encoding, writing, or cancellation fails; the destination may contain partial output. The async method requires `IAsyncBinaryValueCodec`; the built-in codecs implement it using bounded pooled byte buffers and awaited stream writes. The reader does not select a codec, pre-scan values, or materialize the full selection.

| Type | File | Purpose |
|---|---|---|
| `BinaryDataReader<TCodec>` | `BinaryData/BinaryDataReader.cs` | Generic windowed reader for binary-encoded matrix data |
| `BinaryDataReaderStatic` | `BinaryData/BinaryDataReaderStatic.cs` | Static helper methods |
| `IBinaryValueCodec` | `BinaryData/ValueConverters/IBinaryValueCodec.cs` | Static interface for encode/decode |
| `BinaryValueCodecSelector` | `BinaryData/ValueConverters/BinaryValueCodecSelector.cs` | Codec factory by `BinaryValueCodecType` |

### Codecs

All implement `IBinaryValueCodec` (static abstract `ByteCount`):

`DoubleCodec`, `FloatCodec`, `Int16Codec`, `Int24Codec`, `Int32Codec`, `UInt16Codec`, `UInt24Codec`, `UInt32Codec`

Pattern: static interface members (`static abstract`) for zero-allocation encode/decode on spans.

`SentinelValueMapping` shares the seven sentinel offsets across codecs; each codec retains its own sentinel range, numeric conversions, and byte encoding. Bulk read loops remain codec-specific to keep direct static decode calls in the hot path.
