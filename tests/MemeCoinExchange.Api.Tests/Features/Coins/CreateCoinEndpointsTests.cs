using System.Net;
using System.Net.Http.Json;
using MemeCoinExchange.Core.Database;
using MemeCoinExchange.Core.Money;
using MemeCoinExchange.Features.Coins;
using MemeCoinExchange.Features.Portfolio;
using Microsoft.EntityFrameworkCore;

namespace MemeCoinExchange.Tests.Features.Coins;

public sealed class CreateCoinEndpointsTests
{
    private static readonly Dictionary<string, string> Braai = new()
    {
        ["name"] = "Braai Coin",
        ["ticker"] = "BRAAI",
        ["emoji"] = "🔥",
        ["totalSupply"] = "1000",
        ["startingLiquidity"] = "2000",
    };

    private sealed record CreatedCoin(string Ticker);

    private sealed record Problem(int Status, Dictionary<string, string[]> Errors);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private static async Task<TestExchange> StartWithChloeAsync()
    {
        var exchange = await TestExchange.StartAsync();
        await exchange.CreateUserAsync("chloe", rand: 10_000);
        return exchange;
    }

    private static Task<HttpResponseMessage> SubmitAsync(
        TestExchange exchange,
        Dictionary<string, string> form,
        string asUser = "chloe") =>
        exchange.CreateClient(asUser).PostAsJsonAsync("/api/coins", form, Cancellation);

    private static Dictionary<string, string> BraaiWith(params (string Field, string Value)[] changes)
    {
        var form = new Dictionary<string, string>(Braai);
        foreach (var (field, value) in changes)
        {
            form[field] = value;
        }
        return form;
    }

