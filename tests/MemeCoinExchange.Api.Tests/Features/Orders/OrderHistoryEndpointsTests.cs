using System.Net.Http.Json;
using MemeCoinExchange.Core.Database;
using MemeCoinExchange.Features.Users;
using Microsoft.EntityFrameworkCore;

namespace MemeCoinExchange.Tests.Features.Orders;

/// <summary>
/// The TypeScript app's <c>order-history.server.test.ts</c>, <c>order-history.test.ts</c> and
/// <c>your-orders.test.ts</c>, over HTTP: a Coin's Recent Orders on its page, and Your Orders.
/// </summary>
public sealed class OrderHistoryEndpointsTests
{
    private sealed record Identity(string Kind, string? Handle = null, string? Emoji = null, string? Ticker = null);

    private sealed record Row(int Id, string Time, Identity Identity, string Side, string Rand, string Coins, string Price);

    private sealed record History(string IdentityLabel, Row[] Rows);

    private sealed record Page(History History, string? Price = null);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private static DateTimeOffset MinutesAgo(int minutes) => TestExchange.Now.AddMinutes(-minutes);

    private static async Task<History> RecentOrdersAsync(TestExchange exchange, string ticker) =>
        (await exchange.CreateClient().GetFromJsonAsync<Page>($"/api/coins/{ticker}", Cancellation))!.History;

    private static async Task<History> YourOrdersAsync(TestExchange exchange, string asUser) =>
        (await exchange.CreateClient(asUser).GetFromJsonAsync<Page>("/api/orders", Cancellation))!.History;

    /// <summary>Each row without its id, which only the database chooses.</summary>
    private static string[] Shown(History history) =>
        [.. history.Rows.Select(r => $"{r.Time} | {Name(r.Identity)} | {r.Side} | {r.Rand} | {r.Coins} | {r.Price}")];

    private static string Name(Identity identity) =>
        identity.Kind == "user" ? $"user @{identity.Handle}" : $"coin {identity.Emoji} {identity.Ticker}";

    /// <summary>The BRAAI opening, plus @emma with R10,000 and @chloe's FROG (7,000 Coins on R700).</summary>
    private static async Task<(BraaiExchange Braai, User Emma)> StartWithFrogAsync()
    {
        var braai = await BraaiExchange.StartAsync();
        var emma = await braai.Exchange.CreateUserAsync("emma", rand: 10_000);
        await braai.Exchange.CreateCoinAsync(
            braai.Chloe, "Froggy", "FROG", "🐸", supplyCoins: 7_000, startingLiquidityRand: 700);
        return (braai, emma);
    }

    [Fact]
    public async Task A_coins_recent_orders_are_its_own_newest_first_naming_each_user()
    {
        var (braai, emma) = await StartWithFrogAsync();
        await using var _ = braai;
        var exchange = braai.Exchange;
        await exchange.BuyAsync(braai.Bob, "BRAAI", "100", MinutesAgo(30));
        await exchange.BuyAsync(emma, "FROG", "50", MinutesAgo(20));
        await exchange.BuyAsync(emma, "BRAAI", "100", MinutesAgo(10));

        var braaiOrders = await RecentOrdersAsync(exchange, "BRAAI");

        Assert.Equal("User", braaiOrders.IdentityLabel);
        Assert.Equal(
            [
                "14 Mar 2026, 13:50 | user @emma | Buy | R100.00 | 34.632034 | R3.02",
                "14 Mar 2026, 13:30 | user @bob | Buy | R100.00 | 38.095238 | R2.76",
            ],
            Shown(braaiOrders));
        Assert.Single((await RecentOrdersAsync(exchange, "FROG")).Rows);
    }

    [Fact]
    public async Task A_coins_page_shows_only_its_latest_20_orders()
    {
        await using var braai = await BraaiExchange.StartAsync();
        for (var minutes = 25; minutes >= 1; minutes--)
        {
            await braai.Exchange.BuyAsync(braai.Bob, "BRAAI", "1", MinutesAgo(minutes));
        }

        var history = await RecentOrdersAsync(braai.Exchange, "BRAAI");

        Assert.Equal(
            [.. Enumerable.Range(1, 20).Select(minutes => $"14 Mar 2026, 13:{60 - minutes:00}")],
            history.Rows.Select(r => r.Time).ToArray());
    }

