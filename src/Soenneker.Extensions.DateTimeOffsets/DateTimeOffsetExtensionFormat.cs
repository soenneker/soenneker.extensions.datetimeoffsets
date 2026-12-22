using System;
using System.Diagnostics.Contracts;
using System.Globalization;
using System.Runtime.CompilerServices;
using Soenneker.Extensions.TimeZoneInfos;

namespace Soenneker.Extensions.DateTimeOffsets;

/// <summary>
/// Formatting helpers for <see cref="DateTimeOffset"/>.
/// </summary>
/// <remarks>
/// Uses <see cref="CultureInfo.InvariantCulture"/> through <see cref="DateTimeFormatInfo.InvariantInfo"/>
/// for stable, culture-independent output. Time zone methods convert the instant into the supplied
/// <see cref="TimeZoneInfo"/> unless explicitly documented otherwise.
/// </remarks>
public static class DateTimeOffsetExtensionFormat
{
    private static readonly DateTimeFormatInfo _invDtf = DateTimeFormatInfo.InvariantInfo;

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static string FormatMonth(DateTime date, bool abbreviated, bool padded = false, bool weekday = false)
    {
        (int year, int month, int day) = date;
        string name = abbreviated ? _invDtf.GetAbbreviatedMonthName(month) : _invDtf.GetMonthName(month);
        // Longest invariant label is "Wednesday, September 30, 9999".
        Span<char> buffer = stackalloc char[29];
        int pos = 0;
        if (weekday)
        {
            string prefix = _invDtf.GetDayName(date.DayOfWeek);
            prefix.CopyTo(buffer);
            pos = prefix.Length;
            buffer[pos++] = ',';
            buffer[pos++] = ' ';
        }
        name.CopyTo(buffer[pos..]);
        pos += name.Length;
        buffer[pos++] = ' ';
        if (padded || day >= 10)
            buffer[pos++] = (char)('0' + day / 10);
        buffer[pos++] = (char)('0' + day % 10);
        buffer[pos++] = ',';
        buffer[pos++] = ' ';
        WritePair(buffer[pos..], year / 100);
        WritePair(buffer[(pos + 2)..], year % 100);
        return new string(buffer[..(pos + 4)]);
    }

    private static readonly string[] _hours12 =
    [
        "12 AM", "01 AM", "02 AM", "03 AM", "04 AM", "05 AM", "06 AM", "07 AM", "08 AM", "09 AM", "10 AM", "11 AM",
        "12 PM", "01 PM", "02 PM", "03 PM", "04 PM", "05 PM", "06 PM", "07 PM", "08 PM", "09 PM", "10 PM", "11 PM"
    ];

    private static readonly string[] _hours24 =
    [
        "00", "01", "02", "03", "04", "05", "06", "07", "08", "09", "10", "11",
        "12", "13", "14", "15", "16", "17", "18", "19", "20", "21", "22", "23"
    ];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void WritePair(Span<char> destination, int value)
    {
        destination[0] = (char)('0' + value / 10);
        destination[1] = (char)('0' + value % 10);
    }

    private static void WriteDate(Span<char> destination, DateTime date, char separator)
    {
        (int year, int month, int day) = date;
        WritePair(destination, month);
        destination[2] = destination[5] = separator;
        WritePair(destination[3..], day);
        WritePair(destination[6..], year / 100);
        WritePair(destination[8..], year % 100);
    }

    private static string FormatDate(DateTime date, char separator)
    {
        Span<char> buffer = stackalloc char[10];
        WriteDate(buffer, date, separator);
        return new string(buffer);
    }

    private static string FormatClock(DateTime value, bool includeDate, bool use24Hour, bool minutes, bool seconds, string? suffix = null)
    {
        // MM/dd/yyyy hh:mm:ss tt fits in 22 characters. Append the optional zone in the final allocation.
        Span<char> buffer = stackalloc char[22];
        int pos = 0;
        if (includeDate)
        {
            WriteDate(buffer, value, '/');
            buffer[10] = ' ';
            pos = 11;
        }

        int hour = value.Hour;
        if (use24Hour)
        {
            WritePair(buffer[pos..], hour);
            pos += 2;
        }
        else
        {
            int display = hour % 12;
            if (display == 0)
                display = 12;
            if (display >= 10)
                buffer[pos++] = '1';
            buffer[pos++] = (char)('0' + display % 10);
        }

        if (minutes)
        {
            buffer[pos++] = ':';
            WritePair(buffer[pos..], value.Minute);
            pos += 2;
        }

        if (seconds)
        {
            buffer[pos++] = ':';
            WritePair(buffer[pos..], value.Second);
            pos += 2;
        }

        if (!use24Hour)
        {
            buffer[pos++] = ' ';
            buffer[pos++] = hour < 12 ? 'A' : 'P';
            buffer[pos++] = 'M';
        }

        return suffix is null ? new string(buffer[..pos]) : string.Concat(buffer[..pos], " ", suffix);
    }

