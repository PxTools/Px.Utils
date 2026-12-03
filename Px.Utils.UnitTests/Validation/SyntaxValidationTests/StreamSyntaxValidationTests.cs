using Px.Utils.Validation.SyntaxValidation;
using Px.Utils.UnitTests.Validation.Fixtures;
using System.Text;
using System.Reflection;
using Px.Utils.Validation;
using Px.Utils.PxFile;
using Px.Utils.PxFile.Metadata;
using Px.Utils.UnitTests.Validation.SyntaxValidationTests;

namespace Px.Utils.UnitTests.SyntaxValidationTests
{
    [TestClass]
    public class StreamSyntaxValidationTests
    {
        private readonly PxFileConfiguration conf = PxFileConfiguration.Default;
        private ValidationFeedback feedback = [];
        private MethodInfo? entryValidationMethod;
        private MethodInfo? kvpValidationMethod;
        private MethodInfo? structuredValidationMethod;
        private MethodInfo? getValueTypeFromStringMethod;

        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void Initialize()
        {
            entryValidationMethod = typeof(SyntaxValidator)
                .GetMethod("ReportEntryFeedback", BindingFlags.NonPublic | BindingFlags.Static);
            kvpValidationMethod = typeof(SyntaxValidator)
                .GetMethod("ReportKeyValuePairFeedback", BindingFlags.NonPublic | BindingFlags.Static);
            structuredValidationMethod = typeof(SyntaxValidator)
                .GetMethod("ReportStructuredFeedback", BindingFlags.NonPublic | BindingFlags.Static);
            getValueTypeFromStringMethod = typeof(SyntaxValidationUtilityMethods)
                .GetMethod("GetValueTypeFromString", BindingFlags.NonPublic | BindingFlags.Static);
        }

        private ValidationFeedback ReportEntryFeedback(
            IEnumerable<ValidationEntry> entries,
            IEnumerable<EntryValidationFunction> functions)
        {
            object sink = CreateFeedbackSink();
            entryValidationMethod!.Invoke(null, [entries, functions, conf, sink]);
            return GetFeedback(sink);
        }

        private ValidationFeedback ReportKeyValuePairFeedback(
            IEnumerable<ValidationKeyValuePair> keyValuePairs,
            IEnumerable<KeyValuePairValidationFunction> functions)
        {
            object sink = CreateFeedbackSink();
            kvpValidationMethod!.Invoke(null, [keyValuePairs, functions, conf, sink]);
            return GetFeedback(sink);
        }

        private ValidationFeedback ReportStructuredFeedback(
            IEnumerable<ValidationStructuredEntry> structuredEntries,
            IEnumerable<StructuredValidationFunction> functions)
        {
            object sink = CreateFeedbackSink();
            structuredValidationMethod!.Invoke(null, [structuredEntries, functions, conf, sink]);
            return GetFeedback(sink);
        }

        private static object CreateFeedbackSink()
        {
            Type sinkType = typeof(SyntaxValidator).Assembly.GetType("Px.Utils.Validation.ValidationFeedbackSink")!;
            return Activator.CreateInstance(sinkType, [null])!;
        }

        private static ValidationFeedback GetFeedback(object sink)
        {
            MethodInfo toFeedbackMethod = sink.GetType().GetMethod("ToFeedback")!;
            return (ValidationFeedback)toFeedbackMethod.Invoke(sink, null)!;
        }

        [TestMethod]
        public void ValidatePxFileSyntaxCalledWithMininalUtf8ReturnsValidResult()
        {
            // Arrange
            byte[] data = Encoding.UTF8.GetBytes(SyntaxValidationFixtures.MINIMAL_UTF8_N);
            using Stream stream = new MemoryStream(data);
            PxFileMetadataReader reader = new();
            Encoding? encoding = reader.GetEncoding(stream);
            stream.Seek(0, SeekOrigin.Begin);
            SyntaxValidator validator = new();

            // Assert
            Assert.IsNotNull(encoding, "Encoding should not be null");

            // Act
            SyntaxValidationResult result = validator.Validate(stream, "foo", encoding);
            stream.Close();
            Assert.HasCount(8, result.Result);
            Assert.HasCount(0, feedback);
        }

        [TestMethod]
        public async Task ValidateAndValidateAsyncDataWithBomAndMultibyteMetadataReturnSameRawByteOffset()
        {
            // Arrange
            string content = "TITLE=\"Ää Öö\";\r\nDATA=\r\n\t2635 2;";
            byte[] bom = Encoding.UTF8.GetPreamble();
            byte[] data = [.. bom, .. Encoding.UTF8.GetBytes(content)];
            long expectedPosition = bom.Length + Encoding.UTF8.GetByteCount(content[..content.IndexOf("2635", StringComparison.Ordinal)]);
            using Stream synchronousStream = new MemoryStream(data);
            using Stream asynchronousStream = new MemoryStream(data);
            SyntaxValidator synchronousValidator = new();
            SyntaxValidator asynchronousValidator = new();

            // Act
            SyntaxValidationResult synchronousResult = synchronousValidator.Validate(synchronousStream, "foo", Encoding.UTF8);
            SyntaxValidationResult asynchronousResult = await asynchronousValidator.ValidateAsync(asynchronousStream, "foo", Encoding.UTF8, cancellationToken: System.Threading.CancellationToken.None);

            // Assert
            Assert.AreEqual(expectedPosition, synchronousResult.DataStartStreamPosition);
            Assert.AreEqual(synchronousResult.DataStartStreamPosition, asynchronousResult.DataStartStreamPosition);
            Assert.AreEqual(1, synchronousResult.DataStartRow);
            Assert.AreEqual(synchronousResult.DataStartRow, asynchronousResult.DataStartRow);
            synchronousStream.Position = synchronousResult.DataStartStreamPosition;
            Assert.AreEqual('2', (char)synchronousStream.ReadByte());
        }

