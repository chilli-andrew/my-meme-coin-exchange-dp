using MemeCoinExchange.Core.Database;
using MemeCoinExchange.Features.Orders;
using Microsoft.EntityFrameworkCore;

namespace MemeCoinExchange.Features.Coins;

/// <summary>
/// The one home of Coins' Price history: the Coin page's chart, the Exchange's 24h change and any later sparkline
/// all read it from here, so they always agree.
/// </summary>
public sealed class PriceSeriesService(ExchangeDbContext db, RecordedReserveService recordedReserves)
{
    /// <summary>
    /// One Coin's Price history over <paramref name="range"/> ending at <paramref name="now"/>. The Coin must exist:
    /// an id with no Coin behind it is a bug, so it throws rather than answer a flat line.
    /// </summary>
    public async Task<PriceSeries> GetAsync(
        int coinId,
        ChartRange range,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        var series = await GetByCoinAsync([coinId], range, now, cancellationToken);
        return series.TryGetValue(coinId, out var found)
            ? found
            : throw new InvalidOperationException($"No Coin has id {coinId}");
    }

    /// <summary>
    /// Each Coin's Price history over <paramref name="range"/> ending at <paramref name="now"/>, keyed by Coin id,
    /// in two queries however many Coins there are. An id with no Coin behind it has no entry.
    /// </summary>
    public async Task<IReadOnlyDictionary<int, PriceSeries>> GetByCoinAsync(
        IReadOnlyCollection<int> coinIds,
        ChartRange range,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        if (coinIds.Count == 0)
        {
            return new Dictionary<int, PriceSeries>();
        }
        var coins = await db.Set<Coin>()
            .AsNoTracking()
            .Where(coin => coinIds.Contains(coin.Id))
            .ToListAsync(cancellationToken);
        var ordersByCoin = (await recordedReserves.ListAsync(coinIds, now, cancellationToken))
            .ToLookup(order => order.CoinId);

        return coins.ToDictionary(
            coin => coin.Id,
            coin => PriceSeries.Build(coin, [.. ordersByCoin[coin.Id]], range, now));
    }
}
