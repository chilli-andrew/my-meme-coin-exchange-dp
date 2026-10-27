using System.Net.Http.Json;

namespace MemeCoinExchange.Tests.Features.Coins;

public sealed class ExchangeEndpointsTests
{
    private sealed record Exchange(string Sort, string Dir, Column[] Columns, ListedCoin[] Coins);

    private sealed record Column(string Sort, string Label, bool Numeric);

    private sealed record ListedCoin(string Emoji, string Name, string Ticker, string Price, string Change, string Creator);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private static DateTimeOffset HoursAgo(int hours) => TestExchange.Now.AddHours(-hours);

    private static async Task<Exchange> LoadAsync(TestExchange exchange, string search = "") =>
        (await exchange.CreateClient().GetFromJsonAsync<Exchange>($"/api/coins{search}", Cancellation))!;

    /// <summary>
    /// Three Coins whose order differs for every column:
    /// RHINO: 🦏, "Rhino Rand", R125.00, by @dave;
    /// WOOF: 🐕, "Woof", R2.50, by @bob;
    /// ZEBRA: 🦓, "Mielie", R0.04167, by @chloe.
    /// </summary>
    private static async Task<TestExchange> StartWithThreeCoinsAsync()
    {
        var exchange = await TestExchange.StartAsync();
        await exchange.CreateUserAsync("alice", isAdmin: true);
        var bob = await exchange.CreateUserAsync("bob", rand: 10_000);
        var chloe = await exchange.CreateUserAsync("chloe", rand: 10_000);
        var dave = await exchange.CreateUserAsync("dave", rand: 10_000);
        await exchange.CreateCoinAsync(bob, "Woof", "WOOF", "🐕", supplyCoins: 1_000, startingLiquidityRand: 2_000);
        await exchange.CreateCoinAsync(dave, "Rhino Rand", "RHINO", "🦏", supplyCoins: 100, startingLiquidityRand: 10_000);
        await exchange.CreateCoinAsync(chloe, "Mielie", "ZEBRA", "🦓", supplyCoins: 3_000, startingLiquidityRand: 100);
        return exchange;
    }

    private static string[] TickersOf(Exchange page) => [.. page.Coins.Select(coin => coin.Ticker)];

    private static Dictionary<string, string> ChangesOf(Exchange page) =>
        page.Coins.ToDictionary(coin => coin.Ticker, coin => coin.Change);

    [Fact]
    public async Task Lists_each_listed_coin_with_its_price_and_creator_by_name()
    {
        await using var exchange = await StartWithThreeCoinsAsync();

        var page = await LoadAsync(exchange);

        Assert.Equal(("name", "asc"), (page.Sort, page.Dir));
        Assert.Equal(
            [
                new ListedCoin("🦓", "Mielie", "ZEBRA", "R0.04167", "0.00%", "chloe"),
                new ListedCoin("🦏", "Rhino Rand", "RHINO", "R125.00", "0.00%", "dave"),
                new ListedCoin("🐕", "Woof", "WOOF", "R2.50", "0.00%", "bob"),
            ],
            page.Coins);
    }

    [Fact]
    public async Task Heads_the_columns_it_can_be_sorted_by()
    {
        await using var exchange = await StartWithThreeCoinsAsync();

        var page = await LoadAsync(exchange);

        Assert.Equal(
            [
                new Column("emoji", "Emoji", false),
                new Column("name", "Name", false),
                new Column("ticker", "Ticker", false),
                new Column("price", "Price", true),
                new Column("change", "24h", true),
                new Column("creator", "Creator", false),
            ],
            page.Columns);
    }

    [Fact]
    public async Task Leaves_out_delisted_coins()
    {
        await using var exchange = await StartWithThreeCoinsAsync();
        await exchange.DelistAsync("WOOF");

        var page = await LoadAsync(exchange);

        Assert.Equal(["ZEBRA", "RHINO"], TickersOf(page));
    }

    [Fact]
    public async Task Puts_a_relisted_coin_back()
    {
        await using var exchange = await StartWithThreeCoinsAsync();
        await exchange.DelistAsync("WOOF", HoursAgo(6));
        await exchange.RelistAsync("WOOF");

        var page = await LoadAsync(exchange);

        Assert.Equal(["ZEBRA", "RHINO", "WOOF"], TickersOf(page));
    }

