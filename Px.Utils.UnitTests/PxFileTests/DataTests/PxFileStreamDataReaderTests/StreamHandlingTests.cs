using Px.Utils.Models.Data.DataValue;
using Px.Utils.Models.Metadata;
using Px.Utils.PxFile;
using Px.Utils.PxFile.Data;
using Px.Utils.UnitTests.BinaryData;
using PxFileTests.Fixtures;
using System.Text;

namespace Px.Utils.UnitTests.PxFileTests.DataTests.PxFileStreamDataReaderTests
{
    [TestClass]
    public class StreamHandlingTests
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

        private static readonly double[] _expectedFirstRow = [0.0, 1.0, 2.0, 3.0, 4.0, 5.0, 6.0, 7.0, 8.0, 9.0];
        private static readonly double[] _expectedSecondRow = [10.0, 11.0, 12.0, 13.0, 14.0, 15.0, 16.0, 17.0, 18.0, 19.0];

        private static byte[] Data => Encoding.UTF8.GetBytes(DataReaderFixtures.MINIMAL_UTF8_20DATAVALUES);

        [TestMethod]
        [DataRow(2)]
        [DataRow(8)]
        [DataRow(4096)]
        public void ReadDoubleDataValuesFromNonSeekableStreamInPartsReturnsCorrectValues(int readBufferSize)
        {
            // Arrange
            using NonSeekableReadOnlyStream stream = new(Data);
            using PxFileStreamDataReader reader = new(stream, null, readBufferSize);
            DoubleDataValue[] targetBuffer = new DoubleDataValue[10];

            // Act and Assert
            reader.ReadDoubleDataValues(targetBuffer, 0, _firstRow, _testMeta);
            CollectionAssert.AreEqual(_expectedFirstRow, targetBuffer.Select(v => v.UnsafeValue).ToArray());

            reader.ReadDoubleDataValues(targetBuffer, 0, _secondRow, _testMeta);
            CollectionAssert.AreEqual(_expectedSecondRow, targetBuffer.Select(v => v.UnsafeValue).ToArray());
        }

        [TestMethod]
        [DataRow(2)]
        [DataRow(8)]
        [DataRow(4096)]
        public async Task ReadDoubleDataValuesAsyncUsesOnlyAsynchronousStreamReads(int readBufferSize)
        {
            // Arrange
            using AsyncOnlyNonSeekableStream stream = new(Data);
            using PxFileStreamDataReader reader = new(stream, null, readBufferSize);
            DoubleDataValue[] targetBuffer = new DoubleDataValue[10];

            // Act and Assert
            await reader.ReadDoubleDataValuesAsync(targetBuffer, 0, _firstRow, _testMeta, TestContext.CancellationToken);
            CollectionAssert.AreEqual(_expectedFirstRow, targetBuffer.Select(v => v.UnsafeValue).ToArray());

            await reader.ReadDoubleDataValuesAsync(targetBuffer, 0, _secondRow, _testMeta, TestContext.CancellationToken);
            CollectionAssert.AreEqual(_expectedSecondRow, targetBuffer.Select(v => v.UnsafeValue).ToArray());
        }

        [TestMethod]
        public void ReadDoubleDataValuesFromNonSeekableStreamWithDataStartReturnsCorrectValues()
        {
            // Arrange
            byte[] data = Data;
            using MemoryStream seekable = new(data);
            long dataStart = StreamUtilities.FindDataStartPosition(seekable, PxFileConfiguration.Default, 4096);
            using NonSeekableReadOnlyStream stream = new(data);
            using PxFileStreamDataReader reader = new(stream, dataStart, null, 8);
            DoubleDataValue[] targetBuffer = new DoubleDataValue[20];

            // Act
            reader.ReadDoubleDataValues(targetBuffer, 0, _testMeta, _testMeta);

            // Assert
            CollectionAssert.AreEqual(_expectedFirstRow.Concat(_expectedSecondRow).ToArray(), targetBuffer.Select(v => v.UnsafeValue).ToArray());
        }

