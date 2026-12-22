using Px.Utils.BinaryData.ValueConverters;
using Px.Utils.Models.Data;
using Px.Utils.Models.Data.DataValue;

namespace Px.Utils.UnitTests.BinaryData.ValueConverters
{
    [TestClass]
    public class BinaryValueCodecAsyncWriteTests
    {
        [TestMethod]
        public async Task WriteAsyncWritesAllValuesAcrossMultipleBufferFills()
        {
            Int16Codec codec = new(Int16Codec.ByteCount);
            DoubleDataValue[] input = [.. Enumerable.Range(0, 64).Select(value => new DoubleDataValue(value, DataValueType.Exists))];
            using MemoryStream expected = new();
            codec.Write(input, expected);

            using AsyncWriteOnlyStream output = new();
            await ((IAsyncBinaryValueCodec)codec).WriteAsync(input, output);

            Assert.IsTrue(output.WriteLengths.Count > 1);
            Assert.AreEqual(expected.Length, (long)output.WriteLengths.Sum());
            CollectionAssert.AreEqual(expected.ToArray(), output.ToArray());
        }

        private sealed class AsyncWriteOnlyStream : MemoryStream
        {
            internal List<int> WriteLengths { get; } = [];

            public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
            {
                WriteLengths.Add(buffer.Length);
                base.Write(buffer.Span);
                return ValueTask.CompletedTask;
            }
        }
    }
}
