using MemeCoinExchange.Core.Money;
using MemeCoinExchange.Features.Coins;

namespace MemeCoinExchange.Tests.Features.Coins;

public sealed class CoinOrderingTests
{
    /// <summary>
    /// Three Coins whose order differs for every column:
    /// BRAAI: 🔥, "Braai Coin", R125.00, -5.00%, by @dave;
    /// WOOF: 🐕, "Woof", R2.50, 0.00%, by @bob;
    /// ZEBRA: 🦓, "Mielie", R0.04167, +41.72%, by @chloe.
    /// </summary>
    private static readonly CoinRow Woof =
        new("🐕", "Woof", "WOOF", Price.FromUnits(2_500_000), Percent.Zero, "bob");

    private static List<CoinRow> ThreeCoins() =>
    [
        Woof,
        new("🔥", "Braai Coin", "BRAAI", Price.FromUnits(125_000_000), Percent.FromHundredths(-500), "dave"),
        new("🦓", "Mielie", "ZEBRA", Price.FromUnits(41_670), Percent.FromHundredths(4_172), "chloe"),
    ];

    private static string[] OrderedBy(string sort, string dir, List<CoinRow>? rows = null)
    {
        rows ??= ThreeCoins();
        CoinOrdering.Parse(sort, dir).Sort(rows);
        return [.. rows.Select(row => row.Ticker)];
    }

    [Fact]
    public void Names_every_column_the_page_sorts_by_in_the_order_it_shows_them() =>
        Assert.Equal(
            ["emoji", "name", "ticker", "price", "change", "creator"],
            CoinColumn.All.Select(column => column.Sort));

    [Fact]
    public void Lines_up_only_the_figures_on_the_right() =>
        Assert.Equal(
            ["price", "change"],
            CoinColumn.All.Where(column => column.IsNumeric).Select(column => column.Sort));

    [Fact]
    public void Labels_the_change_column_by_the_range_it_covers() =>
        Assert.Equal(
            ["Emoji", "Name", "Ticker", "Price", "24h", "Creator"],
            CoinColumn.All.Select(column => column.Label));

    public static TheoryData<string, string[]> ByColumn => new()
    {
        { "emoji", ["WOOF", "BRAAI", "ZEBRA"] },
        { "name", ["BRAAI", "ZEBRA", "WOOF"] },
        { "ticker", ["BRAAI", "WOOF", "ZEBRA"] },
        { "price", ["ZEBRA", "WOOF", "BRAAI"] },
        { "change", ["BRAAI", "WOOF", "ZEBRA"] },
        { "creator", ["WOOF", "ZEBRA", "BRAAI"] },
    };

    [Theory]
    [InlineData("emoji")]
    [InlineData("name")]
    [InlineData("ticker")]
    [InlineData("price")]
    [InlineData("change")]
    [InlineData("creator")]
    public void Parse_reads_each_column_in_both_directions(string sort)
    {
        Assert.Equal((sort, "asc"), Read(sort, "asc"));
        Assert.Equal((sort, "desc"), Read(sort, "desc"));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("volume", "desc")]
    [InlineData("", "")]
    [InlineData(null, "desc")]
    [InlineData("Price", "asc")]
    public void Parse_falls_back_to_name_ascending(string? sort, string? dir) =>
        Assert.Equal(("name", "asc"), Read(sort, dir));

    [Fact]
    public void Parse_falls_back_to_ascending_when_the_direction_is_unknown() =>
        Assert.Equal(("price", "asc"), Read("price", "sideways"));

    [Theory]
    [MemberData(nameof(ByColumn))]
    public void Sorts_by_each_column_in_both_directions(string sort, string[] ascending)
    {
        Assert.Equal(ascending, OrderedBy(sort, "asc"));
        Assert.Equal(ascending.Reverse(), OrderedBy(sort, "desc"));
    }

    [Fact]
    public void Sorts_prices_by_value_not_by_how_they_read()
    {
        // As text, R10.00 would come before R9.00.
        List<CoinRow> rows =
        [
            Woof with { Ticker = "TEN", Price = Price.FromUnits(10_000_000) },
            Woof with { Ticker = "NINE", Price = Price.FromUnits(9_000_000) },
            Woof with { Ticker = "TINY", Price = Price.FromUnits(400) },
        ];

        Assert.Equal(["TINY", "NINE", "TEN"], OrderedBy("price", "asc", rows));
    }

    [Theory]
    [InlineData("name")]
    [InlineData("creator")]
    public void Sorts_text_regardless_of_case(string sort)
    {
        List<CoinRow> rows =
        [
            Woof with { Ticker = "UPPER", Name = "ZEBRA", Creator = "ZOE" },
            Woof with { Ticker = "LOWER", Name = "apple", Creator = "abe" },
        ];

        Assert.Equal(["LOWER", "UPPER"], OrderedBy(sort, "asc", rows));
    }

    [Theory]
    [InlineData("asc")]
    [InlineData("desc")]
    public void Breaks_ties_by_ticker_ascending_either_way(string dir)
    {
        List<CoinRow> rows = [Woof with { Ticker = "SAME" }, Woof with { Ticker = "ALIKE" }];

        Assert.Equal(["ALIKE", "SAME"], OrderedBy("price", dir, rows));
    }

    private static (string Sort, string Dir) Read(string? sort, string? dir)
    {
        var ordering = CoinOrdering.Parse(sort, dir);
        return (ordering.Column.Sort, ordering.Dir);
    }
}