        [TestMethod]
        public void ReadDoubleDataValuesFromNonSeekableStreamWithUtf8BomReturnsCorrectValues()
        {
            // Arrange
            byte[] data = [.. Encoding.UTF8.GetPreamble(), .. Data];
            using NonSeekableReadOnlyStream stream = new(data);
            using PxFileStreamDataReader reader = new(stream);
            DoubleDataValue[] targetBuffer = new DoubleDataValue[20];

            // Act
            reader.ReadDoubleDataValues(targetBuffer, 0, _testMeta, _testMeta);

            // Assert
            CollectionAssert.AreEqual(_expectedFirstRow.Concat(_expectedSecondRow).ToArray(), targetBuffer.Select(v => v.UnsafeValue).ToArray());
        }

        [TestMethod]
        public void ReadDoubleDataValuesFromNonSeekableStreamWithBomBeforeDataKeywordReturnsCorrectValues()
        {
            byte[] data = [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes("DATA=0 1 2 3 4 5 6 7 8 9;\n")];
            using NonSeekableReadOnlyStream stream = new(data);
            using PxFileStreamDataReader reader = new(stream, null, 1);
            DoubleDataValue[] targetBuffer = new DoubleDataValue[10];

            reader.ReadDoubleDataValues(targetBuffer, 0, _firstRow, _testMeta);

            CollectionAssert.AreEqual(_expectedFirstRow, targetBuffer.Select(value => value.UnsafeValue).ToArray());
        }

        [TestMethod]
        public async Task ReadDoubleDataValuesAsyncFromNonSeekableStreamWithBomBeforeDataKeywordReturnsCorrectValues()
        {
            byte[] data = [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes("DATA=0 1 2 3 4 5 6 7 8 9;\n")];
            using NonSeekableReadOnlyStream stream = new(data);
            using PxFileStreamDataReader reader = new(stream, null, 1);
            DoubleDataValue[] targetBuffer = new DoubleDataValue[10];

            await reader.ReadDoubleDataValuesAsync(targetBuffer, 0, _firstRow, _testMeta, TestContext.CancellationToken);

            CollectionAssert.AreEqual(_expectedFirstRow, targetBuffer.Select(value => value.UnsafeValue).ToArray());
        }

        [TestMethod]
        public void ReadDoubleDataValuesFromNonSeekableStreamWithoutDataThrowsArgumentException()
        {
            // Arrange
            byte[] data = Encoding.UTF8.GetBytes("CHARSET=\"ANSI\";\nCOPYRIGHT=YES;\n");
            using NonSeekableReadOnlyStream stream = new(data);
            using PxFileStreamDataReader reader = new(stream);
            DoubleDataValue[] targetBuffer = new DoubleDataValue[20];

            // Act and Assert
            Assert.ThrowsExactly<ArgumentException>(() => reader.ReadDoubleDataValues(targetBuffer, 0, _testMeta, _testMeta));
        }

        [TestMethod]
        [DataRow(";\n")]
        [DataRow("; ")]
        [DataRow(" ;")]
        public void ReadDoubleDataValuesAtEntryTerminatorDoesNotReadPastIt(string terminatorSuffix)
        {
            byte[] data = Encoding.UTF8.GetBytes($"0 1 2 3 4 5 6 7 8 9 10 11 12 13 14 15 16 17 18 19{terminatorSuffix}");
            using TerminatorBoundedStream stream = new(data);
            using PxFileStreamDataReader reader = new(stream, 0, null, data.Length);
            DoubleDataValue[] targetBuffer = new DoubleDataValue[20];

            reader.ReadDoubleDataValues(targetBuffer, 0, _testMeta, _testMeta);

            Assert.AreEqual(1, stream.ReadCount);
            CollectionAssert.AreEqual(_expectedFirstRow.Concat(_expectedSecondRow).ToArray(), targetBuffer.Select(value => value.UnsafeValue).ToArray());

            Assert.ThrowsExactly<ArgumentException>(() => reader.ReadDoubleDataValues(targetBuffer, 0, _firstRow, _testMeta));
            Assert.AreEqual(1, stream.ReadCount);
        }

