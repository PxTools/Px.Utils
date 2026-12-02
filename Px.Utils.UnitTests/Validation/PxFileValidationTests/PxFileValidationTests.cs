using Px.Utils.UnitTests.Validation.ContentValidationTests;
using Px.Utils.UnitTests.Validation.Fixtures;
using Px.Utils.UnitTests.Validation.SyntaxValidationTests;
using Px.Utils.Validation;
using Px.Utils.ModelBuilders;
using Px.Utils.Models.Metadata;
using Px.Utils.Models.Metadata.Dimensions;
using Px.Utils.Models.Metadata.Enums;
using Px.Utils.Models.Metadata.MetaProperties;
using Px.Utils.PxFile.Metadata;
using System.Text;
using System.Globalization;

namespace Px.Utils.UnitTests.Validation.PxFileValidationTests
{
    [TestClass]
    public class PxFileValidationTests
    {
        private static string TimeRangeFile(string timeVal, string[] codes, string[]? values = null, bool includeCodes = true)
        {
            values ??= codes;
            string valueList = string.Join(",", values.Select(value => $"\"{value}\""));
            string codeList = string.Join(",", codes.Select(value => $"\"{value}\""));
            string source = PxFileFixtures.MINIMAL_PX_FILE
                .Replace("VALUES(\"Vuosi\")=\"2015\",\"2016\",\"2017\",\"2018\",\"2019\",\"2020\",\"2021\",\"2022\",\"2023\",\"2024\";",
                    $"VALUES(\"Vuosi\")={valueList};")
                .Replace("CODES(\"Vuosi\")=\"2015\",\"2016\",\"2017\",\"2018\",\"2019\",\"2020\",\"2021\",\"2022\",\"2023\",\"2024\";",
                    includeCodes ? $"CODES(\"Vuosi\")={codeList};" : string.Empty)
                .Replace("TIMEVAL(\"Vuosi\")=TLIST(A1),\"2015\",\"2016\",\"2017\",\"2018\",\"2019\",\"2020\",\"2021\",\"2022\",\"2023\",\"2024\";",
                    $"TIMEVAL(\"Vuosi\")={timeVal};");
            return source[..source.IndexOf("DATA=", StringComparison.Ordinal)] +
                "DATA=\r\n" + string.Join("\r\n", values.Select((_, index) => index == values.Length - 1 ? "0 1" : "0 1 ")) + "; \r\n";
        }

        private static async Task<ValidationResult> ValidateTimeRangeAsync(string source)
        {
            using MemoryStream stream = new(Encoding.UTF8.GetBytes(source));
            return await new PxFileValidator().ValidateAsync(stream, "range.px", Encoding.UTF8);
        }

        [TestMethod]
        [DataRow("TLIST(A1,\"2015-2024\")")]
        [DataRow("TLIST(A1,\"2015\"-\"2024\")")]
        [DataRow("TLIST ( A1 , \"2015\" - \"2024\" )")]
        public async Task ValidateAndBuildCompleteRangeSucceeds(string timeVal)
        {
            string[] codes = [.. Enumerable.Range(2015, 10).Select(year => year.ToString(CultureInfo.InvariantCulture))];
            string source = TimeRangeFile(timeVal, codes);
            ValidationResult result = await ValidateTimeRangeAsync(source);
            Assert.DoesNotContain(key => key.Level == ValidationFeedbackLevel.Error, result.FeedbackItems.Keys,
                string.Join(", ", result.FeedbackItems.Keys.Select(key => key.Rule)));

            using MemoryStream stream = new(Encoding.UTF8.GetBytes(source));
            PxFileMetadataReader reader = new();
            MatrixMetadata metadata = await new MatrixMetadataBuilder().BuildAsync(reader.ReadMetadataAsync(stream, Encoding.UTF8));
            TimeDimension time = metadata.Dimensions.OfType<TimeDimension>().Single();
            Assert.AreEqual(TimeDimensionInterval.Year, time.Interval);
            Assert.AreEqual("2015-2024", ((StringProperty)time.AdditionalProperties["TIMEVAL"]).Value);
        }

