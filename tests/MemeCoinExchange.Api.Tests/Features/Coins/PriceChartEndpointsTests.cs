using System.Net.Http.Json;

namespace MemeCoinExchange.Tests.Features.Coins;

/// <summary>The Coin page's Price chart over HTTP, as the web app receives it: ready to plot, every label made.</summary>
public sealed class PriceChartEndpointsTests
{
    private sealed record CoinPage(Chart Chart);

    private sealed record Chart(
        string Range,
        List<RangeOption> Ranges,
        bool HasOrders,
        List<Point> Points,
        List<Tick> TimeTicks,
        List<Tick> PriceTicks,
        long? DelistedAt);

    private sealed record RangeOption(string Range, string Label);

    private sealed record Point(long At, double Rand, string Time, string Price);

    private sealed record Tick(double Value, string Label);

    private static readonly DateTimeOffset Now = TestExchange.Now;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private static DateTimeOffset DaysAgo(int days) => Now.AddDays(-days);

    private static DateTimeOffset HoursAgo(int hours) => Now.AddHours(-hours);

    private static async Task<Chart> ChartOfAsync(BraaiExchange braai, string search = "")
    {
        var page = await braai.Exchange.CreateClient("bob")
            .GetFromJsonAsync<CoinPage>($"/api/coins/BRAAI{search}", Cancellation);
        return page!.Chart;
    }

    private static List<(DateTimeOffset, string)> StepsOf(Chart chart) =>
        [.. chart.Points.Select(point => (DateTimeOffset.FromUnixTimeMilliseconds(point.At), point.Price))];

