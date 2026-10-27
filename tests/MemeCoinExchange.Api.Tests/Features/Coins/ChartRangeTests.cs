using MemeCoinExchange.Features.Coins;

namespace MemeCoinExchange.Tests.Features.Coins;

public sealed class ChartRangeTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 14, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("24h")]
    [InlineData("7d")]
    [InlineData("30d")]
    [InlineData("all")]
    public void Parse_takes_each_range(string key) => Assert.Equal(key, ChartRange.Parse(key).Key);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1h")]
    [InlineData("7D")]
    [InlineData("forever")]
    public void Parse_falls_back_to_7d(string? value)
    {
        Assert.Same(ChartRange.Last7Days, ChartRange.Parse(value));
        Assert.Same(ChartRange.Last7Days, ChartRange.Default);
    }

    [Theory]
    [InlineData("24h", "2026-03-13T12:00:00Z")]
    [InlineData("7d", "2026-03-07T12:00:00Z")]
    [InlineData("30d", "2026-02-12T12:00:00Z")]
    public void A_range_starts_its_length_before_now(string key, string start) =>
        Assert.Equal(
            DateTimeOffset.Parse(start, System.Globalization.CultureInfo.InvariantCulture),
            ChartRange.Parse(key).StartBefore(Now));

    [Fact]
    public void All_has_no_start_of_its_own() => Assert.Null(ChartRange.AllTime.StartBefore(Now));

    [Fact]
    public void The_picker_lists_the_ranges_in_order_with_their_labels() =>
        Assert.Equal(
            [("24h", "24H"), ("7d", "7D"), ("30d", "30D"), ("all", "All")],
            ChartRange.Options.Select(range => (range.Key, range.Label)));
}
