using Px.Utils.Models.Metadata.Enums;
using Px.Utils.Models.Metadata.ExtensionMethods;
using Px.Utils.PxFile;
using System.Globalization;

namespace Px.Utils.ModelBuilders
{
    /// <summary>
    /// Class containing utility methods for parsing various types of values from Px-style metadata value string.
    /// </summary>
    public static class ValueParserUtilities
    {
        /// <summary>
        /// Parses a string into a <see cref="TimeDimensionInterval"/> enumeration value.
        /// This method extracts the time interval part from the input string and maps it to a <see cref="TimeDimensionInterval"/> enumeration value.
        /// It throws an exception if the input string is not in the correct format or does not represent a valid time interval.
        /// </summary>
        /// <param name="input">The string to parse into a <see cref="TimeDimensionInterval"/> enumeration value.</param>
        /// <param name="conf">An optional <see cref="PxFileConfiguration"/> object. If not provided, the default configuration is used.</param>
        /// <returns>A <see cref="TimeDimensionInterval"/> enumeration value parsed from the input string.</returns>
        public static TimeDimensionInterval ParseTimeIntervalFromTimeVal(string input, PxFileConfiguration? conf = null)
        {
            conf ??= PxFileConfiguration.Default;
            int tlistTokenEndIndex = input.IndexOf(conf.Symbols.Value.TimeSeriesIntervalEnd, StringComparison.InvariantCulture); 
            if(tlistTokenEndIndex < 0) throw new ArgumentException($"Invalid time value string {input}");
            string timevalString = input[..(tlistTokenEndIndex + 1)];
            int intervalStart = timevalString.IndexOf(conf.Symbols.Value.TimeSeriesIntervalStart);
            char inputEnd = conf.Symbols.Value.TimeSeriesIntervalEnd;
            if(intervalStart >= 0 && timevalString[..intervalStart].Trim() == conf.Tokens.Time.TimeIntervalIndicator && timevalString.EndsWith(inputEnd))
            {
                int endIndex = timevalString.IndexOfAny([conf.Symbols.Value.TimeSeriesIntervalEnd, conf.Symbols.Value.ListSeparator]);
                Dictionary<string, TimeDimensionInterval> map = new()
                {
                    {conf.Tokens.Time.YearInterval, TimeDimensionInterval.Year},
                    {conf.Tokens.Time.HalfYearInterval, TimeDimensionInterval.HalfYear},
                    {conf.Tokens.Time.QuarterYearInterval, TimeDimensionInterval.Quarter},
                    {conf.Tokens.Time.MonthInterval, TimeDimensionInterval.Month},
                    {conf.Tokens.Time.WeekInterval, TimeDimensionInterval.Week}
                };

                if(map.TryGetValue(timevalString[(intervalStart + 1)..endIndex].Trim(), out TimeDimensionInterval interval)) return interval;
                else return TimeDimensionInterval.Other;
            }
            else
            {
                throw new ArgumentException($"Invalid time interval string {input}");
            }
        }

        /// <summary>
        /// Removes the interval entry from the beginning of a time value string.
        /// and returns the rest split into a list of strings.
        /// </summary>
        /// <param name="input">The complete timeval value in one language.</param>
        /// <param name="conf">Configuration used for parsing the value strings and the interval part.</param>
        /// <returns>
        /// List of value strings excluding the interval part.
        /// If the input string is in the range format, empty list is returned.
        /// </returns>
        public static List<string> GetTimeValValueList(string input, PxFileConfiguration? conf = null)
        {
            conf ??= PxFileConfiguration.Default;
            int endOftoken = input.IndexOf(conf.Symbols.Value.TimeSeriesIntervalEnd);
            int firstStringDelimeter = input.IndexOf(conf.Symbols.Value.StringDelimeter, endOftoken);
            if (firstStringDelimeter >= 0)
            {
                return input[firstStringDelimeter..]
                    .SplitToListOfStrings(conf.Symbols.Value.ListSeparator, conf.Symbols.Value.StringDelimeter);
            }
            else return [];
        }

        /// <summary>
        /// Extracts the normalized range from a previously validated TIMEVAL value.
        /// </summary>
        /// <param name="input">The complete, validated TIMEVAL range in one language.</param>
        /// <param name="conf">Configuration used for parsing the range delimiters.</param>
        /// <returns>The range endpoints joined by the configured range separator.</returns>
        /// <exception cref="ArgumentException">Thrown when the delimiters needed to extract the range are missing.</exception>
        public static string GetTimeValValueRangeString(string input, PxFileConfiguration? conf = null)
        {
            conf ??= PxFileConfiguration.Default;
            char quote = conf.Symbols.Value.StringDelimeter;
            char separator = conf.Symbols.Value.TimeSeriesLimitsSeparator;
            int firstQuote = input.IndexOf(quote);
            int separatorIndex = firstQuote < 0 ? -1 : input.IndexOf(separator, firstQuote + 1);
            if (separatorIndex < 0)
            {
                throw new ArgumentException("Cannot extract a time value range: required delimiters are missing.", nameof(input));
            }

            ReadOnlySpan<char> start = input.AsSpan(firstQuote + 1, separatorIndex - firstQuote - 1).TrimEnd();
            ReadOnlySpan<char> remainder = input.AsSpan(separatorIndex + 1).TrimStart();
            if (!start.IsEmpty && start[^1] == quote) start = start[..^1];
            if (!remainder.IsEmpty && remainder[0] == quote) remainder = remainder[1..];
            int lastQuote = remainder.IndexOf(quote);
            if (lastQuote < 0)
            {
                throw new ArgumentException("Cannot extract a time value range: required delimiters are missing.", nameof(input));
            }
            ReadOnlySpan<char> end = remainder[..lastQuote];
            return $"{start}{separator}{end}";
        }

        /// <summary>
        /// Parses a string into a <see cref="DimensionType"/> enumeration value.
        /// This method maps the input string to a <see cref="DimensionType"/> enumeration value based on the provided or default PxFileConfiguration configuration.
        /// Mapping is done using the configured variable type mappings.
        /// If the input string does not map to a known <see cref="DimensionType"/>, the method returns <see cref="DimensionType.Unknown"/>.
        /// </summary>
        /// <param name="input">The string to parse into a <see cref="DimensionType"/> enumeration value.</param>
        /// <param name="conf">An optional <see cref="PxFileConfiguration"/> object. If not provided, the default configuration is used.</param>
        /// <returns>A <see cref="DimensionType"/> enumeration value parsed from the input string.</returns>
        public static DimensionType StringToDimensionType(string input, PxFileConfiguration? conf = null)
        {
            conf ??= PxFileConfiguration.Default;

            string cleanString = input.CleanStringDelimeters(conf.Symbols.Value.StringDelimeter);
            if (conf.Tokens.VariableTypes.Mappings.TryGetValue(cleanString, out DimensionType value))
            {
                return value;
            }

            return DimensionType.Unknown;
        }

    }
}
