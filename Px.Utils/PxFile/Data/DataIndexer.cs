using Px.Utils.Models.Metadata;
using System.Runtime.CompilerServices;

namespace Px.Utils.PxFile.Data
{
    /// <summary>
    /// Maps positions in a target matrix map to linear indexes in a complete matrix map.
    /// </summary>
    public sealed class DataIndexer
    {
        /// <summary>
        /// Current index.
        /// </summary>
        public long CurrentIndex { get; private set; }

        /// <summary>
        /// The number of items that can be indexed.
        /// </summary>
        /// <exception cref="OverflowException">The target map contains more than <see cref="int.MaxValue"/> items.</exception>
        public int DataLength => checked((int)SelectedDataLength);

        internal long SelectedDataLength { get; }
        internal long CompleteDataLength { get; }

        private const int MaxLinearScanSelectedValues = 4;

        private readonly int[] _lastIndices;
        private readonly int[] _indices;
        private readonly long[][] _coordinateDeltas;
        private readonly long[] _resetDeltas;
        private int _lastMovingCoordinateIndex;

        /// <summary>
        /// Builds an indexer based on a complete metadata map of the original set and a target map.
        /// </summary>
        /// <param name="completeMetaMap">Metadata map covering the whole starting set on which the indexing is based on.</param>
        /// <param name="targetMap">Produces the indexes of the items decribed by this map.</param>
        /// <exception cref="OverflowException">A map contains more than <see cref="long.MaxValue"/> items.</exception>
        public DataIndexer(IMatrixMap completeMetaMap, IMatrixMap targetMap)
        {
            if (completeMetaMap.DimensionMaps.Count != targetMap.DimensionMaps.Count)
            {
                throw new ArgumentException("The number of dimensions in the complete metadata map and the target map must be the same.");
            }

            int[] dimensionSizes = completeMetaMap.DimensionMaps.Select(d => d.ValueCodes.Count).ToArray();
            int[] dimOrder = GetDimensionOrder(completeMetaMap, targetMap);
            long[] reverseCumulativeProducts = GenerateRCP(dimensionSizes, out long completeDataLength);
            CompleteDataLength = completeDataLength;
            SelectedDataLength = targetMap.DimensionMaps.Aggregate(1L, (length, dimension) => checked(length * dimension.ValueCodes.Count));
            _indices = new int[targetMap.DimensionMaps.Count];
            _lastIndices = targetMap.DimensionMaps.Select(d => d.ValueCodes.Count - 1).ToArray();
            _lastMovingCoordinateIndex = Array.FindLastIndex(_lastIndices, index => index > 0);
            _coordinateDeltas = new long[targetMap.DimensionMaps.Count][];
            _resetDeltas = new long[targetMap.DimensionMaps.Count];
            bool[] sourceDimensionMapped = new bool[completeMetaMap.DimensionMaps.Count];
            for (int targetIndex = 0; targetIndex < targetMap.DimensionMaps.Count; targetIndex++)
            {
                int dimIndex = dimOrder[targetIndex];
                if (dimIndex < 0)
                {
                    throw new ArgumentException($"The dimension '{targetMap.DimensionMaps[targetIndex].Code}' was not found in the complete metadata map.");
                }
                if (sourceDimensionMapped[dimIndex])
                {
                    throw new ArgumentException($"The dimension '{targetMap.DimensionMaps[targetIndex].Code}' maps to a dimension that is already mapped.");
                }
                sourceDimensionMapped[dimIndex] = true;

                IDimensionMap dimension = completeMetaMap.DimensionMaps[dimIndex];
                IDimensionMap targetDimMap = targetMap.DimensionMaps[targetIndex];
                int selectedCount = targetDimMap.ValueCodes.Count;
                if (selectedCount == 0)
                {
                    throw new ArgumentException($"The target dimension '{targetDimMap.Code}' must contain at least one value.");
                }

                int[] coordinates = ResolveCoordinates(dimension, targetDimMap);

                long stride = reverseCumulativeProducts[dimIndex];
                long firstOffset = coordinates[0] * stride;
                long previousOffset = firstOffset;
                CurrentIndex += firstOffset;
                long[] coordinateDeltas = new long[selectedCount - 1];
                for (int mapIndex = 1; mapIndex < selectedCount; mapIndex++)
                {
                    long offset = coordinates[mapIndex] * stride;
                    coordinateDeltas[mapIndex - 1] = offset - previousOffset;
                    previousOffset = offset;
                }

                _coordinateDeltas[targetIndex] = coordinateDeltas;
                _resetDeltas[targetIndex] = firstOffset - previousOffset;
            }
        }

        /// <summary>
        /// Moves the indexer to the next item in the target map if possible.
        /// </summary>
        /// <returns>True if the indexer was moved to the next item, false if the indexer is at the last item.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Next()
        {
            if (_lastMovingCoordinateIndex < 0) return false;

            int lastIndex = _lastMovingCoordinateIndex;
            if (_indices[lastIndex] < _lastIndices[lastIndex])
            {
                int nextIndex = ++_indices[lastIndex];
                CurrentIndex += _coordinateDeltas[lastIndex][nextIndex - 1];
                return true;
            }

            return NextWithCarry(lastIndex);
        }

