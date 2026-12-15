using Px.Utils.BinaryData.ValueConverters;
using Px.Utils.Models.Data;
using Px.Utils.Models.Data.DataValue;
using Px.Utils.Models.Metadata;
using Px.Utils.PxFile.Data;
using Px.Utils.UnitTests.BinaryData;
using PxFileTests.Fixtures;
using System.Text;

namespace Px.Utils.UnitTests.PxFileTests.DataTests.PxFileStreamDataReaderTests
{
    [TestClass]
    public class ChunkedReadTests
    {
        public TestContext TestContext { get; set; }

        private static readonly MatrixMetadata _testMeta = TestModelBuilder.BuildTestMetadata([2, 5, 2]);

        private static readonly MatrixMap _firstRow = new(
        [
            new DimensionMap("var0", ["var0_val0"]),
            new DimensionMap("var1", ["var1_val0", "var1_val1", "var1_val2", "var1_val3", "var1_val4"]),
            new DimensionMap("var2", ["var2_val0", "var2_val1"])
        ]);

        private static readonly MatrixMap _secondRow = new(
        [
            new DimensionMap("var0", ["var0_val1"]),
            new DimensionMap("var1", ["var1_val0", "var1_val1", "var1_val2", "var1_val3", "var1_val4"]),
            new DimensionMap("var2", ["var2_val0", "var2_val1"])
        ]);

        private static readonly MatrixMap _sparse = new(
        [
            new DimensionMap("var0", ["var0_val0", "var0_val1"]),
            new DimensionMap("var1", ["var1_val1", "var1_val4"]),
            new DimensionMap("var2", ["var2_val1"])
        ]);

        private static readonly double[] _allValues = [.. Enumerable.Range(0, 20).Select(i => (double)i)];
        private static readonly double[] _sparseValues = [3, 9, 13, 19];
        private static readonly double[] _missingMarkers = [0.0, 0.1, 0.2, 0.3, 0.4, 0.5, 0.6];
        private static readonly int[] _defaultChunkLengths = [2048, 2048, 5];
        private static readonly int[] _binaryWriteLengths = [6, 2];
        private static readonly byte[] _binaryBytes = [3, 0, 9, 0, 13, 0, 19, 0];

        private static byte[] Data => Encoding.UTF8.GetBytes(DataReaderFixtures.MINIMAL_UTF8_20DATAVALUES);

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public async Task ReadBinaryDataValuesWritesSelectedValuesInCodecFormat(bool asynchronous)
        {
            using Stream input = asynchronous ? new AsyncOnlyStream(Data) : new MemoryStream(Data);
            using PxFileStreamDataReader reader = new(input);
            using MemoryStream output = asynchronous ? new AsyncBinaryDestination() : new MemoryStream();
            Int16Codec codec = new();
            CancellationToken token = TestContext.CancellationToken;

            if (asynchronous)
            {
                await ((IPxBinaryDataOutput)reader).ReadBinaryDataValuesAsync(output, codec, _sparse, _testMeta, chunkSize: 3, cancellationToken: token);
            }
            else
            {
                ((IPxBinaryDataOutput)reader).ReadBinaryDataValues(output, codec, _sparse, _testMeta, chunkSize: 3);
            }

            Assert.IsTrue(output.CanWrite);
            CollectionAssert.AreEqual(_binaryBytes, output.ToArray());
            if (output is AsyncBinaryDestination asyncOutput)
            {
                CollectionAssert.AreEqual(_binaryWriteLengths, asyncOutput.WriteLengths);
                Assert.AreEqual(token, asyncOutput.WriteToken);
            }
        }

        [TestMethod]
        public async Task ReadBinaryDataValuesAsyncCancellationDuringPendingWriteThrowsTaskCanceledException()
        {
            using CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.CancellationToken);
            using AsyncOnlyStream input = new(Data);
            using PxFileStreamDataReader reader = new(input);
            using PendingCancellationBinaryDestination output = new();

            Task writeTask = ((IPxBinaryDataOutput)reader).ReadBinaryDataValuesAsync(
                output,
                new Int16Codec(),
                _sparse,
                _testMeta,
                chunkSize: 3,
                cancellationToken: cancellation.Token);

            try
            {
                await output.WriteStarted.WaitAsync(TestContext.CancellationToken);
            }
            finally
            {
                await cancellation.CancelAsync();
            }

