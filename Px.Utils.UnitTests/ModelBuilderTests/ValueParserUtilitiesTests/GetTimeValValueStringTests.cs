using Px.Utils.ModelBuilders;

namespace Px.Utils.UnitTests.ModelBuilderTests.ValueParserUtilitiesTests
{
    [TestClass]
    public class GetTimeValValueRangeStringTests
    {
        [TestMethod]
        public void GetTimeValValueRangeStringTestEmptyInputThrowsException()
        {
            string input = "TLIST(A1)";
            Assert.ThrowsExactly<ArgumentException>(() => ValueParserUtilities.GetTimeValValueRangeString(input));
        }

        [TestMethod]
        public void GetTimeValValueRangeStringTestListInputThrowsException()
        {
            string input = "TLIST(A1), \"9000\", \"9001\", \"9002\", \"9003\", \"9004\"";
            Assert.ThrowsExactly<ArgumentException>(() => ValueParserUtilities.GetTimeValValueRangeString(input));
        }

        [TestMethod]
        public void GetTimeValValueRangeStringTestInvalidRangeFormatThrowsException()
        {
            string input = "TLIST(A1, \"9001\")";
            Assert.ThrowsExactly<ArgumentException>(() => ValueParserUtilities.GetTimeValValueRangeString(input));
        }

        [TestMethod]
        public void GetTimeValueStringTestValidInputReturnsString()
        {
            string input = "TLIST(A1, \"9000-9001\")";
            string expected = "9000-9001";
            string actual = ValueParserUtilities.GetTimeValValueRangeString(input);

            Assert.AreEqual(expected, actual);
        }

        [TestMethod]
        public void GetTimeValueStringTestInputWithTwoRangesThrowsException()
        {
            string input = "TLIST(A1, \"9000-9001\", \"9002-9003\")";
            Assert.ThrowsExactly<ArgumentException>(() => ValueParserUtilities.GetTimeValValueRangeString(input));
        }

        [TestMethod]
        public void GetTimeValueStringTestInputWithRangeOfThreePartRangeThrowsException()
        {
            string input = "TLIST(A1, \"9000-9001-9002\")";
            Assert.ThrowsExactly<ArgumentException>(() => ValueParserUtilities.GetTimeValValueRangeString(input));
        }

        [TestMethod]
        public void GetTimeValueStringTestInputRangeWithoutStringDelimetersThrowsException()
        {
            string input = "TLIST(A1, 9000-9001)";
            Assert.ThrowsExactly<ArgumentException>(() => ValueParserUtilities.GetTimeValValueRangeString(input));
        }

        [TestMethod]
        public void GetTimeValueStringTestInputRangeWithExtraWhitespaceReturnsString()
        {
            string input = "TLIST(A1,  \"9000-9001\" )";
            string expected = "9000-9001";
            string actual = ValueParserUtilities.GetTimeValValueRangeString(input);

            Assert.AreEqual(expected, actual);
        }

        [TestMethod]
        public void GetTimeValueStringSeparatelyQuotedEndpointsReturnsNormalizedRange()
        {
            string input = "TLIST(M1, \"200901\" - \"202610\")";
            Assert.AreEqual("200901-202610", ValueParserUtilities.GetTimeValValueRangeString(input));
        }

        [TestMethod]
        public void GetTimeValueStringMalformedEndpointQuotesThrowsException()
        {
            string input = "TLIST(M1,\"20\"0901-\"202610\")";
            Assert.ThrowsExactly<ArgumentException>(() => ValueParserUtilities.GetTimeValValueRangeString(input));
        }
    }
}