        [TestMethod]
        [DataRow(";\n")]
        [DataRow("; ")]
        [DataRow(" ;")]
        public async Task ReadDoubleDataValuesAsyncAtEntryTerminatorDoesNotReadPastIt(string terminatorSuffix)
        {
            byte[] data = Encoding.UTF8.GetBytes($"0 1 2 3 4 5 6 7 8 9 10 11 12 13 14 15 16 17 18 19{terminatorSuffix}");
            using TerminatorBoundedStream stream = new(data);
            using PxFileStreamDataReader reader = new(stream, 0, null, data.Length);
            DoubleDataValue[] targetBuffer = new DoubleDataValue[20];

            await reader.ReadDoubleDataValuesAsync(targetBuffer, 0, _testMeta, _testMeta, TestContext.CancellationToken);

            Assert.AreEqual(1, stream.ReadCount);
            CollectionAssert.AreEqual(_expectedFirstRow.Concat(_expectedSecondRow).ToArray(), targetBuffer.Select(value => value.UnsafeValue).ToArray());

            await Assert.ThrowsExactlyAsync<ArgumentException>(
                () => reader.ReadDoubleDataValuesAsync(targetBuffer, 0, _firstRow, _testMeta, TestContext.CancellationToken));
            Assert.AreEqual(1, stream.ReadCount);
        }

        [TestMethod]
        public void ReadDoubleDataValuesFromSeekableStreamLeavesPositionAfterLastReadValue()
        {
            // Arrange
            byte[] data = Data;
            using MemoryStream stream = new(data);
            using PxFileStreamDataReader reader = new(stream);
            DoubleDataValue[] targetBuffer = new DoubleDataValue[10];
            long expectedPosition = data.AsSpan().IndexOf("9 "u8) + 2;

            // Act
            reader.ReadDoubleDataValues(targetBuffer, 0, _firstRow, _testMeta);

            // Assert
            Assert.AreEqual(expectedPosition, stream.Position);
        }

        [TestMethod]
        public void ReadDoubleDataValuesWithTooSmallBufferThrowsArgumentException()
        {
            // Arrange
            using MemoryStream stream = new(Data);
            using PxFileStreamDataReader reader = new(stream);
            DoubleDataValue[] targetBuffer = new DoubleDataValue[10];

            // Act and Assert
            Assert.ThrowsExactly<ArgumentException>(() => reader.ReadDoubleDataValues(targetBuffer, 1, _firstRow, _testMeta));
        }

        [TestMethod]
        public async Task ReadDoubleDataValuesAsyncDoesNotCaptureSynchronizationContext()
        {
            // Arrange
            using DelayedReadMemoryStream stream = new(Data);
            using PxFileStreamDataReader reader = new(stream);
            DoubleDataValue[] targetBuffer = new DoubleDataValue[20];
            RecordingSynchronizationContext context = new();
            SynchronizationContext? previousContext = SynchronizationContext.Current;
            Task readTask;

            try
            {
                SynchronizationContext.SetSynchronizationContext(context);
                readTask = reader.ReadDoubleDataValuesAsync(targetBuffer, 0, _testMeta, _testMeta, TestContext.CancellationToken);
            }
            finally
            {
                SynchronizationContext.SetSynchronizationContext(previousContext);
            }

            // Act
            await readTask;

            // Assert
            Assert.AreEqual(0, context.PostCount);
            CollectionAssert.AreEqual(
                _expectedFirstRow.Concat(_expectedSecondRow).ToArray(),
                targetBuffer.Select(v => v.UnsafeValue).ToArray());
        }

