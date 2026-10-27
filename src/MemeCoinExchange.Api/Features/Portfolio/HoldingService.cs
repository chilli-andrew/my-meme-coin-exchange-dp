using MemeCoinExchange.Core.Database;
using MemeCoinExchange.Core.Money;
using Microsoft.EntityFrameworkCore;

namespace MemeCoinExchange.Features.Portfolio;

/// <summary>
/// The only code that reads or writes the <c>holdings</c> table. A User with no Holding of an Asset holds none of
/// it. Each write saves at once, so inside a caller's transaction (on the same scoped
/// <see cref="ExchangeDbContext"/>) it commits or rolls back with everything else.
/// </summary>
public sealed class HoldingService(ExchangeDbContext db)
{
    /// <summary>The Rand a User holds, or R0.00 with no Rand Holding.</summary>
    public async Task<Rand> GetRandAsync(int userId, CancellationToken cancellationToken = default) =>
        (await FindAsync(userId, coinId: null, cancellationToken))?.Rand ?? Rand.Zero;

    /// <summary>The Coins of one Coin a User holds, or 0 with no Holding of it.</summary>
    public async Task<CoinAmount> GetCoinsAsync(int userId, int coinId, CancellationToken cancellationToken = default) =>
        (await FindAsync(userId, coinId, cancellationToken))?.Coins ?? CoinAmount.Zero;

    /// <summary>Adds <paramref name="change"/>, which may be negative, to a User's Rand. Checks no floor.</summary>
    public Task ChangeRandAsync(int userId, Rand change, CancellationToken cancellationToken = default) =>
        WriteAsync(userId, coinId: null, () => Holding.OfRand(userId, change), h => h.Add(change), cancellationToken);

    /// <summary>Adds <paramref name="change"/>, which may be negative, to a User's Holding of a Coin.</summary>
    public Task ChangeCoinsAsync(
        int userId,
        int coinId,
        CoinAmount change,
        CancellationToken cancellationToken = default) =>
        WriteAsync(userId, coinId, () => Holding.OfCoin(userId, coinId, change), h => h.Add(change), cancellationToken);

    /// <summary>Replaces a User's Rand with exactly <paramref name="rand"/>. Checks no floor.</summary>
    public Task SetRandAsync(int userId, Rand rand, CancellationToken cancellationToken = default) =>
        WriteAsync(userId, coinId: null, () => Holding.OfRand(userId, rand), h => h.Set(rand), cancellationToken);

    /// <summary>Replaces a User's Holding of a Coin with exactly <paramref name="coins"/>.</summary>
    public Task SetCoinsAsync(
        int userId,
        int coinId,
        CoinAmount coins,
        CancellationToken cancellationToken = default) =>
        WriteAsync(userId, coinId, () => Holding.OfCoin(userId, coinId, coins), h => h.Set(coins), cancellationToken);

    /// <summary>A User's Coin Holdings above zero. A Holding of 0 counts as not held.</summary>
    internal async Task<IReadOnlyList<Holding>> ListCoinsHeldAsync(int userId, CancellationToken cancellationToken = default) =>
        await db.Set<Holding>()
            .AsNoTracking()
            .Where(h => h.UserId == userId && h.CoinId != null && EF.Property<long>(h, "Amount") > 0)
            .ToListAsync(cancellationToken);

    /// <summary>
    /// Writes one Holding: <paramref name="update"/> the User's Holding of the Coin with <paramref name="coinId"/>
    /// (Rand when null), or add the one <paramref name="create"/> makes if they have none, so there is never a second.
    /// </summary>
    private async Task WriteAsync(
        int userId,
        int? coinId,
        Func<Holding> create,
        Action<Holding> update,
        CancellationToken cancellationToken)
    {
        if (await FindAsync(userId, coinId, cancellationToken) is { } holding)
        {
            update(holding);
        }
        else
        {
            db.Add(create());
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>The User's Holding of the Coin with <paramref name="coinId"/>, or of Rand when it is null.</summary>
    private Task<Holding?> FindAsync(int userId, int? coinId, CancellationToken cancellationToken) =>
        db.Set<Holding>().SingleOrDefaultAsync(h => h.UserId == userId && h.CoinId == coinId, cancellationToken);
}
