using System.Net.Http.Json;

namespace MemeCoinExchange.Tests.Features.Coins;

public sealed class NewCoinFormEndpointsTests
{
    private sealed record NewCoinForm(string Rand);

    private sealed record StartingPrice(string? Price);

    private sealed record CoinPage(string Price);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private static async Task<string?> PreviewAsync(HttpClient client, string totalSupply, string startingLiquidity)
    {
        var query = $"totalSupply={Uri.EscapeDataString(totalSupply)}&startingLiquidity={Uri.EscapeDataString(startingLiquidity)}";
        var preview = await client.GetFromJsonAsync<StartingPrice>($"/api/coins/new/starting-price?{query}", Cancellation);
        return preview!.Price;
    }

    [Fact]
    public async Task The_form_says_how_much_rand_the_current_user_has()
    {
        await using var braai = await BraaiExchange.StartAsync();

        var chloe = await braai.Exchange.CreateClient("chloe").GetFromJsonAsync<NewCoinForm>("/api/coins/new", Cancellation);
        var alice = await braai.Exchange.CreateClient().GetFromJsonAsync<NewCoinForm>("/api/coins/new", Cancellation);

        Assert.Equal(new NewCoinForm("R8,000.00"), chloe);
        Assert.Equal(new NewCoinForm("R0.00"), alice);
    }

    [Theory]
    [InlineData("WOOF", "250000", "100", "R0.0005")]
    [InlineData("WOOF", "3000", "100", "R0.04167")]
    [InlineData("WOOF", "200", "128", "R0.80")]
    [InlineData("WOOF", "100", "10000", "R125.00")]
    [InlineData("WOOF", "900", "2000", "R2.78")]
    public async Task The_starting_price_preview_is_the_price_the_new_coin_page_shows(
        string ticker,
        string totalSupply,
        string startingLiquidity,
        string price)
    {
        await using var exchange = await TestExchange.StartAsync();
        await exchange.CreateUserAsync("alice", isAdmin: true);
        await exchange.CreateUserAsync("bob", rand: 10_000);
        var bob = exchange.CreateClient("bob");

        var preview = await PreviewAsync(bob, totalSupply, startingLiquidity);
        await bob.PostAsJsonAsync(
            "/api/coins",
            new { name = "Woof", ticker, emoji = "🐕", totalSupply, startingLiquidity },
            Cancellation);
        var page = await bob.GetFromJsonAsync<CoinPage>($"/api/coins/{ticker}", Cancellation);

        Assert.Equal(price, preview);
        Assert.Equal(price, page!.Price);
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("1000", "")]
    [InlineData("", "2000")]
    [InlineData("lots", "2000")]
    [InlineData("1000", "R2000")]
    [InlineData("1000", "0")]
    [InlineData("1000", "-5")]
    [InlineData("0", "2000")]
    [InlineData("0.000001", "2000")]
    [InlineData("10000000000000", "2000")]
    [InlineData("1000", "100000000000000000000")]
    public async Task There_is_no_preview_until_both_amounts_give_a_price(string totalSupply, string startingLiquidity)
    {
        await using var exchange = await TestExchange.StartAsync();

        Assert.Null(await PreviewAsync(exchange.CreateClient(), totalSupply, startingLiquidity));
    }

    [Fact]
    public async Task The_preview_leaves_the_range_rules_to_creating_the_coin()
    {
        await using var exchange = await TestExchange.StartAsync();

        Assert.Equal("R25.25", await PreviewAsync(exchange.CreateClient(), "99", "2000"));
    }

    [Fact]
    public async Task The_preview_reads_no_query_as_nothing_typed_yet()
    {
        await using var exchange = await TestExchange.StartAsync();

        var preview = await exchange.CreateClient()
            .GetFromJsonAsync<StartingPrice>("/api/coins/new/starting-price", Cancellation);

        Assert.Null(preview!.Price);
    }
}
