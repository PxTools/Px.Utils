using Px.Utils.Models.Metadata.Enums;

namespace Px.Utils.PxFile
{
    /// <summary>
    /// Configures the symbols, tokens, and metadata rules used to parse PX files.
    /// </summary>
    public class PxFileConfiguration
    {
        /// <summary>
        /// Defines the punctuation symbols used by PX file syntax.
        /// </summary>
        public class SymbolDefinitions
        {
            /// <summary>
            /// Defines symbols used in metadata keys and key parameters.
            /// </summary>
            public class KeySymbols
            {
                private const char LIST_SEPARATOR_DEFAULT = ',';
                private const char LANG_PARAM_START_DEFAULT = '[';
                private const char LANG_PARAM_END_DEFAULT = ']';
                private const char SPECIFIER_PARAM_START_DEFAULT = '(';
                private const char SPECIFIER_PARAM_END_DEFAULT = ')';
                private const char STRING_DELIMETER_DEFAULT = '"';

                /// <summary>Gets or sets the separator between key list values.</summary>
                public char ListSeparator { get; set; } = LIST_SEPARATOR_DEFAULT;
                /// <summary>Gets or sets the opening character for a language parameter.</summary>
                public char LangParamStart { get; set; } = LANG_PARAM_START_DEFAULT;
                /// <summary>Gets or sets the closing character for a language parameter.</summary>
                public char LangParamEnd { get; set; } = LANG_PARAM_END_DEFAULT;
                /// <summary>Gets or sets the opening character for a specifier parameter.</summary>
                public char SpecifierParamStart { get; set; } = SPECIFIER_PARAM_START_DEFAULT;
                /// <summary>Gets or sets the closing character for a specifier parameter.</summary>
                public char SpecifierParamEnd { get; set; } = SPECIFIER_PARAM_END_DEFAULT;
                /// <summary>Gets or sets the character used to delimit key strings.</summary>
                public char StringDelimeter { get; set; } = STRING_DELIMETER_DEFAULT;

                private KeySymbols() { }

                /// <summary>Gets the default key-symbol configuration.</summary>
                public static KeySymbols DefaultKeySymbols => new();
            }

            /// <summary>
            /// Defines symbols used in PX metadata values.
            /// </summary>
            public class ValueSymbols
            {
                private const char STRING_DELIMETER_DEFAULT = '"';
                private const char LIST_SEPARATOR_DEFAULT = ',';
                private const char TIME_SERIES_INTERVAL_START_DEFAULT = '(';
                private const char TIME_SERIES_INTERVAL_END_DEFAULT = ')';
                private const char TIME_SERIES_LIMITS_SEPARATOR_DEFAULT = '-';
                private const string DATETIME_FORMAT_DEFAULT = "yyyyMMdd HH:mm";

                /// <summary>Gets or sets the character used to delimit value strings.</summary>
                public char StringDelimeter { get; set; } = STRING_DELIMETER_DEFAULT;
                /// <summary>Gets or sets the separator between values in a list.</summary>
                public char ListSeparator { get; set; } = LIST_SEPARATOR_DEFAULT;
                /// <summary>Gets or sets the opening character for a time-series interval.</summary>
                public char TimeSeriesIntervalStart { get; set; } = TIME_SERIES_INTERVAL_START_DEFAULT;
                /// <summary>Gets or sets the closing character for a time-series interval.</summary>
                public char TimeSeriesIntervalEnd { get; set; } = TIME_SERIES_INTERVAL_END_DEFAULT;
                /// <summary>Gets or sets the separator between time-series limits.</summary>
                public char TimeSeriesLimitsSeparator { get; set; } = TIME_SERIES_LIMITS_SEPARATOR_DEFAULT;
                /// <summary>Gets or sets the format used to parse date and time values.</summary>
                public string DateTimeFormat { get; set; } = DATETIME_FORMAT_DEFAULT;

                private ValueSymbols() { }

                /// <summary>Gets the default value-symbol configuration.</summary>
                public static ValueSymbols DefaultValueSymbols => new();
            }

            private const char KEYWORD_SEPARATOR_DEFAULT = '=';
            private const char ENTRY_SEPARATOR_DEFAULT = ';';
            private const char LINE_BREAK_DEFAULT = '\n';
            private const char END_OF_STREAM_DEFAULT = '\0';

