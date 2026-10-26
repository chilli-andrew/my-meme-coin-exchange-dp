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
        (await FindRandAsync(userId, cancellationToken))?.Rand ?? Rand.Zero;

    /// <summary>The Coins of one Coin a User holds, or 0 with no Holding of it.</summary>
    public async Task<CoinAmount> GetCoinsAsync(int userId, int coinId, CancellationToken cancellationToken = default) =>
        (await FindCoinAsync(userId, coinId, cancellationToken))?.Coins ?? CoinAmount.Zero;

    /// <summary>Adds <paramref name="change"/>, which may be negative, to a User's Rand. Checks no floor.</summary>
    public async Task ChangeRandAsync(int userId, Rand change, CancellationToken cancellationToken = default)
    {
        var holding = await FindRandAsync(userId, cancellationToken);
        if (holding is null)
        {
            db.Add(Holding.OfRand(userId, change));
        }
        else
        {
            holding.Add(change);
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Adds <paramref name="change"/>, which may be negative, to a User's Holding of a Coin.</summary>
    public async Task ChangeCoinsAsync(
        int userId,
        int coinId,
        CoinAmount change,
        CancellationToken cancellationToken = default)
    {
        var holding = await FindCoinAsync(userId, coinId, cancellationToken);
        if (holding is null)
        {
            db.Add(Holding.OfCoin(userId, coinId, change));
        }
        else
        {
            holding.Add(change);
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Replaces a User's Rand with exactly <paramref name="rand"/>. Checks no floor.</summary>
    public async Task SetRandAsync(int userId, Rand rand, CancellationToken cancellationToken = default)
    {
        var holding = await FindRandAsync(userId, cancellationToken);
        if (holding is null)
        {
            db.Add(Holding.OfRand(userId, rand));
        }
        else
        {
            holding.Set(rand);
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Replaces a User's Holding of a Coin with exactly <paramref name="coins"/>.</summary>
    public async Task SetCoinsAsync(
        int userId,
        int coinId,
        CoinAmount coins,
        CancellationToken cancellationToken = default)
    {
        var holding = await FindCoinAsync(userId, coinId, cancellationToken);
        if (holding is null)
        {
            db.Add(Holding.OfCoin(userId, coinId, coins));
        }
        else
        {
            holding.Set(coins);
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>A User's Coin Holdings above zero. A Holding of 0 counts as not held.</summary>
    internal async Task<IReadOnlyList<Holding>> ListCoinsHeldAsync(int userId, CancellationToken cancellationToken = default) =>
        await db.Set<Holding>()
            .AsNoTracking()
            .Where(h => h.UserId == userId && h.CoinId != null && EF.Property<long>(h, "Amount") > 0)
            .ToListAsync(cancellationToken);

    private Task<Holding?> FindRandAsync(int userId, CancellationToken cancellationToken) =>
        db.Set<Holding>().SingleOrDefaultAsync(h => h.UserId == userId && h.CoinId == null, cancellationToken);

    private Task<Holding?> FindCoinAsync(int userId, int coinId, CancellationToken cancellationToken) =>
        db.Set<Holding>().SingleOrDefaultAsync(h => h.UserId == userId && h.CoinId == coinId, cancellationToken);
}