    [Fact]
    public async Task A_new_coin_plots_one_point_at_its_starting_price_with_the_range_picker_and_axes()
    {
        await using var braai = await BraaiExchange.StartAsync();

        var chart = await ChartOfAsync(braai);

        Assert.Equal("7d", chart.Range);
        Assert.Equal(
            [new("24h", "24H"), new("7d", "7D"), new("30d", "30D"), new("all", "All")],
            chart.Ranges);
        Assert.False(chart.HasOrders);
        // Created this very moment, so the series is the one point.
        Assert.Equal([new Point(Now.ToUnixTimeMilliseconds(), 2.5, "14 Mar 2026, 14:00", "R2.50")], chart.Points);
        Assert.Equal([new Tick(Now.ToUnixTimeMilliseconds(), "14:00")], chart.TimeTicks);
        Assert.Equal(["R2.20", "R2.40", "R2.60", "R2.80"], chart.PriceTicks.Select(tick => tick.Label));
        Assert.Null(chart.DelistedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("?range=")]
    [InlineData("?range=1h")]
    [InlineData("?range=7D")]
    public async Task Shows_7d_when_the_range_is_missing_or_unknown(string search)
    {
        await using var braai = await BraaiExchange.StartAsync(DaysAgo(40));

        var chart = await ChartOfAsync(braai, search);

        Assert.Equal("7d", chart.Range);
        Assert.Equal([(DaysAgo(7), "R2.50"), (Now, "R2.50")], StepsOf(chart));
    }

    public static TheoryData<string, string[]> RangesStartingBeforeTheOrders => new()
    {
        { "24h", ["-24h R3.91", "-12h R3.67", "now R3.67"] },
        { "7d", ["-168h R2.76", "-48h R3.91", "-12h R3.67", "now R3.67"] },
        { "30d", ["-720h R2.50", "-240h R2.76", "-48h R3.91", "-12h R3.67", "now R3.67"] },
        { "all", ["-960h R2.50", "-240h R2.76", "-48h R3.91", "-12h R3.67", "now R3.67"] },
    };

    /// <summary>
    /// BRAAI created 40 days ago, with a Buy 10 days ago (R2.76), a bigger Buy 2 days ago (R3.91) and a Sell 12 hours
    /// ago (R3.67). A Range that starts after an Order starts at the Price that Order recorded.
    /// </summary>
    [Theory]
    [MemberData(nameof(RangesStartingBeforeTheOrders))]
    public async Task Each_range_starts_at_the_price_in_effect_when_it_begins(string range, string[] steps)
    {
        await using var braai = await BraaiExchange.StartAsync(DaysAgo(40));
        await braai.Exchange.BuyAsync(braai.Bob, "BRAAI", "100", DaysAgo(10));
        await braai.Exchange.BuyAsync(braai.Bob, "BRAAI", "400", DaysAgo(2));
        await braai.Exchange.SellAsync(braai.Bob, "BRAAI", "20", HoursAgo(12));

        var chart = await ChartOfAsync(braai, $"?range={range}");

        Assert.Equal(range, chart.Range);
        Assert.True(chart.HasOrders);
        Assert.Equal(steps, Relative(chart));
    }

    [Theory]
    [InlineData("24h")]
    [InlineData("7d")]
    [InlineData("30d")]
    [InlineData("all")]
    public async Task Each_range_starts_at_the_coins_creation_when_it_is_newer(string range)
    {
        await using var braai = await BraaiExchange.StartAsync(HoursAgo(3));
        await braai.Exchange.BuyAsync(braai.Bob, "BRAAI", "100", HoursAgo(1));

        var chart = await ChartOfAsync(braai, $"?range={range}");

        Assert.Equal(["-3h R2.50", "-1h R2.76", "now R2.76"], Relative(chart));
        Assert.Equal(["11:00", "12:00", "13:00", "14:00"], chart.TimeTicks.Select(tick => tick.Label));
    }

    [Theory]
    [InlineData("24h", "-24h")]
    [InlineData("7d", "-168h")]
    [InlineData("30d", "-720h")]
    [InlineData("all", "-960h")]
    public async Task Each_range_is_flat_at_the_starting_price_while_there_are_no_orders(string range, string start)
    {
        await using var braai = await BraaiExchange.StartAsync(DaysAgo(40));

        var chart = await ChartOfAsync(braai, $"?range={range}");

        Assert.False(chart.HasOrders);
        Assert.Equal([$"{start} R2.50", "now R2.50"], Relative(chart));
    }

    [Fact]
    public async Task Has_orders_even_when_none_fall_inside_the_range()
    {
        await using var braai = await BraaiExchange.StartAsync(DaysAgo(40));
        await braai.Exchange.BuyAsync(braai.Bob, "BRAAI", "100", DaysAgo(10));

        var chart = await ChartOfAsync(braai, "?range=24h");

        Assert.True(chart.HasOrders);
        Assert.Equal(["-24h R2.76", "now R2.76"], Relative(chart));
    }

    [Fact]
    public async Task Plots_each_price_as_a_number_of_rand_with_its_time_for_the_tooltip()
    {
        await using var braai = await BraaiExchange.StartAsync(HoursAgo(48));
        await braai.Exchange.BuyAsync(braai.Bob, "BRAAI", "100", HoursAgo(24));

        var chart = await ChartOfAsync(braai);

        // The same steps the chart labels R2.50 and R2.76, as plottable numbers.
        Assert.Collection(
            chart.Points,
            point => Assert.Equal(2.5, point.Rand, 5),
            point => Assert.Equal(2.75625, point.Rand, 5),
            point => Assert.Equal(2.75625, point.Rand, 5));
        Assert.Equal(
            ["12 Mar 2026, 14:00", "13 Mar 2026, 14:00", "14 Mar 2026, 14:00"],
            chart.Points.Select(point => point.Time));
        Assert.Equal(["R2.50", "R2.60", "R2.70", "R2.80"], chart.PriceTicks.Select(tick => tick.Label));
        Assert.Equal(["13 Mar", "14 Mar"], chart.TimeTicks.Select(tick => tick.Label));
    }

    [Fact]
    public async Task Marks_where_a_coin_was_delisted_and_ends_its_line_there()
    {
        await using var braai = await BraaiExchange.StartAsync(HoursAgo(48));
        await braai.Exchange.DelistAsync("BRAAI", HoursAgo(6));

        var chart = await ChartOfAsync(braai, "?range=24h");

        Assert.Equal(HoursAgo(6).ToUnixTimeMilliseconds(), chart.DelistedAt);
        Assert.Equal(["-24h R2.50", "-6h R2.50"], Relative(chart));
    }

    [Fact]
    public async Task Has_no_marker_for_a_coin_delisted_before_the_range_began()
    {
        await using var braai = await BraaiExchange.StartAsync(DaysAgo(40));
        await braai.Exchange.DelistAsync("BRAAI", DaysAgo(2));

        var chart = await ChartOfAsync(braai, "?range=24h");

        Assert.Null(chart.DelistedAt);
    }

    [Fact]
    public async Task A_relisted_coins_line_runs_on_to_now_with_no_marker()
    {
        await using var braai = await BraaiExchange.StartAsync(HoursAgo(48));
        await braai.Exchange.DelistAsync("BRAAI", HoursAgo(6));
        await braai.Exchange.RelistAsync("BRAAI");
        await braai.Exchange.BuyAsync(braai.Bob, "BRAAI", "100", HoursAgo(1));

        var chart = await ChartOfAsync(braai, "?range=24h");

        Assert.Null(chart.DelistedAt);
        Assert.Equal(["-24h R2.50", "-1h R2.76", "now R2.76"], Relative(chart));
    }

    /// <summary>Each step as its hours before now and its Price, e.g. <c>-12h R3.67</c>, for a readable assertion.</summary>
    private static string[] Relative(Chart chart) =>
        [.. StepsOf(chart).Select(step => step.Item1 == Now
            ? $"now {step.Item2}"
            : $"-{(Now - step.Item1).TotalHours}h {step.Item2}")];
}
