using MemeCoinExchange.Features.Coins;

namespace MemeCoinExchange.Tests.Features.Coins;

/// <summary>
/// The Price history itself, asked of the service that builds it: Range windowing, the Price in effect when a Range
/// begins, and where a series ends. Each step reads as its instant and its formatted Price.
/// </summary>
public sealed class PriceSeriesServiceTests
{
    private static readonly DateTimeOffset Now = TestExchange.Now;

    private static DateTimeOffset DaysAgo(int days) => Now.AddDays(-days);

    private static DateTimeOffset HoursAgo(int hours) => Now.AddHours(-hours);

    /// <summary>BRAAI, created 40 days ago, with a Buy 10 days ago (R2.76), a bigger Buy 2 days ago (R3.91) and a Sell
    /// 12 hours ago (R3.67).</summary>
    private static async Task<BraaiExchange> StartWithHistoryAsync()
    {
        var braai = await BraaiExchange.StartAsync(DaysAgo(40));
        await braai.Exchange.BuyAsync(braai.Bob, "BRAAI", "100", DaysAgo(10));
        await braai.Exchange.BuyAsync(braai.Bob, "BRAAI", "400", DaysAgo(2));
        await braai.Exchange.SellAsync(braai.Bob, "BRAAI", "20", HoursAgo(12));
        return braai;
    }

    private static Task<PriceSeries> SeriesOfAsync(BraaiExchange braai, ChartRange range, int? coinId = null) =>
        braai.Exchange.WithServiceAsync<PriceSeriesService, PriceSeries>(series =>
            series.GetAsync(coinId ?? braai.Braai.Id, range, Now, TestContext.Current.CancellationToken));

    private static List<(DateTimeOffset, string)> StepsOf(PriceSeries series) =>
        [.. series.Points.Select(point => (point.At, point.Price.ToString()))];

    [Fact]
    public async Task Throws_for_a_coin_id_that_has_no_row()
    {
        await using var braai = await StartWithHistoryAsync();
        var missing = braai.Braai.Id + 1_000;

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            SeriesOfAsync(braai, ChartRange.Last7Days, missing));

