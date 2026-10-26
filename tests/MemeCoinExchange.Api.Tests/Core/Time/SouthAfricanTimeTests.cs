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
}
