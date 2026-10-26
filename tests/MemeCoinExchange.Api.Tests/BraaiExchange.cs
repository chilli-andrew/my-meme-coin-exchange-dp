using MemeCoinExchange.Features.Coins;
using MemeCoinExchange.Features.Users;

namespace MemeCoinExchange.Tests;

/// <summary>
/// The canonical opening the tests arrange, behind one name.
///
/// @alice is the Admin, holds no Rand, and is who a request acts as when it names no User. @chloe's BRAAI Reserve
/// holds R2,000 and 800 Coins, so R2.50 a Coin, and she keeps R8,000 and the other 200 BRAAI. @bob holds R10,000 and
/// no Coins. BRAAI is created at <c>createdAt</c>, defaulting to <see cref="TestExchange.Now"/>, and has no Orders.
///
/// One creation time is the only thing a caller may vary: a test that needs anything else is not running the
/// canonical exchange, and should build its own opening from <see cref="TestExchange"/>'s builders.
/// </summary>
public sealed class BraaiExchange : IAsyncDisposable
{
    private BraaiExchange(TestExchange exchange, User alice, User chloe, User bob, Coin braai)
    {
        Exchange = exchange;
        Alice = alice;
        Chloe = chloe;
        Bob = bob;
        Braai = braai;
    }

    public TestExchange Exchange { get; }

    public User Alice { get; }

    public User Chloe { get; }

    public User Bob { get; }

    public Coin Braai { get; }

    public static async Task<BraaiExchange> StartAsync(DateTimeOffset? createdAt = null)
    {
        var exchange = await TestExchange.StartAsync();
        var alice = await exchange.CreateUserAsync("alice", isAdmin: true);
        var chloe = await exchange.CreateUserAsync("chloe", rand: 10_000);
        var bob = await exchange.CreateUserAsync("bob", rand: 10_000);
        var braai = await exchange.CreateCoinAsync(
            chloe, "Braai Coin", "BRAAI", "🔥", supplyCoins: 1_000, startingLiquidityRand: 2_000, at: createdAt);
        return new BraaiExchange(exchange, alice, chloe, bob, braai);
    }

    public ValueTask DisposeAsync() => Exchange.DisposeAsync();
}
