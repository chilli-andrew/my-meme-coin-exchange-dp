using MemeCoinExchange.Core.Money;
using MemeCoinExchange.Features.Orders;

namespace MemeCoinExchange.Seed;

/// <summary>One thing that happens, at one moment, in the exchange's story.</summary>
internal abstract record SeedEvent(DateTimeOffset At);

internal sealed record CoinCreation(DateTimeOffset At, StoryCoin Coin) : SeedEvent(At);

internal sealed record CoinDelisting(DateTimeOffset At, string Ticker) : SeedEvent(At);

/// <summary>
/// An Order the story places. <c>Handles</c> is the User picked, then the others to fall back to, in order. A Buy
/// only ever uses the first: a Buy that would break the Rand floor is skipped. A Sell walks the list, because a User
/// who holds none of the Coin can't sell it, and dropping those Sells would leave every Coin drifting upwards
/// whatever its story says. A <c>Scripted</c> Order must fill; a background one may be dropped.
/// </summary>
internal sealed record PlannedOrder(
    DateTimeOffset At,
    string Ticker,
    IReadOnlyList<string> Handles,
    OrderSide Side,
    OrderSize Size,
    bool Scripted) : SeedEvent(At);

/// <summary>
/// How big an Order is. The plan works out no amounts itself: the seed reads the Reserve or the Holding at the
/// moment the Order is placed, and hands the amount to the app's own Order code.
/// </summary>
internal abstract record OrderSize;

/// <summary>Exactly this much Rand, for a Buy the story names by amount.</summary>
internal sealed record ExactRand(Rand Rand) : OrderSize;

/// <summary>Tenths of a percent of the Reserve's Rand (a Buy) or Coins (a Sell).</summary>
internal sealed record ShareOfReserve(long PerMille) : OrderSize;

/// <summary>Tenths of a percent of what the User holds.</summary>
internal sealed record ShareOfHolding(long PerMille) : OrderSize;

/// <summary>The story as events in the order they happen, worked out from a fixed-seed <see cref="Random"/>.</summary>
internal static class StoryPlan
{
    /// <summary>
    /// Every event of the story told up to <paramref name="now"/>. Two calls with different "now"s give the same
    /// events, with every time shifted by the same amount.
    /// </summary>
    public static IReadOnlyList<SeedEvent> Build(DateTimeOffset now)
    {
        var random = new Random(Story.RandomSeed);
        DateTimeOffset At(double hoursAgo) =>
            now.AddMilliseconds(-Math.Round(hoursAgo * TimeSpan.MillisecondsPerHour, MidpointRounding.AwayFromZero));

        var events = new List<SeedEvent>();
        events.AddRange(Story.Coins.Select(coin => new CoinCreation(At(coin.CreatedHoursAgo), coin)));
        events.AddRange(Story.ScriptedDelistings.Select(delisting =>
            new CoinDelisting(At(delisting.HoursAgo), delisting.Ticker)));
        events.AddRange(Story.ScriptedOrders.Select(order =>
            new PlannedOrder(At(order.HoursAgo), order.Ticker, [order.Handle], order.Side, order.Size, Scripted: true)));

        // The Random runs over the Coins in table order, so adding a Coin at the end leaves every earlier Coin's
        // Orders untouched.
        foreach (var coin in Story.Coins)
        {
            events.AddRange(BackgroundOrders(coin, random, At));
        }

        // OrderBy is stable, so events at the same moment keep the order above: a Coin's creation always comes
        // before any Order on it.
        return [.. events.OrderBy(e => e.At)];
    }

    /// <summary>The background Orders on one Coin, spread across its listed life.</summary>
    private static IEnumerable<PlannedOrder> BackgroundOrders(
        StoryCoin coin,
        Random random,
        Func<double, DateTimeOffset> at)
    {
        var orderingUsers = Story.Users.Where(user => user.Weight > 0 && !coin.KeepsOut(user.Handle)).ToList();
        var totalWeight = orderingUsers.Sum(user => user.Weight);

        // Orders stop at a delisting, so a delisted Coin never gets one after it.
        var endHoursAgo = Story.ScriptedDelistings.FirstOrDefault(d => d.Ticker == coin.Ticker)?.HoursAgo ?? 0;
        var lifeHours = coin.CreatedHoursAgo - endHoursAgo;

        for (var index = 0; index < coin.BackgroundOrders; index++)
        {
            // Evenly spaced with a nudge, so the times are spread but still sorted, and always strictly inside the
            // Coin's life.
            var progress = (index + random.NextDouble()) / (coin.BackgroundOrders + 1);
            var lean = coin.Mood(progress);
            var side = random.Next(100) < lean.BuyChance ? OrderSide.Buy : OrderSide.Sell;
            var range = side == OrderSide.Buy ? lean.Buy : lean.Sell;
            var picked = PickByWeight(orderingUsers, totalWeight, random);
            var handles = orderingUsers
                .Select((_, offset) => orderingUsers[(picked + offset) % orderingUsers.Count].Handle)
                .ToList();
            var perMille = random.Next(range.Min, range.Max + 1);

            yield return new PlannedOrder(
                at(coin.CreatedHoursAgo - (lifeHours * progress)),
                coin.Ticker,
                handles,
                side,
                new ShareOfReserve(perMille),
                Scripted: false);
        }
    }

    /// <summary>The index of one of <paramref name="users"/>, picked in proportion to their weights.</summary>
    private static int PickByWeight(List<StoryUser> users, int totalWeight, Random random)
    {
        var ticket = random.Next(totalWeight);
        for (var index = 0; index < users.Count; index++)
        {
            ticket -= users[index].Weight;
            if (ticket < 0)
            {
                return index;
            }
        }
        throw new InvalidOperationException("A ticket below the total weight always lands on a User");
    }
}
