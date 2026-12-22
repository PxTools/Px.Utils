namespace Px.Utils.PxFile.Data
{
    /// <summary>
    /// Manages buffered input and locates the start of the PX data section.
    /// </summary>
    internal sealed class PxDataSectionInput : IDisposable
    {
        private enum DataStartState
        {
            Unresolved,
            PendingSkip,
            Resolved
        }

        private readonly Stream _stream;
        private readonly PxFileConfiguration _conf;
        private readonly int _readBufferSize;
        private byte[]? _readBuffer;
        private int _bufferPos;
        private int _bufferLen;
        private DataStartState _dataStartState;
        private long _pendingSkip;

        internal PxDataSectionInput(Stream stream, PxFileConfiguration conf, int readBufferSize, long? dataStart = null)
        {
            _stream = stream;
            _conf = conf;
            _readBufferSize = readBufferSize;

            if (dataStart.HasValue)
            {
                if (_stream.CanSeek)
                {
                    _stream.Position = dataStart.Value;
                    _dataStartState = DataStartState.Resolved;
                }
                else
                {
                    _pendingSkip = dataStart.Value;
                    _dataStartState = DataStartState.PendingSkip;
                }
            }
        }

        internal bool HasBufferedData => _bufferPos < _bufferLen;

        internal bool IsSource(Stream stream) => ReferenceEquals(_stream, stream);

        internal ReadOnlySpan<byte> BufferedBytes => _readBuffer.AsSpan(_bufferPos, _bufferLen - _bufferPos);

        internal void Consume(int byteCount)
        {
            _bufferPos += byteCount;
        }

        internal bool FillBuffer()
        {
            _readBuffer ??= new byte[_readBufferSize];
            _bufferPos = 0;
            _bufferLen = _stream.Read(_readBuffer, 0, _readBuffer.Length);
            return _bufferLen > 0;
        }

        internal async ValueTask<bool> FillBufferAsync(CancellationToken cancellationToken)
        {
            _readBuffer ??= new byte[_readBufferSize];
            _bufferPos = 0;
            _bufferLen = await _stream.ReadAsync(_readBuffer.AsMemory(), cancellationToken).ConfigureAwait(false);
            return _bufferLen > 0;
        }

        internal void EnsureDataStart()
        {
            if (_dataStartState == DataStartState.Resolved) return;

            if (_dataStartState == DataStartState.PendingSkip)
            {
                while (_pendingSkip > 0)
                {
                    if (!FillBuffer()) throw DataStartNotFound();
                    ConsumePendingSkip();
                }
                _dataStartState = DataStartState.Resolved;
                return;
            }

            if (_stream.CanSeek && _stream.Position != 0)
            {
                _dataStartState = DataStartState.Resolved;
                return;
            }

            StreamUtilities.DataStartSearchState state = StreamUtilities.CreateDataStartSearchState(_conf);
            do
            {
                if (!FillBuffer()) throw DataStartNotFound();
            }
            while (!TryResolveDataStartFromBuffer(ref state));
        }

        internal async Task EnsureDataStartAsync(CancellationToken cancellationToken)
        {
            if (_dataStartState == DataStartState.Resolved) return;

            if (_dataStartState == DataStartState.PendingSkip)
            {
                while (_pendingSkip > 0)
                {
                    ThrowIfCancellationRequested(cancellationToken);
                    if (!await FillBufferAsync(cancellationToken).ConfigureAwait(false)) throw DataStartNotFound();
                    ConsumePendingSkip();
                }
                _dataStartState = DataStartState.Resolved;
                return;
            }

            if (_stream.CanSeek && _stream.Position != 0)
            {
                _dataStartState = DataStartState.Resolved;
                return;
            }

            StreamUtilities.DataStartSearchState state = StreamUtilities.CreateDataStartSearchState(_conf);
            do
            {
                ThrowIfCancellationRequested(cancellationToken);
                if (!await FillBufferAsync(cancellationToken).ConfigureAwait(false)) throw DataStartNotFound();
            }
            while (!TryResolveDataStartFromBuffer(ref state));
        }

        internal void ReturnUnreadBytesToSeekableStream()
        {
            int leftover = _bufferLen - _bufferPos;
            if (leftover > 0 && _stream.CanSeek)
            {
                _stream.Position -= leftover;
                _bufferPos = _bufferLen = 0;
            }
        }

        public void Dispose()
        {
            _stream.Dispose();
        }

        private void ConsumePendingSkip()
        {
            int skip = (int)Math.Min(_pendingSkip, _bufferLen - _bufferPos);
            _bufferPos += skip;
            _pendingSkip -= skip;
        }

        private bool TryResolveDataStartFromBuffer(ref StreamUtilities.DataStartSearchState state)
        {
            if (!StreamUtilities.TryFindDataStartPosition(BufferedBytes, 0, ref state, out long index))
            {
                _bufferPos = _bufferLen;
                return false;
            }
            if (index < 0) throw DataStartNotFound();

            _bufferPos += (int)index;
            _dataStartState = DataStartState.Resolved;
            return true;
        }

        private ArgumentException DataStartNotFound()
        {
            return new ArgumentException($"Could not find the first data value after '{_conf.Tokens.KeyWords.Data}='");
        }

        internal static void ThrowIfCancellationRequested(CancellationToken cancellationToken)
        {
            // TaskCanceledException is part of the established contract of the asynchronous read methods.
            if (cancellationToken.IsCancellationRequested) throw new TaskCanceledException(null, null, cancellationToken);
        }
    }
}
