using System.Net;
using System.Net.Http.Json;
using MemeCoinExchange.Features.Portfolio;

namespace MemeCoinExchange.Tests.Features.Coins;

public sealed class CoinPageEndpointsTests
{
    private sealed record CoinPage(CoinHeader Coin, string Creator, string Price, string Rand, string Holding);

    private sealed record CoinHeader(string Emoji, string Name, string Ticker, string? DelistedAt, string? DelistedError);

    private sealed record Problem(int Status, string Title);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_braai_opening_has_a_reserve_of_R2000_and_800_coins_and_chloe_keeps_the_rest()
    {
        await using var braai = await BraaiExchange.StartAsync();

        var (chloeRand, chloeBraai, bobRand, aliceRand) = await braai.Exchange.WithServiceAsync<HoldingService, (string, string, string, string)>(
            async holdings => (
                (await holdings.GetRandAsync(braai.Chloe.Id, Cancellation)).ToString(),
                (await holdings.GetCoinsAsync(braai.Chloe.Id, braai.Braai.Id, Cancellation)).ToString(),
                (await holdings.GetRandAsync(braai.Bob.Id, Cancellation)).ToString(),
                (await holdings.GetRandAsync(braai.Alice.Id, Cancellation)).ToString()));

        Assert.Equal(("R8,000.00", "200", "R10,000.00", "R0.00"), (chloeRand, chloeBraai, bobRand, aliceRand));
        var page = await braai.Exchange.CreateClient().GetFromJsonAsync<CoinPage>("/api/coins/BRAAI", Cancellation);
        Assert.Equal("R2.50", page!.Price);
    }

    [Fact]
    public async Task The_header_shows_the_coin_its_creator_and_its_price()
    {
        await using var braai = await BraaiExchange.StartAsync();

        var page = await braai.Exchange.CreateClient().GetFromJsonAsync<CoinPage>("/api/coins/BRAAI", Cancellation);

        Assert.Equal(
            new CoinPage(new CoinHeader("🔥", "Braai Coin", "BRAAI", null, null), "chloe", "R2.50", "R0.00", "0"),
            page);
    }

    [Fact]
    public async Task The_viewer_sees_the_price_after_their_buy_and_what_they_now_hold()
    {
        await using var braai = await BraaiExchange.StartAsync();
        await braai.Exchange.BuyAsync(braai.Bob, "BRAAI", "100");

        var page = await braai.Exchange.CreateClient("bob").GetFromJsonAsync<CoinPage>("/api/coins/BRAAI", Cancellation);

        Assert.Equal(("R2.76", "R9,900.00", "38.095238"), (page!.Price, page.Rand, page.Holding));
    }

    [Fact]
    public async Task A_delisted_coin_says_when_it_was_delisted_and_why_it_cannot_be_bought_or_sold()
    {
        await using var braai = await BraaiExchange.StartAsync();
        await braai.Exchange.DelistAsync("BRAAI", TestExchange.Now.AddHours(-6));

        var page = await braai.Exchange.CreateClient().GetFromJsonAsync<CoinPage>("/api/coins/BRAAI", Cancellation);

        Assert.Equal(
            new CoinHeader("🔥", "Braai Coin", "BRAAI", "14 Mar 2026, 08:00", "BRAAI is delisted, so it can't be Bought or Sold"),
            page!.Coin);
    }

    [Fact]
    public async Task A_relisted_coin_has_no_banner_and_can_be_traded_again()
    {
        await using var braai = await BraaiExchange.StartAsync();
        await braai.Exchange.DelistAsync("BRAAI", TestExchange.Now.AddHours(-6));
        await braai.Exchange.RelistAsync("BRAAI");

        var page = await braai.Exchange.CreateClient().GetFromJsonAsync<CoinPage>("/api/coins/BRAAI", Cancellation);

        Assert.Equal((null, null), (page!.Coin.DelistedAt, page.Coin.DelistedError));
    }

    [Fact]
    public async Task An_unknown_ticker_is_a_404_problem()
    {
        await using var braai = await BraaiExchange.StartAsync();

        var response = await braai.Exchange.CreateClient().GetAsync("/api/coins/NOPE", Cancellation);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(new Problem(404, "Coin not found"), await response.Content.ReadFromJsonAsync<Problem>(Cancellation));
    }
}
