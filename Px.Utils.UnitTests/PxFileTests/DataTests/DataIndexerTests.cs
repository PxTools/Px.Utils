using Px.Utils.Models.Metadata;
using Px.Utils.PxFile.Data;

namespace Px.Utils.UnitTests.PxFileTests.DataTests
{
    [TestClass]
    public class DataIndexerTests
    {
        [TestMethod]
        public void OneDimension1ValueNextTest()
        {
            MatrixMetadata testMeta = TestModelBuilder.BuildTestMetadata([1]);
            MatrixMap matrixMap = new([new DimensionMap("var0", ["var0_val0"])]);

            DataIndexer generator = new(testMeta, matrixMap);
            long[] expected = [0];
            int i = 0;

            Assert.AreEqual(1, generator.DataLength);

            do
            {
                Assert.AreEqual(expected[i++], generator.CurrentIndex);
            }
            while (generator.Next());
        }

        [TestMethod]
        public void OneDimension5ValuesNextTest()
        {
            MatrixMetadata testMeta = TestModelBuilder.BuildTestMetadata([5]);
            MatrixMap matrixMap = new([new DimensionMap("var0", ["var0_val2", "var0_val3", "var0_val4"])]);
            DataIndexer generator = new(testMeta, matrixMap);
            long[] expected = [2, 3, 4];
            int i = 0;

            Assert.AreEqual(3, generator.DataLength);

            do
            {
                Assert.AreEqual(expected[i++], generator.CurrentIndex);
            }
            while (generator.Next());
        }

        [TestMethod]
        public void OneDimension5ValuesLastTest()
        {
            MatrixMetadata testMeta = TestModelBuilder.BuildTestMetadata([5]);
            MatrixMap matrixMap = new([new DimensionMap("var0", ["var0_val4"])]);
            DataIndexer generator = new(testMeta, matrixMap);
            long[] expected = [4];
            int i = 0;

            do
            {
                Assert.AreEqual(expected[i++], generator.CurrentIndex);
            }
            while (generator.Next());
        }

        [TestMethod]
        public void NextRemainsFalseAfterExhaustion()
        {
            MatrixMetadata testMeta = TestModelBuilder.BuildTestMetadata([5]);
            MatrixMap matrixMap = new([new DimensionMap("var0", ["var0_val2", "var0_val3", "var0_val4"])]);
            DataIndexer indexer = new(testMeta, matrixMap);

            Assert.IsTrue(indexer.Next());
            Assert.IsTrue(indexer.Next());
            Assert.IsFalse(indexer.Next());
            Assert.AreEqual(4, indexer.CurrentIndex);
            Assert.IsFalse(indexer.Next());
            Assert.AreEqual(4, indexer.CurrentIndex);
        }

        [TestMethod]
        public void TwoDimensions3val5valNextTest()
        {
            MatrixMetadata testMeta = TestModelBuilder.BuildTestMetadata([3, 5]);
            MatrixMap matrixMap = new(
            [
                new DimensionMap("var0", ["var0_val1", "var0_val2"]),
                new DimensionMap("var1", ["var1_val2", "var1_val3", "var1_val4"])
            ]);
            DataIndexer generator = new(testMeta, matrixMap);
            long[] expected = [7, 8, 9, 12, 13, 14];
            int i = 0;

            Assert.AreEqual(6, generator.DataLength);

            do
            {
                Assert.AreEqual(expected[i++], generator.CurrentIndex);
            } 
            while (generator.Next());
        }

        [TestMethod]
        public void ThreeDimensions3val2val5valReorderingTest()
        {
            MatrixMetadata testMeta = TestModelBuilder.BuildTestMetadata([3, 2, 5]);
            MatrixMap matrixMap = new(
            [
                new DimensionMap("var0", ["var0_val2", "var0_val1"]),
                new DimensionMap("var1", ["var1_val0", "var1_val1"]),
                new DimensionMap("var2", ["var2_val2", "var2_val3", "var2_val4"])
            ]);
            DataIndexer generator = new(testMeta, matrixMap);

            long[] expected = [22, 23, 24, 27, 28, 29, 12, 13, 14, 17, 18, 19];
            int i = 0;

            Assert.AreEqual(12, generator.DataLength);

            do
            {
                Assert.AreEqual(expected[i++], generator.CurrentIndex);
            }
            while (generator.Next());
        }

        [TestMethod]
        public void ThreeDimensions3val2val5valMultidimensionalReorderingTest()
        {
            MatrixMetadata testMeta = TestModelBuilder.BuildTestMetadata([3, 2, 5]);
            MatrixMap matrixMap = new(
            [
                new DimensionMap("var0", ["var0_val2", "var0_val1"]),
                new DimensionMap("var1", ["var1_val0", "var1_val1"]),
                new DimensionMap("var2", ["var2_val4", "var2_val3", "var2_val2"])
            ]);
            DataIndexer generator = new(testMeta, matrixMap);

            long[] expected = [24, 23, 22, 29, 28, 27, 14, 13, 12, 19, 18, 17];
            int i = 0;

            Assert.AreEqual(12, generator.DataLength);

            do
            {
                Assert.AreEqual(expected[i++], generator.CurrentIndex);
            }
            while (generator.Next());
        }

