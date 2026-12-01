using Px.Utils.PxFile;

namespace Px.Utils.Validation
{
    internal readonly record struct TimeRange(string Interval, string Start, string End)
    {
        internal static bool TryParse(string input, PxFileConfiguration conf, out TimeRange range)
        {
            range = default;
            ReadOnlySpan<char> value = input.AsSpan().Trim();
            ReadOnlySpan<char> indicator = conf.Tokens.Time.TimeIntervalIndicator.AsSpan();
            if (!value.StartsWith(indicator, StringComparison.Ordinal)) return false;
            value = value[indicator.Length..].TrimStart();
            if (value.IsEmpty || value[0] != conf.Symbols.Value.TimeSeriesIntervalStart) return false;
            value = value[1..].TrimStart();
            int comma = value.IndexOf(conf.Symbols.Value.ListSeparator);
            if (comma < 0) return false;
            string interval = value[..comma].Trim().ToString();
            value = value[(comma + 1)..].TrimStart();

            char quote = conf.Symbols.Value.StringDelimeter;
            char separator = conf.Symbols.Value.TimeSeriesLimitsSeparator;
            if (value.IsEmpty || value[0] != quote) return false;
            value = value[1..];
            int quoteIndex = value.IndexOf(quote);
            if (quoteIndex < 0) return false;
            ReadOnlySpan<char> first = value[..quoteIndex];
            value = value[(quoteIndex + 1)..].TrimStart();

            ReadOnlySpan<char> start;
            ReadOnlySpan<char> end;
            int separatorIndex = first.IndexOf(separator);
            if (separatorIndex >= 0)
            {
                start = first[..separatorIndex];
                end = first[(separatorIndex + 1)..];
            }
            else
            {
                if (value.IsEmpty || value[0] != separator) return false;
                value = value[1..].TrimStart();
                if (value.IsEmpty || value[0] != quote) return false;
                value = value[1..];
                quoteIndex = value.IndexOf(quote);
                if (quoteIndex < 0) return false;
                start = first;
                end = value[..quoteIndex];
                value = value[(quoteIndex + 1)..].TrimStart();
            }

            if (!conf.Tokens.Time.TimeIntervalTokens.Contains(interval) ||
                value.Length != 1 || value[0] != conf.Symbols.Value.TimeSeriesIntervalEnd ||
                !HasTimestampFormat(start, interval, conf) ||
                !HasTimestampFormat(end, interval, conf)) return false;

            range = new(interval, start.ToString(), end.ToString());
            return true;
        }

        internal static bool HasTimestampFormat(ReadOnlySpan<char> timestamp, string interval, PxFileConfiguration conf)
        {
            int length = interval == conf.Tokens.Time.YearInterval ? 4 :
                interval == conf.Tokens.Time.HalfYearInterval || interval == conf.Tokens.Time.QuarterYearInterval ? 5 :
                interval == conf.Tokens.Time.MonthInterval || interval == conf.Tokens.Time.WeekInterval ? 6 : 0;
            if (timestamp.Length != length || length == 0) return false;
            foreach (char character in timestamp)
            {
                if (character < '0' || character > '9') return false;
            }
            return true;
        }
    }
}
