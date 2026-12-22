using Px.Utils.UnitTests.Validation.ContentValidationTests;
using Px.Utils.UnitTests.Validation.Fixtures;
using Px.Utils.UnitTests.Validation.SyntaxValidationTests;
using Px.Utils.Validation;
using Px.Utils.ModelBuilders;
using Px.Utils.Models.Metadata;
using Px.Utils.Models.Metadata.Dimensions;
using Px.Utils.Models.Metadata.Enums;
using Px.Utils.Models.Metadata.MetaProperties;
using Px.Utils.PxFile;
using Px.Utils.PxFile.Metadata;
using System.Text;
using System.Globalization;

namespace Px.Utils.UnitTests.Validation.PxFileValidationTests
{
    [TestClass]
    public class PxFileValidatorTests
    {
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public async Task ValidateAndBuildWithConfiguredDateTimeKeywordsSucceeds(bool asynchronous)
        {
            PxFileConfiguration conf = PxFileConfiguration.Default;
            conf.DateTimeKeywords = ["LAST-UPDATED", "CREATION-DATE", "NEXT-UPDATE"];
            string source = PxFileFixtures.MINIMAL_PX_FILE.Replace("DATA=",
                "LAST-UPDATED=\"20240229 09:30\";\r\nCREATION-DATE=\"20240228 08:15\";\r\nDATA=");
            using MemoryStream validationStream = new(Encoding.UTF8.GetBytes(source));
            PxFileValidator validator = new(conf);
            ValidationResult result = asynchronous
                ? await validator.ValidateAsync(validationStream, "dates.px", Encoding.UTF8)
                : validator.Validate(validationStream, "dates.px", Encoding.UTF8);
            Assert.DoesNotContain(key => key.Level == ValidationFeedbackLevel.Error, result.FeedbackItems.Keys,
                string.Join(", ", result.FeedbackItems.Keys.Select(key => key.Rule)));

            using MemoryStream metadataStream = new(Encoding.UTF8.GetBytes(source));
            PxFileMetadataReader reader = new(conf);
            MatrixMetadataBuilder builder = new(conf);
            MatrixMetadata metadata = asynchronous
                ? await builder.BuildAsync(reader.ReadMetadataAsync(metadataStream, Encoding.UTF8))
                : builder.Build(reader.ReadMetadata(metadataStream, Encoding.UTF8));

            Assert.AreEqual(new DateTime(2024, 2, 29, 9, 30, 0),
                ((DateTimeProperty)metadata.AdditionalProperties["LAST-UPDATED"]).Value);
            Assert.AreEqual(new DateTime(2024, 2, 28, 8, 15, 0),
                ((DateTimeProperty)metadata.AdditionalProperties["CREATION-DATE"]).Value);
            Assert.AreEqual(new DateTime(2024, 2, 1, 8, 0, 0),
                ((DateTimeProperty)metadata.AdditionalProperties["NEXT-UPDATE"]).Value);
            ContentDimension content = metadata.Dimensions.OfType<ContentDimension>().Single();
            Assert.AreEqual(new DateTime(2023, 11, 1, 8, 0, 0), content.Values[0].LastUpdated);
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public async Task ValidateAndBuildWithConfiguredDateTimeFormatUsesThatFormat(bool asynchronous)
        {
            PxFileConfiguration conf = PxFileConfiguration.Default;
            conf.DateTimeKeywords = ["CREATION-DATE"];
            conf.Symbols.Value.DateTimeFormat = "yyyy-MM-dd HH:mm:ss";
            string validSource = PxFileFixtures.MINIMAL_PX_FILE.Replace("DATA=",
                "CREATION-DATE=\"2024-02-29 09:30:45\";\r\nDATA=");

            using (MemoryStream validValidationStream = new(Encoding.UTF8.GetBytes(validSource)))
            {
                PxFileValidator validator = new(conf);
                ValidationResult validResult = asynchronous
                    ? await validator.ValidateAsync(validValidationStream, "dates.px", Encoding.UTF8)
                    : validator.Validate(validValidationStream, "dates.px", Encoding.UTF8);

                Assert.DoesNotContain(key => key.Level == ValidationFeedbackLevel.Error, validResult.FeedbackItems.Keys,
                    string.Join(", ", validResult.FeedbackItems.Keys.Select(key => key.Rule)));
            }

            using (MemoryStream validMetadataStream = new(Encoding.UTF8.GetBytes(validSource)))
            {
                PxFileMetadataReader reader = new(conf);
                MatrixMetadataBuilder builder = new(conf);
                MatrixMetadata metadata = asynchronous
                    ? await builder.BuildAsync(reader.ReadMetadataAsync(validMetadataStream, Encoding.UTF8))
                    : builder.Build(reader.ReadMetadata(validMetadataStream, Encoding.UTF8));

                Assert.AreEqual(new DateTime(2024, 2, 29, 9, 30, 45),
                    ((DateTimeProperty)metadata.AdditionalProperties["CREATION-DATE"]).Value);
            }

            string invalidSource = PxFileFixtures.MINIMAL_PX_FILE.Replace("DATA=",
                "CREATION-DATE=\"20240229 09:30\";\r\nDATA=");
            using MemoryStream invalidValidationStream = new(Encoding.UTF8.GetBytes(invalidSource));
            PxFileValidator invalidValidator = new(conf);
            ValidationResult invalidResult = asynchronous
                ? await invalidValidator.ValidateAsync(invalidValidationStream, "dates.px", Encoding.UTF8)
                : invalidValidator.Validate(invalidValidationStream, "dates.px", Encoding.UTF8);

            Assert.IsTrue(invalidResult.FeedbackItems.ContainsKey(
                new(ValidationFeedbackLevel.Error, ValidationFeedbackRule.UnmatchingValueType)));
        }

        [TestMethod]
        [DataRow("LAST-UPDATED", "\"20230229 09:30\"")]
        [DataRow("CREATION-DATE", "\"20241301 09:30\"")]
        [DataRow("NEXT-UPDATE", "\"20240229 24:00\"")]
        [DataRow("CREATION-DATE", "\"2024-02-29 09:30\"")]
        [DataRow("CREATION-DATE", "\"20240229\"")]
        [DataRow("CREATION-DATE", "\"20240229 09:30:00\"")]
        [DataRow("CREATION-DATE", "\"\"\"20240229 09:30\"\"\"")]
        [DataRow("CREATION-DATE", "\"\"")]
        [DataRow("CREATION-DATE", "20240229")]
        [DataRow("CREATION-DATE", "YES")]
        [DataRow("CREATION-DATE", "\"20240229 09:30\",\"20240301 09:30\"")]
        [DataRow("CREATION-DATE[fi](\"Vuosi\",\"2015\")", "\"not a timestamp\"")]
        public async Task ValidateWithInvalidConfiguredDateTimeReturnsError(string key, string value)
        {
            PxFileConfiguration conf = PxFileConfiguration.Default;
            conf.DateTimeKeywords = ["LAST-UPDATED", "CREATION-DATE", "NEXT-UPDATE"];
            string source = PxFileFixtures.MINIMAL_PX_FILE
                .Replace("NEXT-UPDATE=\"20240201 08:00\";", string.Empty)
                .Replace("DATA=", $"{key}={value};\r\nDATA=");

            foreach (bool asynchronous in new[] { false, true })
            {
                using MemoryStream stream = new(Encoding.UTF8.GetBytes(source));
                PxFileValidator validator = new(conf);
                ValidationResult result = asynchronous
                    ? await validator.ValidateAsync(stream, "dates.px", Encoding.UTF8)
                    : validator.Validate(stream, "dates.px", Encoding.UTF8);

                Assert.IsTrue(result.FeedbackItems.ContainsKey(
                    new(ValidationFeedbackLevel.Error, ValidationFeedbackRule.UnmatchingValueType)));
            }
        }

        [TestMethod]
        public async Task ValidateWithoutConfiguredDateTimeKeywordsAcceptsCustomDateText()
        {
            string source = PxFileFixtures.MINIMAL_PX_FILE
                .Replace("NEXT-UPDATE=\"20240201 08:00\";", "NEXT-UPDATE=\"not scheduled\";")
                .Replace("DATA=", "CREATION-DATE=\"unknown\";\r\nDATA=");
            using MemoryStream validationStream = new(Encoding.UTF8.GetBytes(source));

            ValidationResult result = await new PxFileValidator().ValidateAsync(validationStream, "dates.px", Encoding.UTF8);

            Assert.DoesNotContain(key => key.Level == ValidationFeedbackLevel.Error, result.FeedbackItems.Keys);
            using MemoryStream metadataStream = new(Encoding.UTF8.GetBytes(source));
            MatrixMetadata metadata = new MatrixMetadataBuilder().Build(
                new PxFileMetadataReader().ReadMetadata(metadataStream, Encoding.UTF8));
            Assert.AreEqual("not scheduled", ((StringProperty)metadata.AdditionalProperties["NEXT-UPDATE"]).Value);
            Assert.AreEqual("unknown", ((StringProperty)metadata.AdditionalProperties["CREATION-DATE"]).Value);
        }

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
        [DataRow("TLIST(H1,\"20202-20211\")", "2020H2,2021H1", true)]
        [DataRow("TLIST(Q1,\"20204-20211\")", "2020Q4,2021Q1", true)]
        [DataRow("TLIST(M1,\"202012-202102\")", "2020M12,2021M01,2021M02", true)]
        [DataRow("TLIST(M1,\"202012-202102\")", "2020M12,2021M02", false)]
        [DataRow("TLIST(M1,\"000012-000101\")", "0000M12,0001M01", true)]
        [DataRow("TLIST(W1,\"202052-202101\")", "2020W52,2020W53,2021W01", false)]
        [DataRow("TLIST(W1,\"202052-202101\")", "2020W52,2021W01", true)]
        [DataRow("TLIST(W1,\"202051-202101\")", "2020W51,2021W01", false)]
        [DataRow("TLIST(W1,\"202051-202053\")", "2020W51,2020W53", false)]
        [DataRow("TLIST(W1,\"202052-202102\")", "2020W52,2021W02", false)]
        [DataRow("TLIST(W1,\"000101-000101\")", "0001W01", true)]
        [DataRow("TLIST(W1,\"999952-999952\")", "9999W52", true)]
        [DataRow("TLIST(W1,\"202153-202201\")", "2021W53,2022W01", false)]
        [DataRow("TLIST(W1,\"000053-000101\")", "0000W53,0001W01", false)]
        [DataRow("TLIST(W1,\"202051-202053\")", "2020W51,2020W52,2020W53", false)]
        [DataRow("TLIST(A1,\"0000-0001\")", "0000,0001", true)]
        [DataRow("TLIST(A1,\"0000-9999\")", "0000,9999", false)]
        [DataRow("TLIST(M1,\"202000-202001\")", "2020M00,2020M01", false)]
        [DataRow("TLIST(M1,\"202012-202013\")", "2020M12,2020M13", false)]
        [DataRow("TLIST(W1,\"202100-202101\")", "2021W00,2021W01", false)]
        [DataRow("TLIST(W1,\"202153-202154\")", "2021W53,2021W54", false)]
        [DataRow("TLIST(H1,\"20202-20203\")", "2020H2,2020H3", false)]
        [DataRow("TLIST(Q1,\"20204-20205\")", "2020Q4,2020Q5", false)]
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
        [DataRow("TLIST(H1,\"20202\"-\"20211\")", "2020H2,2021H1", true)]
        [DataRow("TLIST(Q1,\"20204-20211\")", "2020Q4,2021Q1", true)]
        [DataRow("TLIST(M1,\"202012\"-\"202102\")", "2020M12,2021M01,2021M02", true)]
        [DataRow("TLIST(W1,\"202052-202101\")", "2020W52,2021W01", true)]
        [DataRow("TLIST(M1,\"202012-202102\")", "2020M12,2021M02", false)]
        [DataRow("TLIST(M1,\"202012-202101\")", "2020M12,2021M01,2021M02", false)]
        [DataRow("TLIST(M1,\"202012-202101\")", "2020M12,2021M01,2021M01", false)]
        [DataRow("TLIST(M1,\"202012-202101\")", "2020M12,2021M00", false)]
        [DataRow("TLIST(W1,\"202052-202101\")", "2020W52,2020W53,2021W01", false)]
        public async Task ValidateTimeRangeWithIntervalIdentifiersChecksAllPeriods(string range, string timestamps, bool valid)
        {
            ValidationResult result = await ValidateTimeRangeAsync(TimeRangeFile(range, timestamps.Split(',')));
            ValidationFeedbackKey error = new(ValidationFeedbackLevel.Error, ValidationFeedbackRule.InvalidValueFound);
            ValidationFeedbackKey warning = new(ValidationFeedbackLevel.Warning, ValidationFeedbackRule.UnexpectedTimeValueCodeFormat);
            Assert.AreEqual(!valid, result.FeedbackItems.ContainsKey(error));
            Assert.IsFalse(result.FeedbackItems.ContainsKey(warning));
            if (valid) Assert.DoesNotContain(key => key.Level == ValidationFeedbackLevel.Error, result.FeedbackItems.Keys);
        }

        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public async Task ValidateTimeRangeWithIntervalIdentifiersUsesCodesOrValues(bool includeCodes)
        {
            string[] timestamps = ["2000M01", "2000M02", "2000M03"];
            string[] labels = includeCodes ? ["January", "February", "March"] : timestamps;
            string source = TimeRangeFile("TLIST(M1,\"200001\"-\"200003\")", timestamps, labels, includeCodes)
                .Replace("TIMEVAL(\"Vuosi\")", "TIMEVAL[fi](\"Vuosi\")");
            ValidationResult result = await ValidateTimeRangeAsync(source);

            Assert.DoesNotContain(key => key.Level == ValidationFeedbackLevel.Error, result.FeedbackItems.Keys);
            Assert.IsFalse(result.FeedbackItems.ContainsKey(new(ValidationFeedbackLevel.Warning, ValidationFeedbackRule.UnexpectedTimeValueCodeFormat)));
        }

        [TestMethod]
        public async Task ValidateTimeRangeWithMissingLetteredValueAndNoCodesReturnsError()
        {
            string[] values = ["2000M01", "2000M03"];
            ValidationResult result = await ValidateTimeRangeAsync(TimeRangeFile(
                "TLIST(M1,\"200001\"-\"200003\")", values, values, includeCodes: false));

            Assert.IsTrue(result.FeedbackItems.ContainsKey(new(ValidationFeedbackLevel.Error, ValidationFeedbackRule.InvalidValueFound)));
            Assert.IsFalse(result.FeedbackItems.ContainsKey(new(ValidationFeedbackLevel.Warning, ValidationFeedbackRule.UnexpectedTimeValueCodeFormat)));
        }

        [TestMethod]
        public async Task ValidateTimeRangeWithMonthlyIdentifiersChecksThreeCompleteYears()
        {
            string[] codes = [.. Enumerable.Range(2000, 3).SelectMany(year =>
                Enumerable.Range(1, 12).Select(month => $"{year.ToString(CultureInfo.InvariantCulture)}M{month.ToString("D2", CultureInfo.InvariantCulture)}"))];
            ValidationResult complete = await ValidateTimeRangeAsync(TimeRangeFile("TLIST(M1,\"200001\"-\"200212\")", codes));
            ValidationResult missing = await ValidateTimeRangeAsync(TimeRangeFile("TLIST(M1,\"200001\"-\"200212\")",
                [.. codes.Where(code => code != "2001M06")]));

            ValidationFeedbackKey error = new(ValidationFeedbackLevel.Error, ValidationFeedbackRule.InvalidValueFound);
            ValidationFeedbackKey warning = new(ValidationFeedbackLevel.Warning, ValidationFeedbackRule.UnexpectedTimeValueCodeFormat);
            Assert.DoesNotContain(key => key.Level == ValidationFeedbackLevel.Error, complete.FeedbackItems.Keys);
            Assert.IsFalse(complete.FeedbackItems.ContainsKey(warning));
            Assert.IsTrue(missing.FeedbackItems.ContainsKey(error));
            Assert.IsFalse(missing.FeedbackItems.ContainsKey(warning));
        }

        [TestMethod]
        public async Task ValidateTimeRangeWithConfiguredIntervalTokenUsesIntervalTypeIdentifier()
        {
            PxFileConfiguration conf = PxFileConfiguration.Default;
            conf.Tokens.Time.MonthInterval = "P1";
            conf.Tokens.Time.TimeIntervalTokens[3] = "P1";
            string source = TimeRangeFile("TLIST(P1,\"200001\"-\"200002\")", ["2000M01", "2000M02"]);
            using MemoryStream stream = new(Encoding.UTF8.GetBytes(source));
            ValidationResult result = await new PxFileValidator(conf).ValidateAsync(stream, "range.px", Encoding.UTF8);

            Assert.DoesNotContain(key => key.Level == ValidationFeedbackLevel.Error, result.FeedbackItems.Keys);
            Assert.IsFalse(result.FeedbackItems.ContainsKey(new(ValidationFeedbackLevel.Warning, ValidationFeedbackRule.UnexpectedTimeValueCodeFormat)));
        }

        [TestMethod]
        public async Task ValidateTimeRangeWithWrongIntervalIdentifierErrorsAndReportsInvalidCode()
        {
            ValidationResult result = await ValidateTimeRangeAsync(TimeRangeFile(
                "TLIST(M1,\"200001-200003\")", ["2000Q1", "2000M04"]));

            ValidationFeedbackKey error = new(ValidationFeedbackLevel.Error, ValidationFeedbackRule.InvalidValueFound);
            ValidationFeedbackKey formatError = new(ValidationFeedbackLevel.Error, ValidationFeedbackRule.UnexpectedTimeValueCodeFormat);
            Assert.IsTrue(result.FeedbackItems.TryGetValue(error, out List<ValidationFeedbackValue>? errors));
            Assert.IsNotNull(errors);
            Assert.Contains("2000M04", errors[0].AdditionalInfo ?? string.Empty);
            Assert.IsTrue(result.FeedbackItems.TryGetValue(formatError, out List<ValidationFeedbackValue>? formatErrors));
            Assert.IsNotNull(formatErrors);
            Assert.Contains("2000Q1", formatErrors[0].AdditionalInfo ?? string.Empty);
        }

        [TestMethod]
        [DataRow("A1", "2000", "2000", true)]
        [DataRow("H1", "20001", "2000H1", true)]
        [DataRow("Q1", "20001", "2000Q1", true)]
        [DataRow("M1", "200001", "2000M01", true)]
        [DataRow("W1", "200001", "2000W01", true)]
        [DataRow("A1", "2000", "2000A1", false)]
        [DataRow("H1", "20001", "20001", false)]
        [DataRow("Q1", "20001", "20001", false)]
        [DataRow("M1", "200001", "200001", false)]
        [DataRow("W1", "200001", "200001", false)]
        [DataRow("M1", "200001", "2000Q1", false)]
        [DataRow("M1", "200001", "2000m01", false)]
        [DataRow("M1", "200001", "2000M1", false)]
        [DataRow("M1", "200001", "M200001", false)]
        [DataRow("M1", "200001", "20000M1", false)]
        [DataRow("M1", "200001", "20X0M01", false)]
        [DataRow("H1", "20001", "2000H3", false)]
        [DataRow("Q1", "20001", "2000Q0", false)]
        [DataRow("M1", "200001", "2000M13", false)]
        [DataRow("W1", "200001", "2000W53", false)]
        public async Task ValidateTimeDimensionCodeRequiresIntervalFormatForRangeAndSeries(
            string interval, string timestamp, string code, bool valid)
        {
            string[] codes = [code];
            ValidationResult range = await ValidateTimeRangeAsync(TimeRangeFile(
                $"TLIST({interval},\"{timestamp}-{timestamp}\")", codes));
            ValidationResult series = await ValidateTimeRangeAsync(TimeRangeFile(
                $"TLIST({interval}),\"{timestamp}\"", codes));

            Assert.AreEqual(!valid, range.FeedbackItems.Keys.Any(key => key.Level == ValidationFeedbackLevel.Error),
                $"Range accepted or rejected {code} incorrectly.");
            Assert.AreEqual(!valid, series.FeedbackItems.Keys.Any(key => key.Level == ValidationFeedbackLevel.Error),
                $"Series accepted or rejected {code} incorrectly.");
            if (!valid)
            {
                Assert.IsTrue(range.FeedbackItems
                    .Where(item => item.Key.Level == ValidationFeedbackLevel.Error &&
                        item.Key.Rule is ValidationFeedbackRule.UnexpectedTimeValueCodeFormat or ValidationFeedbackRule.InvalidValueFound)
                    .SelectMany(item => item.Value)
                    .Any(detail => (detail.AdditionalInfo ?? string.Empty).Contains(code, StringComparison.Ordinal)));
                Assert.IsTrue(series.FeedbackItems.TryGetValue(
                    new(ValidationFeedbackLevel.Error, ValidationFeedbackRule.UnexpectedTimeValueCodeFormat), out List<ValidationFeedbackValue>? errors));
                Assert.IsNotNull(errors);
                Assert.Contains(code, errors[0].AdditionalInfo ?? string.Empty);
            }
        }

        [TestMethod]
        public async Task ValidateTimeRangeWithNumericValuesAndNoCodesReturnsFormatError()
        {
            string[] values = ["200001", "200002"];
            ValidationResult result = await ValidateTimeRangeAsync(TimeRangeFile(
                "TLIST(M1,\"200001-200002\")", values, values, includeCodes: false));
            Assert.IsTrue(result.FeedbackItems.TryGetValue(
                new(ValidationFeedbackLevel.Error, ValidationFeedbackRule.UnexpectedTimeValueCodeFormat), out List<ValidationFeedbackValue>? errors));
            Assert.IsNotNull(errors);
            Assert.Contains("200001", errors[0].AdditionalInfo ?? string.Empty);
        }

        [TestMethod]
        public async Task ValidateTimeValueSeriesWithNoCodesDoesNotRequireTimestampLabels()
        {
            ValidationResult result = await ValidateTimeRangeAsync(TimeRangeFile(
                "TLIST(M1),\"200001\",\"200002\"", ["2000M01", "2000M02"],
                ["January", "February"], includeCodes: false));
            Assert.DoesNotContain(key => key.Level == ValidationFeedbackLevel.Error, result.FeedbackItems.Keys);
        }

        [TestMethod]
        [DataRow("200001")]
        [DataRow("2000M13")]
        public async Task ValidateTimeRangeWithMalformedTranslatedCodesReturnsError(string invalidCode)
        {
            string source = TimeRangeFile("TLIST(M1,\"200001-200002\")", ["2000M01", "2000M02"])
                .Replace("LANGUAGES=\"fi\";", "LANGUAGES=\"fi\",\"en\";")
                .Replace("STUB=\"Vuosi\";", "STUB=\"Vuosi\";\r\nSTUB[en]=\"Year\";")
                .Replace("HEADING=\"Tiedot\";", "HEADING=\"Tiedot\";\r\nHEADING[en]=\"Contents\";")
                .Replace("VALUES(\"Vuosi\")=\"2000M01\",\"2000M02\";",
                    "VALUES(\"Vuosi\")=\"2000M01\",\"2000M02\";\r\nVALUES[en](\"Year\")=\"January\",\"February\";")
                .Replace("CODES(\"Vuosi\")=\"2000M01\",\"2000M02\";",
                    $"CODES(\"Vuosi\")=\"2000M01\",\"2000M02\";\r\nCODES[en](\"Year\")=\"{invalidCode}\",\"2000M02\";");
            ValidationResult result = await ValidateTimeRangeAsync(source);
            Assert.IsTrue(result.FeedbackItems.TryGetValue(
                new(ValidationFeedbackLevel.Error, ValidationFeedbackRule.UnexpectedTimeValueCodeFormat), out List<ValidationFeedbackValue>? errors));
            Assert.IsNotNull(errors);
            Assert.Contains(invalidCode, errors[0].AdditionalInfo ?? string.Empty);
        }

        [TestMethod]
        [DataRow("TLIST(M1,\"200001-200002\")")]
        [DataRow("TLIST(M1),\"200001\",\"200002\"")]
        public async Task ValidateTimeValueWithMultipleMalformedTranslationsReportsOneFormatError(string timeVal)
        {
            string source = TimeRangeFile(timeVal, ["200001", "200002"])
                .Replace("LANGUAGES=\"fi\";", "LANGUAGES=\"fi\",\"en\";")
                .Replace("STUB=\"Vuosi\";", "STUB=\"Vuosi\";\r\nSTUB[en]=\"Year\";")
                .Replace("HEADING=\"Tiedot\";", "HEADING=\"Tiedot\";\r\nHEADING[en]=\"Contents\";")
                .Replace("VALUES(\"Vuosi\")=\"200001\",\"200002\";",
                    "VALUES(\"Vuosi\")=\"200001\",\"200002\";\r\nVALUES[en](\"Year\")=\"January\",\"February\";")
                .Replace("CODES(\"Vuosi\")=\"200001\",\"200002\";",
                    "CODES(\"Vuosi\")=\"200001\",\"200002\";\r\nCODES[en](\"Year\")=\"2000Q1\",\"2000Q2\";")
                .Replace($"TIMEVAL(\"Vuosi\")={timeVal};",
                    $"TIMEVAL(\"Vuosi\")={timeVal};\r\nTIMEVAL[en](\"Year\")={timeVal};");

            ValidationResult result = await ValidateTimeRangeAsync(source);
            Assert.IsTrue(result.FeedbackItems.TryGetValue(
                new(ValidationFeedbackLevel.Error, ValidationFeedbackRule.UnexpectedTimeValueCodeFormat), out List<ValidationFeedbackValue>? errors));
            Assert.IsNotNull(errors);
            Assert.HasCount(1, errors);
            Assert.Contains("200001", errors[0].AdditionalInfo ?? string.Empty);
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
            string[] codes = [.. Enumerable.Range(1, finalWeek).Select(week => $"2020W{week.ToString("D2", CultureInfo.InvariantCulture)}"), "2021W01"];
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
        public async Task ValidateTimeRangeWithUnexpectedDimensionFormatReturnsError(
            string timestamps, bool includeCodes, string keyword, string unexpectedValue)
        {
            string[] checkedValues = timestamps.Split(',');
            string[] labels = includeCodes ? ["2001", "2002", "2003"] : checkedValues;
            ValidationResult result = await ValidateTimeRangeAsync(TimeRangeFile(
                "TLIST(A1,\"2001-2003\")", checkedValues, labels, includeCodes));

            ValidationFeedbackKey error = new(ValidationFeedbackLevel.Error, ValidationFeedbackRule.UnexpectedTimeValueCodeFormat);
            Assert.IsTrue(result.FeedbackItems.TryGetValue(error, out List<ValidationFeedbackValue>? details));
            Assert.IsNotNull(details);
            Assert.HasCount(1, details);
            Assert.Contains(keyword, details[0].AdditionalInfo ?? string.Empty);
            Assert.Contains($"'{unexpectedValue}'", details[0].AdditionalInfo ?? string.Empty);
            Assert.IsFalse(result.FeedbackItems.ContainsKey(new(ValidationFeedbackLevel.Warning, ValidationFeedbackRule.UnexpectedTimeValueCodeFormat)));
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
            ValidationFeedbackKey formatError = new(ValidationFeedbackLevel.Error, ValidationFeedbackRule.UnexpectedTimeValueCodeFormat);

            Assert.IsTrue(result.FeedbackItems.TryGetValue(error, out List<ValidationFeedbackValue>? errors));
            Assert.IsNotNull(errors);
            Assert.HasCount(1, errors);
            Assert.Contains(invalidCode, errors[0].AdditionalInfo ?? string.Empty);
            Assert.IsTrue(result.FeedbackItems.ContainsKey(formatError));
        }

        [TestMethod]
        public async Task UnexpectedTimeValueFormatDoesNotStopOtherValidation()
        {
            string source = TimeRangeFile("TLIST(A1,\"2001-2003\")", ["01", "02", "03"])
                .Replace("0 1;", "0 Z;");
            ValidationResult result = await ValidateTimeRangeAsync(source);
            Assert.Contains(key =>
                key.Level == ValidationFeedbackLevel.Error && key.Rule == ValidationFeedbackRule.UnexpectedTimeValueCodeFormat, result.FeedbackItems.Keys);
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
                .Replace("CODES(\"Vuosi\")=\"2000\",\"2001\",\"2002\";",
                    "CODES(\"Vuosi\")=\"2000\",\"2001\",\"2002\";\r\nCODES[en](\"Year\")=\"2000\",\"2001\",\"2002\";")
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