        [TestMethod]
        [DataRow(true, false)]
        [DataRow(false, false)]
        [DataRow(true, true)]
        [DataRow(false, true)]
        public async Task ReadDoubleDataValuesAsyncCancellationDuringStreamReadThrowsTaskCanceledException(bool canSeek, bool explicitDataStart)
        {
            using CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.CancellationToken);
            using CancellationReadStream stream = new(Data, canSeek);
            using PxFileStreamDataReader reader = explicitDataStart
                ? new(stream, 1)
                : new(stream);
            DoubleDataValue[] buffer = new DoubleDataValue[20];

            Task readTask = reader.ReadDoubleDataValuesAsync(buffer, 0, _testMeta, _testMeta, cancellation.Token);
            try
            {
                await stream.ReadStarted.WaitAsync(TestContext.CancellationToken);
            }
            finally
            {
                await cancellation.CancelAsync();
            }

            TaskCanceledException exception = await Assert.ThrowsExactlyAsync<TaskCanceledException>(() => readTask);
            Assert.AreEqual(cancellation.Token, exception.CancellationToken);
            Assert.IsInstanceOfType<OperationCanceledException>(exception.InnerException);
        }

        private sealed class CancellationReadStream(byte[] data, bool canSeek) : MemoryStream(data)
        {
            private readonly TaskCompletionSource _readStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);

            public override bool CanSeek => canSeek;

            public Task ReadStarted => _readStarted.Task;

            public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            {
                TaskCompletionSource cancelled = new(TaskCreationOptions.RunContinuationsAsynchronously);
                using CancellationTokenRegistration registration = cancellationToken.Register(() => cancelled.TrySetResult());
                _readStarted.TrySetResult();
                await cancelled.Task.ConfigureAwait(false);
                cancellationToken.ThrowIfCancellationRequested();
                return 0;
            }
        }

        private sealed class DelayedReadMemoryStream(byte[] data) : MemoryStream(data)
        {
            public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            {
                await Task.Delay(1, cancellationToken).ConfigureAwait(false);
                return await base.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
            }
        }

        private sealed class TerminatorBoundedStream(byte[] data) : Stream
        {
            private int _readCount;
            private int _position;

            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

            public int ReadCount => _readCount;

            public override int Read(byte[] buffer, int offset, int count)
            {
                return ReadOnce(data.AsSpan(_position, data.Length - _position), buffer.AsSpan(offset, count));
            }

            public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (Interlocked.Increment(ref _readCount) > 1)
                {
                    throw new InvalidOperationException("The reader read beyond the DATA terminator.");
                }

                int bytesRead = Math.Min(buffer.Length, data.Length - _position);
                data.AsMemory(_position, bytesRead).CopyTo(buffer);
                _position += bytesRead;
                return ValueTask.FromResult(bytesRead);
            }

            public override void Flush() { }
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

            private int ReadOnce(ReadOnlySpan<byte> source, Span<byte> destination)
            {
                if (Interlocked.Increment(ref _readCount) > 1)
                {
                    throw new InvalidOperationException("The reader read beyond the DATA terminator.");
                }

                int bytesRead = Math.Min(source.Length, destination.Length);
                source[..bytesRead].CopyTo(destination);
                _position += bytesRead;
                return bytesRead;
            }
        }

        private sealed class RecordingSynchronizationContext : SynchronizationContext
        {
            private int _postCount;

            public int PostCount => _postCount;

            public override void Post(SendOrPostCallback d, object? state)
            {
                Interlocked.Increment(ref _postCount);
                ThreadPool.QueueUserWorkItem(
                    static queuedState =>
                    {
                        (SendOrPostCallback callback, object? state) = ((SendOrPostCallback, object?))queuedState!;
                        callback(state);
                    },
                    (d, state));
            }
        }

        private sealed class AsyncOnlyNonSeekableStream(byte[] data) : Stream
        {
            private readonly MemoryStream _inner = new(data);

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
