using MemeCoinExchange.Core.Database;
using MemeCoinExchange.Core.Money;
using MemeCoinExchange.Features.Coins;
using MemeCoinExchange.Features.Orders;
using MemeCoinExchange.Features.Portfolio;
using Microsoft.EntityFrameworkCore;

namespace MemeCoinExchange.Tests.Core.Database;

/// <summary>Every table stores and reads back each unit at the largest amount the exchange could hold, exactly.</summary>
public sealed class SchemaRoundTripTests
{
    // The largest Coin supply Create Coin allows: a billion Coins.
    private static readonly CoinAmount LargestCoins = CoinAmount.FromMillionths(1_000_000_000 * CoinAmount.MillionthsPerCoin);

    // Far more Rand than the whole exchange holds: R10 trillion.
    private static readonly Rand LargestRand = Rand.FromCents(10_000_000_000_000 * Rand.CentsPerRand);

    private static readonly DateTimeOffset CreatedAt = new(2026, 3, 14, 10, 5, 0, 123, TimeSpan.Zero);

    [Fact]
    public async Task Each_table_keeps_its_amounts_and_instants_exactly()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var exchange = await TestExchange.StartAsync();
        var creator = await exchange.CreateUserAsync("carol");

        var coinId = await exchange.WithServiceAsync<ExchangeDbContext, int>(async db =>
        {
            var coin = new Coin("Braai Coin", "BRAAI", "🔥", LargestCoins, LargestRand, creator.Id, CreatedAt);
            db.Add(coin);
            await db.SaveChangesAsync(cancellationToken);
            db.Add(new Reserve(coin.Id, LargestRand, LargestCoins));
            db.Add(Holding.OfRand(creator.Id, LargestRand));
            db.Add(Holding.OfCoin(creator.Id, coin.Id, LargestCoins));
            db.Add(new Order(
                creator.Id, coin.Id, OrderSide.Sell, LargestRand, LargestCoins, LargestRand, LargestCoins, CreatedAt));
            await db.SaveChangesAsync(cancellationToken);
            return coin.Id;
        });

        await exchange.WithServiceAsync<ExchangeDbContext>(async db =>
        {
            var coin = await db.Set<Coin>().SingleAsync(cancellationToken);
            Assert.Equal(LargestCoins, coin.TotalSupply);
            Assert.Equal(LargestRand, coin.StartingLiquidity);
            Assert.Equal(CreatedAt, coin.CreatedAt);
            Assert.Null(coin.DelistedAt);

            var reserve = await db.Set<Reserve>().SingleAsync(cancellationToken);
            Assert.Equal((coinId, LargestRand, LargestCoins), (reserve.CoinId, reserve.Rand, reserve.Coins));

            var holdings = await db.Set<Holding>().OrderBy(h => h.Id).ToListAsync(cancellationToken);
            Assert.Equal(2, holdings.Count);
            Assert.Equal((null, LargestRand), (holdings[0].CoinId, holdings[0].Rand));
            Assert.Equal((coinId, LargestCoins), (holdings[1].CoinId, holdings[1].Coins));

            var order = await db.Set<Order>().SingleAsync(cancellationToken);
            Assert.Equal(OrderSide.Sell, order.Side);
            Assert.Equal((LargestRand, LargestCoins), (order.RandAmount, order.CoinAmount));
            Assert.Equal((LargestRand, LargestCoins), (order.ReserveRand, order.ReserveCoins));
            Assert.Equal(CreatedAt, order.CreatedAt);
        });
    }

    [Fact]
    public async Task Amounts_instants_and_sides_are_stored_as_the_typescript_schema_stores_them()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var exchange = await TestExchange.StartAsync();
        var creator = await exchange.CreateUserAsync("carol");

        await exchange.WithServiceAsync<ExchangeDbContext>(async db =>
        {
            var coin = new Coin("Braai Coin", "BRAAI", "🔥", LargestCoins, LargestRand, creator.Id, CreatedAt);
            db.Add(coin);
            await db.SaveChangesAsync(cancellationToken);
            db.Add(new Order(
                creator.Id, coin.Id, OrderSide.Buy, LargestRand, LargestCoins, LargestRand, LargestCoins, CreatedAt));
            await db.SaveChangesAsync(cancellationToken);

            var stored = await db.Database
                .SqlQuery<StoredOrder>(
                    $"SELECT side AS Side, rand_amount AS RandAmount, coin_amount AS CoinAmount, created_at AS CreatedAt FROM orders")
                .SingleAsync(cancellationToken);
            Assert.Equal(
                new StoredOrder("buy", LargestRand.Cents, LargestCoins.Millionths, CreatedAt.ToUnixTimeMilliseconds()),
                stored);
        });
    }

    private sealed record StoredOrder(string Side, long RandAmount, long CoinAmount, long CreatedAt);
}