    [Fact]
    public async Task Lists_nothing_when_there_are_no_coins()
    {
        await using var exchange = await TestExchange.StartAsync();
        await exchange.CreateUserAsync("alice", isAdmin: true);

        var page = await LoadAsync(exchange);

        Assert.Empty(page.Coins);
    }

    [Fact]
    public async Task Honours_sort_and_dir()
    {
        await using var exchange = await StartWithThreeCoinsAsync();

        var page = await LoadAsync(exchange, "?sort=price&dir=desc");

        Assert.Equal(("price", "desc"), (page.Sort, page.Dir));
        Assert.Equal(["RHINO", "WOOF", "ZEBRA"], TickersOf(page));
    }

    [Fact]
    public async Task Falls_back_to_name_ascending_for_an_unknown_sort()
    {
        await using var exchange = await StartWithThreeCoinsAsync();

        var page = await LoadAsync(exchange, "?sort=volume&dir=desc");

        Assert.Equal(("name", "asc"), (page.Sort, page.Dir));
        Assert.Equal(["ZEBRA", "RHINO", "WOOF"], TickersOf(page));
    }

    /// <summary>
    /// Three Coins created 40 days ago, each moving differently over the last 24 hours: RISE is Bought, DROP is Sold,
    /// and FLAT has no Orders at all. RISE and DROP also have a Buy 30 hours ago, which sets the Price to compare
    /// against.
    /// </summary>
    private static async Task<TestExchange> StartWithMovingCoinsAsync()
    {
        var exchange = await TestExchange.StartAsync();
        await exchange.CreateUserAsync("alice", isAdmin: true);
        var bob = await exchange.CreateUserAsync("bob", rand: 100_000);
        foreach (var ticker in new[] { "RISE", "DROP", "FLAT" })
        {
            await exchange.CreateCoinAsync(
                bob, ticker, ticker, "🪙", supplyCoins: 1_000, startingLiquidityRand: 2_000, at: HoursAgo(40 * 24));
        }
        foreach (var ticker in new[] { "RISE", "DROP" })
        {
            await exchange.BuyAsync(bob, ticker, "100", HoursAgo(30));
        }
        await exchange.BuyAsync(bob, "RISE", "400", HoursAgo(12));
        await exchange.SellAsync(bob, "DROP", "20", HoursAgo(12));
        return exchange;
    }

    [Fact]
    public async Task The_24h_change_compares_the_price_now_with_the_price_24_hours_ago()
    {
        await using var exchange = await StartWithMovingCoinsAsync();

        var page = await LoadAsync(exchange);

        // Each Price 24 hours ago is the R2.7562… recorded by the Buy 30 hours ago, which the Buy takes to R3.9062…
        // and the Sell to R2.6170….
        Assert.Equal(
            new Dictionary<string, string> { ["RISE"] = "+41.72%", ["DROP"] = "-5.05%", ["FLAT"] = "0.00%" },
            ChangesOf(page));
    }

    [Fact]
    public async Task A_coin_created_in_the_last_24_hours_is_compared_with_its_starting_price()
    {
        await using var exchange = await TestExchange.StartAsync();
        await exchange.CreateUserAsync("alice", isAdmin: true);
        var bob = await exchange.CreateUserAsync("bob", rand: 10_000);
        await exchange.CreateCoinAsync(
            bob, "Woof", "WOOF", "🐕", supplyCoins: 1_000, startingLiquidityRand: 2_000, at: HoursAgo(3));
        await exchange.BuyAsync(bob, "WOOF", "100", HoursAgo(1));

        var page = await LoadAsync(exchange);

        // R2.50 at creation to R2.7562… after the Buy.
        Assert.Equal(new Dictionary<string, string> { ["WOOF"] = "+10.25%" }, ChangesOf(page));
    }

    [Fact]
    public async Task Shows_no_change_for_a_coin_with_no_orders()
    {
        await using var exchange = await StartWithThreeCoinsAsync();

        var page = await LoadAsync(exchange);

        Assert.Equal(
            new Dictionary<string, string> { ["RHINO"] = "0.00%", ["WOOF"] = "0.00%", ["ZEBRA"] = "0.00%" },
            ChangesOf(page));
    }

    [Fact]
    public async Task Sorts_by_the_24h_change()
    {
        await using var exchange = await StartWithMovingCoinsAsync();

        var page = await LoadAsync(exchange, "?sort=change&dir=desc");

        Assert.Equal(["RISE", "FLAT", "DROP"], TickersOf(page));
    }
}