        [TestMethod]
        [DataRow("TLIST(A1,\"2000-2002\")", "2000,2001,2002", true)]
        [DataRow("TLIST(A1,\"2000-2002\")", "2000,2000,2001,2002", false)]
        [DataRow("TLIST(A1,\"2000-2002\")", "2001,2002", false)]
        [DataRow("TLIST(A1,\"2000-2002\")", "2000,2002", false)]
        [DataRow("TLIST(A1,\"2000-2002\")", "2000,2001", false)]
        [DataRow("TLIST(A1,\"2000-2002\")", "1999,2000,2001,2002", false)]
        [DataRow("TLIST(A1,\"2000-2002\")", "2000,2001,2002,2003", false)]
        [DataRow("TLIST(A1,\"2000-2000\")", "2000", true)]
        [DataRow("TLIST(A1,\"2002-2000\")", "2000,2001,2002", false)]
        [DataRow("TLIST(H1,\"20202-20211\")", "20202,20211", true)]
        [DataRow("TLIST(Q1,\"20204-20211\")", "20204,20211", true)]
        [DataRow("TLIST(M1,\"202012-202102\")", "202012,202101,202102", true)]
        [DataRow("TLIST(M1,\"202012-202102\")", "202012,202102", false)]
        [DataRow("TLIST(M1,\"000012-000101\")", "000012,000101", true)]
        [DataRow("TLIST(W1,\"202052-202101\")", "202052,202053,202101", false)]
        [DataRow("TLIST(W1,\"202052-202101\")", "202052,202101", true)]
        [DataRow("TLIST(W1,\"202051-202101\")", "202051,202101", false)]
        [DataRow("TLIST(W1,\"202051-202053\")", "202051,202053", false)]
        [DataRow("TLIST(W1,\"202052-202102\")", "202052,202102", false)]
        [DataRow("TLIST(W1,\"000101-000101\")", "000101", true)]
        [DataRow("TLIST(W1,\"999952-999952\")", "999952", true)]
        [DataRow("TLIST(W1,\"202153-202201\")", "202153,202201", false)]
        [DataRow("TLIST(W1,\"000053-000101\")", "000053,000101", false)]
        [DataRow("TLIST(W1,\"202051-202053\")", "202051,202052,202053", false)]
        [DataRow("TLIST(A1,\"0000-0001\")", "0000,0001", true)]
        [DataRow("TLIST(A1,\"0000-9999\")", "0000,9999", false)]
        [DataRow("TLIST(M1,\"202000-202001\")", "202000,202001", false)]
        [DataRow("TLIST(M1,\"202012-202013\")", "202012,202013", false)]
        [DataRow("TLIST(W1,\"202100-202101\")", "202100,202101", false)]
        [DataRow("TLIST(W1,\"202153-202154\")", "202153,202154", false)]
        [DataRow("TLIST(H1,\"20202-20203\")", "20202,20203", false)]
        [DataRow("TLIST(Q1,\"20204-20205\")", "20204,20205", false)]
        [DataRow("TLIST(A1,\"2000-2002\")", "2002,2000,2001", true)]
        public async Task ValidateTimeRangeChecksAllPeriods(string range, string timestamps, bool valid)
        {
            ValidationResult result = await ValidateTimeRangeAsync(TimeRangeFile(range, timestamps.Split(',')));
            bool hasRangeError = result.FeedbackItems.Keys.Any(key =>
                key.Level == ValidationFeedbackLevel.Error && key.Rule == ValidationFeedbackRule.InvalidValueFound);
            Assert.AreEqual(!valid, hasRangeError, string.Join(", ", result.FeedbackItems.Keys.Select(key => key.Rule)));
            if (valid) Assert.DoesNotContain(key => key.Level == ValidationFeedbackLevel.Error, result.FeedbackItems.Keys);
        }