            TaskCanceledException exception = await Assert.ThrowsExactlyAsync<TaskCanceledException>(() => writeTask);

            Assert.AreEqual(cancellation.Token, exception.CancellationToken);
            Assert.AreEqual(cancellation.Token, output.WriteToken);
            Assert.AreEqual(1, output.WriteCount);
            Assert.AreEqual(0, output.CompletedWriteCount);
        }

        [TestMethod]
        public void ReadBinaryDataValuesRejectsInputAsDestinationBeforeReading()
        {
            using MemoryStream input = new(Data);
            using PxFileStreamDataReader reader = new(input);

            ArgumentException exception = Assert.ThrowsExactly<ArgumentException>(() =>
                reader.ReadBinaryDataValues(input, new Int16Codec(), _sparse, _testMeta));

            Assert.AreEqual("destination", exception.ParamName);
            Assert.AreEqual(0L, input.Position);
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public async Task ChunkedReaderInterfaceSupportsSyncAndAsyncReads(bool asynchronous)
        {
            using Stream input = asynchronous ? new AsyncOnlyStream(Data) : new MemoryStream(Data);
            using PxFileStreamDataReader reader = new(input);
            List<double> values = [];
            void Consume(ReadOnlyMemory<DoubleDataValue> chunk) =>
                values.AddRange(chunk.ToArray().Select(value => value.UnsafeValue));

            if (asynchronous)
            {
                await ((IPxChunkedDataReader)reader).ReadDoubleDataValuesInChunksAsync(
                    (chunk, _) =>
                    {
                        Consume(chunk);
                        return ValueTask.CompletedTask;
                    },
                    _sparse,
                    _testMeta,
                    chunkSize: 3,
                    cancellationToken: TestContext.CancellationToken);
            }
            else
            {
                ((IPxChunkedDataReader)reader).ReadDoubleDataValuesInChunks(Consume, _sparse, _testMeta, chunkSize: 3);
            }

            CollectionAssert.AreEqual(_sparseValues, values);
        }

        private sealed class AsyncBinaryDestination : MemoryStream
        {
            internal List<int> WriteLengths { get; } = [];
            internal CancellationToken WriteToken { get; private set; }

            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
            public override void Write(ReadOnlySpan<byte> buffer) => throw new NotSupportedException();

            public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
            {
                await Task.Yield();
                cancellationToken.ThrowIfCancellationRequested();
                WriteLengths.Add(buffer.Length);
                WriteToken = cancellationToken;
                byte[] bytes = buffer.ToArray();
                base.Write(bytes, 0, bytes.Length);
            }
        }

        private sealed class PendingCancellationBinaryDestination : MemoryStream
        {
            private readonly TaskCompletionSource _writeStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);

            internal Task WriteStarted => _writeStarted.Task;
            internal CancellationToken WriteToken { get; private set; }
            internal int WriteCount { get; private set; }
            internal int CompletedWriteCount { get; private set; }

            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
            public override void Write(ReadOnlySpan<byte> buffer) => throw new NotSupportedException();

            public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
            {
                WriteCount++;
                WriteToken = cancellationToken;
                _writeStarted.TrySetResult();
                await Task.Delay(Timeout.Infinite, cancellationToken);
                CompletedWriteCount++;
            }
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public async Task ReadDoubleDataValuesInChunksWithDefaultSizeReturnsFullAndPartialChunks(bool asynchronous)
        {
            double[] expected = [.. Enumerable.Range(0, 4101).Select(i => (double)i)];
            byte[] data = Encoding.UTF8.GetBytes("DATA=" + string.Join(" ", Enumerable.Range(0, expected.Length)) + ";");
            MatrixMetadata metadata = TestModelBuilder.BuildTestMetadata([1, expected.Length, 1]);
            using MemoryStream stream = new(data);
            using PxFileStreamDataReader reader = new(stream);
            List<int> lengths = [];
            List<double> values = [];

            void Consume(ReadOnlyMemory<DoubleDataValue> chunk)
            {
                lengths.Add(chunk.Length);
                values.AddRange(chunk.ToArray().Select(value => value.UnsafeValue));
            }

            if (asynchronous)
            {
                await reader.ReadDoubleDataValuesInChunksAsync((chunk, _) =>
                {
                    Consume(chunk);
                    return ValueTask.CompletedTask;
                }, metadata, metadata, cancellationToken: TestContext.CancellationToken);
            }
            else
            {
                reader.ReadDoubleDataValuesInChunks(Consume, metadata, metadata);
            }

            CollectionAssert.AreEqual(_defaultChunkLengths, lengths);
            CollectionAssert.AreEqual(expected, values);
        }

        [TestMethod]
        [DataRow(0)]
        [DataRow(-1)]
        public async Task ReadDoubleDataValuesInChunksAsyncWithInvalidSizeThrowsBeforeReading(int chunkSize)
        {
            using AsyncOnlyStream stream = new(Data);
            using PxFileStreamDataReader reader = new(stream);

            ArgumentOutOfRangeException exception = await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() =>
                reader.ReadDoubleDataValuesInChunksAsync((_, _) => ValueTask.CompletedTask, _testMeta, _testMeta, chunkSize, TestContext.CancellationToken));

            Assert.AreEqual("chunkSize", exception.ParamName);
            Assert.AreEqual(0, stream.ReadCount);
        }

