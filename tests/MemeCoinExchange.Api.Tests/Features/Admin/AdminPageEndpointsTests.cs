using System.Net;
using System.Net.Http.Json;
using MemeCoinExchange.Core.Database;
using MemeCoinExchange.Core.Money;
using MemeCoinExchange.Features.Portfolio;
using Microsoft.EntityFrameworkCore;
using static MemeCoinExchange.Tests.Features.Admin.AdminTesting;

namespace MemeCoinExchange.Tests.Features.Admin;

public sealed class AdminPageEndpointsTests
{
    private sealed record AdminPage(ModeratedCoin[] Coins, Editor Editor);

    private sealed record ModeratedCoin(string Emoji, string Name, string Ticker, string Status, bool IsDelisted);

    private sealed record Editor(string[] Users, Option[] Holdings, string User, string Holding, string Amount);

    private sealed record Option(string Value, string Label);

    private static async Task<AdminPage> LoadAsync(BraaiExchange braai, string query = "")
    {
        var response = await braai.Exchange.CreateClient("alice").GetAsync($"/api/admin{query}", Cancellation);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AdminPage>(Cancellation))!;
    }

    [Fact]
    public async Task A_non_admin_is_refused_the_admin_page()
    {
        await using var braai = await BraaiExchange.StartAsync();

        var response = await braai.Exchange.CreateClient("bob").GetAsync("/api/admin", Cancellation);

        var problem = await ReadProblemAsync(response, HttpStatusCode.Forbidden);
        Assert.Equal("Only an Admin can do that", problem.Title);
    }

    [Fact]
    public async Task With_no_cookie_the_page_is_alices_who_is_an_admin()
    {
        await using var braai = await BraaiExchange.StartAsync();

        var response = await braai.Exchange.CreateClient().GetAsync("/api/admin", Cancellation);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Lists_every_coin_oldest_first_listed_and_delisted()
    {
        await using var braai = await BraaiExchange.StartAsync();
        var rugpul = await braai.Exchange.CreateCoinAsync(
            braai.Bob, "Rug Pull", "RUGPUL", "🪤", supplyCoins: 1_000, startingLiquidityRand: 1_000);
        // 11:00 in Johannesburg, three hours before Now. Written straight to the table until Coins can delist.
        var delistedAt = TestExchange.Now.AddHours(-3).ToUnixTimeMilliseconds();
        await braai.Exchange.WithServiceAsync<ExchangeDbContext>(db => db.Database.ExecuteSqlAsync(
            $"UPDATE coins SET delisted_at = {delistedAt} WHERE id = {rugpul.Id}", Cancellation));

        var page = await LoadAsync(braai);

        Assert.Equal(
            [
                new ModeratedCoin("🔥", "Braai Coin", "BRAAI", "Listed", IsDelisted: false),
                new ModeratedCoin("🪤", "Rug Pull", "RUGPUL", "Delisted 14 Mar 2026, 11:00", IsDelisted: true),
            ],
            page.Coins);
    }

    [Fact]
    public async Task With_no_coins_the_table_is_empty()
    {
        await using var exchange = await TestExchange.StartAsync();
        await exchange.CreateUserAsync("alice", isAdmin: true);

        var page = await exchange.CreateClient().GetFromJsonAsync<AdminPage>("/api/admin", Cancellation);

        Assert.Empty(page!.Coins);
        Assert.Equal([new Option("rand", "Rand")], page.Editor.Holdings);
    }

    [Fact]
    public async Task The_editor_starts_on_the_admins_own_rand_and_offers_every_user_and_every_coin()
    {
        await using var braai = await BraaiExchange.StartAsync();
        await braai.Exchange.CreateUserAsync("dave");
        await braai.Exchange.WithServiceAsync<HoldingService>(holdings =>
            holdings.ChangeRandAsync(braai.Alice.Id, Rand.FromCents(800_000), Cancellation));

        var editor = (await LoadAsync(braai)).Editor;

        Assert.Equal(["alice", "chloe", "bob", "dave"], editor.Users);
        Assert.Equal([new Option("rand", "Rand"), new Option("BRAAI", "🔥 BRAAI")], editor.Holdings);
        Assert.Equal(("alice", "rand", "8000.00"), (editor.User, editor.Holding, editor.Amount));
    }

    [Fact]
    public async Task The_pickers_choose_a_users_holding_of_a_coin()
    {
        await using var braai = await BraaiExchange.StartAsync();

        var editor = (await LoadAsync(braai, "?user=chloe&holding=BRAAI")).Editor;

        Assert.Equal(("chloe", "BRAAI", "200"), (editor.User, editor.Holding, editor.Amount));
    }

    [Fact]
    public async Task A_coin_the_user_holds_none_of_reads_as_zero()
    {
        await using var braai = await BraaiExchange.StartAsync();

        var editor = (await LoadAsync(braai, "?user=bob&holding=BRAAI")).Editor;

        Assert.Equal(("bob", "BRAAI", "0"), (editor.User, editor.Holding, editor.Amount));
    }

    [Fact]
    public async Task Picking_rand_shows_the_users_rand_to_the_cent()
    {
        await using var braai = await BraaiExchange.StartAsync();

        var editor = (await LoadAsync(braai, "?user=bob&holding=rand")).Editor;

        Assert.Equal(("bob", "rand", "10000.00"), (editor.User, editor.Holding, editor.Amount));
    }

    [Fact]
    public async Task An_unknown_user_or_coin_falls_back_to_the_admins_own_rand()
    {
        await using var braai = await BraaiExchange.StartAsync();

        var editor = (await LoadAsync(braai, "?user=nobody&holding=NOPE")).Editor;

        Assert.Equal(("alice", "rand", "0.00"), (editor.User, editor.Holding, editor.Amount));
    }
}
