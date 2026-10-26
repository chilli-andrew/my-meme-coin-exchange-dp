using MemeCoinExchange.Core.Money;
using MemeCoinExchange.Features.Orders;

namespace MemeCoinExchange.Features.Coins;

/// <summary>One step of a Coin's Price history: its Price from <see cref="At"/> until the next step.</summary>
public readonly record struct PricePoint(DateTimeOffset At, Price Price);

/// <summary>
/// A Coin's Price history over a Range, as steps: the Price in effect when the Range begins, one step for each Order
/// after that at the Price the Order records, and the last Price held out to now, or to when the Coin was delisted.
/// </summary>
/// <param name="Points">Never empty, oldest first.</param>
/// <param name="HasOrders">False while no Order has ever filled on the Coin, whatever the Range.</param>
public sealed record PriceSeries(IReadOnlyList<PricePoint> Points, bool HasOrders)
{
    /// <summary>
    /// Folds <paramref name="orders"/> (the Coin's, oldest first, none after <paramref name="now"/>) into the
    /// Coin's series over <paramref name="range"/>. It starts at the later of the Range's start and the Coin's
    /// creation.
    /// </summary>
    internal static PriceSeries Build(
        Coin coin,
        IReadOnlyList<RecordedReserve> orders,
        ChartRange range,
        DateTimeOffset now)
    {
        var start = range.StartBefore(now) is { } rangeStart && rangeStart > coin.CreatedAt
            ? rangeStart
            : coin.CreatedAt;

        // The Price when the Range begins: the one the last Order at or before it recorded, or the starting Price
        // while no Order had filled by then.
        var priceAtStart = Price.Of(coin.StartingLiquidity, StartingReserve.CoinsFor(coin.TotalSupply));
        var steps = new List<PricePoint>();
        foreach (var order in orders)
        {
            if (order.At <= start)
            {
                priceAtStart = order.Price;
            }
            else
            {
                steps.Add(new PricePoint(order.At, order.Price));
            }
        }

        List<PricePoint> points = [new(start, priceAtStart), .. steps];

        // Hold the last Price out to the end, so the line reaches the right-hand edge.
        var end = coin.DelistedAt ?? now;
        var last = points[^1];
        if (last.At < end)
        {
            points.Add(last with { At = end });
        }
        return new PriceSeries(points, HasOrders: orders.Count > 0);
    }
}