        [TestMethod]
        [DataRow(1, 1, false)]
        [DataRow(3, 7, false)]
        [DataRow(7, 3, true)]
        [DataRow(20, 64 * 1024, true)]
        [DataRow(64, 5, false)]
        public void ReadDoubleDataValuesInChunksReturnsAllValuesInBoundedChunks(int chunkSize, int readBufferSize, bool canSeek)
        {
            using Stream stream = canSeek ? new MemoryStream(Data) : new NonSeekableReadOnlyStream(Data);
            using PxFileStreamDataReader reader = new(stream, null, readBufferSize);
            List<int> chunkLengths = [];
            List<double> values = [];

            reader.ReadDoubleDataValuesInChunks(chunk =>
            {
                chunkLengths.Add(chunk.Length);
                values.AddRange(chunk.ToArray().Select(v => v.UnsafeValue));
            }, _testMeta, _testMeta, chunkSize);

            CollectionAssert.AreEqual(_allValues, values);
            AssertChunkLengths(chunkLengths, chunkSize, _allValues.Length);
        }

        [TestMethod]
        [DataRow(1)]
        [DataRow(3)]
        public void ReadDecimalDataValuesInChunksSparseSelectionReturnsSelectedValues(int chunkSize)
        {
            using NonSeekableReadOnlyStream stream = new(Data);
            using PxFileStreamDataReader reader = new(stream, null, 4);
            List<decimal> values = [];

            reader.ReadDecimalDataValuesInChunks(chunk => values.AddRange(chunk.ToArray().Select(v => v.UnsafeValue)), _sparse, _testMeta, chunkSize);

            CollectionAssert.AreEqual(new decimal[] { 3, 9, 13, 19 }, values);
        }

        [TestMethod]
        public void ReadUnsafeDoublesInChunksMapsMissingValues()
        {
            byte[] data = Encoding.UTF8.GetBytes(DataReaderFixtures.MINIMAL_UTF8_20DATAVALUES_WITH_MISSING);
            using MemoryStream stream = new(data);
            using PxFileStreamDataReader reader = new(stream, null, 3);
            List<double> values = [];

            reader.ReadUnsafeDoublesInChunks(chunk => values.AddRange(chunk.ToArray()), _testMeta, _testMeta, _missingMarkers, 6);

            double[] expected = [.. Enumerable.Range(0, 20).Select(i => i % 2 == 1 ? i : i < 10 ? 0.1 : 0.3)];
            CollectionAssert.AreEqual(expected, values);
        }

        [TestMethod]
        public void ReadDoubleDataValuesInChunksContinuesFromPreviousRead()
        {
            using NonSeekableReadOnlyStream stream = new(Data);
            using PxFileStreamDataReader reader = new(stream, null, 8);
            DoubleDataValue[] firstRow = new DoubleDataValue[10];
            List<double> secondRow = [];

            reader.ReadDoubleDataValues(firstRow, 0, _firstRow, _testMeta);
            reader.ReadDoubleDataValuesInChunks(chunk => secondRow.AddRange(chunk.ToArray().Select(v => v.UnsafeValue)), _secondRow, _testMeta, 4);

            CollectionAssert.AreEqual(_allValues[10..], secondRow);
            Assert.ThrowsExactly<ArgumentException>(() => reader.ReadDoubleDataValues(firstRow, 0, _firstRow, _testMeta));
        }

