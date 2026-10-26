using MemeCoinExchange.Core.Database;
using MemeCoinExchange.Core.Results;
using MemeCoinExchange.Features.Orders;
using MemeCoinExchange.Features.Portfolio;
using MemeCoinExchange.Features.Users;
using Microsoft.EntityFrameworkCore;

namespace MemeCoinExchange.Features.Coins;

/// <summary>Creates, finds, delists and relists Coins, with their Reserves.</summary>
public sealed class CoinService(
    ExchangeDbContext db,
    HoldingService holdings,
    OrderHistoryService orderHistory,
    PriceSeriesService priceSeries)
{
    /// <summary>
    /// Checks <paramref name="typed"/> against every Create Coin rule and, if it passes, creates it in one
    /// transaction at <paramref name="createdAt"/>: the Creator pays the Starting liquidity, the Reserve gets it with
    /// 80% of the supply, and the Creator gets the other 20%. Each broken rule comes back under its field, the
    /// rules that need only the typed values first.
    /// </summary>
    public async Task<Result<Coin>> CreateAsync(
        NewCoin typed,
        User creator,
        DateTimeOffset createdAt,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var errors = new FieldErrors();
        var coin = NewCoinRules.Check(typed, errors);
        await CheckAgainstDatabaseAsync(coin, creator, errors, cancellationToken);
        if (!errors.IsEmpty
            || coin is not { TotalSupply: { } totalSupply, StartingLiquidity: { } startingLiquidity })
        {
            return new Rejection(errors);
        }

        var created = new Coin(
            coin.Name, coin.Ticker, coin.Emoji, totalSupply, startingLiquidity, creator.Id, createdAt);
        db.Add(created);
        await db.SaveChangesAsync(cancellationToken);

        var reserveCoins = StartingReserve.CoinsFor(totalSupply);
        db.Add(new Reserve(created.Id, startingLiquidity, reserveCoins));
        await db.SaveChangesAsync(cancellationToken);
        await holdings.ChangeRandAsync(creator.Id, -startingLiquidity, cancellationToken);
        await holdings.ChangeCoinsAsync(creator.Id, created.Id, totalSupply - reserveCoins, cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return created;
    }

    /// <summary>
    /// Delists the Coin with <paramref name="ticker"/> at <paramref name="delistedAt"/>: it leaves the Exchange and
    /// every Buy and Sell on it is refused, while its page, Orders, Price history and Holdings all stay. Delisting a
    /// delisted Coin again moves when it was delisted to <paramref name="delistedAt"/>.
    /// </summary>
    public Task<Result<Coin>> DelistAsync(
        string ticker,
        DateTimeOffset delistedAt,
        CancellationToken cancellationToken = default) =>
        ModerateAsync(ticker, coin => coin.Delist(delistedAt), cancellationToken);

    /// <summary>
    /// Relists the Coin with <paramref name="ticker"/>: it is back on the Exchange and tradable, and its Price chart
    /// carries on from now. Relisting a listed Coin changes nothing.
    /// </summary>
    public Task<Result<Coin>> RelistAsync(string ticker, CancellationToken cancellationToken = default) =>
        ModerateAsync(ticker, coin => coin.Relist(), cancellationToken);

    /// <summary>
    /// The Coin with <paramref name="ticker"/>, delisted or not, with its Creator and Reserve, and what
    /// <paramref name="viewer"/> holds to Buy or Sell it with, its Recent Orders, and its Price history over
    /// <paramref name="range"/> ending at <paramref name="now"/>.
    /// </summary>
    public async Task<Result<CoinDetail>> GetDetailAsync(
        string ticker,
        User viewer,
        ChartRange range,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        var found = await (
            from coin in db.Set<Coin>().AsNoTracking()
            join creator in db.Set<User>() on coin.CreatorId equals creator.Id
            join reserve in db.Set<Reserve>().AsNoTracking() on coin.Id equals reserve.CoinId
            where coin.Ticker == ticker
            select new { coin, creator.Handle, reserve }).SingleOrDefaultAsync(cancellationToken);
        if (found is null)
        {
            return Missing.Coin;
        }
        return new CoinDetail(
            found.coin,
            found.Handle,
            found.reserve,
            await holdings.GetRandAsync(viewer.Id, cancellationToken),
            await holdings.GetCoinsAsync(viewer.Id, found.coin.Id, cancellationToken),
            await orderHistory.ReadForCoinAsync(found.coin.Id, cancellationToken),
            range,
            await priceSeries.GetAsync(found.coin.Id, range, now, cancellationToken));
    }

    /// <summary>
    /// Every listed Coin as the Exchange shows it at <paramref name="now"/>, in <paramref name="ordering"/>: its
    /// Creator, its Price now, and how far that Price has moved over <see cref="CoinColumn.ChangeRange"/>. Delisted
    /// Coins are left off.
    /// </summary>
    internal async Task<IReadOnlyList<CoinRow>> ListListedAsync(
        CoinOrdering ordering,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        var listed = await (
            from coin in db.Set<Coin>().AsNoTracking()
            join creator in db.Set<User>() on coin.CreatorId equals creator.Id
            join reserve in db.Set<Reserve>().AsNoTracking() on coin.Id equals reserve.CoinId
            where coin.DelistedAt == null
            select new { coin, creator.Handle, reserve }).ToListAsync(cancellationToken);
        var history = await priceSeries.GetByCoinAsync(
            [.. listed.Select(found => found.coin.Id)], CoinColumn.ChangeRange, now, cancellationToken);

        var rows = listed.ConvertAll(found =>
        {
            var price = found.reserve.Price;
            // The change runs from where the series starts (the Price 24 hours ago, or the starting Price of a
            // younger Coin) to the Price its Reserve sets now.
            var change = PriceChange.Between(history[found.coin.Id].Points[0].Price, price);
            return new CoinRow(found.coin.Emoji, found.coin.Name, found.coin.Ticker, price, change, found.Handle);
        });
        ordering.Sort(rows);
        return rows;
    }

    private async Task<Result<Coin>> ModerateAsync(
        string ticker,
        Action<Coin> moderate,
        CancellationToken cancellationToken)
    {
        if (await db.Set<Coin>().SingleOrDefaultAsync(c => c.Ticker == ticker, cancellationToken) is not { } coin)
        {
            return Missing.Coin;
        }
        moderate(coin);
        await db.SaveChangesAsync(cancellationToken);
        return coin;
    }

    private async Task CheckAgainstDatabaseAsync(
        CheckedCoin coin,
        User creator,
        FieldErrors errors,
        CancellationToken cancellationToken)
    {
        // Delisted Coins keep their tickers, so a ticker is never reused.
        if (await db.Set<Coin>().AnyAsync(c => c.Ticker == coin.Ticker, cancellationToken))
        {
            errors.AddBrokenRule(NewCoinRules.TickerField, $"Another Coin already uses {coin.Ticker}");
        }

        if (coin.StartingLiquidity is { } startingLiquidity)
        {
            var creatorRand = await holdings.GetRandAsync(creator.Id, cancellationToken);
            if (startingLiquidity > creatorRand)
            {
                errors.AddBrokenRule(NewCoinRules.StartingLiquidityField, $"You only have {creatorRand}");
            }
        }
    }
}