            /// <summary>Gets or sets the separator between a keyword and its value.</summary>
            public char KeywordSeparator { get; set; } = KEYWORD_SEPARATOR_DEFAULT;
            /// <summary>Gets or sets the character that terminates a metadata entry.</summary>
            public char EntrySeparator { get; set; } = ENTRY_SEPARATOR_DEFAULT;
            /// <summary>Gets or sets the line-break character used by the file syntax.</summary>
            public char Linebreak { get; set; } = LINE_BREAK_DEFAULT;
            /// <summary>Gets or sets the marker used to represent end of stream.</summary>
            public char EndOfStream { get; set; } = END_OF_STREAM_DEFAULT;

            /// <summary>Gets or sets the symbols used in keys.</summary>
            public KeySymbols Key { get; set; }
            /// <summary>Gets or sets the symbols used in values.</summary>
            public ValueSymbols Value { get; set; }

            private SymbolDefinitions()
            {
                Key = KeySymbols.DefaultKeySymbols;
                Value = ValueSymbols.DefaultValueSymbols;
            }

            /// <summary>Gets the default syntax-symbol configuration.</summary>
            public static SymbolDefinitions DefaultSymbols => new();
        }

        /// <summary>
        /// Defines the keyword and value tokens recognized in PX files.
        /// </summary>
        public class TokenDefinitions
        {
            /// <summary>
            /// Defines tokens used to describe time values and intervals.
            /// </summary>
            public class TimeValue
            {
                private const string TIME_INTERVAL_INDICATOR = "TLIST";
                private const string YEAR_INTERVAL = "A1";
                private const string HALF_YEAR_INTERVAL = "H1";
                private const string QUARTER_YEAR_INTERVAL = "Q1";
                private const string MONTH_INTERVAL = "M1";
                private const string WEEK_INTERVAL = "W1";
                private const string TRIMESTER_INTERVAL = "T1";
                private const string DAY_INTERVAL = "D1";

                private const string DATETIME_FORMAT_STRING = "yyyyMMdd HH:mm";

                /// <summary>Gets or sets the token that introduces a time interval.</summary>
                public string TimeIntervalIndicator { get; set; } = TIME_INTERVAL_INDICATOR;
                /// <summary>Gets or sets the token for a yearly interval.</summary>
                public string YearInterval { get; set; } = YEAR_INTERVAL;
                /// <summary>Gets or sets the token for a half-year interval.</summary>
                public string HalfYearInterval { get; set; } = HALF_YEAR_INTERVAL;
                /// <summary>Gets or sets the token for a quarterly interval.</summary>
                public string QuarterYearInterval { get; set; } = QUARTER_YEAR_INTERVAL;
                /// <summary>Gets or sets the token for a monthly interval.</summary>
                public string MonthInterval { get; set; } = MONTH_INTERVAL;
                /// <summary>Gets or sets the token for a weekly interval.</summary>
                public string WeekInterval { get; set; } = WEEK_INTERVAL;
                /// <summary>Gets or sets the date and time format token.</summary>
                public string DateTimeFormatString { get; set; } = DATETIME_FORMAT_STRING;
                /// <summary>Gets the supported time interval tokens.</summary>
                public string[] TimeIntervalTokens { get; } = [
                    YEAR_INTERVAL, 
                    HALF_YEAR_INTERVAL, 
                    QUARTER_YEAR_INTERVAL, 
                    MONTH_INTERVAL, WEEK_INTERVAL];

                private TimeValue() { }

                /// <summary>Gets the default time-value token configuration.</summary>
                public static TimeValue DefaultTimeValue => new();
            }

            /// <summary>
            /// Defines accepted tokens for parsing and validating dimension types using an expandable dictionary string to <see cref="DimensionType"/>.
            /// </summary>
            public class VariableTypeTokens
            {
                /// <summary>
                /// Gets or sets the expandable dictionary mapping string tokens to dimension types.
                /// </summary>
                public Dictionary<string, DimensionType> Mappings { get; set; } = new(StringComparer.OrdinalIgnoreCase)
                {
                    { "Time", DimensionType.Time },
                    { "Contents", DimensionType.Content },
                    { "Geographical", DimensionType.Geographical },
                    { "Ordinal", DimensionType.Ordinal },
                    { "Nominal", DimensionType.Nominal },
                    { "Other", DimensionType.Other },
                };