        [TestMethod]
        [DataRow("TIMEVAL", "TLIST(M1,\"200913-200914\")")]
        [DataRow("TIMEVAL[fi]", "TLIST(A1,\"2000-2001\")")]
        [DataRow("TIMEVAL", "TLIST(A1),\"2000\",\"2001\"")]
        public async Task ValidateTimeValueWithoutDimensionSpecifierReturnsError(string keyword, string timeVal)
        {
            string source = TimeRangeFile(timeVal, ["2000", "2001"])
                .Replace($"TIMEVAL(\"Vuosi\")={timeVal};", $"{keyword}={timeVal};");

            ValidationResult result = await ValidateTimeRangeAsync(source);
            ValidationFeedbackKey error = new(ValidationFeedbackLevel.Error, ValidationFeedbackRule.RequiredSpecifierDefinitionMissing);
            Assert.IsTrue(result.FeedbackItems.TryGetValue(error, out List<ValidationFeedbackValue>? details));
            Assert.IsNotNull(details);
            Assert.HasCount(1, details);
            Assert.Contains("TIMEVAL", details[0].AdditionalInfo ?? string.Empty);
        }

        [TestMethod]
        [DataRow(52, true)]
        [DataRow(53, false)]
        public async Task ValidateTimeRangeChecksWeekCount(int finalWeek, bool valid)
        {
            string[] codes = [.. Enumerable.Range(1, finalWeek).Select(week => $"2020{week.ToString("D2", CultureInfo.InvariantCulture)}"), "202101"];
            ValidationResult result = await ValidateTimeRangeAsync(TimeRangeFile("TLIST(W1,\"202001-202101\")", codes));
            bool hasRangeError = result.FeedbackItems.Keys.Any(key =>
                key.Level == ValidationFeedbackLevel.Error && key.Rule == ValidationFeedbackRule.InvalidValueFound);
            Assert.AreEqual(!valid, hasRangeError);
            if (valid) Assert.DoesNotContain(key => key.Level == ValidationFeedbackLevel.Error, result.FeedbackItems.Keys);
        }

        [TestMethod]
        public async Task ValidateTimeRangePrefersCodesAndFallsBackToValues()
        {
            string range = "TLIST(A1,\"2000-2002\")";
            string[] good = ["2000", "2001", "2002"];
            string[] bad = ["2000", "2002", "2003"];
            ValidationResult usesCodes = await ValidateTimeRangeAsync(TimeRangeFile(range, good, ["First", "Second", "Third"]));
            ValidationResult badCodes = await ValidateTimeRangeAsync(TimeRangeFile(range, bad, good));
            ValidationResult fallback = await ValidateTimeRangeAsync(TimeRangeFile(range, bad, good, includeCodes: false));
            Assert.DoesNotContain(key => key.Level == ValidationFeedbackLevel.Error, usesCodes.FeedbackItems.Keys);
            Assert.Contains(key =>
                key.Level == ValidationFeedbackLevel.Error && key.Rule == ValidationFeedbackRule.InvalidValueFound, badCodes.FeedbackItems.Keys);
            Assert.DoesNotContain(key => key.Level == ValidationFeedbackLevel.Error, fallback.FeedbackItems.Keys);
        }

        [TestMethod]
        [DataRow("01,02,03", true, "CODES", "01")]
        [DataRow("2001,02,2003", true, "CODES", "02")]
        [DataRow("01,02,03", false, "VALUES", "01")]
        public async Task ValidateTimeRangeWithUnexpectedDimensionFormatWarnsAndSkipsContinuity(
            string timestamps, bool includeCodes, string keyword, string unexpectedValue)
        {
            string[] checkedValues = timestamps.Split(',');
            string[] labels = includeCodes ? ["2001", "2002", "2003"] : checkedValues;
            ValidationResult result = await ValidateTimeRangeAsync(TimeRangeFile(
                "TLIST(A1,\"2001-2003\")", checkedValues, labels, includeCodes));

            ValidationFeedbackKey warning = new(ValidationFeedbackLevel.Warning, ValidationFeedbackRule.UnexpectedTimeValueCodeFormat);
            Assert.IsTrue(result.FeedbackItems.TryGetValue(warning, out List<ValidationFeedbackValue>? details));
            Assert.IsNotNull(details);
            Assert.HasCount(1, details);
            Assert.Contains(keyword, details[0].AdditionalInfo ?? string.Empty);
            Assert.Contains($"'{unexpectedValue}'", details[0].AdditionalInfo ?? string.Empty);
            Assert.DoesNotContain(key => key.Level == ValidationFeedbackLevel.Error, result.FeedbackItems.Keys);
        }