    private static string FormatTimestamp(DateTime value, int length, char separator, string? zone = null)
    {
        // Unspecified and UTC round-trip formats share the same 27-character numeric prefix.
        Span<char> buffer = stackalloc char[28];
        if (!value.TryFormat(buffer, out _, "O", _invDtf))
            throw new InvalidOperationException("Unexpected round-trip timestamp length.");

        buffer[10] = separator;
        if (value.Kind == DateTimeKind.Utc)
            buffer[length++] = 'Z';

        return zone is null ? new string(buffer[..length]) : string.Concat(buffer[..length], " ", zone);
    }

    private static string FormatFileName(DateTime value, bool milliseconds)
    {
        Span<char> buffer = stackalloc char[28];
        if (!value.TryFormat(buffer[1..], out _, "O", _invDtf))
            throw new InvalidOperationException("Unexpected round-trip timestamp length.");

        buffer.Slice(1, 10).CopyTo(buffer);
        buffer[10] = buffer[11] = buffer[14] = buffer[17] = buffer[20] = '-';
        return new string(buffer[..(milliseconds ? 24 : 20)]);
    }

    /// <summary>
    /// Formats as <c>hh tt</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A string in the form <c>hh tt</c>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToHourFormat(this DateTimeOffset value) =>
        _hours12[value.Hour];

    /// <summary>
    /// Formats as <c>h:mm tt</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A string in the form <c>h:mm tt</c>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToHourMinuteFormat(this DateTimeOffset value) =>
        FormatClock(value.DateTime, includeDate: false, use24Hour: false, minutes: true, seconds: false);

    /// <summary>
    /// Formats as <c>h:mm:ss tt</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A string in the form <c>h:mm:ss tt</c>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToHourMinuteSecondFormat(this DateTimeOffset value) =>
        FormatClock(value.DateTime, includeDate: false, use24Hour: false, minutes: true, seconds: true);

    /// <summary>
    /// Formats as <c>HH</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A string in the form <c>HH</c>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string To24HourFormat(this DateTimeOffset value) =>
        _hours24[value.Hour];

    /// <summary>
    /// Formats as <c>HH:mm</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A string in the form <c>HH:mm</c>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string To24HourMinuteFormat(this DateTimeOffset value) =>
        FormatClock(value.DateTime, includeDate: false, use24Hour: true, minutes: true, seconds: false);

    /// <summary>
    /// Formats as <c>HH:mm:ss</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A string in the form <c>HH:mm:ss</c>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string To24HourMinuteSecondFormat(this DateTimeOffset value) =>
        FormatClock(value.DateTime, includeDate: false, use24Hour: true, minutes: true, seconds: true);

    /// <summary>
    /// Formats as <c>MM/dd/yyyy</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A string in the form <c>MM/dd/yyyy</c>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToDateFormat(this DateTimeOffset value) =>
        FormatDate(value.DateTime, '/');

    /// <summary>
    /// Formats as <c>MM-dd-yyyy</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A string in the form <c>MM-dd-yyyy</c>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToDateDashFormat(this DateTimeOffset value) =>
        FormatDate(value.DateTime, '-');

    /// <summary>
    /// Formats as <c>yyyy-MM-dd</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A string in the form <c>yyyy-MM-dd</c>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToYearMonthDayFormat(this DateTimeOffset value) =>
        DateOnly.FromDateTime(value.DateTime).ToString("O", _invDtf);

    /// <summary>
    /// Formats as <c>MM/dd/yyyy h tt</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A string in the form <c>MM/dd/yyyy h tt</c>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToDateHourFormat(this DateTimeOffset value) =>
        FormatClock(value.DateTime, includeDate: true, use24Hour: false, minutes: false, seconds: false);

    /// <summary>
    /// Formats as <c>MM/dd/yyyy h:mm tt</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A string in the form <c>MM/dd/yyyy h:mm tt</c>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToDateHourMinuteFormat(this DateTimeOffset value) =>
        FormatClock(value.DateTime, includeDate: true, use24Hour: false, minutes: true, seconds: false);

