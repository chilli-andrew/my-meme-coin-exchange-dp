using MemeCoinExchange.Core.Database;
using MemeCoinExchange.Core.Results;
using MemeCoinExchange.Features.Coins;
using MemeCoinExchange.Features.Portfolio;
using MemeCoinExchange.Features.Users;
using Microsoft.EntityFrameworkCore;

namespace MemeCoinExchange.Features.Orders;

/// <summary>Quotes and places Buys and Sells of a Coin against its Reserve.</summary>
public sealed class OrderService(ExchangeDbContext db, HoldingService holdings)
{
    /// <summary>
    /// What an Order of <paramref name="amount"/> (Rand for a Buy, Coins for a Sell, as typed) would do right now,
    /// or why it would be rejected. It reads only what <see cref="PlaceOrderAsync"/> re-reads, so a Quote never
    /// promises what an Order can't fill.
    /// </summary>
    public async Task<Result<Fill>> QuoteOrderAsync(
        User user,
        string ticker,
        OrderSide side,
        string amount,
        CancellationToken cancellationToken = default)
    {
        var found = await FindCoinAsync(ticker, cancellationToken);
        if (found is null)
        {
            return Missing.Coin;
        }
        return await FillAsync(user, found, side, amount, cancellationToken);
    }

    /// <summary>
    /// Places a Buy or a Sell at <paramref name="placedAt"/>, or answers why it was rejected, writing nothing. In one
    /// transaction it re-reads the Reserve and both of the User's Holdings, fills the Order against them, writes the
    /// Reserve back, moves both Holdings, and records the Order with the Reserve it leaves. So the Order fills
    /// against the Reserve as it stands now, never against the Quote the User saw.
    /// </summary>
    public async Task<Result<Fill>> PlaceOrderAsync(
        User user,
        string ticker,
        OrderSide side,
        string amount,
        DateTimeOffset placedAt,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var found = await FindCoinAsync(ticker, cancellationToken);
        if (found is null)
        {
            return Missing.Coin;
        }
        var result = await FillAsync(user, found, side, amount, cancellationToken);
        if (!result.TryGetValue(out var fill, out _))
        {
            return result;
        }

        // The one write into another feature's table, safe because the Reserve was re-read in this transaction.
        await db.Set<Reserve>()
            .Where(reserve => reserve.CoinId == found.Coin.Id)
            .ExecuteUpdateAsync(
                set => set
                    .SetProperty(reserve => reserve.Rand, fill.Reserve.Rand)
                    .SetProperty(reserve => reserve.Coins, fill.Reserve.Coins),
                cancellationToken);
        if (side == OrderSide.Buy)
        {
            await holdings.ChangeRandAsync(user.Id, -fill.RandAmount, cancellationToken);
            await holdings.ChangeCoinsAsync(user.Id, found.Coin.Id, fill.CoinAmount, cancellationToken);
        }
        else
        {
            await holdings.ChangeCoinsAsync(user.Id, found.Coin.Id, -fill.CoinAmount, cancellationToken);
            await holdings.ChangeRandAsync(user.Id, fill.RandAmount, cancellationToken);
        }
        db.Add(new Order(user.Id, found.Coin.Id, side, fill, placedAt));
        await db.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return fill;
    }

    private async Task<Result<Fill>> FillAsync(
        User user,
        CoinAndReserve found,
        OrderSide side,
        string amount,
        CancellationToken cancellationToken)
    {
        if (found.Coin.IsDelisted)
        {
            var errors = new FieldErrors();
            errors.AddBrokenRule(ConstantProduct.AmountField, found.Coin.DelistedError);
            return new Rejection(errors);
        }
        var rand = await holdings.GetRandAsync(user.Id, cancellationToken);
        var coins = await holdings.GetCoinsAsync(user.Id, found.Coin.Id, cancellationToken);
        return ConstantProduct.FillOrder(side, amount, found.Reserve, rand, coins, found.Coin.Ticker);
    }

    /// <summary>The Coin with <paramref name="ticker"/> and its Reserve as it stands, or null if there is none.</summary>
    private Task<CoinAndReserve?> FindCoinAsync(string ticker, CancellationToken cancellationToken) =>
        (from coin in db.Set<Coin>().AsNoTracking()
         join reserve in db.Set<Reserve>().AsNoTracking() on coin.Id equals reserve.CoinId
         where coin.Ticker == ticker
         select new CoinAndReserve(coin, new ReserveAmounts(reserve.Rand, reserve.Coins))).SingleOrDefaultAsync(cancellationToken);

    private sealed record CoinAndReserve(Coin Coin, ReserveAmounts Reserve);
}
