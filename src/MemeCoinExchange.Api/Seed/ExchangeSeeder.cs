using System.Globalization;
using MemeCoinExchange.Core.Database;
using MemeCoinExchange.Core.Money;
using MemeCoinExchange.Core.Results;
using MemeCoinExchange.Features.Coins;
using MemeCoinExchange.Features.Orders;
using MemeCoinExchange.Features.Portfolio;
using MemeCoinExchange.Features.Users;
using Microsoft.EntityFrameworkCore;

namespace MemeCoinExchange.Seed;

/// <summary>
/// Fills an empty, migrated database with the exchange's story. Every Coin, Order and delisting goes through the
/// app's own services, so the seeded numbers are only ever ones a User could have produced.
/// </summary>
/// <remarks>
/// That means the seed is not one transaction. <see cref="OrderService.PlaceOrderAsync"/> opens its own so that it
/// can re-read the Reserve inside it, and threading one transaction down from the seed would undo exactly that
/// guarantee. A seed that fails part-way leaves a half-built database, but the reset always starts from a deleted
/// file, so one is never picked up and carried on.
/// </remarks>
internal sealed class ExchangeSeeder(
    ExchangeDbContext db,
    UserService users,
    HoldingService holdings,
    CoinService coins,
    OrderService orders)
{
    /// <summary>The smallest background Buy worth placing.</summary>
    private static readonly Rand MinBackgroundBuy = Rand.FromCents(100);

    /// <summary>The smallest background Sell worth placing: a thousandth of a Coin.</summary>
    private static readonly CoinAmount MinBackgroundSell = CoinAmount.FromMillionths(1_000);

    /// <summary>
    /// Tells the story up to <paramref name="now"/>. Every amount is the same on every run; only the times move with
    /// <paramref name="now"/>.
    /// </summary>
    public async Task SeedAsync(DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        var plan = StoryPlan.Build(now);
        var run = new SeedRun(await CreateUsersAsync(cancellationToken), ReserveRand(plan));

        foreach (var seedEvent in plan)
        {
            switch (seedEvent)
            {
                case CoinCreation creation:
                    await CreateCoinAsync(run, creation, cancellationToken);
                    break;
                case CoinDelisting delisting:
                    var delisted = await coins.DelistAsync(delisting.Ticker, delisting.At, cancellationToken);
                    if (!delisted.TryGetValue(out _, out _))
                    {
                        throw new InvalidOperationException($"The seed has no Coin {delisting.Ticker}");
                    }
                    break;
                case PlannedOrder order:
                    await PlaceOrderAsync(run, order, cancellationToken);
                    break;
            }
        }
    }

    /// <summary>The six Users, each with their R10,000.</summary>
    private async Task<Dictionary<string, User>> CreateUsersAsync(CancellationToken cancellationToken)
    {
        var created = new Dictionary<string, User>();
        foreach (var storyUser in Story.Users)
        {
            var user = await users.CreateAsync(storyUser.Handle, storyUser.IsAdmin, cancellationToken);
            await holdings.ChangeRandAsync(user.Id, Story.StartingRand, cancellationToken);
            created[user.Handle] = user;
        }
        return created;
    }

    /// <summary>
    /// The Rand each User still owes the story: the Starting liquidity of the Coins they have yet to create, plus
    /// their scripted Buys. Background Buys leave it alone, so @chloe, who puts R6,800 of her R10,000 into Starting
    /// liquidity, can never spend her way out of a later Coin, and @bob always has the R3,000 for his whale pump.
    /// </summary>
    private static Dictionary<string, Rand> ReserveRand(IReadOnlyList<SeedEvent> plan)
    {
        var reserved = Story.Users.ToDictionary(user => user.Handle, _ => Rand.Zero);
        foreach (var seedEvent in plan)
        {
            switch (seedEvent)
            {
                case CoinCreation { Coin: var coin }:
                    reserved[coin.Creator] += WholeRand(coin.StartingLiquidity);
                    break;
                case PlannedOrder { Size: ExactRand exact, Handles: [var handle] }:
                    reserved[handle] += exact.Rand;
                    break;
            }
        }
        return reserved;
    }

    private async Task CreateCoinAsync(SeedRun run, CoinCreation creation, CancellationToken cancellationToken)
    {
        var coin = creation.Coin;
        run.Settle(coin.Creator, WholeRand(coin.StartingLiquidity));
        var typed = new NewCoin(
            coin.Name,
            coin.Ticker,
            coin.Emoji,
            coin.Supply.ToString(CultureInfo.InvariantCulture),
            coin.StartingLiquidity.ToString(CultureInfo.InvariantCulture));

        var created = await coins.CreateAsync(typed, run.Users[coin.Creator], creation.At, cancellationToken);
        if (!created.TryGetValue(out _, out var failure))
        {
            throw new InvalidOperationException($"Could not create {coin.Ticker}: {Describe(failure)}");
        }
    }

    /// <summary>
    /// Places one Order through the Orders service, as the User and at the moment the story says. A background Order
    /// is never forced: a Buy that would take its User below the Rand floor is skipped, and a Sell walks the Users
    /// the plan listed, first for one who can sell it in full, then for one who can sell part of it. A scripted
    /// Order has to fill.
    /// </summary>
    private async Task PlaceOrderAsync(SeedRun run, PlannedOrder order, CancellationToken cancellationToken)
    {
        // The seed's one read of its own, to size the Order (ADR 0001).
        var found = await (
            from coin in db.Set<Coin>().AsNoTracking()
            join reserve in db.Set<Reserve>().AsNoTracking() on coin.Id equals reserve.CoinId
            where coin.Ticker == order.Ticker
            select new { coin.Id, reserve.Rand, reserve.Coins }).SingleOrDefaultAsync(cancellationToken)
            ?? throw new InvalidOperationException($"The seed has no Coin {order.Ticker}");

        if (order.Side == OrderSide.Buy)
        {
            // Only the User picked: a Buy they can't afford is skipped.
            var handle = order.Handles[0];
            if (await BuyAmountAsync(run, handle, order.Size, found.Rand, cancellationToken) is { } rand)
            {
                await FillAsync(run, order, handle, rand.ToInput(), cancellationToken);
            }
            return;
        }

        foreach (var inFull in (bool[])[true, false])
        {
            foreach (var handle in order.Handles)
            {
                var selling = await SellAmountAsync(run, handle, found.Id, order.Size, found.Coins, inFull, cancellationToken);
                if (selling is { } coinsToSell
                    && await FillAsync(run, order, handle, coinsToSell.ToInput(), cancellationToken))
                {
                    return;
                }
            }
        }
    }

    /// <summary>Places the Order as typed text, and says whether it filled.</summary>
    private async Task<bool> FillAsync(
        SeedRun run,
        PlannedOrder order,
        string handle,
        string amount,
        CancellationToken cancellationToken)
    {
        var result = await orders.PlaceOrderAsync(
            run.Users[handle], order.Ticker, order.Side, amount, order.At, cancellationToken);
        if (!result.TryGetValue(out _, out var failure))
        {
            // The Order code, not the seed, decides what can fill, so a background Order it turns down is dropped.
            return order.Scripted
                ? throw new InvalidOperationException(
                    $"Could not {order.Side} {order.Ticker} as @{handle}: {Describe(failure)}")
                : false;
        }
        if (order.Size is ExactRand exact)
        {
            run.Settle(handle, exact.Rand);
        }
        return true;
    }

    /// <summary>The Rand to spend, or null if the Buy would break the Rand floor.</summary>
    private async Task<Rand?> BuyAmountAsync(
        SeedRun run,
        string handle,
        OrderSize size,
        Rand reserveRand,
        CancellationToken cancellationToken)
    {
        if (size is ExactRand exact)
        {
            return exact.Rand;
        }
        var perMille = ((ShareOfReserve)size).PerMille;
        var rand = await holdings.GetRandAsync(run.Users[handle].Id, cancellationToken);
        // What's left once this User's later Coins and the Rand floor are safe.
        var spendable = rand - run.Reserved[handle] - Story.RandFloor;
        var wanted = Rand.FromCents(reserveRand.Cents * perMille / 1_000);
        return wanted < MinBackgroundBuy || wanted > spendable ? null : wanted;
    }

    /// <summary>
    /// The Coins to sell, or null if the User holds too few. A background Sell is sized off the Reserve, so that it
    /// moves the Price as much as a Buy of the same share does, but nobody ever sells what they don't hold.
    /// </summary>
    private async Task<CoinAmount?> SellAmountAsync(
        SeedRun run,
        string handle,
        int coinId,
        OrderSize size,
        CoinAmount reserveCoins,
        bool inFull,
        CancellationToken cancellationToken)
    {
        var holding = await holdings.GetCoinsAsync(run.Users[handle].Id, coinId, cancellationToken);
        var wanted = size switch
        {
            ShareOfHolding share => CoinAmount.FromMillionths(holding.Millionths * share.PerMille / 1_000),
            ShareOfReserve share => CoinAmount.FromMillionths(reserveCoins.Millionths * share.PerMille / 1_000),
            _ => throw new InvalidOperationException("A Sell is never sized in Rand"),
        };
        if (inFull && wanted > holding)
        {
            return null;
        }
        var selling = wanted < holding ? wanted : holding;
        return selling < MinBackgroundSell ? null : selling;
    }

    private static Rand WholeRand(long rand) => Rand.FromCents(rand * Rand.CentsPerRand);

    private static string Describe(Failure failure) => failure is Rejection rejection
        ? string.Join("; ", rejection.Errors.ToDictionary().SelectMany(field => field.Value))
        : failure.ToString();

    /// <summary>What every step of the replay needs: the story's Users and the Rand each still owes the story.</summary>
    private sealed record SeedRun(Dictionary<string, User> Users, Dictionary<string, Rand> Reserved)
    {
        /// <summary>Takes <paramref name="spent"/> off what <paramref name="handle"/> holds back for the story.</summary>
        public void Settle(string handle, Rand spent) => Reserved[handle] -= spent;
    }
}