    /// <summary>
    /// Formats as <c>MM/dd/yyyy h:mm:ss tt</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A string in the form <c>MM/dd/yyyy h:mm:ss tt</c>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToDateHourMinuteSecondFormat(this DateTimeOffset value) =>
        FormatClock(value.DateTime, includeDate: true, use24Hour: false, minutes: true, seconds: true);

    /// <summary>
    /// Formats as <c>MM/dd/yyyy HH:mm</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A string in the form <c>MM/dd/yyyy HH:mm</c>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToDate24HourMinuteFormat(this DateTimeOffset value) =>
        FormatClock(value.DateTime, includeDate: true, use24Hour: true, minutes: true, seconds: false);

    /// <summary>
    /// Formats as <c>MM/dd/yyyy HH:mm:ss</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A string in the form <c>MM/dd/yyyy HH:mm:ss</c>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToDate24HourMinuteSecondFormat(this DateTimeOffset value) =>
        FormatClock(value.DateTime, includeDate: true, use24Hour: true, minutes: true, seconds: true);

    /// <summary>
    /// Formats as a sortable value with minute precision: <c>yyyy-MM-dd HH:mm</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A string in the form <c>yyyy-MM-dd HH:mm</c>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToSortableMinuteFormat(this DateTimeOffset value) =>
        FormatTimestamp(value.DateTime, 16, ' ');

    /// <summary>
    /// Formats as a sortable value with second precision: <c>yyyy-MM-dd HH:mm:ss</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A string in the form <c>yyyy-MM-dd HH:mm:ss</c>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToSortableSecondFormat(this DateTimeOffset value) =>
        FormatTimestamp(value.DateTime, 19, ' ');

    /// <summary>
    /// Formats as <c>MMM dd, yyyy</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A string in the form <c>MMM dd, yyyy</c>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToShortMonthDayYearString(this DateTimeOffset value) =>
        FormatMonth(value.DateTime, abbreviated: true, padded: true);

    /// <summary>
    /// Formats as <c>MMM d, yyyy</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A string in the form <c>MMM d, yyyy</c>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToShortMonthDayYearFormat(this DateTimeOffset value) =>
        FormatMonth(value.DateTime, abbreviated: true);

    /// <summary>
    /// Formats as <c>MMMM d, yyyy</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A string in the form <c>MMMM d, yyyy</c>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToLongMonthDayYearString(this DateTimeOffset value) =>
        FormatMonth(value.DateTime, abbreviated: false);

    /// <summary>
    /// Formats as <c>MMMM d, yyyy</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A string in the form <c>MMMM d, yyyy</c>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToLongMonthDayYearFormat(this DateTimeOffset value) =>
        FormatMonth(value.DateTime, abbreviated: false);

    /// <summary>
    /// Formats as <c>dddd, MMMM d, yyyy</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A string in the form <c>dddd, MMMM d, yyyy</c>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToLongWeekdayMonthDayYearFormat(this DateTimeOffset value) =>
        FormatMonth(value.DateTime, abbreviated: false, weekday: true);

    /// <summary>
    /// Formats as <c>yyyy-MM-ddTHH:mm:ss.fffffff</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A string in the form <c>yyyy-MM-ddTHH:mm:ss.fffffff</c>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToPreciseFormat(this DateTimeOffset value) =>
        value.DateTime.ToString("O", _invDtf);

    /// <summary>
    /// Converts to UTC and formats as <c>yyyy-MM-ddTHH:mm:ss.fffffffZ</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A UTC string in the form <c>yyyy-MM-ddTHH:mm:ss.fffffffZ</c>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToPreciseUtcFormat(this DateTimeOffset value) =>
        value.UtcDateTime.ToString("O", _invDtf);

    /// <summary>
    /// Converts to UTC and formats as ISO-8601 with millisecond precision: <c>yyyy-MM-ddTHH:mm:ss.fffZ</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A UTC string in the form <c>yyyy-MM-ddTHH:mm:ss.fffZ</c>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToIso8601(this DateTimeOffset value) =>
        FormatTimestamp(value.UtcDateTime, 23, 'T');

    /// <summary>
    /// Converts to UTC and formats as a web-safe ISO-8601 string with millisecond precision.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A UTC string in the form <c>yyyy-MM-ddTHH:mm:ss.fffZ</c>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToWebString(this DateTimeOffset value) =>
        value.ToIso8601();