        [TestMethod]
        public void TwoDimensionsWithSingleValueDimOrderChange()
        {
            MatrixMetadata testMeta = TestModelBuilder.BuildTestMetadata([1, 1]);
            MatrixMap matrixMap = new(
            [
                new DimensionMap("var1", ["var1_val0"]),
                new DimensionMap("var0", ["var0_val0"])
            ]);
            DataIndexer generator = new(testMeta, matrixMap);

            long[] expected = [0];
            int i = 0;

            Assert.AreEqual(1, generator.DataLength);

            do
            {
                Assert.AreEqual(expected[i++], generator.CurrentIndex);
            }
            while (generator.Next());
        }

        [TestMethod]
        public void ThreeDimensions3val2val5valMultidimensionalReorderingTestWithDimOrderChange()
        {
            MatrixMetadata testMeta = TestModelBuilder.BuildTestMetadata([3, 2, 5]);
            MatrixMap matrixMap = new(
            [
                new DimensionMap("var1", ["var1_val0", "var1_val1"]),
                new DimensionMap("var0", ["var0_val2", "var0_val1"]),
                new DimensionMap("var2", ["var2_val4", "var2_val3", "var2_val2"])
            ]);
            DataIndexer generator = new(testMeta, matrixMap);

            long[] expected = [24, 23, 22, 14, 13, 12, 29, 28, 27, 19, 18, 17];
            int i = 0;

            do
            {
                Assert.AreEqual(expected[i++], generator.CurrentIndex);
            }
            while (generator.Next());
        }

        [TestMethod]
        public void LargeStridesAndCoordinateProductsDoNotWrap()
        {
            MatrixMetadata complete = TestModelBuilder.BuildTestMetadata([2, 256, 256, 256, 256]);
            MatrixMap target = new(
            [
                new DimensionMap("var0", ["var0_val0", "var0_val1"]),
                new DimensionMap("var1", ["var1_val255"]),
                new DimensionMap("var2", ["var2_val0"]),
                new DimensionMap("var3", ["var3_val0"]),
                new DimensionMap("var4", ["var4_val0"])
            ]);
            DataIndexer indexer = new(complete, target);

            Assert.AreEqual(4_278_190_080L, indexer.CurrentIndex);
            Assert.IsTrue(indexer.Next());
            Assert.AreEqual(8_573_157_376L, indexer.CurrentIndex);
            Assert.IsFalse(indexer.Next());
        }

        [TestMethod]
        public void CompleteMapLargerThanLongThrowsInsteadOfWrapping()
        {
            IMatrixMap complete = TestModelBuilder.BuildTestMetadata([256, 256, 256, 256, 256, 256, 256, 256]);
            MatrixMap target = new([.. complete.DimensionMaps.Select(d => new DimensionMap(d.Code, [d.ValueCodes[0]]))]);

            Assert.ThrowsExactly<OverflowException>(() => new DataIndexer(complete, target));
        }

        [TestMethod]
        public void DataLengthLargerThanIntThrowsInsteadOfWrapping()
        {
            IMatrixMap complete = TestModelBuilder.BuildTestMetadata([2, 256, 256, 256, 256]);
            DataIndexer indexer = new(complete, complete);

            Assert.ThrowsExactly<OverflowException>(() => _ = indexer.DataLength);
        }

        [TestMethod]
        public void DuplicateSourceValueCodesUseLastMatchingCoordinate()
        {
            MatrixMap complete = new([new DimensionMap("dim", ["a", "b", "a"])]);
            MatrixMap target = new([new DimensionMap("dim", ["a", "b"])]);
            DataIndexer indexer = new(complete, target);

            Assert.AreEqual(2, indexer.CurrentIndex);
            Assert.IsTrue(indexer.Next());
            Assert.AreEqual(1, indexer.CurrentIndex);
            Assert.IsFalse(indexer.Next());
            Assert.AreEqual(1, indexer.CurrentIndex);
        }

        [TestMethod]
        public void DuplicateSourceValueCodesUseLastMatchingCoordinateInLargeDimensions()
        {
            List<string> sourceCodes = ["a", "b", .. Enumerable.Range(0, 4096).Select(i => $"v{i}"), "a"];
            MatrixMap complete = new([new DimensionMap("dim", sourceCodes)]);
            MatrixMap target = new([new DimensionMap("dim", ["a", "b", "v0", "v1", "v2"])]);
            DataIndexer indexer = new(complete, target);

            Assert.AreEqual(sourceCodes.Count - 1, indexer.CurrentIndex);
            Assert.IsTrue(indexer.Next());
            Assert.AreEqual(1, indexer.CurrentIndex);
            Assert.IsTrue(indexer.Next());
            Assert.AreEqual(2, indexer.CurrentIndex);
            Assert.IsTrue(indexer.Next());
            Assert.AreEqual(3, indexer.CurrentIndex);
            Assert.IsTrue(indexer.Next());
            Assert.AreEqual(4, indexer.CurrentIndex);
        }