        [TestMethod]
        public void ValidateWithLimitRepeatedCustomSyntaxFeedbackRetainsOnlyConfiguredCount()
        {
            const int limit = 2;
            List<EntryValidationFunction> entryFunctions = [static (entry, _) => new(
                new(ValidationFeedbackLevel.Warning, ValidationFeedbackRule.MultipleEntriesOnOneLine),
                new(entry.File, entry.KeyStartLineIndex))];
            CustomSyntaxValidationFunctions functions = new(entryFunctions, [], []);
            SyntaxValidator validator = new(customValidationFunctions: functions);
            using Stream stream = new MemoryStream(Encoding.UTF8.GetBytes("A=1;B=2;C=3;D=4;DATA=1;"));

            SyntaxValidationResult result = validator.Validate(stream, "syntax.px", Encoding.UTF8, null, new ValidationOptions { MaxFeedbackItemsPerSignature = limit });

            ValidationFeedbackKey key = new(ValidationFeedbackLevel.Warning, ValidationFeedbackRule.MultipleEntriesOnOneLine);
            Assert.HasCount(limit, result.FeedbackItems[key]);
            string? additionalInfo = result.FeedbackItems[key][^1].AdditionalInfo;
            Assert.IsNotNull(additionalInfo);
            Assert.Contains("Feedback limit of 2 instances", additionalInfo);
        }

        [TestMethod]
        public async Task ValidateDefaultOverloadsRepeatedCustomSyntaxFeedbackRetainDefaultFeedbackCount()
        {
            List<EntryValidationFunction> entryFunctions = [static (entry, _) => new(
                new(ValidationFeedbackLevel.Warning, ValidationFeedbackRule.MultipleEntriesOnOneLine),
                new(entry.File, entry.KeyStartLineIndex))];
            CustomSyntaxValidationFunctions functions = new(entryFunctions, [], []);
            byte[] data = Encoding.UTF8.GetBytes(string.Concat(Enumerable.Range(1, 101).Select(index => $"A{index}=1;")) + "DATA=1;");
            using Stream synchronousStream = new MemoryStream(data);
            using Stream asynchronousStream = new MemoryStream(data);
            SyntaxValidator synchronousValidator = new(customValidationFunctions: functions);
            SyntaxValidator asynchronousValidator = new(customValidationFunctions: functions);

            SyntaxValidationResult synchronousResult = synchronousValidator.Validate(synchronousStream, "syntax.px", Encoding.UTF8);
            SyntaxValidationResult asynchronousResult = await asynchronousValidator.ValidateAsync(
                asynchronousStream, "syntax.px", Encoding.UTF8, cancellationToken: TestContext.CancellationToken);

            ValidationFeedbackKey key = new(ValidationFeedbackLevel.Warning, ValidationFeedbackRule.MultipleEntriesOnOneLine);
            Assert.HasCount(100, synchronousResult.FeedbackItems[key]);
            Assert.Contains("Feedback limit of 100 instances", synchronousResult.FeedbackItems[key][^1].AdditionalInfo!);
            Assert.HasCount(100, asynchronousResult.FeedbackItems[key]);
            Assert.Contains("Feedback limit of 100 instances", asynchronousResult.FeedbackItems[key][^1].AdditionalInfo!);
        }

        [TestMethod]
        public void ValidateObjectsCalledWithMultipleEntriesInSingleLineReturnsWithWarnings()
        {
            // Arrange
            List<ValidationEntry> entries = SyntaxValidationFixtures.MULTIPLE_ENTRIES_IN_SINGLE_LINE;
            List<EntryValidationFunction> functions = [SyntaxValidationFunctions.MultipleEntriesOnLine];

            // Act
            feedback = ReportEntryFeedback(entries, functions);

            Assert.HasCount(1, feedback);
            Assert.HasCount(2, feedback.First().Value);
            Assert.AreEqual(ValidationFeedbackRule.MultipleEntriesOnOneLine, feedback.First().Key.Rule);
        }

        [TestMethod]
        public void ValidatePxFileSyntaxCalledWithWithSpecifiersSReturnsWithRightStructure()
        {
            // Arrange
            byte[] data = Encoding.UTF8.GetBytes(SyntaxValidationFixtures.UTF8_N_WITH_SPECIFIERS);
            using Stream stream = new MemoryStream(data);
            PxFileMetadataReader reader = new();
            Encoding? encoding = reader.GetEncoding(stream);
            stream.Seek(0, SeekOrigin.Begin);
            SyntaxValidator validator = new();

            // Assert
            Assert.IsNotNull(encoding, "Encoding should not be null");

            // Act
            SyntaxValidationResult result = validator.Validate(stream, "foo", encoding);
            stream.Close();
            Assert.HasCount(10, result.Result);
            Assert.AreEqual("YES", result.Result[8].Value);
            Assert.AreEqual("NO", result.Result[9].Value);
            Assert.AreEqual("fi", result.Result[8].Key.Language);
            Assert.AreEqual("fi", result.Result[9].Key.Language);
            Assert.AreEqual("first_specifier", result.Result[8].Key.FirstSpecifier);
            Assert.AreEqual("first_specifier", result.Result[9].Key.FirstSpecifier);
            Assert.AreEqual("second_specifier", result.Result[8].Key.SecondSpecifier);
        }