    /// <summary>
    /// Formats as ISO-8601 without an offset and with second precision: <c>yyyy-MM-ddTHH:mm:ss</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A string in the form <c>yyyy-MM-ddTHH:mm:ss</c>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToIso8601SecondFormat(this DateTimeOffset value) =>
        FormatTimestamp(value.DateTime, 19, 'T');

    /// <summary>
    /// Formats as ISO-8601 without an offset and with millisecond precision: <c>yyyy-MM-ddTHH:mm:ss.fff</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A string in the form <c>yyyy-MM-ddTHH:mm:ss.fff</c>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToIso8601MillisFormat(this DateTimeOffset value) =>
        FormatTimestamp(value.DateTime, 23, 'T');

    /// <summary>
    /// Converts to UTC and formats as <c>MM/dd/yyyy h:mm:ss tt UTC</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A UTC string in the form <c>MM/dd/yyyy h:mm:ss tt UTC</c>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToUtcDateTimeFormat(this DateTimeOffset value) =>
        FormatClock(value.UtcDateTime, includeDate: true, use24Hour: false, minutes: true, seconds: true, "UTC");

    /// <summary>
    /// Converts to UTC and formats as <c>MM/dd/yyyy h:mm tt UTC</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A UTC string in the form <c>MM/dd/yyyy h:mm tt UTC</c>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToUtcDateHourMinuteFormat(this DateTimeOffset value) =>
        FormatClock(value.UtcDateTime, includeDate: true, use24Hour: false, minutes: true, seconds: false, "UTC");

    /// <summary>
    /// Formats as a file-name friendly string: <c>yyyy-MM-dd--HH-mm-ss</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A file-name friendly timestamp string.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToFileName(this DateTimeOffset value) =>
        FormatFileName(value.DateTime, milliseconds: false);

    /// <summary>
    /// Formats as a file-name friendly string with millisecond precision: <c>yyyy-MM-dd--HH-mm-ss-fff</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A file-name friendly timestamp string with millisecond precision.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToFileNameMillis(this DateTimeOffset value) =>
        FormatFileName(value.DateTime, milliseconds: true);

    /// <summary>
    /// Converts to <paramref name="tz"/> and formats as <c>hh tt {tz}</c>.
    /// </summary>
    /// <param name="value">The instant to format.</param>
    /// <param name="tz">The time zone to convert into.</param>
    /// <returns>A string in the form <c>hh tt {tz}</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tz"/> is <see langword="null"/>.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToTzHourFormat(this DateTimeOffset value, TimeZoneInfo tz)
    {
        ArgumentNullException.ThrowIfNull(tz);

        DateTimeOffset converted = TimeZoneInfo.ConvertTime(value, tz);
        return string.Concat(_hours12[converted.Hour], " ", tz.ToSimpleAbbreviation());
    }

    /// <summary>
    /// Converts to <paramref name="tz"/> and formats as <c>h:mm tt {tz}</c>.
    /// </summary>
    /// <param name="value">The instant to format.</param>
    /// <param name="tz">The time zone to convert into.</param>
    /// <returns>A string in the form <c>h:mm tt {tz}</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tz"/> is <see langword="null"/>.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToTzHourMinuteFormat(this DateTimeOffset value, TimeZoneInfo tz)
    {
        ArgumentNullException.ThrowIfNull(tz);

        DateTimeOffset converted = TimeZoneInfo.ConvertTime(value, tz);
        return FormatClock(converted.DateTime, includeDate: false, use24Hour: false, minutes: true, seconds: false, tz.ToSimpleAbbreviation());
    }

    /// <summary>
    /// Converts to <paramref name="tz"/> and formats as <c>h:mm:ss tt {tz}</c>.
    /// </summary>
    /// <param name="value">The instant to format.</param>
    /// <param name="tz">The time zone to convert into.</param>
    /// <returns>A string in the form <c>h:mm:ss tt {tz}</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tz"/> is <see langword="null"/>.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToTzHourMinuteSecondFormat(this DateTimeOffset value, TimeZoneInfo tz)
    {
        ArgumentNullException.ThrowIfNull(tz);

        DateTimeOffset converted = TimeZoneInfo.ConvertTime(value, tz);
        return FormatClock(converted.DateTime, includeDate: false, use24Hour: false, minutes: true, seconds: true, tz.ToSimpleAbbreviation());
    }

