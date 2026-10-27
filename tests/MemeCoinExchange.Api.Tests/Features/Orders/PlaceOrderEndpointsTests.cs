using System.Net;
using System.Net.Http.Json;
using MemeCoinExchange.Core.Database;
using MemeCoinExchange.Features.Coins;
using MemeCoinExchange.Features.Orders;
using MemeCoinExchange.Features.Portfolio;
using Microsoft.EntityFrameworkCore;

namespace MemeCoinExchange.Tests.Features.Orders;

/// <summary>
/// The TypeScript app's <c>orders.server.test.ts</c> and the Coin page's Order action tests, over HTTP: what an Order
/// does to the Reserve, the two Holdings it moves and the Order it records.
/// </summary>
public sealed class PlaceOrderEndpointsTests
{
    private sealed record Placed(string Rand, string Coins, string Price);

    private sealed record Problem(int Status, Dictionary<string, string[]> Errors);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private static Task<HttpResponseMessage> PostAsync(
        TestExchange exchange,
        string ticker,
        object form,
        string asUser = "bob") =>
        exchange.CreateClient(asUser).PostAsJsonAsync($"/api/coins/{ticker}/orders", form, Cancellation);

    private static async Task<Placed> PlaceAsync(
        TestExchange exchange,
        string ticker,
        string side,
        string amount,
        string asUser = "bob")
    {
        var response = await PostAsync(exchange, ticker, new { side, amount }, asUser);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Placed>(Cancellation))!;
    }

    private static async Task<Problem> RejectedAsync(HttpResponseMessage response, HttpStatusCode status)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        return (await response.Content.ReadFromJsonAsync<Problem>(Cancellation))!;
    }

    private static Task<string[]> ReservesAsync(TestExchange exchange) =>
        exchange.WithServiceAsync<ExchangeDbContext, string[]>(async db =>
            (await db.Set<Reserve>().OrderBy(r => r.CoinId).ToListAsync(Cancellation))
                .Select(r => $"{r.CoinId}: {r.Rand.Cents} / {r.Coins.Millionths}")
                .ToArray());

    /// <summary>A User's Holdings, Rand first, as raw cents and millionths.</summary>
    private static Task<string[]> HoldingsAsync(TestExchange exchange, int userId) =>
        exchange.WithServiceAsync<ExchangeDbContext, string[]>(async db =>
            (await db.Set<Holding>().Where(h => h.UserId == userId).OrderBy(h => h.CoinId).ToListAsync(Cancellation))
                .Select(h => h.IsRand ? $"Rand: {h.Rand.Cents}" : $"{h.CoinId}: {h.Coins.Millionths}")
                .ToArray());

    private static Task<string[]> OrdersAsync(TestExchange exchange) =>
        exchange.WithServiceAsync<ExchangeDbContext, string[]>(async db =>
            (await db.Set<Order>().OrderBy(o => o.Id).ToListAsync(Cancellation))
                .Select(o => $"{o.UserId} {o.CoinId} {o.Side} {o.RandAmount.Cents} {o.CoinAmount.Millionths} "
                    + $"{o.ReserveRand.Cents} / {o.ReserveCoins.Millionths} at {o.CreatedAt:O}")
                .ToArray());

    /// <summary>Every row an Order writes, to show a rejection wrote nothing.</summary>
    private static async Task<string[]> SnapshotAsync(TestExchange exchange)
    {
        var holdings = await exchange.WithServiceAsync<ExchangeDbContext, string[]>(async db =>
            (await db.Set<Holding>().OrderBy(h => h.Id).ToListAsync(Cancellation))
                .Select(h => $"holding {h.UserId} {h.CoinId} {(h.IsRand ? h.Rand.ToString() : h.Coins.ToString())}")
                .ToArray());
        return [.. await ReservesAsync(exchange), .. holdings, .. await OrdersAsync(exchange)];
    }

    [Fact]
    public async Task A_buy_moves_rand_into_the_reserve_and_coins_to_the_user_and_records_the_order()
    {
        await using var braai = await BraaiExchange.StartAsync();
        var (exchange, bob, coin) = (braai.Exchange, braai.Bob, braai.Braai.Id);

        var placed = await PlaceAsync(exchange, "BRAAI", "buy", "100");

        Assert.Equal(new Placed("R100.00", "38.095238", "R2.76"), placed);
        Assert.Equal([$"{coin}: 210000 / 761904762"], await ReservesAsync(exchange));
        Assert.Equal(["Rand: 990000", $"{coin}: 38095238"], await HoldingsAsync(exchange, bob.Id));
        Assert.Equal(
            [$"{bob.Id} {coin} Buy 10000 38095238 210000 / 761904762 at {TestExchange.Now:O}"],
            await OrdersAsync(exchange));
    }

    [Fact]
    public async Task A_sell_moves_coins_into_the_reserve_and_rand_to_the_user_and_records_the_order()
    {
        await using var braai = await BraaiExchange.StartAsync();
        var (exchange, chloe, coin) = (braai.Exchange, braai.Chloe, braai.Braai.Id);

        var placed = await PlaceAsync(exchange, "BRAAI", "sell", "100", asUser: "chloe");

        Assert.Equal(new Placed("R222.22", "100", "R1.98"), placed);
        Assert.Equal([$"{coin}: 177778 / 900000000"], await ReservesAsync(exchange));
        Assert.Equal(["Rand: 822222", $"{coin}: 100000000"], await HoldingsAsync(exchange, chloe.Id));
        Assert.Equal(
            [$"{chloe.Id} {coin} Sell 22222 100000000 177778 / 900000000 at {TestExchange.Now:O}"],
            await OrdersAsync(exchange));
    }

    [Fact]
    public async Task Selling_back_what_was_bought_returns_a_cent_less_and_keeps_the_empty_holding()
    {
        await using var braai = await BraaiExchange.StartAsync();
        var (exchange, bob, coin) = (braai.Exchange, braai.Bob, braai.Braai.Id);

        await PlaceAsync(exchange, "BRAAI", "buy", "100");
        var placed = await PlaceAsync(exchange, "BRAAI", "sell", "38.095238");

        Assert.Equal("R99.99", placed.Rand);
        Assert.Equal(["Rand: 999999", $"{coin}: 0"], await HoldingsAsync(exchange, bob.Id));
    }

    [Fact]
    public async Task A_second_buy_gets_fewer_coins_and_each_order_records_the_reserve_it_left()
    {
        await using var braai = await BraaiExchange.StartAsync();
        var (exchange, bob, coin) = (braai.Exchange, braai.Bob, braai.Braai.Id);

        await PlaceAsync(exchange, "BRAAI", "buy", "100");
        var second = await PlaceAsync(exchange, "BRAAI", "buy", "100");

        Assert.Equal("34.632034", second.Coins);
        Assert.Equal(
            [
                $"{bob.Id} {coin} Buy 10000 38095238 210000 / 761904762 at {TestExchange.Now:O}",
                $"{bob.Id} {coin} Buy 10000 34632034 220000 / 727272728 at {TestExchange.Now:O}",
            ],
            await OrdersAsync(exchange));
        Assert.Equal(["Rand: 980000", $"{coin}: 72727272"], await HoldingsAsync(exchange, bob.Id));
    }

    [Theory]
    [InlineData("buy", "100")]
    [InlineData("sell", "100")]
    [InlineData("buy", "0.01")]
    [InlineData("sell", "0.5")]
    public async Task An_order_fills_exactly_as_its_quote_said_when_nothing_moved(string side, string amount)
    {
        await using var braai = await BraaiExchange.StartAsync();
        var client = braai.Exchange.CreateClient("chloe");

        var quoted = await client.GetFromJsonAsync<Placed>(
            $"/api/coins/BRAAI/quote?side={side}&amount={amount}", Cancellation);
        var placed = await PlaceAsync(braai.Exchange, "BRAAI", side, amount, asUser: "chloe");

        Assert.Equal(quoted, placed);
    }

    [Fact]
    public async Task An_order_fills_at_the_reserve_as_it_stands_not_at_the_quote_the_user_saw()
    {
        await using var braai = await BraaiExchange.StartAsync();
        var exchange = braai.Exchange;
        var quoted = await exchange.CreateClient("bob").GetFromJsonAsync<Placed>(
            "/api/coins/BRAAI/quote?side=buy&amount=100", Cancellation);

        await exchange.BuyAsync(braai.Chloe, "BRAAI", "100");
        var placed = await PlaceAsync(exchange, "BRAAI", "buy", "100");

        Assert.Equal(new Placed("R100.00", "38.095238", "R2.76"), quoted);
        Assert.Equal(new Placed("R100.00", "34.632034", "R3.02"), placed);
        Assert.Equal(["Rand: 990000", $"{braai.Braai.Id}: 34632034"], await HoldingsAsync(exchange, braai.Bob.Id));
    }

    [Theory]
    [InlineData("buy", "10000.01", "You only have R10,000.00")]
    [InlineData("sell", "1", "You only have 0 BRAAI")]
    [InlineData("buy", "0", "Enter an amount above R0.00")]
    [InlineData("sell", "-1", "Enter an amount above 0 Coins")]
    public async Task A_rejected_order_answers_422_and_changes_nothing(string side, string amount, string message)
    {
        await using var braai = await BraaiExchange.StartAsync();
        var before = await SnapshotAsync(braai.Exchange);

        var response = await PostAsync(braai.Exchange, "BRAAI", new { side, amount });

        Assert.Equal([message], (await RejectedAsync(response, HttpStatusCode.UnprocessableEntity)).Errors["amount"]);
        Assert.Equal(before, await SnapshotAsync(braai.Exchange));
    }

    [Fact]
    public async Task An_order_too_small_to_get_any_coins_is_rejected_and_changes_nothing()
    {
        await using var braai = await BraaiExchange.StartAsync();
        var whale = await braai.Exchange.CreateUserAsync("whale", rand: 10_000_000_000);
        await braai.Exchange.CreateCoinAsync(
            whale, "Gold Bar", "GOLD", "🪙", supplyCoins: 100, startingLiquidityRand: 10_000_000_000);
        var before = await SnapshotAsync(braai.Exchange);

        var response = await PostAsync(braai.Exchange, "GOLD", new { side = "buy", amount = "0.01" });

        Assert.Equal(
            ["Too small to get any Coins"],
            (await RejectedAsync(response, HttpStatusCode.UnprocessableEntity)).Errors["amount"]);
        Assert.Equal(before, await SnapshotAsync(braai.Exchange));
    }

    [Fact]
    public async Task An_order_too_small_to_get_any_rand_is_rejected()
    {
        await using var braai = await BraaiExchange.StartAsync();

        var response = await PostAsync(braai.Exchange, "BRAAI", new { side = "sell", amount = "0.000001" }, "chloe");

        Assert.Equal(
            ["Too small to get any Rand"],
            (await RejectedAsync(response, HttpStatusCode.UnprocessableEntity)).Errors["amount"]);
    }

    [Theory]
    [InlineData("not a number", "Enter a number")]
    [InlineData("", "Enter a number")]
    [InlineData("1.005", "Use no more than 2 decimal places")]
    public async Task An_amount_that_is_not_rand_answers_400(string amount, string message)
    {
        await using var braai = await BraaiExchange.StartAsync();

        var response = await PostAsync(braai.Exchange, "BRAAI", new { side = "buy", amount });

        Assert.Equal([message], (await RejectedAsync(response, HttpStatusCode.BadRequest)).Errors["amount"]);
        Assert.Empty(await OrdersAsync(braai.Exchange));
    }

    public static TheoryData<object> FormsWithNoSide => new()
    {
        new { side = "", amount = "100" },
        new { side = "steal", amount = "100" },
        new { amount = "100" },
    };

    [Theory]
    [MemberData(nameof(FormsWithNoSide))]
    public async Task An_order_needs_a_side_of_buy_or_sell(object form)
    {
        await using var braai = await BraaiExchange.StartAsync();

        var response = await PostAsync(braai.Exchange, "BRAAI", form);

        Assert.Equal(["Choose Buy or Sell"], (await RejectedAsync(response, HttpStatusCode.BadRequest)).Errors["side"]);
        Assert.Empty(await OrdersAsync(braai.Exchange));
    }

    [Fact]
    public async Task An_order_takes_only_the_side_and_the_amount_from_the_form()
    {
        await using var braai = await BraaiExchange.StartAsync();

        var placed = await PostAsync(
            braai.Exchange,
            "BRAAI",
            new { side = "buy", amount = "100", coins = "800", coinAmount = "800000000", price = "0.01" });

        Assert.Equal(HttpStatusCode.OK, placed.StatusCode);
        Assert.Equal(
            [$"{braai.Bob.Id} {braai.Braai.Id} Buy 10000 38095238 210000 / 761904762 at {TestExchange.Now:O}"],
            await OrdersAsync(braai.Exchange));
    }

    [Fact]
    public async Task An_unknown_ticker_is_a_404_before_the_amount_is_judged()
    {
        await using var braai = await BraaiExchange.StartAsync();

        var response = await PostAsync(braai.Exchange, "NOPE", new { side = "buy", amount = "not a number" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(await OrdersAsync(braai.Exchange));
    }

    [Theory]
    [InlineData("buy")]
    [InlineData("sell")]
    public async Task A_delisted_coin_cannot_be_bought_or_sold(string side)
    {
        await using var braai = await BraaiExchange.StartAsync();
        await braai.Exchange.BuyAsync(braai.Bob, "BRAAI", "100");
        await braai.Exchange.DelistAsync("BRAAI");
        var before = await SnapshotAsync(braai.Exchange);

        var response = await PostAsync(braai.Exchange, "BRAAI", new { side, amount = "1" });

        Assert.Equal(
            ["BRAAI is delisted, so it can't be Bought or Sold"],
            (await RejectedAsync(response, HttpStatusCode.UnprocessableEntity)).Errors["amount"]);
        Assert.Equal(before, await SnapshotAsync(braai.Exchange));
    }

    [Fact]
    public async Task A_relisted_coin_can_be_bought_again()
    {
        await using var braai = await BraaiExchange.StartAsync();
        await braai.Exchange.DelistAsync("BRAAI");
        await braai.Exchange.RelistAsync("BRAAI");

        var response = await PostAsync(braai.Exchange, "BRAAI", new { side = "buy", amount = "100" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Single(await OrdersAsync(braai.Exchange));
    }

    [Fact]
    public async Task Rand_and_coins_are_conserved_and_the_reserve_product_never_falls_across_many_orders()
    {
        await using var braai = await BraaiExchange.StartAsync();
        var exchange = braai.Exchange;
        await exchange.CreateUserAsync("emma", rand: 10_000);
        var steps = new (string User, string Side, string Amount)[]
        {
            ("bob", "buy", "0.01"), ("chloe", "sell", "0.5"), ("emma", "buy", "3.33"), ("bob", "buy", "250"),
            ("bob", "sell", "12.345678"), ("emma", "buy", "1234.56"), ("chloe", "sell", "199.5"),
            ("emma", "sell", "0.25"), ("bob", "buy", "9.99"), ("emma", "sell", "100"),
        };
        var start = await TotalsAsync(exchange);

        foreach (var (user, side, amount) in steps)
        {
            var product = (await TotalsAsync(exchange)).Product;

            await PlaceAsync(exchange, "BRAAI", side, amount, asUser: user);

            var totals = await TotalsAsync(exchange);
            Assert.Equal((start.Rand, 1_000_000_000L), (totals.Rand, totals.Coins));
            Assert.True(totals.Product >= product, $"Rand × Coins fell after {user} {side} {amount}");
        }
        Assert.Equal(steps.Length, (await OrdersAsync(exchange)).Length);
    }

    /// <summary>
    /// All Rand on the exchange (every Rand Holding and the Reserve), all BRAAI (every Holding and the Reserve), and
    /// the Reserve's Rand × Coins.
    /// </summary>
    private static Task<(long Rand, long Coins, Int128 Product)> TotalsAsync(TestExchange exchange) =>
        exchange.WithServiceAsync<ExchangeDbContext, (long, long, Int128)>(async db =>
        {
            var holdings = await db.Set<Holding>().ToListAsync(Cancellation);
            var reserve = await db.Set<Reserve>().SingleAsync(Cancellation);
            var rand = holdings.Where(h => h.IsRand).Sum(h => h.Rand.Cents) + reserve.Rand.Cents;
            var coins = holdings.Where(h => !h.IsRand).Sum(h => h.Coins.Millionths) + reserve.Coins.Millionths;
            return (rand, coins, (Int128)reserve.Rand.Cents * reserve.Coins.Millionths);
        });
}
