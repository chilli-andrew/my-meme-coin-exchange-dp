using System.Globalization;
using System.Text.Json;
using MemeCoinExchange.Core.Database;
using MemeCoinExchange.Core.Money;
using MemeCoinExchange.Core.Results;
using MemeCoinExchange.Features.Coins;
using MemeCoinExchange.Features.Orders;
using MemeCoinExchange.Features.Portfolio;
using MemeCoinExchange.Features.Users;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace MemeCoinExchange.Tests;

/// <summary>
/// The whole app over HTTP, on a freshly migrated, empty database of its own, with its clock stopped at
/// <see cref="Now"/>. Start one per test: <c>await using var exchange = await TestExchange.StartAsync();</c>
/// </summary>
public sealed class TestExchange : IAsyncDisposable
{
    /// <summary>The exchange's "now" in every test: 14:00 in Johannesburg on 14 March 2026.</summary>
    public static readonly DateTimeOffset Now = new(2026, 3, 14, 12, 0, 0, TimeSpan.Zero);

    private readonly SqliteConnection _database;
    private readonly WebApplicationFactory<Program> _app;

    private TestExchange(SqliteConnection database, WebApplicationFactory<Program> app, FakeTimeProvider clock)
    {
        _database = database;
        _app = app;
        Clock = clock;
    }

    /// <summary>The app's clock. Move it with <c>Clock.SetUtcNow</c> or <c>Clock.Advance</c>.</summary>
    public FakeTimeProvider Clock { get; }

    public static async Task<TestExchange> StartAsync()
    {
        // A named in-memory database lives as long as one connection to it stays open.
        var connectionString = $"Data Source=exchange-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
        var database = new SqliteConnection(connectionString);
        await database.OpenAsync(TestContext.Current.CancellationToken);

        var clock = new FakeTimeProvider(Now);
        var app = new WebApplicationFactory<Program>().WithWebHostBuilder(host => host
            .UseSetting("ConnectionStrings:Exchange", connectionString)
            .ConfigureTestServices(services => services.AddSingleton<TimeProvider>(clock)));

        var exchange = new TestExchange(database, app, clock);
        await exchange.WithServiceAsync<ExchangeDbContext>(db =>
            db.Database.MigrateAsync(TestContext.Current.CancellationToken));
        return exchange;
    }

    /// <summary>
    /// A browser on the exchange. It keeps cookies between requests, and starts out acting as
    /// <paramref name="asUser"/> when given, as if the user switcher had already picked them.
    /// </summary>
    public HttpClient CreateClient(string? asUser = null)
    {
        var client = _app.CreateClient();
        if (asUser is not null)
        {
            client.DefaultRequestHeaders.Add("Cookie", $"current-user={asUser}");
        }
        return client;
    }