    /// <summary>
    /// Converts to <paramref name="tz"/> and formats as <c>HH {tz}</c>.
    /// </summary>
    /// <param name="value">The instant to format.</param>
    /// <param name="tz">The time zone to convert into.</param>
    /// <returns>A string in the form <c>HH {tz}</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tz"/> is <see langword="null"/>.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToTz24HourFormat(this DateTimeOffset value, TimeZoneInfo tz)
    {
        ArgumentNullException.ThrowIfNull(tz);

        DateTimeOffset converted = TimeZoneInfo.ConvertTime(value, tz);
        return string.Concat(_hours24[converted.Hour], " ", tz.ToSimpleAbbreviation());
    }

    /// <summary>
    /// Converts to <paramref name="tz"/> and formats as <c>HH:mm {tz}</c>.
    /// </summary>
    /// <param name="value">The instant to format.</param>
    /// <param name="tz">The time zone to convert into.</param>
    /// <returns>A string in the form <c>HH:mm {tz}</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tz"/> is <see langword="null"/>.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToTz24HourMinuteFormat(this DateTimeOffset value, TimeZoneInfo tz)
    {
        ArgumentNullException.ThrowIfNull(tz);

        DateTimeOffset converted = TimeZoneInfo.ConvertTime(value, tz);
        return FormatClock(converted.DateTime, includeDate: false, use24Hour: true, minutes: true, seconds: false, tz.ToSimpleAbbreviation());
    }

    /// <summary>
    /// Converts to <paramref name="tz"/> and formats as <c>HH:mm:ss {tz}</c>.
    /// </summary>
    /// <param name="value">The instant to format.</param>
    /// <param name="tz">The time zone to convert into.</param>
    /// <returns>A string in the form <c>HH:mm:ss {tz}</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tz"/> is <see langword="null"/>.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToTz24HourMinuteSecondFormat(this DateTimeOffset value, TimeZoneInfo tz)
    {
        ArgumentNullException.ThrowIfNull(tz);

        DateTimeOffset converted = TimeZoneInfo.ConvertTime(value, tz);
        return FormatClock(converted.DateTime, includeDate: false, use24Hour: true, minutes: true, seconds: true, tz.ToSimpleAbbreviation());
    }

    /// <summary>
    /// Converts to <paramref name="tz"/> and formats as <c>MM/dd/yyyy</c>.
    /// </summary>
    /// <param name="value">The instant to format.</param>
    /// <param name="tz">The time zone to convert into.</param>
    /// <returns>A string in the form <c>MM/dd/yyyy</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tz"/> is <see langword="null"/>.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToTzDateFormat(this DateTimeOffset value, TimeZoneInfo tz)
    {
        ArgumentNullException.ThrowIfNull(tz);

        DateTimeOffset converted = TimeZoneInfo.ConvertTime(value, tz);
        return FormatDate(converted.DateTime, '/');
    }

    /// <summary>
    /// Converts to <paramref name="tz"/> and formats as <c>MM-dd-yyyy</c>.
    /// </summary>
    /// <param name="value">The instant to format.</param>
    /// <param name="tz">The time zone to convert into.</param>
    /// <returns>A string in the form <c>MM-dd-yyyy</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tz"/> is <see langword="null"/>.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToTzDateDashFormat(this DateTimeOffset value, TimeZoneInfo tz)
    {
        ArgumentNullException.ThrowIfNull(tz);

        DateTimeOffset converted = TimeZoneInfo.ConvertTime(value, tz);
        return FormatDate(converted.DateTime, '-');
    }

    /// <summary>
    /// Converts to <paramref name="tz"/> and formats as <c>yyyy-MM-dd</c>.
    /// </summary>
    /// <param name="value">The instant to format.</param>
    /// <param name="tz">The time zone to convert into.</param>
    /// <returns>A string in the form <c>yyyy-MM-dd</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tz"/> is <see langword="null"/>.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToTzYearMonthDayFormat(this DateTimeOffset value, TimeZoneInfo tz)
    {
        ArgumentNullException.ThrowIfNull(tz);

        DateTimeOffset converted = TimeZoneInfo.ConvertTime(value, tz);
        return DateOnly.FromDateTime(converted.DateTime).ToString("O", _invDtf);
    }

