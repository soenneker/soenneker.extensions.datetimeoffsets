using System;
using AwesomeAssertions;
using Soenneker.Extensions.DateTimeOffsets;
using Soenneker.Tests.Unit;

namespace Soenneker.Extensions.DateTimeOffsets.Tests;

public sealed class DateTimeOffsetExtensionFormatTests : UnitTest
{
    private static TimeZoneInfo GetEastern() =>
        TimeZoneInfo.FindSystemTimeZoneById("America/New_York");

    [Test]
    public void Month_labels_preserve_padding_and_the_requested_calendar_day()
    {
        var value = new DateTimeOffset(2024, 9, 25, 0, 15, 0, TimeSpan.FromHours(14));
        value.ToLongWeekdayMonthDayYearFormat().Should().Be("Wednesday, September 25, 2024");
        value.ToTzLongWeekdayMonthDayYearFormat(TimeZoneInfo.Utc).Should().Be("Tuesday, September 24, 2024");
        DateTimeOffset.MinValue.ToShortMonthDayYearString().Should().Be("Jan 01, 0001");
        DateTimeOffset.MinValue.ToShortMonthDayYearFormat().Should().Be("Jan 1, 0001");
    }

    [Test]
    public void ToTzHourFormat_throws_when_tz_is_null()
    {
        var dto = new DateTimeOffset(2024, 6, 15, 14, 30, 0, TimeSpan.Zero);
        Assert.Throws<ArgumentNullException>(() => dto.ToTzHourFormat(null!));
    }

    [Test]
    public void ToPreciseFormat_handles_DateTimeOffset_MinValue()
    {
        var dto = DateTimeOffset.MinValue;
        string result = dto.ToPreciseFormat();
        result.Should().Contain("0001-01-01");
    }

    [Test]
    public void ToPreciseFormat_handles_DateTimeOffset_MaxValue()
    {
        var dto = DateTimeOffset.MaxValue;
        string result = dto.ToPreciseFormat();
        result.Should().Contain("9999-12-31");
    }

    [Test]
    public void ToMonthFirstDateFormat_midnight()
    {
        var dto = new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero);
        dto.ToMonthFirstDateFormat().Should().Be("01-01-2024");
    }

    [Test]
    public void ToPreciseUtcFormat_preserves_instant_across_offset()
    {
        var utc = new DateTimeOffset(2024, 6, 15, 12, 0, 0, TimeSpan.Zero);
        var est = new DateTimeOffset(2024, 6, 15, 8, 0, 0, TimeSpan.FromHours(-4));
        est.ToPreciseUtcFormat().Should().Be(utc.ToPreciseUtcFormat());
    }

    [Test]
    public void ToIso8601_and_ToWebString_are_equal()
    {
        var dto = new DateTimeOffset(2024, 3, 2, 10, 30, 45, 123, TimeSpan.Zero);
        dto.ToWebString().Should().Be(dto.ToIso8601());
    }

    [Test]
    public void ToIso8601_has_Z_suffix()
    {
        var dto = new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.FromHours(5));
        string result = dto.ToIso8601();
        result.Should().EndWith("Z");
    }

    [Test]
    public void ToTzDateTimeFormat_throws_when_tz_is_null()
    {
        var dto = new DateTimeOffset(2024, 6, 15, 12, 0, 0, TimeSpan.Zero);
        Assert.Throws<ArgumentNullException>(() => dto.ToTzDateTimeFormat(null!));
    }

    [Test]
    public void ToTzDateFormat_converts_to_target_zone()
    {
        var utc = new DateTimeOffset(2024, 6, 16, 3, 0, 0, TimeSpan.Zero); // 16th 03:00 UTC
        TimeZoneInfo tz = GetEastern();
        string result = utc.ToTzDateFormat(tz);
        // In EDT (UTC-4), 03:00 UTC = 23:00 on 15th
        result.Should().Be("06/15/2024");
    }

    [Test]
    public void ToTzDateHourFormat_throws_when_tz_is_null()
    {
        var dto = new DateTimeOffset(2024, 6, 15, 12, 0, 0, TimeSpan.Zero);
        Assert.Throws<ArgumentNullException>(() => dto.ToTzDateHourFormat(null!));
    }

    [Test]
    public void ToDateTimeFormatAsTz_throws_when_tz_is_null()
    {
        var dto = new DateTimeOffset(2024, 6, 15, 12, 0, 0, TimeSpan.Zero);
        Assert.Throws<ArgumentNullException>(() => dto.ToDateTimeFormatAsTz(null!));
    }

    [Test]
    public void ToUtcDateTimeFormat_contains_UTC()
    {
        var dto = new DateTimeOffset(2024, 6, 15, 12, 0, 0, TimeSpan.FromHours(-4));
        string result = dto.ToUtcDateTimeFormat();
        result.Should().Contain("UTC");
    }

    [Test]
    public void ToTzFileName_throws_when_tz_is_null()
    {
        var dto = new DateTimeOffset(2024, 6, 15, 12, 0, 0, TimeSpan.Zero);
        Assert.Throws<ArgumentNullException>(() => dto.ToTzFileName(null!));
    }

    [Test]
    public void ToFileName_has_no_spaces_or_colons()
    {
        var dto = new DateTimeOffset(2024, 6, 15, 12, 30, 45, TimeSpan.Zero);
        string result = dto.ToFileName();
        result.Should().NotContain(" ");
        result.Should().NotContain(":");
        result.Should().Contain("--");
    }

    [Test]
    public void ToShortMonthDayYearString_invariant_month_name()
    {
        var dto = new DateTimeOffset(2024, 3, 2, 0, 0, 0, TimeSpan.Zero);
        string result = dto.ToShortMonthDayYearString();
        result.Should().StartWith("Mar");
    }

    [Test]
    public void ToLongMonthDayYearString_invariant_month_name()
    {
        var dto = new DateTimeOffset(2024, 3, 2, 0, 0, 0, TimeSpan.Zero);
        string result = dto.ToLongMonthDayYearString();
        result.Should().StartWith("March");
    }

    [Test]
    public void ToTzHourFormat_noon_in_UTC_shows_12_PM()
    {
        var dto = new DateTimeOffset(2024, 6, 15, 12, 0, 0, TimeSpan.Zero);
        string result = dto.ToTzHourFormat(TimeZoneInfo.Utc);
        result.Should().Contain("12");
        result.Should().Contain("PM");
    }

    [Test]
    public void ToTzHourFormat_midnight_in_UTC_shows_12_AM()
    {
        var dto = new DateTimeOffset(2024, 6, 16, 0, 0, 0, TimeSpan.Zero);
        string result = dto.ToTzHourFormat(TimeZoneInfo.Utc);
        result.Should().Contain("12");
        result.Should().Contain("AM");
    }

    [Test]
    public void Invariant_labels_keep_local_and_UTC_components_distinct()
    {
        var value = new DateTimeOffset(2024, 3, 1, 0, 5, 9, TimeSpan.FromMinutes(345)).AddTicks(1234567);
        value.ToFileNameMillis().Should().Be("2024-03-01--00-05-09-123");
        value.ToIso8601().Should().Be("2024-02-29T18:20:09.123Z");
        value.ToPreciseFormat().Should().Be("2024-03-01T00:05:09.1234567");
        value.ToDateHourMinuteSecondFormat().Should().Be("03/01/2024 12:05:09 AM");
        value.To24HourFormat().Should().Be("00");
    }
}
