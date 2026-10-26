using MemeCoinExchange.Core.Database;
using MemeCoinExchange.Features.Coins;
using MemeCoinExchange.Features.Users;
using Microsoft.EntityFrameworkCore;

namespace MemeCoinExchange.Features.Orders;

/// <summary>
/// Reads the Order history of a Coin or of a User, newest first, with ties broken by the later Order. The joins and a
/// Coin's 20-row limit come with the scope, not from the caller. There is no paging.
/// </summary>
public sealed class OrderHistoryService(ExchangeDbContext db)
{
    /// <summary>How many Orders a Coin's page shows.</summary>
    public const int RecentOrders = 20;

    /// <summary>The latest <see cref="RecentOrders"/> Orders on the Coin, by every User, naming each User.</summary>
    public async Task<OrderHistory> ReadForCoinAsync(int coinId, CancellationToken cancellationToken = default)
    {
        var rows = await (
            from order in db.Set<Order>().AsNoTracking()
            join user in db.Set<User>() on order.UserId equals user.Id
            where order.CoinId == coinId
            orderby order.CreatedAt descending, order.Id descending
            select new { order, user.Handle }).Take(RecentOrders).ToListAsync(cancellationToken);
        return new OrderHistory(
            OrderHistoryScope.Coin,
            [.. rows.Select(row => EntryOf(row.order, new PlacedBy(row.Handle)))]);
    }

    /// <summary>Every Order the User has placed, naming each Coin.</summary>
    public async Task<OrderHistory> ReadForUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        var rows = await (
            from order in db.Set<Order>().AsNoTracking()
            join coin in db.Set<Coin>() on order.CoinId equals coin.Id
            where order.UserId == userId
            orderby order.CreatedAt descending, order.Id descending
            select new { order, coin.Emoji, coin.Ticker }).ToListAsync(cancellationToken);
        return new OrderHistory(
            OrderHistoryScope.User,
            [.. rows.Select(row => EntryOf(row.order, new PlacedIn(row.Emoji, row.Ticker)))]);
    }

    private static OrderHistoryEntry EntryOf(Order order, OrderHistoryIdentity identity) =>
        new(order.Id, order.CreatedAt, identity, order.Side, order.RandAmount, order.CoinAmount, order.RecordedReserve);
}
