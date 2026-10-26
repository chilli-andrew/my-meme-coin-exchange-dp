using System.Net.Http.Json;

namespace MemeCoinExchange.Tests.Features.Portfolio;

public sealed class PortfolioEndpointsTests
{
    private sealed record PortfolioPage(string Rand, HoldingRow[] Holdings, string Total);

    private sealed record HoldingRow(string Emoji, string Name, string Ticker, string Amount, string Value, string Share);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    /// <summary>
    /// Bob creates WOOF (1,000 at R2,000, keeping 200 WOOF at R2.50), then Buys R100 of BRAAI, leaving him R7,900.
    /// </summary>
    private static async Task<BraaiExchange> BobWithTwoCoinsAsync()
    {
        var braai = await BraaiExchange.StartAsync();
        await braai.Exchange.CreateCoinAsync(braai.Bob, "Woof", "WOOF", "🐕", 1_000, 2_000);
        await braai.Exchange.BuyAsync(braai.Bob, "BRAAI", "100");
        return braai;
    }

    private static async Task<PortfolioPage> GetPortfolioAsync(TestExchange exchange, string asUser) =>
        (await exchange.CreateClient(asUser).GetFromJsonAsync<PortfolioPage>("/api/portfolio", Cancellation))!;

    // A record compares its array by reference, so the rows are compared as a sequence.
    private static void AssertPortfolio(string rand, HoldingRow[] holdings, string total, PortfolioPage page)
    {
        Assert.Equal((rand, total), (page.Rand, page.Total));
        Assert.Equal(holdings, page.Holdings);
    }

    [Fact]
    public async Task Bob_sees_his_rand_then_each_holding_largest_value_first_then_the_total()
    {
        await using var braai = await BobWithTwoCoinsAsync();

        var page = await GetPortfolioAsync(braai.Exchange, "bob");

        AssertPortfolio(
            "R7,900.00",
            [
                new("🐕", "Woof", "WOOF", "200", "R500.00", "5.88%"),
                new("🔥", "Braai Coin", "BRAAI", "38.095238", "R104.99", "1.23%"),
            ],
            "R8,504.99",
            page);
    }

    [Fact]
    public async Task Chloes_braai_is_valued_at_the_price_bobs_buy_moved_it_to()
    {
        await using var braai = await BobWithTwoCoinsAsync();

        var page = await GetPortfolioAsync(braai.Exchange, "chloe");

        AssertPortfolio("R8,000.00", [new("🔥", "Braai Coin", "BRAAI", "200", "R551.24", "6.45%")], "R8,551.24", page);
    }

    [Fact]
    public async Task Holdings_of_equal_value_are_listed_by_ticker()
    {
        await using var exchange = await TestExchange.StartAsync();
        var chloe = await exchange.CreateUserAsync("chloe", rand: 10_000);
        await exchange.CreateCoinAsync(chloe, "Zulu", "ZULU", "🪙", 1_000, 2_000);
        await exchange.CreateCoinAsync(chloe, "Alfa", "ALFA", "🪙", 1_000, 2_000);

        var page = await GetPortfolioAsync(exchange, "chloe");

        Assert.Equal(["ALFA", "ZULU"], page.Holdings.Select(h => h.Ticker));
    }

    [Fact]
    public async Task A_holding_of_zero_counts_as_not_held()
    {
        await using var braai = await BobWithTwoCoinsAsync();
        await braai.Exchange.SellAsync(braai.Bob, "WOOF", "200");

        var page = await GetPortfolioAsync(braai.Exchange, "bob");

        Assert.Equal(["BRAAI"], page.Holdings.Select(h => h.Ticker));
    }

    [Fact]
    public async Task A_new_user_with_no_coins_sees_just_their_rand()
    {
        await using var exchange = await TestExchange.StartAsync();
        await exchange.CreateUserAsync("alice", isAdmin: true);
        await exchange.CreateUserAsync("finn", rand: 10_000);

        var page = await GetPortfolioAsync(exchange, "finn");

        AssertPortfolio("R10,000.00", [], "R10,000.00", page);
    }

    [Fact]
    public async Task A_delisted_coin_is_still_held_and_valued_at_its_last_price()
    {
        await using var braai = await BobWithTwoCoinsAsync();
        await braai.Exchange.DelistAsync("BRAAI");

        var page = await GetPortfolioAsync(braai.Exchange, "bob");

        Assert.Contains(new HoldingRow("🔥", "Braai Coin", "BRAAI", "38.095238", "R104.99", "1.23%"), page.Holdings);
        Assert.Equal("R8,504.99", page.Total);
    }

    [Fact]
    public async Task A_user_worth_nothing_has_no_shares_to_divide()
    {
        await using var exchange = await TestExchange.StartAsync();
        await exchange.CreateUserAsync("alice", isAdmin: true);

        var page = await GetPortfolioAsync(exchange, "alice");

        AssertPortfolio("R0.00", [], "R0.00", page);
    }
}
