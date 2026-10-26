using MemeCoinExchange.Core.Money;
using MemeCoinExchange.Features.Coins;

namespace MemeCoinExchange.Tests.Features.Coins;

public sealed class PriceChartAxesTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 14, 12, 0, 0, TimeSpan.Zero);

    /// <summary>A Price of <paramref name="cents"/> a Coin.</summary>
    private static Price CentsPerCoin(long cents) => Price.Of(Rand.FromCents(cents), CoinAmount.FromMillionths(1_000_000));

    public static TheoryData<string, double> PlottedPrices => new()
    {
        { "0", 0 },
        { "1000000000000000000", 1 },
        { "500000000000000000", 0.5 },
        { "1234000000000000000000", 1234 },
        { "1", 1e-18 },
    };

    [Theory]
    [MemberData(nameof(PlottedPrices))]
    public void Plots_a_price_as_a_number_of_rand(string units, double rand) =>
        Assert.Equal(rand, PriceChartAxes.Plotted(Price.FromUnits(Int128.Parse(units, System.Globalization.CultureInfo.InvariantCulture))));

    [Fact]
    public void Spans_the_prices_in_round_steps()
    {
        var ticks = PriceChartAxes.PriceTicks([CentsPerCoin(250), CentsPerCoin(276), CentsPerCoin(391), CentsPerCoin(367)]);

        Assert.Equal(["R2.50", "R3.00", "R3.50", "R4.00"], ticks.Select(tick => tick.Label));
        Assert.Equal([2.5, 3, 3.5, 4], ticks.Select(tick => tick.Value));
    }

    [Fact]
    public void Gives_a_flat_line_room_above_and_below()
    {
        var ticks = PriceChartAxes.PriceTicks([CentsPerCoin(250), CentsPerCoin(250)]);

        Assert.Equal(["R2.20", "R2.40", "R2.60", "R2.80"], ticks.Select(tick => tick.Label));
    }

    [Fact]
    public void Labels_prices_under_r1_to_their_significant_figures()
    {
        var woof = Price.Of(Rand.FromCents(10_000), CoinAmount.FromMillionths(200_000_000_000));

        var ticks = PriceChartAxes.PriceTicks([woof]);

        Assert.Equal(["R0.00045", "R0.0005", "R0.00055"], ticks.Select(tick => tick.Label));
    }

    [Fact]
    public void Never_steps_finer_than_the_price_format_can_tell_apart()
    {
        var almostSame = Price.FromUnits(CentsPerCoin(367).Units + 2_000_000_000_000_000);

        var ticks = PriceChartAxes.PriceTicks([CentsPerCoin(367), almostSame]);

        Assert.Equal(["R3.67", "R3.68"], ticks.Select(tick => tick.Label));
    }

    [Fact]
    public void Ticks_24_hours_every_4_hours_on_the_hour()
    {
        var ticks = PriceChartAxes.TimeTicks(Now.AddHours(-24), Now);

        Assert.Equal(["16:00", "20:00", "00:00", "04:00", "08:00", "12:00"], ticks.Select(tick => tick.Label));
        Assert.Equal(new DateTimeOffset(2026, 3, 13, 14, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds(), ticks[0].Value);
    }

    [Fact]
    public void Ticks_7_days_at_each_midnight()
    {
        var ticks = PriceChartAxes.TimeTicks(Now.AddDays(-7), Now);

        Assert.Equal(
            ["08 Mar", "09 Mar", "10 Mar", "11 Mar", "12 Mar", "13 Mar", "14 Mar"],
            ticks.Select(tick => tick.Label));
        Assert.Equal(new DateTimeOffset(2026, 3, 7, 22, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds(), ticks[0].Value);
    }

    [Fact]
    public void Ticks_30_days_every_5_days()
    {
        var ticks = PriceChartAxes.TimeTicks(Now.AddDays(-30), Now);

        Assert.Equal(
            ["13 Feb", "18 Feb", "23 Feb", "28 Feb", "05 Mar", "10 Mar"],
            ticks.Select(tick => tick.Label));
    }

    [Fact]
    public void Ticks_a_short_span_as_times_of_day_whatever_the_range()
    {
        var ticks = PriceChartAxes.TimeTicks(Now.AddHours(-3), Now);

        Assert.Equal(["11:00", "12:00", "13:00", "14:00"], ticks.Select(tick => tick.Label));
    }

    [Fact]
    public void Ticks_a_single_instant_once_when_it_falls_on_the_hour() =>
        Assert.Equal(["14:00"], PriceChartAxes.TimeTicks(Now, Now).Select(tick => tick.Label));
}