        [TestMethod]
        public void ValidatePxFileSyntaxCalledWithWithFeedbacksReturnsRightLineAndCharacterIndexes()
        {
            // Arrange
            byte[] data = Encoding.UTF8.GetBytes(SyntaxValidationFixtures.UTF8_N_WITH_FEEDBACKS);
            using Stream stream = new MemoryStream(data);
            PxFileMetadataReader reader = new();
            Encoding? encoding = reader.GetEncoding(stream);
            stream.Seek(0, SeekOrigin.Begin);
            SyntaxValidator validator = new();
            ValidationFeedbackKey keyWhiteSpaceFeedbackKey = new(ValidationFeedbackLevel.Warning, ValidationFeedbackRule.KeyContainsExcessWhiteSpace);
            ValidationFeedbackKey valueWhiteSpaceFeedbackKey = new(ValidationFeedbackLevel.Warning, ValidationFeedbackRule.ExcessWhitespaceInValue);
            ValidationFeedbackKey entryWithoutValueFeedbackKey = new(ValidationFeedbackLevel.Error, ValidationFeedbackRule.EntryWithoutValue);
            ValidationFeedbackKey invalidValue = new(ValidationFeedbackLevel.Error, ValidationFeedbackRule.InvalidValueFormat);

            // Assert
            Assert.IsNotNull(encoding, "Encoding should not be null");

            // Act
            SyntaxValidationResult result = validator.Validate(stream, "foo", encoding);
            stream.Close();
            Assert.HasCount(4, result.FeedbackItems);
            Assert.AreEqual(9, result.FeedbackItems[keyWhiteSpaceFeedbackKey][0].Line);
            Assert.AreEqual(12, result.FeedbackItems[valueWhiteSpaceFeedbackKey][0].Line);
            Assert.AreEqual(14, result.FeedbackItems[entryWithoutValueFeedbackKey][0].Line);
            Assert.AreEqual(13, result.FeedbackItems[invalidValue][0].Line);
        }

        [TestMethod]
        public void ValidateObjectsCalledWithKvpWithMultipleLangParamsReturnsWithError()
        {
            // Arrange
            List<ValidationKeyValuePair> keyValuePairs = SyntaxValidationFixtures.KEYVALUEPAIR_WITH_MULTIPLE_LANGUAGE_PARAMETERS;
            List<KeyValuePairValidationFunction> functions = [SyntaxValidationFunctions.MoreThanOneLanguageParameter];

            // Act
            feedback = ReportKeyValuePairFeedback(keyValuePairs, functions);

            Assert.HasCount(1, feedback);
            Assert.AreEqual(ValidationFeedbackRule.MoreThanOneLanguageParameterSection, feedback.First().Key.Rule);
        }


        [TestMethod]
        public void ValidateObjectsCalledWithKvpWithMultipleSpecifierParamsSReturnsWithError()
        {
            // Arrange
            List<ValidationKeyValuePair> keyValuePairs = SyntaxValidationFixtures.KEYVALUEPAIR_WITH_MULTIPLE_SPECIFIER_PARAMETER_SECTIONS;
            List<KeyValuePairValidationFunction> functions = [SyntaxValidationFunctions.MoreThanOneSpecifierParameter];

            // Act
            feedback = ReportKeyValuePairFeedback(keyValuePairs, functions);

            Assert.HasCount(1, feedback);
            Assert.AreEqual(ValidationFeedbackRule.MoreThanOneSpecifierParameterSection, feedback.First().Key.Rule);
        }

        [TestMethod]
        public void ValidateObjectsCalledWithKvpWithWrongOrderAndMissingKeywordReturnsWithErrors()
        {
            // Arrange
            List<ValidationKeyValuePair> keyValuePairs = SyntaxValidationFixtures.KEYVALUEPAIRS_IN_WRONG_ORDER_AND_MISSING_KEYWORD;
            List<KeyValuePairValidationFunction> functions = [SyntaxValidationFunctions.WrongKeyOrderOrMissingKeyword];

            // Act
            feedback = ReportKeyValuePairFeedback(keyValuePairs, functions);

            Assert.HasCount(2, feedback);
            Assert.IsTrue(feedback.ContainsKey(new(ValidationFeedbackLevel.Error, ValidationFeedbackRule.KeyHasWrongOrder)));
            Assert.IsTrue(feedback.ContainsKey(new(ValidationFeedbackLevel.Error, ValidationFeedbackRule.MissingKeyword)));
            Assert.HasCount(2, feedback[new(ValidationFeedbackLevel.Error, ValidationFeedbackRule.KeyHasWrongOrder)]);
        }

        [TestMethod]
        public void ValidateObjectsCalledWithKvpWithInvalidSpecifiersReturnsWithErrors()
        {
            // Arrange
            List<ValidationKeyValuePair> keyValuePairs = SyntaxValidationFixtures.KEYVALUEPAIRS_WITH_INVALID_SPECIFIERS;
            List<KeyValuePairValidationFunction> functions = [
                SyntaxValidationFunctions.MoreThanTwoSpecifierParts,
                SyntaxValidationFunctions.SpecifierPartNotEnclosed, 
                SyntaxValidationFunctions.NoDelimiterBetweenSpecifierParts];
            ValidationFeedbackKey missingDelimeterFeedbackKey = new(ValidationFeedbackLevel.Error, ValidationFeedbackRule.SpecifierDelimiterMissing);
            ValidationFeedbackKey tooManySpecifiersFeedbackKey = new(ValidationFeedbackLevel.Error, ValidationFeedbackRule.TooManySpecifiers);
            ValidationFeedbackKey notEnclosedFeedbackKey = new(ValidationFeedbackLevel.Error, ValidationFeedbackRule.SpecifierPartNotEnclosed);

            // Act
            feedback = ReportKeyValuePairFeedback(keyValuePairs, functions);

            Assert.HasCount(3, feedback);
            Assert.IsTrue(feedback.ContainsKey(missingDelimeterFeedbackKey));
            Assert.IsTrue(feedback.ContainsKey(tooManySpecifiersFeedbackKey));
            Assert.IsTrue(feedback.ContainsKey(notEnclosedFeedbackKey));
            Assert.HasCount(2, feedback[notEnclosedFeedbackKey]);
        }

