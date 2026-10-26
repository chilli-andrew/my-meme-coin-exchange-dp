using MemeCoinExchange.Core.Database;
using MemeCoinExchange.Features.Coins;
using MemeCoinExchange.Features.Users;
using Microsoft.EntityFrameworkCore;

namespace MemeCoinExchange.Features.Portfolio;

/// <summary>What a User's Holdings are worth at current Prices.</summary>
internal sealed class PortfolioService(ExchangeDbContext db, HoldingService holdings)
{
    /// <summary>
    /// The <paramref name="user"/>'s Rand and each Coin Holding above zero, valued at the Coin's current Price,
    /// largest first and ties by ticker. Delisted Coins count too, at the Price their Reserve was left at.
    /// </summary>
    public async Task<ValuedPortfolio> GetAsync(User user, CancellationToken cancellationToken = default)
    {
        var rand = await holdings.GetRandAsync(user.Id, cancellationToken);
        var held = await holdings.ListCoinsHeldAsync(user.Id, cancellationToken);
        var coinIds = held.Select(h => h.CoinId).ToList();

        // Portfolio reads the coins and reserves tables itself, as other features may; only Coins writes them.
        var coins = await db.Set<Coin>()
            .AsNoTracking()
            .Where(c => coinIds.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, cancellationToken);
        var reserves = await db.Set<Reserve>()
            .AsNoTracking()
            .Where(r => coinIds.Contains(r.CoinId))
            .ToDictionaryAsync(r => r.CoinId, cancellationToken);

        var valued = held
            .Select(h => ValuedHolding.At(coins[h.CoinId!.Value], h.Coins, reserves[h.CoinId.Value].Amounts))
            .OrderByDescending(h => h.Value)
            .ThenBy(h => h.Coin.Ticker, StringComparer.Ordinal)
            .ToList();
        return new ValuedPortfolio(rand, valued);
    }
}
