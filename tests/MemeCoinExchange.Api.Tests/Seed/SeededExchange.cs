using MemeCoinExchange.Core.Database;
using MemeCoinExchange.Features.Coins;
using MemeCoinExchange.Features.Orders;
using MemeCoinExchange.Features.Portfolio;
using MemeCoinExchange.Features.Users;
using MemeCoinExchange.Seed;
using Microsoft.EntityFrameworkCore;

namespace MemeCoinExchange.Tests.Seed;

/// <summary>
/// One seeded exchange, seeded once and shared by every test in the <see cref="ReadsSeededExchange"/> collection
/// (ADR 0002).
/// </summary>
/// <remarks>
/// Each test normally gets a freshly migrated database of its own, and this bends that: seeding replays the whole
/// story through the app's own services and takes a few seconds, so a database per test would add that to every
/// test, on <c>main</c> and on each Checkpoint CI checks. The tests sharing it only ever read, so they can't
/// disturb each other. Any test that writes must start a <see cref="TestExchange"/> of its own instead.
/// </remarks>
public sealed class SeededExchange : IAsyncLifetime
{
    private TestExchange? _exchange;

    public TestExchange Exchange => _exchange ?? throw new InvalidOperationException("Not seeded yet");

    /// <summary>Every User, by id.</summary>
    public IReadOnlyList<User> Users { get; private set; } = [];

    /// <summary>Every Coin, by id.</summary>
    public IReadOnlyList<Coin> Coins { get; private set; } = [];

    internal IReadOnlyList<Reserve> Reserves { get; private set; } = [];

    internal IReadOnlyList<Holding> Holdings { get; private set; } = [];

    /// <summary>Every Order, oldest first, the way the Price series reads them.</summary>
    internal IReadOnlyList<Order> Orders { get; private set; } = [];

    public async ValueTask InitializeAsync()
    {
        _exchange = await TestExchange.StartAsync();
        await SeedAsync(_exchange, TestExchange.Now);

        await _exchange.WithServiceAsync<ExchangeDbContext>(async db =>
        {
            var cancellationToken = TestContext.Current.CancellationToken;
            Users = await db.Set<User>().AsNoTracking().OrderBy(u => u.Id).ToListAsync(cancellationToken);
            Coins = await db.Set<Coin>().AsNoTracking().OrderBy(c => c.Id).ToListAsync(cancellationToken);
            Reserves = await db.Set<Reserve>().AsNoTracking().OrderBy(r => r.CoinId).ToListAsync(cancellationToken);
            Holdings = await db.Set<Holding>().AsNoTracking().OrderBy(h => h.Id).ToListAsync(cancellationToken);
            Orders = [.. (await db.Set<Order>().AsNoTracking().ToListAsync(cancellationToken))
                .OrderBy(o => o.CreatedAt).ThenBy(o => o.Id)];
        });
    }

    /// <summary>Tells the story into <paramref name="exchange"/>, up to <paramref name="now"/>.</summary>
    public static Task SeedAsync(TestExchange exchange, DateTimeOffset now) =>
        exchange.WithServiceAsync<ExchangeSeeder>(seeder => seeder.SeedAsync(now, TestContext.Current.CancellationToken));

    public User UserBy(string handle) => Users.Single(u => u.Handle == handle);

    public Coin CoinBy(string ticker) => Coins.Single(c => c.Ticker == ticker);

    internal Reserve ReserveOf(Coin coin) => Reserves.Single(r => r.CoinId == coin.Id);

    internal IEnumerable<Order> OrdersOn(Coin coin) => Orders.Where(o => o.CoinId == coin.Id);

    internal IEnumerable<Holding> HoldingsOf(User user) => Holdings.Where(h => h.UserId == user.Id);

    public async ValueTask DisposeAsync()
    {
        if (_exchange is not null)
        {
            await _exchange.DisposeAsync();
        }
    }
}

/// <summary>
/// The tests that read the one <see cref="SeededExchange"/>. A test class joins with
/// <c>[Collection&lt;ReadsSeededExchange&gt;]</c> and takes the <see cref="SeededExchange"/> in its constructor.
/// </summary>
[CollectionDefinition]
public sealed class ReadsSeededExchange : ICollectionFixture<SeededExchange>;