                private VariableTypeTokens() { }

                /// <summary>
                /// Gets the default variable type tokens configuration.
                /// </summary>
                public static VariableTypeTokens DefaultVariableTypeTokens => new();
            }

            /// <summary>
            /// Defines the metadata keywords recognized by the PX parser.
            /// </summary>
            public class KeyWordTokens
            {
                private const string DATA = "DATA";
                private const string CODEPAGE = "CODEPAGE";
                private const string DEFAULT_LANGUAGE = "LANGUAGE";
                private const string AVAILABLE_LANGUAGES = "LANGUAGES";
                private const string CONTENT_VARIABLE_IDENTIFIER = "CONTVARIABLE";
                private const string VARIABLE_CODE = "VARIABLECODE";
                private const string VARIABLE_VALUE_CODES = "CODES";
                private const string VARIABLE_VALUES = "VALUES";
                private const string UNITS = "UNITS";
                private const string LAST_UPDATED = "LAST-UPDATED";
                private const string PRECISION = "PRECISION";
                private const string DECIMALS = "DECIMALS";
                private const string SHOWDECIMALS = "SHOWDECIMALS";
                private const string DIMENSION_DEFAULT_VALUE = "ELIMINATION";
                private const string TIME_VAL = "TIMEVAL";
                private const string MAP = "MAP";
                private const string DIMENSION_TYPE = "VARIABLE-TYPE";
                private const string STUB_DIMENSIONS = "STUB";
                private const string HEADING_DIMENSIONS = "HEADING";
                private const string CHARSET = "CHARSET";
                private const string TABLEID = "TABLEID";
                private const string DESCRIPTION = "DESCRIPTION";
                private const string CONTACT = "CONTACT";
                private const string VALUE_NOTE = "VALUENOTE";

                /// <summary>Gets or sets the DATA section keyword.</summary>
                public string Data { get; set; } = DATA;
                /// <summary>Gets or sets the code-page keyword.</summary>
                public string CodePage { get; set; } = CODEPAGE;
                /// <summary>Gets or sets the default-language keyword.</summary>
                public string DefaultLanguage { get; set; } = DEFAULT_LANGUAGE;
                /// <summary>Gets or sets the available-languages keyword.</summary>
                public string AvailableLanguages { get; set; } = AVAILABLE_LANGUAGES;
                /// <summary>Gets or sets the content-variable identifier keyword.</summary>
                public string ContentVariableIdentifier { get; set; } = CONTENT_VARIABLE_IDENTIFIER;
                /// <summary>Gets or sets the dimension-code keyword.</summary>
                public string DimensionCode { get; set; } = VARIABLE_CODE;
                /// <summary>Gets or sets the variable value-codes keyword.</summary>
                public string VariableValueCodes { get; set; } = VARIABLE_VALUE_CODES;
                /// <summary>Gets or sets the variable values keyword.</summary>
                public string VariableValues { get; set; } = VARIABLE_VALUES;
                /// <summary>Gets or sets the units keyword.</summary>
                public string Units { get; set; } = UNITS;
                /// <summary>Gets or sets the last-updated keyword.</summary>
                public string LastUpdated { get; set; } = LAST_UPDATED;
                /// <summary>Gets or sets the precision keyword.</summary>
                public string Precision { get; set; } = PRECISION;
                /// <summary>Gets or sets the decimals keyword.</summary>
                public string Decimals { get; set; } = DECIMALS;
                /// <summary>Gets or sets the show-decimals keyword.</summary>
                public string ShowDecimals { get; set; } = SHOWDECIMALS;
                /// <summary>Gets or sets the dimension default-value keyword.</summary>
                public string DimensionDefaultValue { get; set; } = DIMENSION_DEFAULT_VALUE;
                /// <summary>Gets or sets the time-value keyword.</summary>
                public string TimeVal { get; set; } = TIME_VAL;
                /// <summary>Gets or sets the map keyword.</summary>
                public string Map { get; set; } = MAP;
                /// <summary>Gets or sets the dimension-type keyword.</summary>
                public string DimensionType { get; set; } = DIMENSION_TYPE;
                /// <summary>Gets or sets the stub-dimensions keyword.</summary>
                public string StubDimensions { get; set; } = STUB_DIMENSIONS;
                /// <summary>Gets or sets the heading-dimensions keyword.</summary>
                public string HeadingDimensions { get; set; } = HEADING_DIMENSIONS;
                /// <summary>Gets or sets the character-set keyword.</summary>
                public string Charset { get; set; } = CHARSET;
                /// <summary>Gets or sets the table identifier keyword.</summary>
                public string TableId { get; set; } = TABLEID;
                /// <summary>Gets or sets the description keyword.</summary>
                public string Description { get; set; } = DESCRIPTION;
                /// <summary>Gets or sets the contact keyword.</summary>
                public string Contact { get; set; } = CONTACT;
                /// <summary>Gets or sets the value-note keyword.</summary>
                public string ValueNote { get; set; } = VALUE_NOTE;