        [TestMethod]
        public void RepeatedTargetValueCodesResolveInTargetOrderInLargeSelections()
        {
            MatrixMap complete = new([new DimensionMap("dim", ["a", "b", "c", "d", "e", "f"])]);
            MatrixMap target = new([new DimensionMap("dim", ["e", "b", "e", "a", "b", "f"])]);
            DataIndexer indexer = new(complete, target);

            List<long> indexes = [indexer.CurrentIndex];
            while (indexer.Next()) indexes.Add(indexer.CurrentIndex);

            CollectionAssert.AreEqual(new long[] { 4, 1, 4, 0, 1, 5 }, indexes);
        }

        [TestMethod]
        public void MissingValueCodeInLargeSelectionCausesArgumentException()
        {
            MatrixMap complete = new([new DimensionMap("dim", ["a", "b", "c", "d", "e", "f"])]);
            MatrixMap target = new([new DimensionMap("dim", ["a", "b", "c", "missing", "e"])]);

            ArgumentException ex = Assert.ThrowsExactly<ArgumentException>(() => new DataIndexer(complete, target));
            StringAssert.Contains(ex.Message, "'missing'");
        }

        [TestMethod]
        public void SparseLookupAllocationsDoNotScaleWithSourceDimensionSize()
        {
            const int smallSourceSize = 1_024;
            const int largeSourceSize = 131_072;
            MatrixMap smallComplete = CreateCompleteMap(smallSourceSize);
            MatrixMap largeComplete = CreateCompleteMap(largeSourceSize);
            MatrixMap target = new([new DimensionMap("dim", ["v0", "v1", "v2", "v3", "v4"])]);

            long smallAllocation = MeasureIndexerAllocations(smallComplete, target);
            long largeAllocation = MeasureIndexerAllocations(largeComplete, target);

            Assert.IsTrue(
                largeAllocation <= smallAllocation + 16 * 1024,
                $"Sparse lookup allocations scaled with source size: {smallAllocation:N0} bytes for {smallSourceSize:N0} values, " +
                $"{largeAllocation:N0} bytes for {largeSourceSize:N0} values.");
        }

        [TestMethod]
        public void UnknownDimensionCodeCausesArgumentException()
        {
            MatrixMap complete = new([new DimensionMap("source", ["a"])]);
            MatrixMap target = new([new DimensionMap("target", ["a"])]);

            Assert.ThrowsExactly<ArgumentException>(() => new DataIndexer(complete, target));
        }

        [TestMethod]
        public void EmptyTargetDimensionCausesArgumentException()
        {
            MatrixMap complete = new([new DimensionMap("dim", ["a"])]);
            MatrixMap target = new([new DimensionMap("dim", [])]);

            Assert.ThrowsExactly<ArgumentException>(() => new DataIndexer(complete, target));
        }

        [TestMethod]
        public void MismatchingValueCodesShouldCauseArgumentException()
        {
            MatrixMetadata testMeta = TestModelBuilder.BuildTestMetadata([3, 2, 5]);
            MatrixMap matrixMap = new(
            [
                new DimensionMap("var0", ["var0_val2", "var0_val1"]),
                new DimensionMap("var1", ["var2_val0", "var1_val1"]),
                new DimensionMap("var2", ["var2_val4", "var2_val3"])
            ]);

            Assert.ThrowsExactly<ArgumentException>(() => new DataIndexer(testMeta, matrixMap));
        }

        [TestMethod]
        public void MissingDimensionShouldCauseArgumentException()
        {
            MatrixMetadata testMeta = TestModelBuilder.BuildTestMetadata([3, 2, 5]);
            MatrixMap matrixMap = new(
            [
                new DimensionMap("var0", ["var0_val2", "var0_val1"]),
                new DimensionMap("var1", ["var1_val0", "var1_val1"])
            ]);

            Assert.ThrowsExactly<ArgumentException>(() => new DataIndexer(testMeta, matrixMap));
        }

        [TestMethod]
        public void RepeatedTargetDimensionShouldCauseArgumentException()
        {
            MatrixMap complete = new(
            [
                new DimensionMap("dim0", ["dim0_val0", "dim0_val1"]),
                new DimensionMap("dim1", ["dim1_val0", "dim1_val1"])
            ]);
            MatrixMap target = new(
            [
                new DimensionMap("dim0", ["dim0_val0", "dim0_val1"]),
                new DimensionMap("dim0", ["dim0_val0", "dim0_val1"])
            ]);

            Assert.ThrowsExactly<ArgumentException>(() => new DataIndexer(complete, target));
        }

        private static MatrixMap CreateCompleteMap(int sourceSize)
        {
            List<string> valueCodes = Enumerable.Range(0, sourceSize).Select(i => $"v{i}").ToList();
            return new MatrixMap([new DimensionMap("dim", valueCodes)]);
        }

        private static long MeasureIndexerAllocations(MatrixMap complete, MatrixMap target)
        {
            const int iterations = 8;
            for (int i = 0; i < 4; i++) _ = new DataIndexer(complete, target);

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < iterations; i++) _ = new DataIndexer(complete, target);
            return (GC.GetAllocatedBytesForCurrentThread() - before) / iterations;
        }
    }
}
