using Px.Utils.ModelBuilders;
using Px.Utils.PxFile;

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
        [DataRow("TLIST(A1,\"2000-2001\")", "2000-2001")]
        [DataRow("TLIST(H1,\"20201\"-\"20202\")", "20201-20202")]
        [DataRow("TLIST(Q1,\"20201-20204\")", "20201-20204")]
        [DataRow("TLIST(M1,\"202000-202013\")", "202000-202013")]
        [DataRow("TLIST(W1,\"202053\"-\"202154\")", "202053-202154")]
        public void GetTimeValValueRangeStringFormattedRangesReturnNormalizedRange(string input, string expected)
        {
            Assert.AreEqual(expected, ValueParserUtilities.GetTimeValValueRangeString(input));
        }

        [TestMethod]
        [DataRow("TLIST(M1,\"200901-202610)")]
        [DataRow("TLIST(M1,\"200901\"-\"202610)")]
        public void GetTimeValValueRangeStringMissingClosingDelimiterThrowsArgumentException(string input)
        {
            Assert.ThrowsExactly<ArgumentException>(() => ValueParserUtilities.GetTimeValValueRangeString(input));
        }

        [TestMethod]
        [DataRow("TLIST(T1,\"20201-20202\")", "20201-20202")]
        [DataRow("TLIST(M1,\"20090X-202610\")", "20090X-202610")]
        public void GetTimeValValueRangeStringDoesNotValidateIntervalOrEndpoints(string input, string expected)
        {
            Assert.AreEqual(expected, ValueParserUtilities.GetTimeValValueRangeString(input));
        }

        [TestMethod]
        public void GetTimeValValueRangeStringConfiguredSymbolsAndIntervalReturnsNormalizedRange()
        {
            PxFileConfiguration conf = PxFileConfiguration.Default;
            conf.Symbols.Value.TimeSeriesIntervalStart = '[';
            conf.Symbols.Value.TimeSeriesIntervalEnd = ']';
            conf.Symbols.Value.TimeSeriesLimitsSeparator = '~';
            conf.Symbols.Value.StringDelimeter = '\'';
            conf.Tokens.Time.MonthInterval = "D1";
            conf.Tokens.Time.TimeIntervalTokens[3] = "D1";

            Assert.AreEqual("200901~200902", ValueParserUtilities.GetTimeValValueRangeString(
                "TLIST[D1,'200901'~'200902']", conf));
            Assert.AreEqual("200901~200902", ValueParserUtilities.GetTimeValValueRangeString(
                "TLIST[D1,'200901~200902']", conf));
        }
    }
}