        [TestMethod]
        [DataRow("TLIST(W1,\"202053-202101\")")]
        [DataRow("TLIST(A1,\"2003-2001\")")]
        public async Task ValidateTimeRangeWithInvalidEndpointsStillErrorsWhenCodesHaveUnexpectedFormat(string range)
        {
            ValidationResult result = await ValidateTimeRangeAsync(TimeRangeFile(range, ["01", "02"]));
            Assert.Contains(key =>
                key.Level == ValidationFeedbackLevel.Error && key.Rule == ValidationFeedbackRule.InvalidValueFound, result.FeedbackItems.Keys);
        }

        [TestMethod]
        [DataRow("2005,01", "2005")]
        [DataRow("01,2005", "2005")]
        public async Task ValidateTimeRangeReportsKnownInvalidCodesAlongsideUnexpectedFormat(string timestamps, string invalidCode)
        {
            ValidationResult result = await ValidateTimeRangeAsync(TimeRangeFile(
                "TLIST(A1,\"2000-2002\")", timestamps.Split(',')));
            ValidationFeedbackKey error = new(ValidationFeedbackLevel.Error, ValidationFeedbackRule.InvalidValueFound);
            ValidationFeedbackKey warning = new(ValidationFeedbackLevel.Warning, ValidationFeedbackRule.UnexpectedTimeValueCodeFormat);

            Assert.IsTrue(result.FeedbackItems.TryGetValue(error, out List<ValidationFeedbackValue>? errors));
            Assert.IsNotNull(errors);
            Assert.HasCount(1, errors);
            Assert.Contains(invalidCode, errors[0].AdditionalInfo ?? string.Empty);
            Assert.IsTrue(result.FeedbackItems.ContainsKey(warning));
        }

        [TestMethod]
        public async Task UnexpectedTimeValueFormatDoesNotStopOtherValidation()
        {
            string source = TimeRangeFile("TLIST(A1,\"2001-2003\")", ["01", "02", "03"])
                .Replace("0 1;", "0 Z;");
            ValidationResult result = await ValidateTimeRangeAsync(source);
            Assert.Contains(key =>
                key.Level == ValidationFeedbackLevel.Warning && key.Rule == ValidationFeedbackRule.UnexpectedTimeValueCodeFormat, result.FeedbackItems.Keys);
            Assert.Contains(key => key.Level == ValidationFeedbackLevel.Error, result.FeedbackItems.Keys);
        }

        [TestMethod]
        public async Task ValidateTimeRangeResolvesTranslatedDimensionCodes()
        {
            string[] codes = ["2000", "2001", "2002"];
            string source = TimeRangeFile("TLIST(A1,\"2000\"-\"2002\")", codes, ["Ensimmäinen", "Toinen", "Kolmas"])
                .Replace("LANGUAGES=\"fi\";", "LANGUAGES=\"fi\",\"en\";")
                .Replace("STUB=\"Vuosi\";", "STUB=\"Vuosi\";\r\nSTUB[en]=\"Year\";")
                .Replace("HEADING=\"Tiedot\";", "HEADING=\"Tiedot\";\r\nHEADING[en]=\"Contents\";")
                .Replace("VALUES(\"Vuosi\")=\"Ensimmäinen\",\"Toinen\",\"Kolmas\";",
                    "VALUES(\"Vuosi\")=\"Ensimmäinen\",\"Toinen\",\"Kolmas\";\r\nVALUES[en](\"Year\")=\"First\",\"Second\",\"Third\";")
                .Replace("CODES(\"Vuosi\")=\"2000\",\"2001\",\"2002\";", "CODES[en](\"Year\")=\"2000\",\"2001\",\"2002\";")
                .Replace("TIMEVAL(\"Vuosi\")=TLIST(A1,\"2000\"-\"2002\");",
                    "TIMEVAL(\"Vuosi\")=TLIST(A1,\"2000\"-\"2002\");\r\nTIMEVAL[en](\"Year\")=TLIST(A1,\"2000\"-\"2002\");");
            ValidationResult good = await ValidateTimeRangeAsync(source);
            ValidationResult bad = await ValidateTimeRangeAsync(source.Replace("CODES[en](\"Year\")=\"2000\",\"2001\",\"2002\";",
                "CODES[en](\"Year\")=\"2000\",\"2002\",\"2003\";"));
            Assert.DoesNotContain(key => key.Level == ValidationFeedbackLevel.Error && key.Rule == ValidationFeedbackRule.InvalidValueFound, good.FeedbackItems.Keys);
            Assert.Contains(key => key.Level == ValidationFeedbackLevel.Error && key.Rule == ValidationFeedbackRule.InvalidValueFound, bad.FeedbackItems.Keys);
        }