    [Fact]
    public async Task A_coin_nobody_has_traded_has_no_recent_orders()
    {
        await using var braai = await BraaiExchange.StartAsync();

        Assert.Equal(new History("User", []), await RecentOrdersAsync(braai.Exchange, "BRAAI"), HistoryComparer);
    }

    [Fact]
    public async Task Your_orders_are_every_order_you_placed_newest_first_naming_each_coin()
    {
        var (braai, emma) = await StartWithFrogAsync();
        await using var _ = braai;
        var exchange = braai.Exchange;
        await exchange.BuyAsync(braai.Bob, "BRAAI", "100", MinutesAgo(30));
        await exchange.SellAsync(braai.Bob, "BRAAI", "38.095238", MinutesAgo(20));
        await exchange.BuyAsync(emma, "BRAAI", "50", MinutesAgo(10));
        await exchange.BuyAsync(braai.Bob, "FROG", "10", MinutesAgo(5));

        var history = await YourOrdersAsync(exchange, "bob");

        Assert.Equal("Coin", history.IdentityLabel);
        Assert.Equal(
            [
                "14 Mar 2026, 13:55 | coin 🐸 FROG | Buy | R10.00 | 78.873239 | R0.1286",
                "14 Mar 2026, 13:40 | coin 🔥 BRAAI | Sell | R99.99 | 38.095238 | R2.50",
                "14 Mar 2026, 13:30 | coin 🔥 BRAAI | Buy | R100.00 | 38.095238 | R2.76",
            ],
            Shown(history));
    }

    [Fact]
    public async Task Your_orders_are_all_on_one_page()
    {
        await using var braai = await BraaiExchange.StartAsync();
        for (var minutes = 25; minutes >= 1; minutes--)
        {
            await braai.Exchange.BuyAsync(braai.Bob, "BRAAI", "1", MinutesAgo(minutes));
        }

        Assert.Equal(25, (await YourOrdersAsync(braai.Exchange, "bob")).Rows.Length);
    }

    [Fact]
    public async Task A_user_who_has_placed_no_orders_has_an_empty_order_history()
    {
        await using var braai = await BraaiExchange.StartAsync();
        await braai.Exchange.CreateUserAsync("finn");
        await braai.Exchange.BuyAsync(braai.Bob, "BRAAI", "100");

        Assert.Equal(new History("Coin", []), await YourOrdersAsync(braai.Exchange, "finn"), HistoryComparer);
    }

    [Fact]
    public async Task Orders_placed_at_the_same_moment_show_the_later_one_first()
    {
        await using var braai = await BraaiExchange.StartAsync();
        foreach (var rand in new[] { "1", "2", "3" })
        {
            await braai.Exchange.BuyAsync(braai.Bob, "BRAAI", rand);
        }

        string[] newestFirst = ["R3.00", "R2.00", "R1.00"];
        Assert.Equal(newestFirst, (await RecentOrdersAsync(braai.Exchange, "BRAAI")).Rows.Select(r => r.Rand));
        Assert.Equal(newestFirst, (await YourOrdersAsync(braai.Exchange, "bob")).Rows.Select(r => r.Rand));
    }

    [Fact]
    public async Task Each_rows_price_is_the_one_its_order_recorded_not_the_price_now()
    {
        await using var braai = await BraaiExchange.StartAsync();
        await braai.Exchange.BuyAsync(braai.Bob, "BRAAI", "100", MinutesAgo(10));
        // Move the Reserve behind the Order's back: a recomputed Price would follow it, a recorded one doesn't.
        await braai.Exchange.WithServiceAsync<ExchangeDbContext>(db =>
            db.Database.ExecuteSqlAsync($"UPDATE reserves SET rand = 100000", Cancellation));

        var page = await braai.Exchange.CreateClient().GetFromJsonAsync<Page>("/api/coins/BRAAI", Cancellation);
        var yours = await YourOrdersAsync(braai.Exchange, "bob");

        Assert.Equal("R1.31", page!.Price);
        Assert.Equal("R2.76", page.History.Rows.Single().Price);
        Assert.Equal("R2.76", yours.Rows.Single().Price);
    }

    /// <summary>Records holding arrays compare arrays by reference, so compare what they show instead.</summary>
    private static readonly IEqualityComparer<History> HistoryComparer = EqualityComparer<History>.Create(
        (a, b) => a!.IdentityLabel == b!.IdentityLabel && Shown(a).SequenceEqual(Shown(b)));
}