                private KeyWordTokens() { }

                /// <summary>Gets the default keyword configuration.</summary>
                public static KeyWordTokens DefaultKeyWordTokens => new();
            }

            /// <summary>
            /// Defines tokens for Boolean values.
            /// </summary>
            public class BooleanTokens
            {
                private const string YES = "YES";
                private const string NO = "NO";

                /// <summary>Gets or sets the token representing <see langword="true"/>.</summary>
                public string Yes { get; set; } = YES;
                /// <summary>Gets or sets the token representing <see langword="false"/>.</summary>
                public string No { get; set; } = NO;

                /// <summary>Gets the default Boolean-token configuration.</summary>
                public static BooleanTokens DefaultBooleanTokens => new();
            }
            
            /// <summary>
            /// Defines tokens for missing and special data values.
            /// </summary>
            public class DataValueTokens
            {
                private const string DATA_IS_MISSING = "\".\"";
                private const string DATA_CATEGORY_NOT_APPLICABLE = "\"..\"";
                private const string DATA_IS_CONFIDENTIAL = "\"...\"";
                private const string DATA_IS_NOT_AVAILABLE = "\"....\"";
                private const string DATA_HAS_NOT_BEEN_ASKED = "\".....\"";
                private const string MISSING6 = "\"......\"";
                private const string DATA_IS_NONE = "\"-\"";
                
                /// <summary>Gets the token representing a missing value.</summary>
                public string DataIsMissing { get; } = DATA_IS_MISSING;
                /// <summary>Gets the token representing a category that does not apply.</summary>
                public string DataCategoryNotApplicable { get; } = DATA_CATEGORY_NOT_APPLICABLE;
                /// <summary>Gets the token representing a confidential value.</summary>
                public string DataIsConfidential { get; } = DATA_IS_CONFIDENTIAL;
                /// <summary>Gets the token representing unavailable data.</summary>
                public string DataIsNotAvailable { get; } = DATA_IS_NOT_AVAILABLE;
                /// <summary>Gets the token representing data that was not requested.</summary>
                public string DataHasNotBeenAsked { get; } = DATA_HAS_NOT_BEEN_ASKED;
                /// <summary>Gets the sixth missing-value token.</summary>
                public string Missing6 { get; } = MISSING6;
                /// <summary>Gets the token representing a nil value.</summary>
                public string DataIsNone { get; } = DATA_IS_NONE;

                /// <summary>Gets the default data-value token configuration.</summary>
                public static DataValueTokens DefaultDataValueTokens=> new();
            }

            /// <summary>
            /// Defines tokens used in database alias files.
            /// </summary>
            public class DatabaseTokens
            {
                private const string INDEX = "_INDEX";
                private const char LANGUAGE_SEPARATOR = '_';

                /// <summary>Gets the database index token.</summary>
                public string Index { get; } = INDEX;
                /// <summary>Gets the character separating a database name from its language code.</summary>
                public char LanguageSeparator { get; } = LANGUAGE_SEPARATOR;

                /// <summary>Gets the default database-token configuration.</summary>
                public static DatabaseTokens DefaultDatabaseTokens => new();
            }

            /// <summary>Gets or sets the time-value tokens.</summary>
            public TimeValue Time { get; set; }

            /// <summary>Gets or sets the metadata keyword tokens.</summary>
            public KeyWordTokens KeyWords { get; set; }

            /// <summary>Gets or sets the tokens that map variable types to dimension types.</summary>
            public VariableTypeTokens VariableTypes { get; set; }
            /// <summary>Gets or sets the Boolean tokens.</summary>
            public BooleanTokens Booleans { get; set; }
            
