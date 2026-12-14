using Px.Utils.Models.Data.DataValue;
using Px.Utils.Models.Metadata;
using System.Runtime.CompilerServices;

namespace Px.Utils.PxFile.Data
{
    /// <summary>
    /// Converts one raw data value token into <typeparamref name="T"/>.
    /// Implemented by structs so the parse call can be inlined into the hot loop.
    /// </summary>
    internal interface IDataValueParser<T>
    {
        T Parse(char[] buffer, int length);
    }

    internal readonly struct DoubleDataValueParser : IDataValueParser<DoubleDataValue>
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DoubleDataValue Parse(char[] buffer, int length) => DataValueParsers.FastParseDoubleDataValueDangerous(buffer, length);
    }

    internal readonly struct DecimalDataValueParser : IDataValueParser<DecimalDataValue>
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DecimalDataValue Parse(char[] buffer, int length) => DataValueParsers.FastParseDecimalDataValueDangerous(buffer, length);
    }

    internal readonly struct UnsafeDoubleParser(double[] missingValueEncodings) : IDataValueParser<double>
    {
        private readonly double[] _missingValueEncodings = missingValueEncodings;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double Parse(char[] buffer, int length) => DataValueParsers.FastParseUnsafeDoubleDangerous(buffer, length, _missingValueEncodings);
    }

    /// <summary>
    /// Forward-only, resumable parser for the data section of a PX file.
    /// Consumes the data section in arbitrary byte chunks and emits the values selected by the target map,
    /// so the caller decides how input is read and where output goes. Never seeks.
    /// </summary>
    internal sealed class DataSectionParser<T, TParser> where TParser : struct, IDataValueParser<T>
    {
        private const int ValidCharactersMinIndex = 0x21;
        private const byte ValueSeparator = (byte)' ';
        private const int MaxValueLength = 30;

        private readonly DataIndexer _indexer;
        private readonly TParser _parser;
        private readonly char _entrySeparator;
        private readonly char[] _valueBuffer = new char[MaxValueLength];
        private int _valueLength;

        /// <summary>
        /// Number of data values passed in the data section so far, including values not selected by the target.
        /// </summary>
        public long ReadIndex { get; private set; }

        /// <summary>
        /// Number of values selected by the target map.
        /// </summary>
        public int DataLength => _indexer.DataLength;

        /// <summary>
        /// Number of values in the complete data map.
        /// </summary>
        public long CompleteDataLength { get; }

        /// <summary>
        /// True when every value selected by the target has been emitted, or the input ended.
        /// </summary>
        public bool IsFinished { get; private set; }

        /// <summary>
        /// True when the current value ends with the data section entry separator.
        /// </summary>
        public bool IsAtEntryTerminator => _valueLength > 0 && _valueBuffer[_valueLength - 1] == _entrySeparator;

        /// <summary>
        /// True when the data section entry separator was parsed with the final value.
        /// </summary>
        public bool HasReachedEntryTerminator { get; private set; }

        /// <param name="complete">Map of the complete data section.</param>
        /// <param name="target">Map of the values to emit. Must follow the order of <paramref name="complete"/>.</param>
        /// <param name="parser">Value parser.</param>
        /// <param name="readIndex">Number of values already passed in the data section before the first byte given to this parser.</param>
        /// <param name="entrySeparator">Character that terminates the data section.</param>
        public DataSectionParser(IMatrixMap complete, IMatrixMap target, TParser parser, long readIndex, char entrySeparator)
        {
            _indexer = new DataIndexer(complete, target);
            _parser = parser;
            _entrySeparator = entrySeparator;
            CompleteDataLength = complete.DimensionMaps.Aggregate(1L, (length, dimension) => length * dimension.ValueCodes.Count);
            ReadIndex = readIndex;
        }

        /// <summary>
        /// Parses bytes from <paramref name="input"/> until the input is exhausted, <paramref name="output"/> is full
        /// or every selected value has been emitted. A value split between two calls is carried over.
        /// </summary>
        /// <param name="input">Next chunk of the data section.</param>
        /// <param name="output">Destination for the emitted values.</param>
        /// <param name="produced">Number of values written to <paramref name="output"/>.</param>
        /// <returns>Number of bytes consumed from <paramref name="input"/>.</returns>
        public int Parse(ReadOnlySpan<byte> input, Span<T> output, out int produced)
        {
            produced = 0;
            if (IsFinished || output.IsEmpty) return 0;

            // Locals instead of fields keep the hot loop in registers.
            char[] valueBuffer = _valueBuffer;
            int valueLength = _valueLength;
            long readIndex = ReadIndex;
            long targetIndex = _indexer.CurrentIndex;
            int written = 0;
            int i = 0;

            for (; i < input.Length; i++) // Hot loop, mind the performance!
            {
                byte b = input[i];
                if (b > ValidCharactersMinIndex)
                {
                    valueBuffer[valueLength++] = (char)b;
                }
                else if (b == ValueSeparator)
                {
                    if (readIndex++ == targetIndex)
                    {
                        if (!_indexer.Next())
                        {
                            output[written++] = ParseLast(valueBuffer, valueLength);
                            valueLength = 0;
                            IsFinished = true;
                            i++;
                            break;
                        }
                        output[written++] = _parser.Parse(valueBuffer, valueLength);
                        targetIndex = _indexer.CurrentIndex;
                        if (written == output.Length)
                        {
                            valueLength = 0;
                            i++;
                            break;
                        }
                    }
                    valueLength = 0;
                }
            }

            _valueLength = valueLength;
            ReadIndex = readIndex;
            produced = written;
            return i;
        }

        /// <summary>
        /// Signals the end of input. Emits the final value of the data section if it is selected and was not
        /// followed by a value separator.
        /// </summary>
        /// <param name="output">Destination for the final value. Must have room for one value if the parser is not finished.</param>
        /// <returns>The number of values written to <paramref name="output"/>, 0 or 1.</returns>
        public int Complete(Span<T> output)
        {
            if (IsFinished) return 0;
            IsFinished = true;
            if (_valueLength == 0 || ReadIndex != _indexer.CurrentIndex) return 0;

            ReadIndex++;
            output[0] = ParseLast(_valueBuffer, _valueLength);
            _valueLength = 0;
            return 1;
        }

        private T ParseLast(char[] valueBuffer, int valueLength)
        {
            // The last value of the data section may carry the entry separator.
            if (valueBuffer[valueLength - 1] == _entrySeparator)
            {
                valueLength--;
                HasReachedEntryTerminator = true;
            }
            return _parser.Parse(valueBuffer, valueLength);
        }
    }
}