        [TestMethod]
        public async Task ValidateTimeValueListDoesNotRequireConsecutivePeriods()
        {
            ValidationResult result = await ValidateTimeRangeAsync(TimeRangeFile(
                "TLIST(A1),\"2000\",\"2002\"", ["2000", "2002"]));
            Assert.DoesNotContain(key => key.Level == ValidationFeedbackLevel.Error, result.FeedbackItems.Keys);
        }

        [TestMethod]
        [DataRow("TLIST(T1,\"20201-20202\")", "20201,20202")]
        [DataRow("TLIST(T1,\"20201\"-\"20202\")", "20201,20202")]
        [DataRow("TLIST(T1),\"20201\",\"20202\"", "20201,20202")]
        [DataRow("TLIST(D1,\"20200101-20200102\")", "20200101,20200102")]
        [DataRow("TLIST(D1,\"20200101\"-\"20200102\")", "20200101,20200102")]
        [DataRow("TLIST(D1),\"20200101\",\"20200102\"", "20200101,20200102")]
        public async Task ValidateTimeValueWithUnsupportedIntervalReturnsSyntaxError(string timeVal, string timestamps)
        {
            ValidationResult result = await ValidateTimeRangeAsync(TimeRangeFile(timeVal, timestamps.Split(',')));
            Assert.Contains(key =>
                key.Level == ValidationFeedbackLevel.Error && key.Rule == ValidationFeedbackRule.InvalidValueFormat, result.FeedbackItems.Keys);
        }

        [TestMethod]
        public void ValidatePxFileWithMinimalPxFileReturnsValidResult()
        {
            // Arrange
            Stream stream = new MemoryStream(Encoding.UTF8.GetBytes(PxFileFixtures.MINIMAL_PX_FILE));
            PxFileValidator validator = new();

            // Act
            ValidationResult result = validator.Validate(stream, "foo", Encoding.UTF8);

            // Assert
            Assert.IsNotNull(result, "Validation result should not be null");
            Assert.HasCount(0, result.FeedbackItems);
        }

        [TestMethod]
        public async Task ValidatePxFileAsyncWithMinimalPxFileReturnsValidResult()
        {
            // Arrange
            Stream stream = new MemoryStream(Encoding.UTF8.GetBytes(PxFileFixtures.MINIMAL_PX_FILE));
            PxFileValidator validator = new();

            // Act
            ValidationResult result = await validator.ValidateAsync(stream, "foo", Encoding.UTF8);

            // Assert
            Assert.IsNotNull(result, "Validation result should not be null");
            Assert.HasCount(0, result.FeedbackItems);
        }

        [TestMethod]
        public void ValidatePxFileWithOnlyHeadingDimensionsReturnsValidResult()
        {
            // Arrange
            Stream stream = new MemoryStream(Encoding.UTF8.GetBytes(PxFileFixtures.HEADING_ONLY_PX_FILE));
            PxFileValidator validator = new();

            // Act
            ValidationResult result = validator.Validate(stream, "foo", Encoding.UTF8);

            // Assert
            Assert.IsNotNull(result, "Validation result should not be null");
            Assert.DoesNotContain(key => key.Rule == ValidationFeedbackRule.DataValidationFeedbackInvalidRowCount, result.FeedbackItems.Keys);
        }

        [TestMethod]
        public void ValidatePxFileWithOnlyStubDimensionsReturnsValidResult()
        {
            // Arrange
            Stream stream = new MemoryStream(Encoding.UTF8.GetBytes(PxFileFixtures.STUB_ONLY_PX_FILE));
            PxFileValidator validator = new();

            // Act
            ValidationResult result = validator.Validate(stream, "foo", Encoding.UTF8);

            // Assert
            Assert.IsNotNull(result, "Validation result should not be null");
            Assert.DoesNotContain(key => key.Rule == ValidationFeedbackRule.DataValidationFeedbackInvalidRowCount, result.FeedbackItems.Keys);
        }