            /// <summary>Gets the tokens for missing and special data values.</summary>
            public DataValueTokens DataValues { get; set; }
            /// <summary>Gets the database alias-file tokens.</summary>
            public DatabaseTokens Database { get; set; }

            private TokenDefinitions()
            {
                Time = TimeValue.DefaultTimeValue;
                KeyWords = KeyWordTokens.DefaultKeyWordTokens;
                VariableTypes = VariableTypeTokens.DefaultVariableTypeTokens;
                Booleans = BooleanTokens.DefaultBooleanTokens;
                DataValues = DataValueTokens.DefaultDataValueTokens;
                Database = DatabaseTokens.DefaultDatabaseTokens;
            }

            /// <summary>Gets the default token configuration.</summary>
            public static TokenDefinitions DefaultTokens => new();
        }

        /// <summary>
        /// Defines the metadata value types assigned to content entries.
        /// </summary>
        public class ContentConfiguration
        {
            /// <summary>
            /// Defines how content-entry keywords map to metadata property types.
            /// </summary>
            public class EntryValueTypes
            {
                private const MetaPropertyType STUB = MetaPropertyType.MultilanguageTextArray;
                private const MetaPropertyType HEADING = MetaPropertyType.MultilanguageTextArray;

                /// <summary>Gets or sets the property type used for STUB entries.</summary>
                public MetaPropertyType Stub { get; set; } = STUB;
                /// <summary>Gets or sets the property type used for HEADING entries.</summary>
                public MetaPropertyType Heading { get; set; } = HEADING;

                /// <summary>Gets the default entry-value-type configuration.</summary>
                public static EntryValueTypes DefaultEntryValueTypes => new();

                /// <summary>Gets or sets additional keyword-to-property-type mappings.</summary>
                public Dictionary<string, MetaPropertyType> PropertyTypeDefinitions { get; set; } = [];

                /// <summary>
                /// Builds the property-type lookup using the supplied configuration.
                /// </summary>
                /// <param name="conf">The PX file configuration containing the token and type mappings.</param>
                /// <returns>A dictionary mapping content-entry keywords to property types.</returns>
                public static Dictionary<string, MetaPropertyType> GetTypeDictionary(PxFileConfiguration conf)
                {
                    Dictionary<string, MetaPropertyType> typeDictionary = new()
                    {
                        { conf.Tokens.KeyWords.StubDimensions, conf.Content.EntryTypes.Stub },
                        { conf.Tokens.KeyWords.HeadingDimensions, conf.Content.EntryTypes.Heading }
                    };

                    foreach (KeyValuePair<string, MetaPropertyType> entry in conf.Content.EntryTypes.PropertyTypeDefinitions)
                    {
                        typeDictionary[entry.Key] = entry.Value;
                    }

                    foreach (string keyword in conf.DateTimeKeywords)
                    {
                        typeDictionary[keyword] = MetaPropertyType.DateTime;
                    }

                    return typeDictionary;
                }
            }

            /// <summary>Gets or sets the configured content-entry value types.</summary>
            public EntryValueTypes EntryTypes { get; set; }

            private ContentConfiguration()
            {
                EntryTypes = EntryValueTypes.DefaultEntryValueTypes;
            }

            /// <summary>Gets the default content configuration.</summary>
            public static ContentConfiguration DefaultValues => new();
        }

        /// <summary>Gets or sets the PX syntax symbols.</summary>
        public SymbolDefinitions Symbols { get; set; }
        /// <summary>Gets or sets the PX token definitions.</summary>
        public TokenDefinitions Tokens { get; set; }
        /// <summary>Gets or sets the content metadata configuration.</summary>
        public ContentConfiguration Content { get; set; }

        /// <summary>
        /// Gets or sets keywords whose metadata values are parsed as dates and times using
        /// <see cref="SymbolDefinitions.ValueSymbols.DateTimeFormat"/>. Empty by default.
        /// </summary>
        public string[] DateTimeKeywords { get; set; } = [];

        private PxFileConfiguration()
        {
            Symbols = SymbolDefinitions.DefaultSymbols;
            Tokens = TokenDefinitions.DefaultTokens;
            Content = ContentConfiguration.DefaultValues;
        }

        /// <summary>Gets a new configuration populated with the default PX symbols and tokens.</summary>
        public static PxFileConfiguration Default => new();
    }
}
