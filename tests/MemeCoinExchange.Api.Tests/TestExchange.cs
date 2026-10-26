using MemeCoinExchange.Core.Database;
using MemeCoinExchange.Features.Users;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MemeCoinExchange.Tests;

/// <summary>
/// The whole app over HTTP, on a freshly migrated, empty database of its own. Start one per test:
/// <c>await using var exchange = await TestExchange.StartAsync();</c>
/// </summary>
public sealed class TestExchange : IAsyncDisposable
{
    private readonly SqliteConnection _database;
    private readonly WebApplicationFactory<Program> _app;

    private TestExchange(SqliteConnection database, WebApplicationFactory<Program> app)
    {
        _database = database;
        _app = app;
    }

    public static async Task<TestExchange> StartAsync()
    {
        // A named in-memory database lives as long as one connection to it stays open.
        var connectionString = $"Data Source=exchange-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
        var database = new SqliteConnection(connectionString);
        await database.OpenAsync(TestContext.Current.CancellationToken);

        var app = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
            host.UseSetting("ConnectionStrings:Exchange", connectionString));

        var exchange = new TestExchange(database, app);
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

    public Task<User> CreateUserAsync(string handle, bool isAdmin = false) =>
        WithServiceAsync<UserService, User>(users =>
            users.CreateAsync(handle, isAdmin, TestContext.Current.CancellationToken));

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

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        await _database.DisposeAsync();
    }
}