        [TestMethod]
        public void ReadDoubleDataValuesInChunksCanContinueWithArrayRead()
        {
            using NonSeekableReadOnlyStream stream = new(Data);
            using PxFileStreamDataReader reader = new(stream, null, 8);
            List<double> firstRow = [];
            DoubleDataValue[] secondRow = new DoubleDataValue[10];

            reader.ReadDoubleDataValuesInChunks(
                chunk => firstRow.AddRange(chunk.ToArray().Select(value => value.UnsafeValue)),
                _firstRow,
                _testMeta,
                4);
            reader.ReadDoubleDataValues(secondRow, 0, _secondRow, _testMeta);

            CollectionAssert.AreEqual(_allValues[..10], firstRow);
            CollectionAssert.AreEqual(_allValues[10..], secondRow.Select(value => value.UnsafeValue).ToArray());
        }

        [TestMethod]
        public void ReadDoubleDataValuesInChunksBeyondDataSectionThrowsAfterDeliveringAvailableValues()
        {
            MatrixMetadata largerMeta = TestModelBuilder.BuildTestMetadata([3, 5, 2]);
            using MemoryStream stream = new(Data);
            using PxFileStreamDataReader reader = new(stream);
            List<double> values = [];

            Assert.ThrowsExactly<ArgumentException>(() =>
                reader.ReadDoubleDataValuesInChunks(chunk => values.AddRange(chunk.ToArray().Select(v => v.UnsafeValue)), largerMeta, largerMeta, 8));

            CollectionAssert.AreEqual(_allValues, values);
        }

        [TestMethod]
        public void ReadDoubleDataValuesInChunksPropagatesConsumerException()
        {
            using MemoryStream stream = new(Data);
            using PxFileStreamDataReader reader = new(stream);
            int calls = 0;

            Assert.ThrowsExactly<InvalidOperationException>(() =>
                reader.ReadDoubleDataValuesInChunks(_ =>
                {
                    calls++;
                    throw new InvalidOperationException();
                }, _testMeta, _testMeta, 5));

            Assert.AreEqual(1, calls);
        }