    /// <summary>
    /// Converts to <paramref name="tz"/> and formats as <c>MM/dd/yyyy h tt {tz}</c>.
    /// </summary>
    /// <param name="value">The instant to format.</param>
    /// <param name="tz">The time zone to convert into.</param>
    /// <returns>A string in the form <c>MM/dd/yyyy h tt {tz}</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tz"/> is <see langword="null"/>.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToTzDateHourFormat(this DateTimeOffset value, TimeZoneInfo tz)
    {
        ArgumentNullException.ThrowIfNull(tz);

        DateTimeOffset converted = TimeZoneInfo.ConvertTime(value, tz);
        return FormatClock(converted.DateTime, includeDate: true, use24Hour: false, minutes: false, seconds: false, tz.ToSimpleAbbreviation());
    }

    /// <summary>
    /// Converts to <paramref name="tz"/> and formats as <c>MM/dd/yyyy h:mm tt {tz}</c>.
    /// </summary>
    /// <param name="value">The instant to format.</param>
    /// <param name="tz">The time zone to convert into.</param>
    /// <returns>A string in the form <c>MM/dd/yyyy h:mm tt {tz}</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tz"/> is <see langword="null"/>.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToTzDateHourMinuteFormat(this DateTimeOffset value, TimeZoneInfo tz)
    {
        ArgumentNullException.ThrowIfNull(tz);

        DateTimeOffset converted = TimeZoneInfo.ConvertTime(value, tz);
        return FormatClock(converted.DateTime, includeDate: true, use24Hour: false, minutes: true, seconds: false, tz.ToSimpleAbbreviation());
    }

    /// <summary>
    /// Converts to <paramref name="tz"/> and formats as <c>MM/dd/yyyy h:mm:ss tt {tz}</c>.
    /// </summary>
    /// <param name="value">The instant to format.</param>
    /// <param name="tz">The time zone to convert into.</param>
    /// <returns>A string in the form <c>MM/dd/yyyy h:mm:ss tt {tz}</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tz"/> is <see langword="null"/>.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToTzDateHourMinuteSecondFormat(this DateTimeOffset value, TimeZoneInfo tz)
    {
        ArgumentNullException.ThrowIfNull(tz);

        DateTimeOffset converted = TimeZoneInfo.ConvertTime(value, tz);
        return FormatClock(converted.DateTime, includeDate: true, use24Hour: false, minutes: true, seconds: true, tz.ToSimpleAbbreviation());
    }

    /// <summary>
    /// Converts to <paramref name="tz"/> and formats as <c>MM/dd/yyyy HH:mm {tz}</c>.
    /// </summary>
    /// <param name="value">The instant to format.</param>
    /// <param name="tz">The time zone to convert into.</param>
    /// <returns>A string in the form <c>MM/dd/yyyy HH:mm {tz}</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tz"/> is <see langword="null"/>.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToTzDate24HourMinuteFormat(this DateTimeOffset value, TimeZoneInfo tz)
    {
        ArgumentNullException.ThrowIfNull(tz);

        DateTimeOffset converted = TimeZoneInfo.ConvertTime(value, tz);
        return FormatClock(converted.DateTime, includeDate: true, use24Hour: true, minutes: true, seconds: false, tz.ToSimpleAbbreviation());
    }

    /// <summary>
    /// Converts to <paramref name="tz"/> and formats as <c>MM/dd/yyyy HH:mm:ss {tz}</c>.
    /// </summary>
    /// <param name="value">The instant to format.</param>
    /// <param name="tz">The time zone to convert into.</param>
    /// <returns>A string in the form <c>MM/dd/yyyy HH:mm:ss {tz}</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tz"/> is <see langword="null"/>.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToTzDate24HourMinuteSecondFormat(this DateTimeOffset value, TimeZoneInfo tz)
    {
        ArgumentNullException.ThrowIfNull(tz);

        DateTimeOffset converted = TimeZoneInfo.ConvertTime(value, tz);
        return FormatClock(converted.DateTime, includeDate: true, use24Hour: true, minutes: true, seconds: true, tz.ToSimpleAbbreviation());
    }

    /// <summary>
    /// Converts to <paramref name="tz"/> and formats as a sortable value with minute precision:
    /// <c>yyyy-MM-dd HH:mm {tz}</c>.
    /// </summary>
    /// <param name="value">The instant to format.</param>
    /// <param name="tz">The time zone to convert into.</param>
    /// <returns>A string in the form <c>yyyy-MM-dd HH:mm {tz}</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tz"/> is <see langword="null"/>.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToTzSortableMinuteFormat(this DateTimeOffset value, TimeZoneInfo tz)
    {
        ArgumentNullException.ThrowIfNull(tz);

        DateTimeOffset converted = TimeZoneInfo.ConvertTime(value, tz);
        return FormatTimestamp(converted.DateTime, 16, ' ', tz.ToSimpleAbbreviation());
    }