        Assert.Equal($"No Coin has id {missing}", thrown.Message);
    }

    [Fact]
    public async Task All_steps_from_the_coins_creation_through_every_order_to_now()
    {
        await using var braai = await StartWithHistoryAsync();

        var series = await SeriesOfAsync(braai, ChartRange.AllTime);

        Assert.True(series.HasOrders);
        Assert.Equal(
            [(DaysAgo(40), "R2.50"), (DaysAgo(10), "R2.76"), (DaysAgo(2), "R3.91"), (HoursAgo(12), "R3.67"), (Now, "R3.67")],
            StepsOf(series));
    }

    [Fact]
    public async Task Starts_30d_at_the_range_because_the_coin_is_older_than_it()
    {
        await using var braai = await StartWithHistoryAsync();

        Assert.Equal(
            [(DaysAgo(30), "R2.50"), (DaysAgo(10), "R2.76"), (DaysAgo(2), "R3.91"), (HoursAgo(12), "R3.67"), (Now, "R3.67")],
            StepsOf(await SeriesOfAsync(braai, ChartRange.Last30Days)));
    }

    [Fact]
    public async Task Starts_7d_at_the_price_recorded_by_the_order_before_the_range()
    {
        await using var braai = await StartWithHistoryAsync();

        Assert.Equal(
            [(DaysAgo(7), "R2.76"), (DaysAgo(2), "R3.91"), (HoursAgo(12), "R3.67"), (Now, "R3.67")],
            StepsOf(await SeriesOfAsync(braai, ChartRange.Last7Days)));
    }

    [Fact]
    public async Task Starts_24h_at_the_price_recorded_by_the_order_before_the_range()
    {
        await using var braai = await StartWithHistoryAsync();

        Assert.Equal(
            [(HoursAgo(24), "R3.91"), (HoursAgo(12), "R3.67"), (Now, "R3.67")],
            StepsOf(await SeriesOfAsync(braai, ChartRange.Last24Hours)));
    }

    [Fact]
    public async Task Is_flat_at_the_starting_price_while_the_coin_has_no_orders()
    {
        await using var braai = await BraaiExchange.StartAsync(DaysAgo(40));

        var series = await SeriesOfAsync(braai, ChartRange.Last7Days);

        Assert.False(series.HasOrders);
        Assert.Equal([(DaysAgo(7), "R2.50"), (Now, "R2.50")], StepsOf(series));
    }

    [Fact]
    public async Task Starts_at_the_coins_creation_when_it_is_newer_than_the_range()
    {
        await using var braai = await BraaiExchange.StartAsync(HoursAgo(3));

        var series = await SeriesOfAsync(braai, ChartRange.Last7Days);

        Assert.False(series.HasOrders);
        Assert.Equal([(HoursAgo(3), "R2.50"), (Now, "R2.50")], StepsOf(series));
    }

    [Fact]
    public async Task Leaves_out_orders_placed_after_now()
    {
        await using var braai = await BraaiExchange.StartAsync(DaysAgo(1));
        await braai.Exchange.BuyAsync(braai.Bob, "BRAAI", "100", Now.AddHours(1));

        var series = await SeriesOfAsync(braai, ChartRange.Last7Days);

        Assert.False(series.HasOrders);
        Assert.Equal([(DaysAgo(1), "R2.50"), (Now, "R2.50")], StepsOf(series));
    }

    [Fact]
    public async Task By_coin_gives_each_coin_its_own_series_and_skips_unknown_ids()
    {
        await using var braai = await StartWithHistoryAsync();
        var woof = await braai.Exchange.CreateCoinAsync(
            braai.Bob, "Woof", "WOOF", "🐶", supplyCoins: 250_000, startingLiquidityRand: 100, at: HoursAgo(3));
        var missing = woof.Id + 1_000;

        var series = await braai.Exchange.WithServiceAsync<PriceSeriesService, IReadOnlyDictionary<int, PriceSeries>>(
            prices => prices.GetByCoinAsync(
                [braai.Braai.Id, woof.Id, missing], ChartRange.Last24Hours, Now, TestContext.Current.CancellationToken));

        Assert.Equal([braai.Braai.Id, woof.Id], series.Keys.Order());
        Assert.Equal(
            [(HoursAgo(24), "R3.91"), (HoursAgo(12), "R3.67"), (Now, "R3.67")],
            StepsOf(series[braai.Braai.Id]));
        Assert.Equal([(HoursAgo(3), "R0.0005"), (Now, "R0.0005")], StepsOf(series[woof.Id]));
    }

    [Fact]
    public async Task By_coin_answers_nothing_for_no_coins()
    {
        await using var braai = await BraaiExchange.StartAsync();

        var series = await braai.Exchange.WithServiceAsync<PriceSeriesService, IReadOnlyDictionary<int, PriceSeries>>(
            prices => prices.GetByCoinAsync([], ChartRange.AllTime, Now, TestContext.Current.CancellationToken));

        Assert.Empty(series);
    }

    [Fact]
    public async Task A_delisted_coins_series_ends_at_delisted_at_rather_than_at_now()
    {
        await using var braai = await StartWithHistoryAsync();
        await braai.Exchange.DelistAsync("BRAAI", HoursAgo(6));

        Assert.Equal(
            [(DaysAgo(40), "R2.50"), (DaysAgo(10), "R2.76"), (DaysAgo(2), "R3.91"), (HoursAgo(12), "R3.67"), (HoursAgo(6), "R3.67")],
            StepsOf(await SeriesOfAsync(braai, ChartRange.AllTime)));
    }

    [Fact]
    public async Task Holds_the_price_flat_across_the_delisted_spell_with_no_gap_once_trading_resumes()
    {
        await using var braai = await StartWithHistoryAsync();
        await braai.Exchange.DelistAsync("BRAAI", HoursAgo(6));
        await braai.Exchange.RelistAsync("BRAAI");
        await braai.Exchange.BuyAsync(braai.Bob, "BRAAI", "100", HoursAgo(1));

        // One unbroken run of steps. The last Buy leaves R2,524.25 over 633.854433 Coins, so R3.98.
        Assert.Equal(
            [(HoursAgo(24), "R3.91"), (HoursAgo(12), "R3.67"), (HoursAgo(1), "R3.98"), (Now, "R3.98")],
            StepsOf(await SeriesOfAsync(braai, ChartRange.Last24Hours)));
    }

    [Fact]
    public async Task Runs_the_series_to_now_again_once_the_coin_is_relisted()
    {
        await using var braai = await StartWithHistoryAsync();
        await braai.Exchange.DelistAsync("BRAAI", HoursAgo(6));
        await braai.Exchange.RelistAsync("BRAAI");

        Assert.Equal((Now, "R3.67"), StepsOf(await SeriesOfAsync(braai, ChartRange.AllTime))[^1]);
    }
}