        [TestMethod]
        [DataRow(0)]
        [DataRow(-1)]
        public void ReadDoubleDataValuesInChunksWithInvalidArgumentsThrowsBeforeReading(int chunkSize)
        {
            using CountingSeekableStream stream = new(Data);
            using PxFileStreamDataReader reader = new(stream);

            ArgumentOutOfRangeException exception = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => reader.ReadDoubleDataValuesInChunks(_ => { }, _testMeta, _testMeta, chunkSize));
            Assert.AreEqual("chunkSize", exception.ParamName);
            Assert.ThrowsExactly<ArgumentNullException>(() => reader.ReadDoubleDataValuesInChunks(null!, _testMeta, _testMeta));
            Assert.AreEqual(0, stream.Position);
        }

        [TestMethod]
        public void ReadDoubleDataValuesInChunksWithEmptyTargetDimensionThrowsBeforeReading()
        {
            MatrixMap emptyTarget = new(
            [
                new DimensionMap("var0", []),
                new DimensionMap("var1", ["var1_val0"]),
                new DimensionMap("var2", ["var2_val0"])
            ]);
            using CountingSeekableStream stream = new(Data);
            using PxFileStreamDataReader reader = new(stream);
            int calls = 0;

            ArgumentException exception = Assert.ThrowsExactly<ArgumentException>(() =>
                reader.ReadDoubleDataValuesInChunks(_ => calls++, emptyTarget, _testMeta));

            Assert.AreEqual("target", exception.ParamName);
            Assert.AreEqual(0, calls);
            Assert.AreEqual(0, stream.Position);
        }

        [TestMethod]
        public async Task ReadDoubleDataValuesInChunksAsyncWithEmptyTargetDimensionThrowsBeforeReading()
        {
            MatrixMap emptyTarget = new(
            [
                new DimensionMap("var0", ["var0_val0"]),
                new DimensionMap("var1", []),
                new DimensionMap("var2", ["var2_val0"])
            ]);
            using AsyncOnlyStream stream = new(Data);
            using PxFileStreamDataReader reader = new(stream);
            int calls = 0;

            ArgumentException exception = await Assert.ThrowsExactlyAsync<ArgumentException>(() =>
                reader.ReadDoubleDataValuesInChunksAsync((_, _) =>
                {
                    calls++;
                    return ValueTask.CompletedTask;
                }, emptyTarget, _testMeta, cancellationToken: TestContext.CancellationToken));

            Assert.AreEqual("target", exception.ParamName);
            Assert.AreEqual(0, calls);
            Assert.AreEqual(0, stream.ReadCount);
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public async Task ReadDoubleDataValuesInChunksWithLargeSelectionDeliversValuesBeforeReportingTruncatedInput(bool asynchronous)
        {
            MatrixMetadata complete = TestModelBuilder.BuildTestMetadata([2, 256, 256, 256, 256]);
            using MemoryStream stream = new(Data);
            using PxFileStreamDataReader reader = new(stream);
            List<double> values = [];
            void Consume(ReadOnlyMemory<DoubleDataValue> chunk) =>
                values.AddRange(chunk.ToArray().Select(value => value.UnsafeValue));

            ArgumentException exception = await Assert.ThrowsExactlyAsync<ArgumentException>(async () =>
            {
                if (asynchronous)
                {
                    await reader.ReadDoubleDataValuesInChunksAsync((chunk, _) =>
                    {
                        Consume(chunk);
                        return ValueTask.CompletedTask;
                    }, complete, complete, chunkSize: 8, cancellationToken: TestContext.CancellationToken);
                }
                else
                {
                    reader.ReadDoubleDataValuesInChunks(Consume, complete, complete, chunkSize: 8);
                }
            });

            Assert.IsNull(exception.ParamName);
            CollectionAssert.AreEqual(_allValues, values);
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public async Task ReadDoubleDataValuesInChunksWithLargeTargetOffsetDoesNotWrap(bool asynchronous)
        {
            MatrixMetadata complete = TestModelBuilder.BuildTestMetadata([2, 256, 256, 256, 256]);
            MatrixMap target = new(
            [
                new DimensionMap("var0", ["var0_val1"]),
                new DimensionMap("var1", ["var1_val0"]),
                new DimensionMap("var2", ["var2_val0"]),
                new DimensionMap("var3", ["var3_val0"]),
                new DimensionMap("var4", ["var4_val0"])
            ]);
            using MemoryStream stream = new(Data);
            using PxFileStreamDataReader reader = new(stream);
            int delivered = 0;

            ArgumentException exception = await Assert.ThrowsExactlyAsync<ArgumentException>(async () =>
            {
                if (asynchronous)
                {
                    await reader.ReadDoubleDataValuesInChunksAsync((chunk, _) =>
                    {
                        delivered += chunk.Length;
                        return ValueTask.CompletedTask;
                    }, target, complete, chunkSize: 1, cancellationToken: TestContext.CancellationToken);
                }
                else
                {
                    reader.ReadDoubleDataValuesInChunks(chunk => delivered += chunk.Length, target, complete, chunkSize: 1);
                }
            });

            Assert.IsNull(exception.ParamName);
            Assert.AreEqual(0, delivered);
        }

        [TestMethod]
        public void ReadDoubleDataValuesRejectsLargeSelectionThatDoesNotFitInArray()
        {
            MatrixMetadata complete = TestModelBuilder.BuildTestMetadata([2, 256, 256, 256, 256]);
            using MemoryStream stream = new(Data);
            using PxFileStreamDataReader reader = new(stream);
            DoubleDataValue[] buffer = new DoubleDataValue[1];

            ArgumentException exception = Assert.ThrowsExactly<ArgumentException>(() =>
                reader.ReadDoubleDataValues(buffer, 0, complete, complete));

            Assert.AreEqual("buffer", exception.ParamName);
            Assert.AreEqual(0, stream.Position);
        }

        [TestMethod]
        [DataRow(1, 1)]
        [DataRow(3, 7)]
        [DataRow(20, 64 * 1024)]
        public async Task ReadDoubleDataValuesInChunksAsyncUsesOnlyAsynchronousReadsAndReturnsAllValues(int chunkSize, int readBufferSize)
        {
            using AsyncOnlyStream stream = new(Data);
            using PxFileStreamDataReader reader = new(stream, null, readBufferSize);
            List<int> chunkLengths = [];
            List<double> values = [];

            await reader.ReadDoubleDataValuesInChunksAsync(async (chunk, cancellationToken) =>
            {
                chunkLengths.Add(chunk.Length);
                values.AddRange(chunk.ToArray().Select(v => v.UnsafeValue));
                await Task.Yield();
            }, _testMeta, _testMeta, chunkSize, TestContext.CancellationToken);

            CollectionAssert.AreEqual(_allValues, values);
            AssertChunkLengths(chunkLengths, chunkSize, _allValues.Length);
        }

        [TestMethod]
        public async Task ReadDecimalAndUnsafeDoublesInChunksAsyncReturnSelectedValues()
        {
            using NonSeekableReadOnlyStream decimalStream = new(Data);
            using PxFileStreamDataReader decimalReader = new(decimalStream, null, 4);
            List<decimal> decimals = [];
            using NonSeekableReadOnlyStream doubleStream = new(Data);
            using PxFileStreamDataReader doubleReader = new(doubleStream, null, 4);
            List<double> doubles = [];

            await decimalReader.ReadDecimalDataValuesInChunksAsync((chunk, _) =>
            {
                decimals.AddRange(chunk.ToArray().Select(v => v.UnsafeValue));
                return ValueTask.CompletedTask;
            }, _sparse, _testMeta, 3, TestContext.CancellationToken);
            await doubleReader.ReadUnsafeDoublesInChunksAsync((chunk, _) =>
            {
                doubles.AddRange(chunk.ToArray());
                return ValueTask.CompletedTask;
            }, _sparse, _testMeta, _missingMarkers, 3, TestContext.CancellationToken);

            CollectionAssert.AreEqual(new decimal[] { 3, 9, 13, 19 }, decimals);
            CollectionAssert.AreEqual(new double[] { 3, 9, 13, 19 }, doubles);
        }

        [TestMethod]
        public async Task ReadDoubleDataValuesInChunksAsyncDoesNotReadWhileConsumerIsPending()
        {
            using AsyncOnlyStream stream = new(Data);
            using PxFileStreamDataReader reader = new(stream, null, 1);
            List<(int Before, int After)> readCounts = [];

            await reader.ReadDoubleDataValuesInChunksAsync(async (chunk, cancellationToken) =>
            {
                int before = stream.ReadCount;
                await Task.Delay(5, cancellationToken);
                readCounts.Add((before, stream.ReadCount));
            }, _testMeta, _testMeta, 4, TestContext.CancellationToken);

            Assert.HasCount(5, readCounts);
            Assert.IsTrue(readCounts.All(counts => counts.Before == counts.After));
        }

        [TestMethod]
        public async Task ReadDoubleDataValuesInChunksAsyncCancelledByConsumerStopsAtNextChunkBoundary()
        {
            using CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.CancellationToken);
            using MemoryStream stream = new(Data);
            using PxFileStreamDataReader reader = new(stream);
            int calls = 0;

            TaskCanceledException exception = await Assert.ThrowsExactlyAsync<TaskCanceledException>(() =>
                reader.ReadDoubleDataValuesInChunksAsync(async (chunk, cancellationToken) =>
                {
                    calls++;
                    await cancellation.CancelAsync();
                }, _testMeta, _testMeta, 5, cancellation.Token));

            Assert.AreEqual(1, calls);
            Assert.AreEqual(cancellation.Token, exception.CancellationToken);
        }

        [TestMethod]
        public async Task ReadDoubleDataValuesInChunksAsyncPropagatesConsumerException()
        {
            using MemoryStream stream = new(Data);
            using PxFileStreamDataReader reader = new(stream);

            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() =>
                reader.ReadDoubleDataValuesInChunksAsync((_, _) => throw new InvalidOperationException(), _testMeta, _testMeta, 5, TestContext.CancellationToken));
        }

        private static void AssertChunkLengths(List<int> chunkLengths, int chunkSize, int total)
        {
            Assert.AreEqual(total, chunkLengths.Sum());
            Assert.IsTrue(chunkLengths.All(length => length > 0));
            Assert.IsTrue(chunkLengths.SkipLast(1).All(length => length == chunkSize));
            Assert.IsLessThanOrEqualTo(chunkSize, chunkLengths[^1]);
        }

        private sealed class AsyncOnlyStream(byte[] data) : Stream
        {
            private readonly MemoryStream _inner = new(data);
            private int _readCount;

            public int ReadCount => _readCount;

            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
            public override void Flush() { }
            public override int Read(byte[] buffer, int offset, int count) => throw new InvalidOperationException("Synchronous read is not allowed.");
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

            public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            {
                await Task.Yield();
                Interlocked.Increment(ref _readCount);
                return _inner.Read(buffer.Span);
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing) _inner.Dispose();
                base.Dispose(disposing);
            }
        }
    }
}