    /// <summary>
    /// Converts to <paramref name="tz"/> and formats as a sortable value with second precision:
    /// <c>yyyy-MM-dd HH:mm:ss {tz}</c>.
    /// </summary>
    /// <param name="value">The instant to format.</param>
    /// <param name="tz">The time zone to convert into.</param>
    /// <returns>A string in the form <c>yyyy-MM-dd HH:mm:ss {tz}</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tz"/> is <see langword="null"/>.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToTzSortableSecondFormat(this DateTimeOffset value, TimeZoneInfo tz)
    {
        ArgumentNullException.ThrowIfNull(tz);

        DateTimeOffset converted = TimeZoneInfo.ConvertTime(value, tz);
        return FormatTimestamp(converted.DateTime, 19, ' ', tz.ToSimpleAbbreviation());
    }

    /// <summary>
    /// Converts to <paramref name="tz"/> and formats as <c>MMM d, yyyy</c>.
    /// </summary>
    /// <param name="value">The instant to format.</param>
    /// <param name="tz">The time zone to convert into.</param>
    /// <returns>A string in the form <c>MMM d, yyyy</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tz"/> is <see langword="null"/>.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToTzShortMonthDayYearFormat(this DateTimeOffset value, TimeZoneInfo tz)
    {
        ArgumentNullException.ThrowIfNull(tz);

        DateTimeOffset converted = TimeZoneInfo.ConvertTime(value, tz);
        return FormatMonth(converted.DateTime, abbreviated: true);
    }

    /// <summary>
    /// Converts to <paramref name="tz"/> and formats as <c>MMMM d, yyyy</c>.
    /// </summary>
    /// <param name="value">The instant to format.</param>
    /// <param name="tz">The time zone to convert into.</param>
    /// <returns>A string in the form <c>MMMM d, yyyy</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tz"/> is <see langword="null"/>.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToTzLongMonthDayYearFormat(this DateTimeOffset value, TimeZoneInfo tz)
    {
        ArgumentNullException.ThrowIfNull(tz);

        DateTimeOffset converted = TimeZoneInfo.ConvertTime(value, tz);
        return FormatMonth(converted.DateTime, abbreviated: false);
    }

    /// <summary>
    /// Converts to <paramref name="tz"/> and formats as <c>dddd, MMMM d, yyyy</c>.
    /// </summary>
    /// <param name="value">The instant to format.</param>
    /// <param name="tz">The time zone to convert into.</param>
    /// <returns>A string in the form <c>dddd, MMMM d, yyyy</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tz"/> is <see langword="null"/>.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToTzLongWeekdayMonthDayYearFormat(this DateTimeOffset value, TimeZoneInfo tz)
    {
        ArgumentNullException.ThrowIfNull(tz);

        DateTimeOffset converted = TimeZoneInfo.ConvertTime(value, tz);
        return FormatMonth(converted.DateTime, abbreviated: false, weekday: true);
    }

    /// <summary>
    /// Converts to <paramref name="tz"/> and formats as ISO-8601 without an offset and with second precision:
    /// <c>yyyy-MM-ddTHH:mm:ss</c>.
    /// </summary>
    /// <param name="value">The instant to format.</param>
    /// <param name="tz">The time zone to convert into.</param>
    /// <returns>A string in the form <c>yyyy-MM-ddTHH:mm:ss</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tz"/> is <see langword="null"/>.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToTzIso8601SecondFormat(this DateTimeOffset value, TimeZoneInfo tz)
    {
        ArgumentNullException.ThrowIfNull(tz);

        DateTimeOffset converted = TimeZoneInfo.ConvertTime(value, tz);
        return FormatTimestamp(converted.DateTime, 19, 'T');
    }

