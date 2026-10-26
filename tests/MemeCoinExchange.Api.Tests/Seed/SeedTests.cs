using System.Net.Http.Json;

namespace MemeCoinExchange.Tests.Seed;

[Collection<ReadsSeededExchange>]
public sealed class SeedTests(SeededExchange seeded)
{
    private sealed record UserView(string Handle, bool IsAdmin);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task It_creates_the_six_users_with_only_alice_as_an_admin()
    {
        var client = seeded.Exchange.CreateClient();

        var users = await client.GetFromJsonAsync<UserView[]>("/api/users", Cancellation);
        var current = await client.GetFromJsonAsync<UserView>("/api/users/current", Cancellation);

        Assert.Equal(
            [
                new UserView("alice", true),
                new UserView("bob", false),
                new UserView("chloe", false),
                new UserView("dave", false),
                new UserView("emma", false),
                new UserView("finn", false),
            ],
            users!);
        Assert.Equal("alice", current!.Handle);
    }

    [Fact]
    public void It_creates_the_18_coins_each_with_a_creator_and_a_reserve()
    {
        Assert.Equal(
            [
                "BRAAI", "LOADS", "RHINO", "VUVU", "TAXI", "RUGPUL", "BILTNG", "WOOF", "JOL",
                "PROTEA", "ROBOT", "MEOW", "FROG", "HODL", "LEKKER", "BANANA", "MOON", "EISH",
            ],
            seeded.Coins.Select(coin => coin.Ticker));
        Assert.All(seeded.Coins, coin => Assert.Single(seeded.Reserves, reserve => reserve.CoinId == coin.Id));
        Assert.Equal(
            ["alice", "bob", "chloe", "dave", "emma"],
            seeded.Coins
                .Select(coin => seeded.Users.Single(user => user.Id == coin.CreatorId).Handle)
                .Distinct()
                .Order());
    }

    [Fact]
    public void It_places_400_to_600_orders_each_after_its_coin_was_created()
    {
        Assert.InRange(seeded.Orders.Count, 400, 600);
        Assert.All(seeded.Orders, order =>
            Assert.True(order.CreatedAt > seeded.Coins.Single(coin => coin.Id == order.CoinId).CreatedAt));
    }
}
