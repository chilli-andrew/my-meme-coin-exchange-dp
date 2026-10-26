using MemeCoinExchange.Core.Time;

namespace MemeCoinExchange.Tests.Core.Time;

public sealed class SouthAfricanTimeTests
{
    [Theory]
    [InlineData("2026-03-14T08:05:00Z", "14 Mar 2026, 10:05")]
    [InlineData("2026-01-05T10:00:00Z", "05 Jan 2026, 12:00")]
    [InlineData("2026-09-05T10:00:00Z", "05 Sept 2026, 12:00")]
    [InlineData("2026-12-31T22:30:00Z", "01 Jan 2027, 00:30")]
    [InlineData("2026-03-14T10:05:00+02:00", "14 Mar 2026, 10:05")]
    public void Writes_the_day_month_year_and_24_hour_time_in_south_african_time(string instant, string expected) =>
        Assert.Equal(expected, SouthAfricanTime.Format(DateTimeOffset.Parse(instant, System.Globalization.CultureInfo.InvariantCulture)));

    [Theory]
    [InlineData("2026-03-14T08:05:00Z", "10:05")]
    [InlineData("2026-03-13T22:00:00Z", "00:00")]
    public void Writes_the_time_of_day_alone(string instant, string expected) =>
        Assert.Equal(expected, SouthAfricanTime.FormatTimeOfDay(Parse(instant)));

    [Theory]
    [InlineData("2026-03-05T12:00:00Z", "05 Mar")]
    [InlineData("2026-09-15T12:00:00Z", "15 Sept")]
    [InlineData("2026-03-13T22:30:00Z", "14 Mar")]
    public void Writes_the_day_and_month_alone(string instant, string expected) =>
        Assert.Equal(expected, SouthAfricanTime.FormatDay(Parse(instant)));

    [Theory]
    [InlineData("2026-03-14T12:00:00Z", "2026-03-13T22:00:00Z")]
    [InlineData("2026-03-13T21:59:00Z", "2026-03-12T22:00:00Z")]
    public void Finds_the_south_african_midnight_a_day_starts_at(string instant, string midnight) =>
        Assert.Equal(Parse(midnight), SouthAfricanTime.StartOfDay(Parse(instant)));

    private static DateTimeOffset Parse(string instant) =>
        DateTimeOffset.Parse(instant, System.Globalization.CultureInfo.InvariantCulture);
}
