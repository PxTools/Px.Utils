using Px.Utils.PxFile;
using Px.Utils.Validation.SyntaxValidation;
using System.Globalization;

namespace Px.Utils.Validation.ContentValidation
{
    public sealed partial class ContentValidator
    {
        /// <summary>
        /// Checks that each short TIMEVAL range matches its dimension codes or values.
        /// </summary>
        /// <param name="entries">Structured PX metadata entries.</param>
        /// <param name="validator">The content validator and its dimension context.</param>
        /// <returns>Feedback for invalid ranges or dimension values whose format prevents continuity checks.</returns>
        public static ValidationFeedback? ValidateTimeRanges(ValidationStructuredEntry[] entries, ContentValidator validator)
        {
            ValidationFeedback feedback = [];
            foreach (ValidationStructuredEntry entry in entries)
            {
                if (entry.Key.Keyword != validator.Conf.Tokens.KeyWords.TimeVal ||
                    entry.ValueType != ValueType.TimeValRange ||
                    entry.Key.FirstSpecifier is null ||
                    !TimeRange.TryParse(entry.Value, validator.Conf, out TimeRange range))
                {
                    continue;
                }

                string language = entry.Key.Language ?? validator._defaultLanguage ?? string.Empty;
                Dictionary<string, string[]>? axis = FindAxis(validator._stubDimensionNames, language, entry.Key.FirstSpecifier)
                    ?? FindAxis(validator._headingDimensionNames, language, entry.Key.FirstSpecifier);
                if (axis is null) continue;

                int dimensionIndex = Array.IndexOf(axis[language], entry.Key.FirstSpecifier);
                List<(string Language, string Name)> dimensionNames = [];
                string[] languages = validator._availableLanguages ?? [language];
                foreach (string currentLanguage in languages.OrderBy(lang => lang == validator._defaultLanguage ? 0 : 1))
                {
                    if (axis.TryGetValue(currentLanguage, out string[]? names) && dimensionIndex < names.Length)
                    {
                        dimensionNames.Add((currentLanguage, names[dimensionIndex]));
                    }
                }

                ValidationStructuredEntry? dimensionEntry = FindDimensionEntry(entries, validator, dimensionNames, validator.Conf.Tokens.KeyWords.VariableValueCodes);
                if (dimensionEntry is null)
                {
                    List<(string Language, string Name)> defaultNames = [.. dimensionNames.Where(name => name.Language == validator._defaultLanguage)];
                    dimensionEntry = FindDimensionEntry(entries, validator, defaultNames, validator.Conf.Tokens.KeyWords.VariableValues);
                    if (dimensionEntry is null && defaultNames.Count > 0)
                    {
                        feedback.Add(new(
                            new(ValidationFeedbackLevel.Error, ValidationFeedbackRule.VariableValuesMissing),
                            new(validator._filename, additionalInfo: $"{defaultNames[0].Name}, {validator._defaultLanguage}")
                        ));
                    }
                }
                if (dimensionEntry is null || dimensionEntry.ValueType is not (ValueType.StringValue or ValueType.ListOfStrings)) continue;

                bool startValid = TryGetRangePeriod(range.Start, range.Interval, validator.Conf, out int start);
                bool endValid = TryGetRangePeriod(range.End, range.Interval, validator.Conf, out int end);
                HashSet<int> uniquePeriods = [];
                string? invalidValue = !startValid ? range.Start : !endValid ? range.End : null;
                string? unexpectedFormat = null;
                foreach (string item in SyntaxValidationUtilityMethods.GetListItemsFromString(
                    dimensionEntry.Value, validator.Conf.Symbols.Value.ListSeparator, validator.Conf.Symbols.Value.StringDelimeter))
                {
                    string timestamp = item.Trim().Trim(validator.Conf.Symbols.Value.StringDelimeter);
                    if (!TimeRange.HasTimestampFormat(timestamp, range.Interval, validator.Conf))
                    {
                        unexpectedFormat ??= timestamp;
                        continue;
                    }
                    if (!TryGetRangePeriod(timestamp, range.Interval, validator.Conf, out int period) ||
                        (startValid && endValid && (period < start || period > end)))
                    {
                        invalidValue ??= timestamp;
                    }
                    else
                    {
                        if (!uniquePeriods.Add(period))
                        {
                            invalidValue ??= timestamp;
                        }
                    }
                }
                if (unexpectedFormat is not null && startValid && endValid && start <= end)
                {
                    if (invalidValue is not null)
                    {
                        AddInvalidRangeFeedback(feedback, entry, range, validator, invalidValue);
                    }
                    KeyValuePair<int, int> position = SyntaxValidationUtilityMethods.GetLineAndCharacterIndex(
                        dimensionEntry.KeyStartLineIndex, dimensionEntry.ValueStartIndex, dimensionEntry.LineChangeIndexes);
                    feedback.Add(new(
                        new(ValidationFeedbackLevel.Warning, ValidationFeedbackRule.UnexpectedTimeValueCodeFormat),
                        new(validator._filename, position.Key, position.Value,
                            $"Cannot check TIMEVAL range continuity for dimension {entry.Key.FirstSpecifier}: " +
                            $"{dimensionEntry.Key.Keyword} value '{unexpectedFormat}' does not match interval {range.Interval}.")
                    ));
                    continue;
                }
                SortedSet<int> periods = [.. uniquePeriods];
                bool complete = periods.Count > 0 && periods.Min == start && periods.Max == end;
                int? previous = null;
                foreach (int period in periods)
                {
                    if (previous is not null && !AreConsecutive(previous.Value, period, range.Interval, validator.Conf))
                    {
                        complete = false;
                        break;
                    }
                    previous = period;
                }
                if (invalidValue is not null || !complete)
                {
                    AddInvalidRangeFeedback(feedback, entry, range, validator, invalidValue);
                }
            }
            return feedback;
        }