    /// <summary>
    /// Converts to <paramref name="tz"/> and formats as ISO-8601 without an offset and with millisecond precision:
    /// <c>yyyy-MM-ddTHH:mm:ss.fff</c>.
    /// </summary>
    /// <param name="value">The instant to format.</param>
    /// <param name="tz">The time zone to convert into.</param>
    /// <returns>A string in the form <c>yyyy-MM-ddTHH:mm:ss.fff</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tz"/> is <see langword="null"/>.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToTzIso8601MillisFormat(this DateTimeOffset value, TimeZoneInfo tz)
    {
        ArgumentNullException.ThrowIfNull(tz);

        DateTimeOffset converted = TimeZoneInfo.ConvertTime(value, tz);
        return FormatTimestamp(converted.DateTime, 23, 'T');
    }

    /// <summary>
    /// Converts to <paramref name="tz"/> and formats as <c>yyyy-MM-ddTHH:mm:ss.fffffff</c>.
    /// </summary>
    /// <param name="value">The instant to format.</param>
    /// <param name="tz">The time zone to convert into.</param>
    /// <returns>A string in the form <c>yyyy-MM-ddTHH:mm:ss.fffffff</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tz"/> is <see langword="null"/>.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToTzPreciseFormat(this DateTimeOffset value, TimeZoneInfo tz)
    {
        ArgumentNullException.ThrowIfNull(tz);

        DateTimeOffset converted = TimeZoneInfo.ConvertTime(value, tz);
        return converted.DateTime.ToString("O", _invDtf);
    }

    /// <summary>
    /// Converts to <paramref name="tz"/> and formats as a file-name friendly string:
    /// <c>yyyy-MM-dd--HH-mm-ss</c>.
    /// </summary>
    /// <param name="value">The instant to format.</param>
    /// <param name="tz">The time zone to convert into.</param>
    /// <returns>A file-name friendly timestamp string.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tz"/> is <see langword="null"/>.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToTzFileName(this DateTimeOffset value, TimeZoneInfo tz)
    {
        ArgumentNullException.ThrowIfNull(tz);

        DateTimeOffset converted = TimeZoneInfo.ConvertTime(value, tz);
        return converted.ToFileName();
    }

    /// <summary>
    /// Converts to <paramref name="tz"/> and formats as a file-name friendly string with millisecond precision:
    /// <c>yyyy-MM-dd--HH-mm-ss-fff</c>.
    /// </summary>
    /// <param name="value">The instant to format.</param>
    /// <param name="tz">The time zone to convert into.</param>
    /// <returns>A file-name friendly timestamp string with millisecond precision.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tz"/> is <see langword="null"/>.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToTzFileNameMillis(this DateTimeOffset value, TimeZoneInfo tz)
    {
        ArgumentNullException.ThrowIfNull(tz);

        DateTimeOffset converted = TimeZoneInfo.ConvertTime(value, tz);
        return converted.ToFileNameMillis();
    }

    /// <summary>
    /// Does not convert. Formats as <c>MM/dd/yyyy h:mm:ss tt {tz}</c> using the abbreviation from <paramref name="tz"/>.
    /// </summary>
    /// <remarks>
    /// This method assumes <paramref name="value"/> already represents the desired local time.
    /// The supplied <paramref name="tz"/> is used only for its abbreviation.
    /// </remarks>
    /// <param name="value">The value to format. No conversion is performed.</param>
    /// <param name="tz">The time zone used only for its abbreviation.</param>
    /// <returns>A string in the form <c>MM/dd/yyyy h:mm:ss tt {tz}</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tz"/> is <see langword="null"/>.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToDateTimeFormatAsTz(this DateTimeOffset value, TimeZoneInfo tz)
    {
        ArgumentNullException.ThrowIfNull(tz);

        return FormatClock(value.DateTime, includeDate: true, use24Hour: false, minutes: true, seconds: true, tz.ToSimpleAbbreviation());
    }

    /// <summary>
    /// Converts to <paramref name="tz"/> and formats as <c>MM/dd/yyyy h:mm:ss tt {tz}</c>.
    /// </summary>
    /// <param name="value">The instant to format.</param>
    /// <param name="tz">The time zone to convert into.</param>
    /// <returns>A string in the form <c>MM/dd/yyyy h:mm:ss tt {tz}</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tz"/> is <see langword="null"/>.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToTzDateTimeFormat(this DateTimeOffset value, TimeZoneInfo tz) =>
        value.ToTzDateHourMinuteSecondFormat(tz);

    /// <summary>
    /// Formats as <c>MM-dd-yyyy</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A string in the form <c>MM-dd-yyyy</c>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ToMonthFirstDateFormat(this DateTimeOffset value) =>
        value.ToDateDashFormat();
}