        [TestMethod]
        public void ValidateObjectsCalledWithKvpWithIllegalSymbolsInLanguageParamReturnsWithErrors()
        {
            // Arrange
            List<ValidationKeyValuePair> keyValuePairs = SyntaxValidationFixtures.KEYVALUEPAIRS_WITH_ILLEGAL_SYMBOLS_IN_LANGUAGE_SECTIONS;
            List<KeyValuePairValidationFunction> functions = [SyntaxValidationFunctions.IllegalSymbolsInLanguageParamSection];

            // Act
            feedback = ReportKeyValuePairFeedback(keyValuePairs, functions);

            Assert.HasCount(1, feedback);
            Assert.HasCount(3, feedback.First().Value);
            Assert.AreEqual(ValidationFeedbackRule.IllegalCharactersInLanguageSection, feedback.First().Key.Rule);
        }

        [TestMethod]
        public void ValidateObjectsCalledWithKvpWithIllegalSymbolsInSpecifierParamReturnsWithErrors()
        {
            // Arrange
            List<ValidationKeyValuePair> keyValuePairs = SyntaxValidationFixtures.KEYVALUEPAIR_WITH_ILLEGAL_SYMBOLS_IN_SPECIFIER_SECTIONS;
            List<KeyValuePairValidationFunction> functions = [SyntaxValidationFunctions.IllegalCharactersInSpecifierSection];

            // Act
            feedback = ReportKeyValuePairFeedback(keyValuePairs, functions);

            Assert.HasCount(1, feedback);
            Assert.HasCount(3, feedback.First().Value);
            Assert.AreEqual(ValidationFeedbackRule.IllegalCharactersInSpecifierSection, feedback.First().Key.Rule);
        }

        [TestMethod]
        public void ValidateObjectsCalledWithKvpWithBadValuesReturnsErrors()
        {
            // Arrange
            List<ValidationKeyValuePair> keyValuePairs = SyntaxValidationFixtures.KEYVALUEPAIRS_WITH_BAD_VALUES;
            List<KeyValuePairValidationFunction> functions = [SyntaxValidationFunctions.InvalidValueFormat];

            // Act
            feedback = ReportKeyValuePairFeedback(keyValuePairs, functions);

            Assert.HasCount(1, feedback);
            Assert.HasCount(4, feedback.First().Value);
            Assert.AreEqual(ValidationFeedbackRule.InvalidValueFormat, feedback.First().Key.Rule);
        }

        [TestMethod]
        public void ValidateObjectsCalledWithKvpWithExcessListValueWhitespaceReturnsWithWarning()
        {
            // Arrange
            List<ValidationKeyValuePair> keyValuePairs = SyntaxValidationFixtures.KEYVALUEPAIR_WITH_EXCESS_LIST_VALUE_WHITESPACE;
            List<KeyValuePairValidationFunction> functions = [SyntaxValidationFunctions.ExcessWhitespaceInValue];

            // Act
            feedback = ReportKeyValuePairFeedback(keyValuePairs, functions);

            Assert.HasCount(1, feedback);
            Assert.AreEqual(ValidationFeedbackRule.ExcessWhitespaceInValue, feedback.First().Key.Rule);
        }

        [TestMethod]
        public void ValidateObjectsCalledWithKvpWithExcessKeyWhitespaceReturnsWithWarning()
        {
            // Arrange
            List<ValidationKeyValuePair> keyValuePairs = SyntaxValidationFixtures.KEYVALUEPAIR_WITH_EXCESS_KEY_WHITESPACE;
            List<KeyValuePairValidationFunction> functions = [SyntaxValidationFunctions.KeyContainsExcessWhiteSpace];

            // Act
            feedback = ReportKeyValuePairFeedback(keyValuePairs, functions);

            Assert.HasCount(1, feedback);
            Assert.AreEqual(ValidationFeedbackRule.KeyContainsExcessWhiteSpace, feedback.First().Key.Rule);
        }

        [TestMethod]
        public void ValidateObjectsCalledWithKvpWithShortMultilineValueReturnsWithWarnings()
        {
            // Arrange
            List<ValidationKeyValuePair> keyValuePairs = SyntaxValidationFixtures.KEYVALUEPAIRS_WITH_SHORT_MULTILINE_VALUES;
            List<KeyValuePairValidationFunction> functions = [SyntaxValidationFunctions.ExcessNewLinesInValue];

            // Act
            feedback = ReportKeyValuePairFeedback(keyValuePairs, functions);

            Assert.HasCount(1, feedback);
            Assert.HasCount(2, feedback.First().Value);
            Assert.AreEqual(ValidationFeedbackRule.ExcessNewLinesInValue, feedback.First().Key.Rule);
        }

