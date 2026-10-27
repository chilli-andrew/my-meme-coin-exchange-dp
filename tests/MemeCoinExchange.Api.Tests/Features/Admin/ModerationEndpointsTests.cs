using System.Net;
using System.Net.Http.Json;
using static MemeCoinExchange.Tests.Features.Admin.AdminTesting;

namespace MemeCoinExchange.Tests.Features.Admin;

/// <summary>Delisting and relisting a Coin from the Admin table, over HTTP.</summary>
public sealed class ModerationEndpointsTests
{
    private sealed record ModeratedCoin(string Emoji, string Name, string Ticker, string Status, bool IsDelisted);

    private sealed record AdminPage(ModeratedCoin[] Coins);

    private static Task<HttpResponseMessage> ModerateAsync(TestExchange exchange, string asUser, string ticker, string act) =>
        exchange.CreateClient(asUser).PostAsync($"/api/admin/coins/{ticker}/{act}", content: null, Cancellation);

    private static async Task<ModeratedCoin> ModeratedAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ModeratedCoin>(Cancellation))!;
    }

    private static async Task<string> StatusOfBraaiAsync(TestExchange exchange)
    {
        var page = await exchange.CreateClient("alice").GetFromJsonAsync<AdminPage>("/api/admin", Cancellation);
        return page!.Coins.Single(coin => coin.Ticker == "BRAAI").Status;
    }

    [Fact]
    public async Task Delisting_records_when_it_happened()
    {
        await using var braai = await BraaiExchange.StartAsync();

        var coin = await ModeratedAsync(await ModerateAsync(braai.Exchange, "alice", "BRAAI", "delist"));

        Assert.Equal(new ModeratedCoin("🔥", "Braai Coin", "BRAAI", "Delisted 14 Mar 2026, 14:00", true), coin);
        Assert.Equal("Delisted 14 Mar 2026, 14:00", await StatusOfBraaiAsync(braai.Exchange));
    }

    [Fact]
    public async Task Delisting_a_delisted_coin_again_restamps_when()
    {
        await using var braai = await BraaiExchange.StartAsync();
        await braai.Exchange.DelistAsync("BRAAI", TestExchange.Now.AddHours(-3));

        var coin = await ModeratedAsync(await ModerateAsync(braai.Exchange, "alice", "BRAAI", "delist"));

        Assert.Equal("Delisted 14 Mar 2026, 14:00", coin.Status);
    }

    [Fact]
    public async Task Relisting_clears_when_it_was_delisted()
    {
        await using var braai = await BraaiExchange.StartAsync();
        await braai.Exchange.DelistAsync("BRAAI", TestExchange.Now.AddHours(-3));

        var coin = await ModeratedAsync(await ModerateAsync(braai.Exchange, "alice", "BRAAI", "relist"));

        Assert.Equal(new ModeratedCoin("🔥", "Braai Coin", "BRAAI", "Listed", false), coin);
        Assert.Equal("Listed", await StatusOfBraaiAsync(braai.Exchange));
    }

    [Fact]
    public async Task Relisting_a_listed_coin_changes_nothing()
    {
        await using var braai = await BraaiExchange.StartAsync();

        var coin = await ModeratedAsync(await ModerateAsync(braai.Exchange, "alice", "BRAAI", "relist"));

        Assert.Equal("Listed", coin.Status);
    }

    [Theory]
    [InlineData("delist")]
    [InlineData("relist")]
    public async Task An_unknown_ticker_is_a_404_problem(string act)
    {
        await using var braai = await BraaiExchange.StartAsync();

        var response = await ModerateAsync(braai.Exchange, "alice", "NOPE", act);

        Assert.Equal("Coin not found", (await ReadProblemAsync(response, HttpStatusCode.NotFound)).Title);
    }

    [Fact]
    public async Task A_non_admin_cannot_delist_and_the_coin_stays_listed()
    {
        await using var braai = await BraaiExchange.StartAsync();

        var response = await ModerateAsync(braai.Exchange, "bob", "BRAAI", "delist");

        Assert.Equal("Only an Admin can do that", (await ReadProblemAsync(response, HttpStatusCode.Forbidden)).Title);
        Assert.Equal("Listed", await StatusOfBraaiAsync(braai.Exchange));
    }

    [Fact]
    public async Task A_non_admin_cannot_relist_and_the_coin_stays_delisted()
    {
        await using var braai = await BraaiExchange.StartAsync();
        await braai.Exchange.DelistAsync("BRAAI", TestExchange.Now.AddHours(-3));

        var response = await ModerateAsync(braai.Exchange, "bob", "BRAAI", "relist");

        Assert.Equal("Only an Admin can do that", (await ReadProblemAsync(response, HttpStatusCode.Forbidden)).Title);
        Assert.Equal("Delisted 14 Mar 2026, 11:00", await StatusOfBraaiAsync(braai.Exchange));
    }
}