        // Inlined as well: any call left inside DataSectionParser's byte loop makes the JIT spill the loop's
        // locals to the stack, which slows down skipping unselected values.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private bool NextWithCarry(int lastIndex)
        {
            long indexDelta = _resetDeltas[lastIndex];
            _indices[lastIndex] = 0;
            for (int i = lastIndex - 1; i >= 0; i--)
            {
                if (_indices[i] < _lastIndices[i])
                {
                    int nextIndex = ++_indices[i];
                    indexDelta += _coordinateDeltas[i][nextIndex - 1];
                    CurrentIndex += indexDelta;
                    return true;
                }

                _indices[i] = 0;
                indexDelta += _resetDeltas[i];
            }

            _lastMovingCoordinateIndex = -1;
            return false;
        }

        private static int[] GetDimensionOrder(IMatrixMap completeMetaMap, IMatrixMap targetMap)
        {
            string[] sourceCodes = completeMetaMap.DimensionMaps.Select(d => d.Code).ToArray();
            return targetMap.DimensionMaps.Select(d => Array.IndexOf(sourceCodes, d.Code)).ToArray();
        }

        private static long[] GenerateRCP(int[] dimensionSizes, out long cumulativeMultiplier)
        {
            int numOfDims = dimensionSizes.Length;
            long[] cnt = new long[numOfDims];
            cumulativeMultiplier = 1;
            for (int i = numOfDims - 1; i >= 0; i--)
            {
                cnt[i] = cumulativeMultiplier;
                cumulativeMultiplier = checked(cumulativeMultiplier * dimensionSizes[i]);
            }
            return cnt;
        }

        // Returns the source coordinate of each target value code in target order. Duplicate source codes
        // resolve to the last match in both paths because both scan the source from the end.
        private static int[] ResolveCoordinates(IDimensionMap source, IDimensionMap target)
        {
            IReadOnlyList<string> targetCodes = target.ValueCodes;
            int[] coordinates = new int[targetCodes.Count];
            if (targetCodes.Count <= MaxLinearScanSelectedValues)
            {
                for (int i = 0; i < targetCodes.Count; i++)
                {
                    coordinates[i] = FindCoordinateLinear(source, target, targetCodes[i]);
                }
                return coordinates;
            }

            // Keyed by the selected codes only, so lookup memory scales with the selection rather than the source.
            Dictionary<string, int> firstTargetPositions = new(targetCodes.Count, StringComparer.Ordinal);
            List<int>? repeatedPositions = null;
            for (int i = 0; i < targetCodes.Count; i++)
            {
                if (firstTargetPositions.TryAdd(targetCodes[i], i)) coordinates[i] = -1;
                else (repeatedPositions ??= []).Add(i);
            }

            if (!ResolveFromSourceEnd(source.ValueCodes, firstTargetPositions, coordinates))
            {
                // Repeated positions are never negative, so this reports the first missing code in target order.
                int missing = Array.FindIndex(coordinates, coordinate => coordinate < 0);
                throw MissingValueCode(target, targetCodes[missing]);
            }

            if (repeatedPositions is not null)
            {
                foreach (int position in repeatedPositions)
                {
                    coordinates[position] = coordinates[firstTargetPositions[targetCodes[position]]];
                }
            }

            return coordinates;
        }

        // Kept separate from ResolveCoordinates: inlining this loop into the larger method roughly doubled
        // the per-source-code cost of sparse selections in benchmarks.
        private static bool ResolveFromSourceEnd(IReadOnlyList<string> sourceCodes, Dictionary<string, int> firstTargetPositions, int[] coordinates)
        {
            int unresolved = firstTargetPositions.Count;
            for (int i = sourceCodes.Count - 1; i >= 0 && unresolved > 0; i--)
            {
                if (firstTargetPositions.TryGetValue(sourceCodes[i], out int position) && coordinates[position] < 0)
                {
                    coordinates[position] = i;
                    unresolved--;
                }
            }

            return unresolved == 0;
        }

        private static int FindCoordinateLinear(IDimensionMap source, IDimensionMap target, string valueCode)
        {
            IReadOnlyList<string> sourceCodes = source.ValueCodes;
            for (int i = sourceCodes.Count - 1; i >= 0; i--)
            {
                if (string.Equals(sourceCodes[i], valueCode, StringComparison.Ordinal)) return i;
            }

            throw MissingValueCode(target, valueCode);
        }

        private static ArgumentException MissingValueCode(IDimensionMap dimension, string valueCode)
        {
            string msg = $"The value code '{valueCode}' was not found in the dimension '{dimension.Code}' of the complete metadata map.";
            return new ArgumentException(msg);
        }
    }
}