        [TestMethod]
        public void ValidateObjectsCalledWithStructuredEntriesWithInvalidKeywordsReturnsWithErrors()
        {
            // Arrange
            List<ValidationStructuredEntry> structuredEntries = SyntaxValidationFixtures.STRUCTURED_ENTRIES_WITH_INVALID_KEYWORDS;
            List<StructuredValidationFunction> functions = [SyntaxValidationFunctions.KeywordDoesntStartWithALetter, SyntaxValidationFunctions.KeywordContainsIllegalCharacters];
            ValidationFeedbackKey startWithletterFeedbackKey = new(ValidationFeedbackLevel.Error, ValidationFeedbackRule.KeywordDoesntStartWithALetter);
            ValidationFeedbackKey illegalCharactersFeedbackKey = new(ValidationFeedbackLevel.Error, ValidationFeedbackRule.IllegalCharactersInKeyword);

            // Act
            feedback = ReportStructuredFeedback(structuredEntries, functions);

            Assert.HasCount(2, feedback);
            Assert.IsTrue(feedback.ContainsKey(startWithletterFeedbackKey));
            Assert.IsTrue(feedback.ContainsKey(illegalCharactersFeedbackKey));
            Assert.HasCount(2, feedback[illegalCharactersFeedbackKey]);
        }

        [TestMethod]
        public void ValidateObjectsCalledWithStructuredEntriesWithValidLanguagesReturnsWithNoFeedback()
        {
            // Arrange
            List<ValidationStructuredEntry> structuredEntries = SyntaxValidationFixtures.STRUCTURED_ENTRIES_WITH_VALID_LANGUAGES;
            List<StructuredValidationFunction> functions = [SyntaxValidationFunctions.IllegalCharactersInLanguageParameter];

            // Act
            feedback = ReportStructuredFeedback(structuredEntries, functions);

            Assert.HasCount(0, feedback);
        }

        [TestMethod]
        public void ValidateObjectsCalledWithStructuredEntriesWithInvalidLanguagesReturnsWithErrors()
        {
            // Arrange
            List<ValidationStructuredEntry> structuredEntries = SyntaxValidationFixtures.STRUCTURED_ENTRIES_WITH_INVALID_LANGUAGES;
            List<StructuredValidationFunction> functions = [SyntaxValidationFunctions.IllegalCharactersInLanguageParameter];

            // Act
            feedback = ReportStructuredFeedback(structuredEntries, functions);

            Assert.HasCount(1, feedback);
            Assert.AreEqual(ValidationFeedbackRule.IllegalCharactersInLanguageSection, feedback.First().Key.Rule);
        }

        [TestMethod]
        public void ValidateObjectsCalledWithStructuredEntriesWithIllegalCharactersInSpecifiersReturnsWithErrors()
        {
            // Arrange
            List<ValidationStructuredEntry> structuredEntries = SyntaxValidationFixtures.STRUCTIRED_ENTRIES_WITH_ILLEGAL_CHARACTERS_IN_SPECIFIER_PARTS;
            List<StructuredValidationFunction> functions = [SyntaxValidationFunctions.IllegalCharactersInSpecifierParts];

            // Act
            feedback = ReportStructuredFeedback(structuredEntries, functions);

            Assert.HasCount(1, feedback);
            Assert.AreEqual(ValidationFeedbackRule.IllegalCharactersInSpecifierPart, feedback.First().Key.Rule);
        }

        [TestMethod]
        public void ValidateObjectsCalledWithEntryWithoutValueReturnsWithError()
        {
            // Arrange
            List<ValidationEntry> entries = SyntaxValidationFixtures.ENTRY_WITHOUT_VALUE;
            List<EntryValidationFunction> functions = [SyntaxValidationFunctions.EntryWithoutValue];

            // Act
            feedback = ReportEntryFeedback(entries, functions);

            Assert.HasCount(1, feedback);
            Assert.AreEqual(ValidationFeedbackRule.EntryWithoutValue, feedback.First().Key.Rule);
        }

        [TestMethod]
        public void ValidateObjectsCalledWithStructuredEntriesWithIncompliantLanguagesReturnsWithWarnings()
        {
            // Arrange
            List<ValidationStructuredEntry> structuredEntries = SyntaxValidationFixtures.STRUCTURED_ENTRIES_WITH_INCOMPLIANT_LANGUAGES;
            List<StructuredValidationFunction> functions = [SyntaxValidationFunctions.IncompliantLanguage];

            // Act
            feedback = ReportStructuredFeedback(structuredEntries, functions);

            Assert.HasCount(1, feedback);
            Assert.HasCount(2, feedback.First().Value);
            Assert.AreEqual(ValidationFeedbackRule.IncompliantLanguage, feedback.First().Key.Rule);
        }

        [TestMethod]
        public void ValidateObjectsCalledWithStructuredEntriesWithUnrecommendedKeywordNamingReturnsWithWarnings()
        {
            // Arrange
            List<ValidationStructuredEntry> structuredEntries = SyntaxValidationFixtures.STRUCTURED_ENTRIES_WITH_UNRECOMMENDED_KEYWORD_NAMING;
            List<StructuredValidationFunction> functions = [SyntaxValidationFunctions.KeywordContainsUnderscore, SyntaxValidationFunctions.KeywordIsNotInUpperCase];

            // Act
            feedback = ReportStructuredFeedback(structuredEntries, functions);

            Assert.HasCount(2, feedback);
            Assert.IsTrue(feedback.ContainsKey(new(ValidationFeedbackLevel.Warning, ValidationFeedbackRule.KeywordIsNotInUpperCase)));
            Assert.IsTrue(feedback.ContainsKey(new(ValidationFeedbackLevel.Warning, ValidationFeedbackRule.KeywordContainsUnderscore)));
        }