        [TestMethod]
        public async Task ValidatePxFileWithInvalidPxFileReturnsFeedbacks()
        {
            // Arrange
            Stream stream = new MemoryStream(Encoding.UTF8.GetBytes(PxFileFixtures.INVALID_PX_FILE));
            PxFileValidator validator = new();

            // Act
            ValidationResult result = await validator.ValidateAsync(stream, "foo", Encoding.UTF8);

            // Assert
            Assert.IsNotNull(result, "Validation result should not be null");
            Assert.HasCount(10, result.FeedbackItems); // Unique feedbacks
            Assert.HasCount(12, result.FeedbackItems.Values.SelectMany(f => f)); // Total feedbacks including duplicates
        }

        [TestMethod]
        public void ValidatePxFileWithCustomValidatorsReturnsValidResult()
        {
            // Arrange
            Stream stream = new MemoryStream(Encoding.UTF8.GetBytes(PxFileFixtures.MINIMAL_PX_FILE));
            PxFileValidator validator = new();
            validator.SetCustomValidators([new MockCustomStreamValidator()], [new MockCustomStreamAsyncValidator()], [new MockCustomValidator()], [new MockCustomAsyncValidator()]);

            // Act
            ValidationResult result = validator.Validate(stream, "foo", Encoding.UTF8);

            // Assert
            Assert.IsNotNull(result, "Validation result should not be null");
            Assert.HasCount(0, result.FeedbackItems);
        }

        [TestMethod]
        public void ValidatePxFileWithoutDataReturnsError()
        {
            // Arrange
            Stream stream = new MemoryStream(Encoding.UTF8.GetBytes(PxFileFixtures.PX_FILE_WITHOUT_DATA));
            PxFileValidator validator = new();

            // Act
            ValidationResult result = validator.Validate(stream, "foo", Encoding.UTF8);

            // Assert
            Assert.IsNotNull(result, "Validation result should not be null");
            Assert.HasCount(1, result.FeedbackItems);
        }

        [TestMethod]
        public async Task ValidatePxFileAsyncWithoutDataReturnsError()
        {
            // Arrange
            Stream stream = new MemoryStream(Encoding.UTF8.GetBytes(PxFileFixtures.PX_FILE_WITHOUT_DATA));
            PxFileValidator validator = new();

            // Act
            ValidationResult result = await validator.ValidateAsync(stream, "foo", Encoding.UTF8);

            // Assert
            Assert.IsNotNull(result, "Validation result should not be null");
            Assert.HasCount(1, result.FeedbackItems);
        }

        [TestMethod]
        public async Task ValidatePxFileAsyncWithCustomValidatorsReturnsValidResult()
        {
            // Arrange
            Stream stream = new MemoryStream(Encoding.UTF8.GetBytes(PxFileFixtures.MINIMAL_PX_FILE));
            PxFileValidator validator = new();
            validator.SetCustomValidators([new MockCustomStreamValidator()], [new MockCustomStreamAsyncValidator()], [new MockCustomValidator()], [new MockCustomAsyncValidator()]);

            // Act
            ValidationResult result = await validator.ValidateAsync(stream, "foo", Encoding.UTF8);

            // Assert
            Assert.IsNotNull(result, "Validation result should not be null");
            Assert.HasCount(0, result.FeedbackItems);
        }

        [TestMethod]
        public void ValidatePxFileWithCustomValidationFunctionsReturnsValidResult()
        {
            // Arrange
            Stream stream = new MemoryStream(Encoding.UTF8.GetBytes(PxFileFixtures.MINIMAL_PX_FILE));
            PxFileValidator validator = new();
            validator.SetCustomValidatorFunctions(new MockCustomSyntaxValidationFunctions(), new MockCustomContentValidationFunctions());

            // Act
            ValidationResult result = validator.Validate(stream, "foo", Encoding.UTF8);

            // Assert
            Assert.IsNotNull(result, "Validation result should not be null");
            Assert.HasCount(0, result.FeedbackItems);
        }
    }
}
