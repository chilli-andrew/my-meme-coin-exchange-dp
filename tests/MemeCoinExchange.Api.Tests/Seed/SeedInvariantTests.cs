using System.Net.Http.Json;
using MemeCoinExchange.Core.Money;
using MemeCoinExchange.Features.Coins;
using MemeCoinExchange.Features.Orders;

namespace MemeCoinExchange.Tests.Seed;

[Collection<ReadsSeededExchange>]
public sealed class SeedInvariantTests(SeededExchange seeded)
{
    private static readonly Rand StartingRand = Rand.FromCents(10_000 * Rand.CentsPerRand);
    private static readonly Rand RandFloor = Rand.FromCents(1_000 * Rand.CentsPerRand);

    private sealed record NewCoinFormView(string Rand);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public void It_conserves_rand_across_every_holding_and_every_reserve()
    {
        var held = seeded.Holdings.Where(h => h.IsRand).Sum(h => h.Rand.Cents);
        var reserved = seeded.Reserves.Sum(r => r.Rand.Cents);

        Assert.Equal(6 * StartingRand.Cents, held + reserved);
    }

    [Fact]
    public void It_conserves_each_coin_across_its_holdings_and_its_reserve()
    {
        Assert.All(seeded.Coins, coin =>
        {
            var held = seeded.Holdings.Where(h => h.CoinId == coin.Id).Sum(h => h.Coins.Millionths);

            Assert.Equal((coin.Ticker, coin.TotalSupply.Millionths), (coin.Ticker, held + seeded.ReserveOf(coin).Coins.Millionths));
        });
    }

    [Fact]
    public void Every_order_records_a_reserve_that_replays_from_creation_and_never_leaks()
    {
        Assert.All(seeded.Coins, coin =>
        {
            var rand = coin.StartingLiquidity;
            var coins = StartingReserve.CoinsFor(coin.TotalSupply);
            var product = (Int128)rand.Cents * coins.Millionths;

            foreach (var order in seeded.OrdersOn(coin))
            {
                (rand, coins) = order.Side == OrderSide.Buy
                    ? (rand + order.RandAmount, coins - order.CoinAmount)
                    : (rand - order.RandAmount, coins + order.CoinAmount);
                Assert.Equal((coin.Ticker, order.Id, order.ReserveRand, order.ReserveCoins), (coin.Ticker, order.Id, rand, coins));

                // Rounding always goes against the User, so the Reserve never leaks.
                var next = (Int128)rand.Cents * coins.Millionths;
                Assert.True(next >= product, $"{coin.Ticker} Order {order.Id} shrank Rand × Coins");
                product = next;
            }

            var reserve = seeded.ReserveOf(coin);
            Assert.Equal((coin.Ticker, reserve.Rand, reserve.Coins), (coin.Ticker, rand, coins));
        });
    }

    [Fact]
    public void It_starts_every_coin_between_one_cent_and_five_rand_except_sub_cent_woof()
    {
        var lowest = Price.Of(Rand.FromCents(1), CoinAmount.FromMillionths(CoinAmount.MillionthsPerCoin));
        var highest = Price.Of(Rand.FromCents(500), CoinAmount.FromMillionths(CoinAmount.MillionthsPerCoin));

        Assert.All(seeded.Coins, coin =>
        {
            var price = StartingPrice(coin);
            Assert.Equal((coin.Ticker, coin.Ticker != "WOOF"), (coin.Ticker, price >= lowest && price <= highest));
        });
        Assert.Equal("R0.0005", StartingPrice(seeded.CoinBy("WOOF")).ToString());
    }

    [Fact]
    public void It_gives_bob_more_than_50_orders_and_more_than_anyone_else()
    {
        var placed = seeded.Orders
            .GroupBy(order => seeded.Users.Single(user => user.Id == order.UserId).Handle)
            .ToDictionary(byUser => byUser.Key, byUser => byUser.Count());
        var bob = placed["bob"];

        Assert.True(bob > 50, $"@bob placed {bob} Orders");
        Assert.All(placed.Where(byUser => byUser.Key != "bob"), byUser =>
            Assert.True(byUser.Value < bob, $"@{byUser.Key} placed {byUser.Value} Orders to @bob's {bob}"));
    }

    [Fact]
    public void It_leaves_everyone_but_finn_at_least_the_rand_floor()
    {
        Assert.All(seeded.Users.Where(user => user.Handle != "finn"), user =>
        {
            var rand = seeded.HoldingsOf(user).Single(h => h.IsRand).Rand;
            Assert.True(rand >= RandFloor, $"@{user.Handle} has {rand}");
        });
    }

    [Fact]
    public async Task It_leaves_finn_with_exactly_ten_thousand_rand_and_nothing_else()
    {
        var finn = seeded.UserBy("finn");

        var form = await seeded.Exchange.CreateClient(asUser: "finn")
            .GetFromJsonAsync<NewCoinFormView>("/api/coins/new", Cancellation);

        Assert.Equal("R10,000.00", form!.Rand);
        Assert.Equal(StartingRand, seeded.HoldingsOf(finn).Single(h => h.IsRand).Rand);
        Assert.DoesNotContain(seeded.HoldingsOf(finn), h => !h.IsRand && h.Coins > CoinAmount.Zero);
        Assert.DoesNotContain(seeded.Orders, order => order.UserId == finn.Id);
    }

    [Fact]
    public void It_leaves_eish_listed_with_no_orders_at_all()
    {
        var eish = seeded.CoinBy("EISH");

        Assert.Null(eish.DelistedAt);
        Assert.Empty(seeded.OrdersOn(eish));
    }

    [Fact]
    public void It_delists_rugpul_with_no_orders_after_it_and_emma_still_holding()
    {
        var rugpul = seeded.CoinBy("RUGPUL");
        var emma = seeded.UserBy("emma");

        var delistedAt = Assert.NotNull(rugpul.DelistedAt);
        Assert.True(delistedAt < TestExchange.Now);
        Assert.All(seeded.OrdersOn(rugpul), order => Assert.True(order.CreatedAt <= delistedAt));
        var emmaHolds = seeded.HoldingsOf(emma).Single(h => h.CoinId == rugpul.Id).Coins;
        Assert.True(emmaHolds > CoinAmount.Zero);
    }

    private static Price StartingPrice(Coin coin) =>
        Price.Of(coin.StartingLiquidity, StartingReserve.CoinsFor(coin.TotalSupply));
}