    private static async Task<Problem> ReadProblemAsync(HttpResponseMessage response)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        return (await response.Content.ReadFromJsonAsync<Problem>(Cancellation))!;
    }

    /// <summary>Every row of the tables creating a Coin writes, to show a rejection wrote nothing.</summary>
    private static Task<string[]> SnapshotAsync(TestExchange exchange) =>
        exchange.WithServiceAsync<ExchangeDbContext, string[]>(async db =>
        {
            var coins = await db.Set<Coin>().OrderBy(c => c.Id).ToListAsync(Cancellation);
            var reserves = await db.Set<Reserve>().OrderBy(r => r.CoinId).ToListAsync(Cancellation);
            var holdings = await db.Set<Holding>().OrderBy(h => h.Id).ToListAsync(Cancellation);
            return
            [
                .. coins.Select(c => $"coin {c.Id} {c.Ticker} {c.TotalSupply} {c.StartingLiquidity} {c.CreatorId}"),
                .. reserves.Select(r => $"reserve {r.CoinId} {r.Rand} {r.Coins}"),
                .. holdings.Select(h => $"holding {h.UserId} {h.CoinId} {(h.IsRand ? h.Rand.ToString() : h.Coins.ToString())}"),
            ];
        });

    [Fact]
    public async Task Puts_the_starting_liquidity_and_80_percent_of_the_supply_in_the_reserve_and_gives_the_creator_the_other_20()
    {
        await using var exchange = await StartWithChloeAsync();

        var response = await SubmitAsync(exchange, Braai);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("/api/coins/BRAAI", response.Headers.Location?.OriginalString);
        Assert.Equal(new CreatedCoin("BRAAI"), await response.Content.ReadFromJsonAsync<CreatedCoin>(Cancellation));

        await exchange.WithServiceAsync<ExchangeDbContext>(async db =>
        {
            var chloe = await db.Set<MemeCoinExchange.Features.Users.User>().SingleAsync(Cancellation);
            var coin = await db.Set<Coin>().SingleAsync(Cancellation);
            Assert.Equal(
                ("Braai Coin", "BRAAI", "🔥", CoinAmount.FromMillionths(1_000_000_000), Rand.FromCents(200_000)),
                (coin.Name, coin.Ticker, coin.Emoji, coin.TotalSupply, coin.StartingLiquidity));
            Assert.Equal((chloe.Id, TestExchange.Now, (DateTimeOffset?)null), (coin.CreatorId, coin.CreatedAt, coin.DelistedAt));

            var reserve = await db.Set<Reserve>().SingleAsync(Cancellation);
            Assert.Equal(
                (coin.Id, Rand.FromCents(200_000), CoinAmount.FromMillionths(800_000_000)),
                (reserve.CoinId, reserve.Rand, reserve.Coins));

            var holdings = await db.Set<Holding>().OrderBy(h => h.Id).ToListAsync(Cancellation);
            Assert.Equal(2, holdings.Count);
            Assert.Equal((chloe.Id, null, Rand.FromCents(800_000)), (holdings[0].UserId, holdings[0].CoinId, holdings[0].Rand));
            Assert.Equal(
                (chloe.Id, coin.Id, CoinAmount.FromMillionths(200_000_000)),
                (holdings[1].UserId, holdings[1].CoinId, holdings[1].Coins));
        });
    }

    [Theory]
    [InlineData("name", "  ", "Enter a name", 400)]
    [InlineData("ticker", "", "Use 3 to 6 uppercase letters", 400)]
    [InlineData("ticker", "BR", "Use 3 to 6 uppercase letters", 422)]
    [InlineData("ticker", "BRAAIXX", "Use 3 to 6 uppercase letters", 422)]
    [InlineData("ticker", "braai", "Use 3 to 6 uppercase letters", 422)]
    [InlineData("ticker", "BRAA1", "Use 3 to 6 uppercase letters", 422)]
    [InlineData("emoji", "", "Pick a single emoji", 400)]
    [InlineData("emoji", "🔥🔥", "Pick a single emoji", 422)]
    [InlineData("emoji", "B", "Pick a single emoji", 422)]
    [InlineData("emoji", "1", "Pick a single emoji", 422)]
    [InlineData("totalSupply", "", "Enter a number", 400)]
    [InlineData("totalSupply", "lots", "Enter a number", 400)]
    [InlineData("totalSupply", "99", "Use from 100 to 1,000,000,000 Coins", 422)]
    [InlineData("totalSupply", "1000000001", "Use from 100 to 1,000,000,000 Coins", 422)]
    [InlineData("totalSupply", "-1000", "Use from 100 to 1,000,000,000 Coins", 422)]
    [InlineData("totalSupply", "10000000000000", "Use from 100 to 1,000,000,000 Coins", 422)]
    [InlineData("totalSupply", "-10000000000000", "Use from 100 to 1,000,000,000 Coins", 422)]
    [InlineData("totalSupply", "1000.5", "Use a whole number of Coins", 422)]
    [InlineData("startingLiquidity", "R2000", "Enter a number", 400)]
    [InlineData("startingLiquidity", "2000.001", "Use no more than 2 decimal places", 400)]
    [InlineData("startingLiquidity", "99.99", "Use at least R100.00", 422)]
    [InlineData("startingLiquidity", "10000.01", "You only have R10,000.00", 422)]
    [InlineData("startingLiquidity", "100000000000000000000", "You only have R10,000.00", 422)]
    [InlineData("startingLiquidity", "-100000000000000000000", "Use at least R100.00", 422)]
    public async Task Rejects_a_broken_rule_under_its_field_and_changes_nothing(
        string field,
        string value,
        string message,
        int status)
    {
        await using var exchange = await StartWithChloeAsync();
        var before = await SnapshotAsync(exchange);

        var response = await SubmitAsync(exchange, BraaiWith((field, value)));

        Assert.Equal((HttpStatusCode)status, response.StatusCode);
        var problem = await ReadProblemAsync(response);
        Assert.Equal(status, problem.Status);
        Assert.Equal(new Dictionary<string, string[]> { [field] = [message] }, problem.Errors);
        Assert.Equal(before, await SnapshotAsync(exchange));
    }

    [Fact]
    public async Task Reports_every_rule_broken_at_once_even_when_the_amounts_arent_numbers()
    {
        await using var exchange = await StartWithChloeAsync();
        var before = await SnapshotAsync(exchange);

        var response = await SubmitAsync(exchange, new Dictionary<string, string>
        {
            ["name"] = "",
            ["ticker"] = "br",
            ["emoji"] = "B",
            ["totalSupply"] = "lots",
            ["startingLiquidity"] = "R2000",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            new Dictionary<string, string[]>
            {
                ["name"] = ["Enter a name"],
                ["ticker"] = ["Use 3 to 6 uppercase letters"],
                ["emoji"] = ["Pick a single emoji"],
                ["totalSupply"] = ["Enter a number"],
                ["startingLiquidity"] = ["Enter a number"],
            },
            (await ReadProblemAsync(response)).Errors);
        Assert.Equal(before, await SnapshotAsync(exchange));
    }

    // The typed-value rules and the database rules are separate stages, and a field the first stage passed still
    // has to answer for the rules that need a query.
    [Fact]
    public async Task Reports_starting_liquidity_the_creator_cant_cover_alongside_a_field_that_broke_another_rule()
    {
        await using var exchange = await StartWithChloeAsync();
        var before = await SnapshotAsync(exchange);

        var response = await SubmitAsync(exchange, BraaiWith(("name", "  "), ("startingLiquidity", "10000.01")));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            new Dictionary<string, string[]>
            {
                ["name"] = ["Enter a name"],
                ["startingLiquidity"] = ["You only have R10,000.00"],
            },
            (await ReadProblemAsync(response)).Errors);
        Assert.Equal(before, await SnapshotAsync(exchange));
    }

    [Fact]
    public async Task Reports_a_taken_ticker_alongside_a_field_that_broke_another_rule()
    {
        await using var exchange = await StartWithChloeAsync();
        await exchange.CreateUserAsync("dave", rand: 10_000);
        Assert.Equal(HttpStatusCode.Created, (await SubmitAsync(exchange, Braai, asUser: "dave")).StatusCode);
        var before = await SnapshotAsync(exchange);

        var response = await SubmitAsync(exchange, BraaiWith(("emoji", "B")));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(
            new Dictionary<string, string[]>
            {
                ["emoji"] = ["Pick a single emoji"],
                ["ticker"] = ["Another Coin already uses BRAAI"],
            },
            (await ReadProblemAsync(response)).Errors);
        Assert.Equal(before, await SnapshotAsync(exchange));
    }

    [Fact]
    public async Task Rejects_a_ticker_another_coin_already_has()
    {
        await using var exchange = await StartWithChloeAsync();
        await exchange.CreateUserAsync("dave", rand: 10_000);
        await SubmitAsync(exchange, Braai, asUser: "dave");
        var before = await SnapshotAsync(exchange);

        var response = await SubmitAsync(exchange, BraaiWith(("name", "Other Braai")));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(
            new Dictionary<string, string[]> { ["ticker"] = ["Another Coin already uses BRAAI"] },
            (await ReadProblemAsync(response)).Errors);
        Assert.Equal(before, await SnapshotAsync(exchange));
    }

    [Fact]
    public async Task Rejects_the_ticker_of_a_delisted_coin_so_tickers_are_never_reused()
    {
        await using var exchange = await StartWithChloeAsync();
        await SubmitAsync(exchange, Braai);
        await exchange.DelistAsync("BRAAI");

        var response = await SubmitAsync(exchange, Braai);

        Assert.Equal(["Another Coin already uses BRAAI"], (await ReadProblemAsync(response)).Errors["ticker"]);
    }

    [Theory]
    [InlineData("100", "100")]
    [InlineData("1000000000", "10000")]
    [InlineData(" 1000 ", "2000.50")]
    public async Task Accepts_a_supply_and_starting_liquidity_at_the_limits(string totalSupply, string startingLiquidity)
    {
        await using var exchange = await StartWithChloeAsync();

        var response = await SubmitAsync(
            exchange, BraaiWith(("totalSupply", totalSupply), ("startingLiquidity", startingLiquidity)));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Theory]
    [InlineData("🕯️")]
    [InlineData("🪙")]
    [InlineData(" 🐸 ")]
    public async Task Accepts_any_single_emoji(string emoji)
    {
        await using var exchange = await StartWithChloeAsync();

        var response = await SubmitAsync(exchange, BraaiWith(("emoji", emoji)));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Changes_nothing_if_any_step_of_creating_the_coin_fails()
    {
        await using var exchange = await StartWithChloeAsync();
        var before = await SnapshotAsync(exchange);
        // Fail when the Creator is given their 20%, after the Coin, the Reserve and the Rand were already written.
        await exchange.WithServiceAsync<ExchangeDbContext>(db => db.Database.ExecuteSqlRawAsync(
            "CREATE TRIGGER fail_new_holding BEFORE INSERT ON holdings BEGIN SELECT RAISE(ABORT, 'no new Holdings'); END;",
            Cancellation));

        var response = await SubmitAsync(exchange, Braai);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(before, await SnapshotAsync(exchange));
    }
}
