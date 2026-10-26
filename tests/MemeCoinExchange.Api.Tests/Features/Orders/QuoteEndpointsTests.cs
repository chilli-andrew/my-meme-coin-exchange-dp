using System.Net;
using System.Net.Http.Json;

namespace MemeCoinExchange.Tests.Features.Orders;

/// <summary>The TypeScript app's <c>routes/quote.test.ts</c>, over HTTP.</summary>
public sealed class QuoteEndpointsTests
{
    private sealed record Quote(string Rand, string Coins, string Price);

    private sealed record Problem(int Status, Dictionary<string, string[]> Errors);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    /// <summary>The canonical exchange, plus @chloe's DUST: R100 and 200,000 Coins.</summary>
    private static async Task<BraaiExchange> StartAsync()
    {
        var braai = await BraaiExchange.StartAsync();
        await braai.Exchange.CreateCoinAsync(
            braai.Chloe, "Dust Coin", "DUST", "🪨", supplyCoins: 250_000, startingLiquidityRand: 100);
        return braai;
    }

    private static Task<HttpResponseMessage> QuoteAsync(
        TestExchange exchange,
        string ticker,
        string side,
        string amount,
        string asUser = "bob") =>
        exchange.CreateClient(asUser).GetAsync(
            $"/api/coins/{ticker}/quote?side={side}&amount={Uri.EscapeDataString(amount)}", Cancellation);

    private static async Task<Quote> QuotedAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Quote>(Cancellation))!;
    }

    private static async Task<Problem> RejectedAsync(HttpResponseMessage response)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        return (await response.Content.ReadFromJsonAsync<Problem>(Cancellation))!;
    }

    [Theory]
    // 800 × 100 ÷ 2,100 = 38.0952380…; R2,100 ÷ 761.904762 Coins = R2.7562…
    [InlineData("BRAAI", "100", "R100.00", "38.095238", "R2.76")]
    // 800 × 200 ÷ 2,200 = 72.7272727…, rounded down rather than up.
    [InlineData("BRAAI", "200", "R200.00", "72.727272", "R3.02")]
    [InlineData("DUST", "0.50", "R0.50", "995.024875", "R0.000505")]
    [InlineData("DUST", "5000", "R5,000.00", "196,078.431372", "R1.30")]
    public async Task A_buy_quote_shows_what_the_rand_gets_and_where_the_price_moves(
        string ticker, string amount, string rand, string coins, string price)
    {
        await using var braai = await StartAsync();

        var quote = await QuotedAsync(await QuoteAsync(braai.Exchange, ticker, "buy", amount));

        Assert.Equal(new Quote(rand, coins, price), quote);
    }

    [Theory]
    [InlineData("BRAAI", "100", "R222.22", "100", "R1.98")]
    [InlineData("BRAAI", "1", "R2.49", "1", "R2.49")]
    [InlineData("DUST", "1000", "R0.49", "1,000", "R0.0004951")]
    [InlineData("DUST", "50000", "R20.00", "50,000", "R0.00032")]
    public async Task A_sell_quote_shows_what_the_coins_get_and_where_the_price_moves(
        string ticker, string amount, string rand, string coins, string price)
    {
        await using var braai = await StartAsync();

        var quote = await QuotedAsync(await QuoteAsync(braai.Exchange, ticker, "sell", amount, asUser: "chloe"));

        Assert.Equal(new Quote(rand, coins, price), quote);
    }

    [Fact]
    public async Task A_quote_over_the_users_rand_is_rejected_with_what_they_have()
    {
        await using var braai = await StartAsync();
        await braai.Exchange.CreateUserAsync("finn", rand: 50);

        var response = await QuoteAsync(braai.Exchange, "BRAAI", "buy", "50.01", asUser: "finn");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(["You only have R50.00"], (await RejectedAsync(response)).Errors["amount"]);
    }

    [Theory]
    [InlineData("", 400, "Enter a number")]
    [InlineData("lots", 400, "Enter a number")]
    [InlineData("1.005", 400, "Use no more than 2 decimal places")]
    [InlineData("0", 422, "Enter an amount above R0.00")]
    [InlineData("10000.01", 422, "You only have R10,000.00")]
    [InlineData("100000000000000000000", 422, "You only have R10,000.00")]
    public async Task A_quote_carries_the_rejection_the_order_would_get(string amount, int status, string message)
    {
        await using var braai = await StartAsync();

        var response = await QuoteAsync(braai.Exchange, "BRAAI", "buy", amount);

        Assert.Equal((HttpStatusCode)status, response.StatusCode);
        Assert.Equal([message], (await RejectedAsync(response)).Errors["amount"]);
    }

    [Fact]
    public async Task A_quote_with_no_amount_reads_as_blank()
    {
        await using var braai = await StartAsync();

        var response = await braai.Exchange.CreateClient("bob")
            .GetAsync("/api/coins/BRAAI/quote?side=buy", Cancellation);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(["Enter a number"], (await RejectedAsync(response)).Errors["amount"]);
    }

    [Theory]
    [InlineData("?side=steal&amount=100")]
    [InlineData("?side=&amount=100")]
    [InlineData("?amount=100")]
    public async Task A_quote_needs_a_side_of_buy_or_sell(string query)
    {
        await using var braai = await StartAsync();

        var response = await braai.Exchange.CreateClient("bob").GetAsync($"/api/coins/BRAAI/quote{query}", Cancellation);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(["Choose Buy or Sell"], (await RejectedAsync(response)).Errors["side"]);
    }

    [Fact]
    public async Task A_quote_for_an_unknown_ticker_is_a_404()
    {
        await using var braai = await StartAsync();

        var response = await QuoteAsync(braai.Exchange, "NOPE", "buy", "100");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("buy")]
    [InlineData("sell")]
    public async Task A_delisted_coin_cannot_be_quoted(string side)
    {
        await using var braai = await StartAsync();
        await braai.Exchange.DelistAsync("BRAAI");

        var response = await QuoteAsync(braai.Exchange, "BRAAI", side, "100", asUser: "chloe");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(
            ["BRAAI is delisted, so it can't be Bought or Sold"],
            (await RejectedAsync(response)).Errors["amount"]);
    }
}
