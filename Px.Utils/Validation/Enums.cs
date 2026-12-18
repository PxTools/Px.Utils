namespace Px.Utils.Validation
{
    /// <summary>
    /// Defines the levels of validation feedback. These levels can be used to categorize feedback items by severity.
    /// </summary>
    public enum ValidationFeedbackLevel
    {
        /// <summary>A validation issue that does not invalidate the file.</summary>
        Warning = 0,
        /// <summary>A validation issue that makes the file invalid.</summary>
        Error = 1
    }

    /// <summary>
    /// Defines the types of values found in Px files that can be validated.
    /// </summary>
    public enum ValueType
    {
        /// <summary>A single string value.</summary>
        StringValue,
        /// <summary>A list of string values.</summary>
        ListOfStrings,
        /// <summary>A numeric value.</summary>
        Number,
        /// <summary>A Boolean value.</summary>
        Boolean,
        /// <summary>A date and time value.</summary>
        DateTime,
        /// <summary>A range of time values.</summary>
        TimeValRange,
        /// <summary>A series of time values.</summary>
        TimeValSeries
    }

    /// <summary>
    /// Defines the types of validation feedback rules. Can be used to categorize feedback by rule type or for translations.
    /// </summary>
    public enum ValidationFeedbackRule
    {
        /// <summary>Multiple entries appear on one line.</summary>
        MultipleEntriesOnOneLine = 0,
        /// <summary>The file encoding could not be determined.</summary>
        NoEncoding = 1,
        /// <summary>A key contains multiple language parameter sections.</summary>
        MoreThanOneLanguageParameterSection = 2,
        /// <summary>A key contains multiple specifier parameter sections.</summary>
        MoreThanOneSpecifierParameterSection = 3,
        /// <summary>A metadata key appears in an invalid order.</summary>
        KeyHasWrongOrder = 4,
        /// <summary>A required keyword is missing.</summary>
        MissingKeyword = 5,
        /// <summary>A key contains more specifiers than allowed.</summary>
        TooManySpecifiers = 6,
        /// <summary>A required specifier delimiter is missing.</summary>
        SpecifierDelimiterMissing = 7,
        /// <summary>A specifier part is not enclosed by its delimiters.</summary>
        SpecifierPartNotEnclosed = 8,
        /// <summary>A metadata value has an invalid format.</summary>
        InvalidValueFormat = 9,
        /// <summary>A metadata value contains excess whitespace.</summary>
        ExcessWhitespaceInValue = 10,
        /// <summary>A metadata key contains excess whitespace.</summary>
        KeyContainsExcessWhiteSpace = 11,
        /// <summary>A metadata value contains excess newlines.</summary>
        ExcessNewLinesInValue = 12,
        /// <summary>A keyword contains illegal characters.</summary>
        IllegalCharactersInKeyword = 13,
        /// <summary>A keyword does not start with a letter.</summary>
        KeywordDoesntStartWithALetter = 14,
        /// <summary>A validation regular expression exceeded its time limit.</summary>
        RegexTimeout = 15,
        /// <summary>A language parameter contains illegal characters.</summary>
        IllegalCharactersInLanguageSection = 17,
        /// <summary>A specifier parameter contains illegal characters.</summary>
        IllegalCharactersInSpecifierSection = 18,
        /// <summary>An entry has no value.</summary>
        EntryWithoutValue = 19,
        /// <summary>A language identifier does not follow a supported format.</summary>
        IncompliantLanguage = 20,
        /// <summary>A keyword contains an underscore.</summary>
        KeywordContainsUnderscore = 21,
        /// <summary>A keyword is not uppercase.</summary>
        KeywordIsNotInUpperCase = 22,
        /// <summary>A keyword exceeds the recommended length.</summary>
        KeywordExcessivelyLong = 23,
        /// <summary>A specifier part contains illegal characters.</summary>
        IllegalCharactersInSpecifierPart = 24,
        /// <summary>An entry contains more than one value.</summary>
        EntryWithMultipleValues = 25,
        /// <summary>The default language definition is missing.</summary>
        MissingDefaultLanguage = 26,
        /// <summary>A required metadata key is missing.</summary>
        RequiredKeyMissing = 27,
        /// <summary>A recommended metadata key is missing.</summary>
        RecommendedKeyMissing = 28,
        /// <summary>A required language definition is missing.</summary>
        RequiredLanguageDefinitionMissing = 29,
        /// <summary>A recommended language definition is missing.</summary>
        RecommendedLanguageDefinitionMissing = 30,
        /// <summary>An undefined language was found.</summary>
        UndefinedLanguageFound = 31,
        /// <summary>An illegal language definition was found.</summary>
        IllegalLanguageDefinitionFound = 32,
        /// <summary>A language definition uses a non-recommended form.</summary>
        UnrecommendedLanguageDefinitionFound = 33,
        /// <summary>A required specifier definition is missing.</summary>
        RequiredSpecifierDefinitionMissing = 34,
        /// <summary>A recommended specifier definition is missing.</summary>
        RecommendedSpecifierDefinitionMissing = 35,
        /// <summary>An illegal specifier definition was found.</summary>
        IllegalSpecifierDefinitionFound = 36,
        /// <summary>A specifier definition uses a non-recommended form.</summary>
        UnrecommendedSpecifierDefinitionFound = 37,
        /// <summary>A metadata value is invalid.</summary>
        InvalidValueFound = 38,
        /// <summary>A value is not uppercase.</summary>
        ValueIsNotInUpperCase = 39,
        /// <summary>A value does not match its expected type.</summary>
        UnmatchingValueType = 40,
        /// <summary>A value list does not contain the expected number of items.</summary>
        UnmatchingValueAmount = 41,
        /// <summary>A key that must be unique occurs more than once.</summary>
        MultipleInstancesOfUniqueKey = 42,
        /// <summary>The STUB and HEADING definitions are missing.</summary>
        MissingStubAndHeading = 43,
        /// <summary>Variable value definitions are missing.</summary>
        VariableValuesMissing = 44,
        /// <summary>The data section has an invalid token structure.</summary>
        DataValidationFeedbackInvalidStructure = 45,
        /// <summary>The data section has an unexpected number of rows.</summary>
        DataValidationFeedbackInvalidRowCount = 46,
        /// <summary>A data row has an unexpected number of values.</summary>
        DataValidationFeedbackInvalidRowLength = 47,
        /// <summary>Data values use inconsistent separators.</summary>
        DataValidationFeedbackInconsistentSeparator = 48,
        /// <summary>A string data value is invalid.</summary>
        DataValidationFeedbackInvalidString = 49,
        /// <summary>A numeric data value is invalid.</summary>
        DataValidationFeedbackInvalidNumber = 50,
        /// <summary>The data section contains an invalid character.</summary>
        DataValidationFeedbackInvalidChar = 51,
        /// <summary>The file language differs from the database language.</summary>
        FileLanguageDiffersFromDatabase = 52,
        /// <summary>The file encoding differs from the database encoding.</summary>
        FileEncodingDiffersFromDatabase = 53,
        /// <summary>An expected alias file is missing.</summary>
        AliasFileMissing = 54,
        /// <summary>Multiple files have the same name.</summary>
        DuplicateFileNames = 55,
        /// <summary>The beginning of the data section was not found.</summary>
        StartOfDataSectionNotFound = 56,
        /// <summary>A metadata entry occurs more than once.</summary>
        DuplicateEntry = 57,
        /// <summary>A dimension occurs more than once.</summary>
        DuplicateDimension = 58,
        /// <summary>An alias file could not be read.</summary>
        UnreadableAliasFile = 60,
        /// <summary>No alias files were found.</summary>
        NoAliasFilesFound = 61,
        /// <summary>No PX files were found.</summary>
        NoPxFilesFound = 62,
        /// <summary>STUB dimension definitions are missing.</summary>
        MissingStubDimensions = 64,
        /// <summary>HEADING dimension definitions are missing.</summary>
        MissingHeadingDimensions = 65,
        /// <summary>
        /// A time dimension CODES value, or a default-language VALUES value when a short TIMEVAL range
        /// has no CODES, has an unexpected format or invalid period for the specified interval.
        /// </summary>
        UnexpectedTimeValueCodeFormat = 66,
    }
}
