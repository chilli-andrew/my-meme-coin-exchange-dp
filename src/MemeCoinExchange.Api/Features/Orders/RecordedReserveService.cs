using MemeCoinExchange.Core.Database;
using MemeCoinExchange.Features.Coins;
using Microsoft.EntityFrameworkCore;

namespace MemeCoinExchange.Features.Orders;

/// <summary>Reads the Reserves Orders recorded, which is all a Coin's Price history is made of.</summary>
public sealed class RecordedReserveService(ExchangeDbContext db)
{
    /// <summary>
    /// The Reserve every Order on <paramref name="coinIds"/> recorded up to and including <paramref name="upTo"/>,
    /// oldest first, Orders filled at the same instant in the order they were placed.
    /// </summary>
    public async Task<IReadOnlyList<RecordedReserve>> ListAsync(
        IReadOnlyCollection<int> coinIds,
        DateTimeOffset upTo,
        CancellationToken cancellationToken = default)
    {
        if (coinIds.Count == 0)
        {
            return [];
        }
        // One Order per fill and no history beyond them, so every Coin's Orders are read at once rather than one
        // query per Coin.
        return await db.Set<Order>()
            .AsNoTracking()
            .Where(order => coinIds.Contains(order.CoinId) && order.CreatedAt <= upTo)
            .OrderBy(order => order.CreatedAt)
            .ThenBy(order => order.Id)
            .Select(order => new RecordedReserve(
                order.CoinId, order.CreatedAt, new ReserveAmounts(order.ReserveRand, order.ReserveCoins)))
            .ToListAsync(cancellationToken);
    }
}