        [TestMethod]
        public void ValidateObjectsCalledWithLongKeywordReturnsWithWarnings()
        {
            // Arrange
            List<ValidationStructuredEntry> structuredEntries = SyntaxValidationFixtures.STRUCTS_WITH_LONG_KEYWORD;
            List<StructuredValidationFunction> functions = [SyntaxValidationFunctions.KeywordIsExcessivelyLong];

            // Act
            feedback = ReportStructuredFeedback(structuredEntries, functions);

            Assert.HasCount(1, feedback);
            Assert.AreEqual(ValidationFeedbackRule.KeywordExcessivelyLong, feedback.First().Key.Rule);
        }

        [TestMethod]
        [DataRow("\"Item1\", \"Item2\", \"Item3\"")]
        [DataRow("\"Item 1\", \"Item 2\", \"Item 3\"")]
        [DataRow("\"Item1\",\"Item2\",\"Item3\"")]
        [DataRow("\"Item, 1\", \"Item, 2\", \"Item, 3\"")]
        [DataRow("\"Item1\",\"Item2\"")]
        public void GetValueTypeFromStringCalledWithValidListsValuesCorrectValueType(string list)
        {
            // Arrange
            List<ValidationKeyValuePair> keyValuePairs = [new("foo", new KeyValuePair<string, string>("foo-key", list), 0, [], 0)];
            List<KeyValuePairValidationFunction> functions = [SyntaxValidationFunctions.InvalidValueFormat];

            // Act
            feedback = ReportKeyValuePairFeedback(keyValuePairs, functions);
            Utils.Validation.ValueType? valueType = getValueTypeFromStringMethod?.Invoke(null, [keyValuePairs[0].KeyValuePair.Value, PxFileConfiguration.Default]) as Utils.Validation.ValueType?;

            // Assert
            Assert.AreEqual(Utils.Validation.ValueType.ListOfStrings, valueType);
            Assert.HasCount(0, feedback);
        }

        [TestMethod]
        [DataRow("TLIST(A1),\"2000\",\"2001\",\"2003\"", Utils.Validation.ValueType.TimeValSeries)]
        [DataRow("TLIST(A1),\"2000\"", Utils.Validation.ValueType.TimeValSeries)] // Only one value - not a list
        [DataRow("TLIST(H1),\"20001\", \"20002\", \"20011\", \"20012\"", Utils.Validation.ValueType.TimeValSeries)] // Has spaces between values
        [DataRow("TLIST(Q1),\"20001\",\"20002\",\"20003\",\"20004\"", Utils.Validation.ValueType.TimeValSeries)]
        [DataRow("TLIST(M1),\"200001\",\"200002\",\n\"200003\"", Utils.Validation.ValueType.TimeValSeries)] // Has newline between values
        [DataRow("TLIST(W1),\"200050\",\"200051\",\"200052\"", Utils.Validation.ValueType.TimeValSeries)]
        [DataRow("TLIST(A1, \"2000-2003\")", Utils.Validation.ValueType.TimeValRange)]
        [DataRow("TLIST(H1, \"20001-20012\")", Utils.Validation.ValueType.TimeValRange)]
        [DataRow("TLIST(Q1, \"20001-20004\")", Utils.Validation.ValueType.TimeValRange)]
        [DataRow("TLIST(M1, \"200001-200003\")", Utils.Validation.ValueType.TimeValRange)]
        [DataRow("TLIST(M1,\"200901\"-\"202610\")", Utils.Validation.ValueType.TimeValRange)]
        [DataRow("TLIST(H1,\"20001\"-\"20002\")", Utils.Validation.ValueType.TimeValRange)]
        [DataRow("TLIST(Q1,\"20001\"-\"20004\")", Utils.Validation.ValueType.TimeValRange)]
        [DataRow("TLIST(W1,\"200001\"-\"200002\")", Utils.Validation.ValueType.TimeValRange)]
        [DataRow("TLIST ( M1 , \"200901\" - \"202610\" )", Utils.Validation.ValueType.TimeValRange)]
        [DataRow("TLIST(W1,\"202053-202101\")", Utils.Validation.ValueType.TimeValRange)]
        [DataRow("TLIST(W1,\"202153-202201\")", Utils.Validation.ValueType.TimeValRange)]
        [DataRow("TLIST(A1,\"0000-0001\")", Utils.Validation.ValueType.TimeValRange)]
        [DataRow("TLIST(M1,\"200913-202610\")", Utils.Validation.ValueType.TimeValRange)]
        [DataRow("TLIST(M1,\"200900-202610\")", Utils.Validation.ValueType.TimeValRange)]
        [DataRow("TLIST(W1,\"202154-202201\")", Utils.Validation.ValueType.TimeValRange)]
        [DataRow("TLIST(W1,\"202100-202201\")", Utils.Validation.ValueType.TimeValRange)]
        [DataRow("TLIST(H1,\"20203-20211\")", Utils.Validation.ValueType.TimeValRange)]
        [DataRow("TLIST(W1, \"200050-200052\")", Utils.Validation.ValueType.TimeValRange)]
        public void CorrectlyDefinedRangeAndSeriesTimeValuesReturnCorrectValueType(string timeval, Utils.Validation.ValueType type)
        {
            // Arrange
            List<ValidationKeyValuePair> keyValuePairs = [ new("foo", new KeyValuePair<string, string>("foo-key", timeval), 0, [], 0) ];
            List<KeyValuePairValidationFunction> functions = [SyntaxValidationFunctions.InvalidValueFormat];

            // Act
            feedback = ReportKeyValuePairFeedback(keyValuePairs, functions);
            Utils.Validation.ValueType? valueType = getValueTypeFromStringMethod?.Invoke(null, [keyValuePairs[0].KeyValuePair.Value, PxFileConfiguration.Default]) as Utils.Validation.ValueType?;

            // Assert
            Assert.HasCount(0, feedback);
            Assert.AreEqual(type, valueType);
        }