    /// <summary>
    /// Adds a User through the real services, holding <paramref name="rand"/> whole Rand when given. Without it
    /// they have no Rand Holding at all, which reads as R0.00.
    /// </summary>
    public async Task<User> CreateUserAsync(string handle, bool isAdmin = false, long? rand = null)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var user = await WithServiceAsync<UserService, User>(users =>
            users.CreateAsync(handle, isAdmin, cancellationToken));
        if (rand is { } wholeRand)
        {
            await WithServiceAsync<HoldingService>(holdings =>
                holdings.ChangeRandAsync(user.Id, Rand.FromCents(wholeRand * Rand.CentsPerRand), cancellationToken));
        }
        return user;
    }

    /// <summary>
    /// Creates a Coin through the real Create Coin service at <paramref name="at"/> (default <see cref="Now"/>), so
    /// the Creator must hold enough Rand. Amounts are whole Coins and whole Rand.
    /// </summary>
    public async Task<Coin> CreateCoinAsync(
        User creator,
        string name,
        string ticker,
        string emoji,
        long supplyCoins,
        long startingLiquidityRand,
        DateTimeOffset? at = null)
    {
        var typed = new NewCoin(
            name,
            ticker,
            emoji,
            supplyCoins.ToString(CultureInfo.InvariantCulture),
            startingLiquidityRand.ToString(CultureInfo.InvariantCulture));
        var result = await WithServiceAsync<CoinService, Result<Coin>>(coins =>
            coins.CreateAsync(typed, creator, at ?? Now, TestContext.Current.CancellationToken));
        if (!result.TryGetValue(out var coin, out var failure))
        {
            throw new InvalidOperationException($"Could not create {ticker}: {Describe(failure)}");
        }
        return coin;
    }

    /// <summary>
    /// Delists the Coin with <paramref name="ticker"/> at <paramref name="at"/> (default <see cref="Now"/>). There is
    /// no delisting service yet, so this writes the column directly.
    /// </summary>
    public Task DelistAsync(string ticker, DateTimeOffset? at = null) =>
        WithServiceAsync<ExchangeDbContext>(db =>
        {
            var delistedAt = (at ?? Now).ToUnixTimeMilliseconds();
            return db.Database.ExecuteSqlAsync(
                $"UPDATE coins SET delisted_at = {delistedAt} WHERE ticker = {ticker}",
                TestContext.Current.CancellationToken);
        });

    /// <summary>
    /// Relists the Coin with <paramref name="ticker"/>. There is no relisting service yet, so this clears the column
    /// directly.
    /// </summary>
    public Task RelistAsync(string ticker) =>
        WithServiceAsync<ExchangeDbContext>(db => db.Database.ExecuteSqlAsync(
            $"UPDATE coins SET delisted_at = NULL WHERE ticker = {ticker}",
            TestContext.Current.CancellationToken));

    /// <summary>
    /// Places a Buy through the real Orders service as <paramref name="user"/> at <paramref name="at"/> (default
    /// <see cref="Now"/>). <paramref name="rand"/> is Rand as a User would type it. Throws if it's rejected.
    /// </summary>
    public Task<Fill> BuyAsync(User user, string ticker, string rand, DateTimeOffset? at = null) =>
        PlaceAsync(user, ticker, OrderSide.Buy, rand, at);

    /// <summary>
    /// Places a Sell through the real Orders service as <paramref name="user"/> at <paramref name="at"/> (default
    /// <see cref="Now"/>). <paramref name="coins"/> is Coins as a User would type them. Throws if it's rejected.
    /// </summary>
    public Task<Fill> SellAsync(User user, string ticker, string coins, DateTimeOffset? at = null) =>
        PlaceAsync(user, ticker, OrderSide.Sell, coins, at);

    /// <summary>Runs <paramref name="use"/> with one of the app's own services, in its own scope.</summary>
    public async Task<TResult> WithServiceAsync<TService, TResult>(Func<TService, Task<TResult>> use)
        where TService : notnull
    {
        await using var scope = _app.Services.CreateAsyncScope();
        return await use(scope.ServiceProvider.GetRequiredService<TService>());
    }

    public Task WithServiceAsync<TService>(Func<TService, Task> use)
        where TService : notnull =>
        WithServiceAsync<TService, bool>(async service =>
        {
            await use(service);
            return true;
        });

    private async Task<Fill> PlaceAsync(User user, string ticker, OrderSide side, string amount, DateTimeOffset? at)
    {
        var result = await WithServiceAsync<OrderService, Result<Fill>>(orders =>
            orders.PlaceOrderAsync(user, ticker, side, amount, at ?? Now, TestContext.Current.CancellationToken));
        if (!result.TryGetValue(out var fill, out var failure))
        {
            throw new InvalidOperationException($"Could not {side} {amount} {ticker}: {Describe(failure)}");
        }
        return fill;
    }

    private static string Describe(Failure failure) => failure is Rejection rejection
        ? JsonSerializer.Serialize(rejection.Errors.ToDictionary())
        : failure.ToString();

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        await _database.DisposeAsync();
    }
}
