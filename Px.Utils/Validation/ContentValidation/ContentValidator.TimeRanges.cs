using Px.Utils.PxFile;
using Px.Utils.Validation.SyntaxValidation;
using System.Globalization;

namespace Px.Utils.Validation.ContentValidation
{
    public sealed partial class ContentValidator
    {
        /// <summary>
        /// Checks time dimension code formats and that each short TIMEVAL range matches its dimension codes or values.
        /// </summary>
        /// <param name="entries">Structured PX metadata entries.</param>
        /// <param name="validator">The content validator and its dimension context.</param>
        /// <returns>Feedback for invalid codes, ranges, or dimension values.</returns>
        public static ValidationFeedback? ValidateTimeRanges(ValidationStructuredEntry[] entries, ContentValidator validator)
        {
            ValidationFeedback feedback = [];
            HashSet<(Dictionary<string, string[]> Axis, int DimensionIndex, string Interval)> reportedFormats = [];
            foreach (ValidationStructuredEntry entry in entries)
            {
                if (entry.Key.Keyword != validator.Conf.Tokens.KeyWords.TimeVal ||
                    entry.ValueType is not (ValueType.TimeValRange or ValueType.TimeValSeries) ||
                    entry.Key.FirstSpecifier is null)
                {
                    continue;
                }

                TimeRange range = default;
                bool isRange = entry.ValueType == ValueType.TimeValRange;
                string interval;
                if (isRange)
                {
                    if (!TimeRange.TryParse(entry.Value, validator.Conf, out range)) continue;
                    interval = range.Interval;
                }
                else
                {
                    int intervalStart = entry.Value.IndexOf(validator.Conf.Symbols.Value.TimeSeriesIntervalStart);
                    int intervalEnd = entry.Value.IndexOf(validator.Conf.Symbols.Value.TimeSeriesIntervalEnd);
                    if (intervalStart < 0 || intervalEnd <= intervalStart) continue;
                    interval = entry.Value[(intervalStart + 1)..intervalEnd].Trim();
                    if (!validator.Conf.Tokens.Time.TimeIntervalTokens.Contains(interval)) continue;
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

                List<ValidationStructuredEntry> codeEntries = [];
                foreach ((string currentLanguage, string name) in dimensionNames)
                {
                    ValidationStructuredEntry? codeEntry = FindDimensionEntry(entries, validator, [(currentLanguage, name)], validator.Conf.Tokens.KeyWords.VariableValueCodes);
                    if (codeEntry is not null && !codeEntries.Contains(codeEntry)) codeEntries.Add(codeEntry);
                }
                ValidationStructuredEntry? dimensionEntry = codeEntries.FirstOrDefault();
                if (dimensionEntry is null)
                {
                    if (!isRange) continue;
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

                IEnumerable<ValidationStructuredEntry> entriesToCheck = codeEntries.Count > 0 ? codeEntries : [dimensionEntry];
                HashSet<ValidationStructuredEntry> entriesWithUnexpectedFormat = [];
                foreach (ValidationStructuredEntry codeEntry in entriesToCheck)
                {
                    if (codeEntry.ValueType is not (ValueType.StringValue or ValueType.ListOfStrings)) continue;
                    foreach (string item in SyntaxValidationUtilityMethods.GetListItemsFromString(
                        codeEntry.Value, validator.Conf.Symbols.Value.ListSeparator, validator.Conf.Symbols.Value.StringDelimeter))
                    {
                        string timestamp = item.Trim().Trim(validator.Conf.Symbols.Value.StringDelimeter);
                        if (TryNormalizeDimensionTimestamp(timestamp, interval, validator.Conf, out string normalizedTimestamp) &&
                            ((isRange && ReferenceEquals(codeEntry, dimensionEntry)) ||
                             TryGetRangePeriod(normalizedTimestamp, interval, validator.Conf, out _))) continue;
                        entriesWithUnexpectedFormat.Add(codeEntry);
                        if (reportedFormats.Add((axis, dimensionIndex, interval)))
                        {
                            KeyValuePair<int, int> position = SyntaxValidationUtilityMethods.GetLineAndCharacterIndex(
                                codeEntry.KeyStartLineIndex, codeEntry.ValueStartIndex, codeEntry.LineChangeIndexes);
                            feedback.Add(new(
                                new(ValidationFeedbackLevel.Error, ValidationFeedbackRule.UnexpectedTimeValueCodeFormat),
                                new(validator._filename, position.Key, position.Value,
                                    $"{codeEntry.Key.Keyword} value '{timestamp}' does not match interval {interval}.")
                            ));
                        }
                        break;
                    }
                }
                if (!isRange) continue;

                bool startValid = TryGetRangePeriod(range.Start, range.Interval, validator.Conf, out int start);
                bool endValid = TryGetRangePeriod(range.End, range.Interval, validator.Conf, out int end);
                bool rangeOrderValid = startValid && endValid && start <= end;
                bool complete = rangeOrderValid;
                string? invalidValue = !startValid ? range.Start : !endValid ? range.End : null;
                foreach (ValidationStructuredEntry codeEntry in entriesToCheck)
                {
                    if (codeEntry.ValueType is not (ValueType.StringValue or ValueType.ListOfStrings)) continue;

                    HashSet<int> uniquePeriods = [];
                    foreach (string item in SyntaxValidationUtilityMethods.GetListItemsFromString(
                        codeEntry.Value, validator.Conf.Symbols.Value.ListSeparator, validator.Conf.Symbols.Value.StringDelimeter))
                    {
                        string timestamp = item.Trim().Trim(validator.Conf.Symbols.Value.StringDelimeter);
                        if (!TryNormalizeDimensionTimestamp(timestamp, range.Interval, validator.Conf, out string normalizedTimestamp)) continue;
                        if (!TryGetRangePeriod(normalizedTimestamp, range.Interval, validator.Conf, out int period) ||
                            (startValid && endValid && (period < start || period > end)))
                        {
                            invalidValue ??= timestamp;
                        }
                        else if (!uniquePeriods.Add(period))
                        {
                            invalidValue ??= timestamp;
                        }
                    }

                    if (entriesWithUnexpectedFormat.Contains(codeEntry) && rangeOrderValid) continue;

                    SortedSet<int> periods = [.. uniquePeriods];
                    bool listComplete = periods.Count > 0 && periods.Min == start && periods.Max == end;
                    int? previous = null;
                    foreach (int period in periods)
                    {
                        if (previous is not null && !AreConsecutive(previous.Value, period, range.Interval, validator.Conf))
                        {
                            listComplete = false;
                            break;
                        }
                        previous = period;
                    }

                    if (!listComplete)
                    {
                        complete = false;
                    }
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

        private static bool TryNormalizeDimensionTimestamp(string timestamp, string interval, PxFileConfiguration conf, out string normalizedTimestamp)
        {
            normalizedTimestamp = timestamp;
            char identifier = interval == conf.Tokens.Time.HalfYearInterval ? 'H' :
                interval == conf.Tokens.Time.QuarterYearInterval ? 'Q' :
                interval == conf.Tokens.Time.MonthInterval ? 'M' :
                interval == conf.Tokens.Time.WeekInterval ? 'W' : '\0';
            if (identifier != '\0')
            {
                if (timestamp.Length <= 4 || timestamp[4] != identifier) return false;
                normalizedTimestamp = timestamp.Remove(4, 1);
            }
            return TimeRange.HasTimestampFormat(normalizedTimestamp, interval, conf);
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