        [TestMethod]
        public void TimeRangeWithConfiguredSymbolsValidatesAndBuilds()
        {
            PxFileConfiguration conf = PxFileConfiguration.Default;
            conf.Symbols.Value.TimeSeriesIntervalStart = '[';
            conf.Symbols.Value.TimeSeriesIntervalEnd = ']';
            conf.Symbols.Value.TimeSeriesLimitsSeparator = '~';
            conf.Symbols.Value.StringDelimeter = '\'';
            string input = "TLIST[M1,'200901'~'200902']";
            Utils.Validation.ValueType? type = getValueTypeFromStringMethod?.Invoke(null, [input, conf]) as Utils.Validation.ValueType?;
            Assert.AreEqual(Utils.Validation.ValueType.TimeValRange, type);
            Assert.AreEqual("200901~200902", Px.Utils.ModelBuilders.ValueParserUtilities.GetTimeValValueRangeString(input, conf));
        }

        [TestMethod]
        [DataRow("T1", "20001", "20002", true)]
        [DataRow("D1", "200001", "200002", false)]
        public void ConfiguredIntervalTokensValidateSeriesAndRanges(string interval, string start, string end, bool halfYear)
        {
            PxFileConfiguration conf = PxFileConfiguration.Default;
            if (halfYear)
            {
                conf.Tokens.Time.HalfYearInterval = interval;
            }
            else
            {
                conf.Tokens.Time.MonthInterval = interval;
            }
            conf.Tokens.Time.TimeIntervalTokens[0] = interval;
            string series = $"TLIST({interval}),\"{start}\",\"{end}\"";
            string range = $"TLIST({interval},\"{start}-{end}\")";

            Utils.Validation.ValueType? seriesType = getValueTypeFromStringMethod?.Invoke(null, [series, conf]) as Utils.Validation.ValueType?;
            Utils.Validation.ValueType? rangeType = getValueTypeFromStringMethod?.Invoke(null, [range, conf]) as Utils.Validation.ValueType?;
            Assert.AreEqual(Utils.Validation.ValueType.TimeValSeries, seriesType);
            Assert.AreEqual(Utils.Validation.ValueType.TimeValRange, rangeType);
        }

        [TestMethod]
        public void TimeRangeWithIntervalRemovedFromTokenListIsRejected()
        {
            PxFileConfiguration conf = PxFileConfiguration.Default;
            conf.Tokens.Time.TimeIntervalTokens[0] = "A2";
            string input = "TLIST(A1,\"2000-2001\")";
            Utils.Validation.ValueType? type = getValueTypeFromStringMethod?.Invoke(null, [input, conf]) as Utils.Validation.ValueType?;
            Assert.IsNull(type);
        }

        [TestMethod]
        [DataRow("TLIST(A1),2000,2001,2003", null)]
        [DataRow("TLIST(T1),\"20001\",\"20002\"", null)]
        [DataRow("TLIST(T1,\"20001-20002\")", null)]
        [DataRow("TLIST(T1,\"20001\"-\"20002\")", null)]
        [DataRow("TLIST(D1),\"20001010\",\"20001011\"", null)]
        [DataRow("TLIST(D1,\"20001010-20001011\")", null)]
        [DataRow("TLIST(D1,\"20001010\"-\"20001011\")", null)]
        [DataRow("\"TLIST(H1)\",\"20001\", \"20002\", \"20011\", \"20012\"", Utils.Validation.ValueType.ListOfStrings)]
        [DataRow("TLIST(T1)=\"20001\",\"20002\",\"20003\"", null)]
        [DataRow("TLIST(Q1):\"20001\",\"20002\",\"20003\",\"20004\"", null)]
        [DataRow("TLIST(M1),\"20001\",\"20002\",\"20003\"", null)]
        [DataRow("TLIST(W1),\"2000-50\",\"2000-51\",\"2000-52\"", null)]
        [DataRow("TLIST(W1),\"202052\",\"202053\"", null)]
        [DataRow("TLIST(D1),\"2000/1010\",\"2000/1011\",\"2000/1012\"", null)]
        [DataRow("TLIST(A1, 2000-2003)", null)]
        [DataRow("TLIST(H1, \"20001,20012\")", null)]
        [DataRow("TLIST(T1, \"20001/20003\"", null)]
        [DataRow("TLIST(Q1, \"2001-2004\")", null)]
        [DataRow("TLIST(M1, \"2000/01-2000/03\")", null)]
        [DataRow("TLIST(W1, \"2000.50-2000.52\")", null)]
        [DataRow("TLIST(D1, \"10/10/2000-10/11/2000\")", null)]
        [DataRow("TLIST(M1,\"200901\"-\"202610\")junk", null)]
        [DataRow("TLIST(M1,\"20\"0901-\"202610\")", null)]
        [DataRow("TLIST(M1,\"200901-202610\"),\"202611\"", null)]
        [DataRow("TLIST(M1,\"\"200901-202610\"\")", null)]
        [DataRow("TLIST(M1,\"200901-\"\"202610\")", null)]
        [DataRow("TLIST(M1,\"2009 01-202610\")", null)]
        [DataRow("TLIST(A2,\"2000-2010\")", null)]
        [DataRow("TLIST(M1,\"20090X-202610\")", null)]
        [DataRow("TLIST(M1,\"20090-202610\")", null)]
        [DataRow("TLIST(H1,\"2000H1\"-\"2000H2\")", null)]
        [DataRow("TLIST(Q1,\"2000Q1\"-\"2000Q2\")", null)]
        [DataRow("TLIST(M1,\"2000M01\"-\"2000M02\")", null)]
        [DataRow("TLIST(W1,\"2000W01\"-\"2000W02\")", null)]
        [DataRow("TLIST(M1),\"2000M01\",\"2000M02\"", null)]
        public void IncorrectlyDefinedRangeAndSeriesTimeValuesReturnWithErrors(string timeval, Utils.Validation.ValueType? type)
        {
            // Arrange
            List<ValidationKeyValuePair> keyValuePairs = [new("foo", new KeyValuePair<string, string>("foo-key", timeval), 0, [], 0)];
            List<KeyValuePairValidationFunction> functions = [SyntaxValidationFunctions.InvalidValueFormat];

            // Act
            feedback = ReportKeyValuePairFeedback(keyValuePairs, functions);
            Utils.Validation.ValueType? valueType = getValueTypeFromStringMethod?.Invoke(null, [keyValuePairs.First().KeyValuePair.Value, PxFileConfiguration.Default]) as Utils.Validation.ValueType?;

            // Assert
            if (type is null)
            {
                Assert.HasCount(1, feedback);
                Assert.AreEqual(ValidationFeedbackRule.InvalidValueFormat, feedback.First().Key.Rule);
            }
            Assert.AreEqual(type, valueType);
        }

