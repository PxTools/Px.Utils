# Architecture — Readers & Binary Data

> Metadata reading, data reading, and binary data codecs. For the reasons behind the PX streaming design, see [architecture decision records 001–004](adr.md#001-share-a-forward-only-px-read-pipeline).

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

`IPxChunkedDataReader` exposes `ReadUnsafeDoublesInChunks`, `ReadDoubleDataValuesInChunks`, `ReadDecimalDataValuesInChunks` and their `*Async` variants. `chunkSize` is a positive maximum number of values per callback and defaults to 2048. Each target dimension must select at least one value. Only the last chunk may be shorter than `chunkSize`. Copy any values needed after the callback returns (or its `ValueTask` completes), because the reader reuses the buffer. Do not start another read on the same reader while a read is in progress. Async reads await the callback and check cancellation at refills and chunk boundaries.

`DataIndexer` requires a one-to-one mapping of target to source dimensions. It matches value codes ordinally and uses the last matching source code if there are duplicates. Strides and cell counts use checked 64-bit arithmetic. Reader methods throw `OverflowException` if the complete map or target selection exceeds `long.MaxValue` cells. The public `DataIndexer.DataLength` remains an `int` and throws `OverflowException` if the selection does not fit.

Both constructors default to a 64 KiB stream read buffer. Pass `readBufferSize` to override it.

When constructed at stream position `0`, `PxFileStreamDataReader` uses an internal trusted-input locator to find the first non-whitespace value following the top-level `DATA=` entry. This path retains quote-aware top-level matching but assumes that the PX syntax was validated before reading. The overload that accepts `dataStart` requires that value's absolute raw byte offset and avoids a metadata rescan; use a validated `SyntaxValidationResult.DataStartStreamPosition` when one is available.

The reader is forward-only and never seeks backwards to find data. Its pipeline is shared by the sync and async methods:

- `PxDataSectionInput` (`PxFile/Data/PxDataSectionInput.cs`, internal) owns the stream buffer and cursor, resolves the data start lazily on the first read, and restores unread bytes to seekable streams after a selection. It uses the shared `StreamUtilities` search state machine (`StreamUtilities.TryFindDataStartPosition`); bytes read past the start stay buffered for parsing.
- `DataSectionParser<T, TParser>` (`PxFile/Data/DataSectionParser.cs`, internal) carries split values across input buffers and writes selected values to a `Span<T>`. `DataIndexer` identifies the next selected position; `DataValueParsers` converts the value.
- `PxFileStreamDataReader` coordinates map validation, parser state, and sync/async reads; stream buffering and data-start handling stay in `PxDataSectionInput`.
- The async methods await `Stream.ReadAsync` and parse each buffer synchronously. When cancellation is observed for the supplied token, the read throws `TaskCanceledException`. A normalized stream cancellation retains the original exception and the supplied token.

Stream handling:

- **Non-seekable streams:** supported. With the `dataStart` overload, the stream must be at its origin, and the reader discards `dataStart` bytes before parsing. Bytes read past the last requested value stay buffered in the reader, so continue with the same instance.
- **Seekable streams:** after each read, the reader returns unparsed bytes to the stream. The position then lies directly after the value separator that follows the last requested value.

Array reads validate that the buffer can hold the requested values from `offset`. Reads throw `ArgumentException` when fewer values than requested exist in the data section.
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