        private static void AddInvalidRangeFeedback(
            ValidationFeedback feedback,
            ValidationStructuredEntry entry,
            TimeRange range,
            ContentValidator validator,
            string? invalidValue)
        {
            KeyValuePair<int, int> position = SyntaxValidationUtilityMethods.GetLineAndCharacterIndex(
                entry.KeyStartLineIndex, entry.ValueStartIndex, entry.LineChangeIndexes);
            string detail = invalidValue is null ? "missing periods or reversed endpoints" : $"invalid or out-of-range value '{invalidValue}'";
            feedback.Add(new(
                new(ValidationFeedbackLevel.Error, ValidationFeedbackRule.InvalidValueFound),
                new(validator._filename, position.Key, position.Value,
                    $"TIMEVAL range {range.Start}{validator.Conf.Symbols.Value.TimeSeriesLimitsSeparator}{range.End} " +
                    $"does not match dimension {entry.Key.FirstSpecifier}: {detail}.")
            ));
        }

        private static bool TryGetRangePeriod(string timestamp, string interval, PxFileConfiguration conf, out int period)
        {
            period = 0;
            if (!TimeRange.HasTimestampFormat(timestamp, interval, conf)) return false;
            period = int.Parse(timestamp, CultureInfo.InvariantCulture);
            if (interval == conf.Tokens.Time.YearInterval) return true;
            int scale = timestamp.Length == 5 ? 10 : 100;
            int max = interval == conf.Tokens.Time.HalfYearInterval ? 2 :
                interval == conf.Tokens.Time.QuarterYearInterval ? 4 :
                interval == conf.Tokens.Time.MonthInterval ? 12 : 52;
            int part = period % scale;
            return part >= 1 && part <= max;
        }

        private static bool AreConsecutive(int previous, int next, string interval, PxFileConfiguration conf)
        {
            if (interval == conf.Tokens.Time.YearInterval) return next == previous + 1;
            int scale = interval == conf.Tokens.Time.HalfYearInterval ||
                interval == conf.Tokens.Time.QuarterYearInterval ? 10 : 100;
            int part = previous % scale;
            int max = interval == conf.Tokens.Time.HalfYearInterval ? 2 :
                interval == conf.Tokens.Time.QuarterYearInterval ? 4 :
                interval == conf.Tokens.Time.MonthInterval ? 12 : 52;
            int nextYear = (previous / scale + 1) * scale + 1;
            return (part < max && next == previous + 1) || (part == max && next == nextYear);
        }

        private static Dictionary<string, string[]>? FindAxis(Dictionary<string, string[]>? axis, string language, string dimension)
            => axis is not null && axis.TryGetValue(language, out string[]? names) && names.Contains(dimension) ? axis : null;

        private static ValidationStructuredEntry? FindDimensionEntry(
            ValidationStructuredEntry[] entries,
            ContentValidator validator,
            List<(string Language, string Name)> names,
            string keyword)
        {
            foreach ((string language, string name) in names)
            {
                ValidationStructuredEntry? match = Array.Find(entries, entry =>
                    entry.Key.Keyword == keyword &&
                    entry.Key.FirstSpecifier == name &&
                    entry.Key.SecondSpecifier is null &&
                    (entry.Key.Language == language || (entry.Key.Language is null && language == validator._defaultLanguage)));
                if (match is not null) return match;
            }
            return null;
        }
    }
}