        [TestMethod]
        public void ValidatePxFileSyntaxCalledWithTimevalsSRetunrsWithValidResult()
        {
            // Arrange
            byte[] data = Encoding.UTF8.GetBytes(SyntaxValidationFixtures.UTF8_N_WITH_TIMEVALS);
            using Stream stream = new MemoryStream(data);
            PxFileMetadataReader reader = new();
            Encoding? encoding = reader.GetEncoding(stream);
            stream.Seek(0, SeekOrigin.Begin);
            SyntaxValidator validator = new();

            // Assert
            Assert.IsNotNull(encoding, "Encoding should not be null");

            // Act
            SyntaxValidationResult result = validator.Validate(stream, "foo", encoding);
            stream.Close();
            Assert.HasCount(0, result.FeedbackItems);
        }

        [TestMethod]
        public void ValidatePxFileSyntaxCalledWithBadTimevalsReturnsErrors()
        {
            // Arrange
            byte[] data = Encoding.UTF8.GetBytes(SyntaxValidationFixtures.UTF8_N_WITH_BAD_TIMEVALS);
            using Stream stream = new MemoryStream(data);
            PxFileMetadataReader reader = new();
            Encoding? encoding = reader.GetEncoding(stream);
            stream.Seek(0, SeekOrigin.Begin);
            SyntaxValidator validator = new();

            // Assert
            Assert.IsNotNull(encoding, "Encoding should not be null");

            // Act
            SyntaxValidationResult result = validator.Validate(stream, "foo", encoding);
            stream.Close();
            Assert.HasCount(1, result.FeedbackItems);
            Assert.AreEqual(9, result.FeedbackItems.First().Value[0].Line);
            Assert.AreEqual(16, result.FeedbackItems.First().Value[0].Character);
            Assert.AreEqual(ValidationFeedbackRule.InvalidValueFormat, result.FeedbackItems.First().Key.Rule);
            Assert.AreEqual(10, result.FeedbackItems.First().Value[1].Line);
            Assert.AreEqual(16, result.FeedbackItems.First().Value[1].Character);
            Assert.AreEqual(ValidationFeedbackRule.InvalidValueFormat, result.FeedbackItems.First().Key.Rule);
        }

        [TestMethod]
        public void TestWithCustomSyntaxValidationFunctions()
        {
            // Arrange
            byte[] data = Encoding.UTF8.GetBytes(SyntaxValidationFixtures.MINIMAL_UTF8_N);
            using Stream stream = new MemoryStream(data);
            PxFileMetadataReader reader = new();
            Encoding? encoding = reader.GetEncoding(stream);
            stream.Seek(0, SeekOrigin.Begin);

            // Act
            SyntaxValidator validator = new(customValidationFunctions: new MockCustomSyntaxValidationFunctions());
            SyntaxValidationResult result = validator.Validate(stream, "foo", encoding);
            stream.Close();

            // Assert
            Assert.HasCount(0, result.FeedbackItems);
        }

        [TestMethod]
        public async Task TestWithCustomSyntaxValidationFunctionsAsync()
        {
            // Arrange
            byte[] data = Encoding.UTF8.GetBytes(SyntaxValidationFixtures.MINIMAL_UTF8_N);
            using Stream stream = new MemoryStream(data);
            PxFileMetadataReader reader = new();
            Encoding? encoding = await reader.GetEncodingAsync(stream);
            stream.Seek(0, SeekOrigin.Begin);

            // Act
            SyntaxValidator validator = new(customValidationFunctions: new MockCustomSyntaxValidationFunctions());
            SyntaxValidationResult result = await validator.ValidateAsync(stream, "foo", encoding);
            stream.Close();

            // Assert
            Assert.HasCount(0, result.FeedbackItems);
        }
    }
}
