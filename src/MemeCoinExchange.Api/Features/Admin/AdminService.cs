using MemeCoinExchange.Core.Database;
using MemeCoinExchange.Core.Results;
using MemeCoinExchange.Features.Coins;
using MemeCoinExchange.Features.Portfolio;
using MemeCoinExchange.Features.Users;
using Microsoft.EntityFrameworkCore;

namespace MemeCoinExchange.Features.Admin;

/// <summary>What an Admin moderates: every Coin, and every User's Holdings. It owns no table.</summary>
internal sealed class AdminService(ExchangeDbContext db, UserService users, HoldingService holdings)
{
    /// <summary>
    /// The Admin page, with the Holding editor on <paramref name="pickedUser"/>'s Holding of
    /// <paramref name="pickedHolding"/>. A User the pickers don't name falls back to the <paramref name="admin"/>,
    /// and a Coin they don't name to Rand.
    /// </summary>
    public async Task<AdminPage> GetPageAsync(
        User admin,
        string? pickedUser,
        string? pickedHolding,
        CancellationToken cancellationToken = default)
    {
        var everyCoin = await EveryCoinAsync(cancellationToken);
        var everyUser = await users.ListAsync(cancellationToken);
        var user = everyUser.FirstOrDefault(u => u.Handle == pickedUser) ?? admin;
        var asset = everyCoin.FirstOrDefault(c => c.Ticker == pickedHolding) is { } coin ? Asset.Of(coin) : Asset.Rand;
        var amount = await asset.ReadAsync(holdings, user.Id, cancellationToken);
        return new AdminPage(everyCoin, everyUser, new PickedHolding(user, asset, amount));
    }

    /// <summary>
    /// Replaces the <paramref name="handle"/>'s Holding of <paramref name="holding"/> (what the picker sends: a
    /// ticker, or <c>rand</c>) with the <paramref name="amount"/> typed: Rand to the cent, a Coin to a millionth,
    /// zero or more. It's a moderation act, so no Order is recorded, and nor is the edit.
    /// </summary>
    public async Task<Result<PickedHolding>> SetHoldingAsync(
        string handle,
        string holding,
        string amount,
        CancellationToken cancellationToken = default)
    {
        if (await users.FindAsync(handle, cancellationToken) is not { } user)
        {
            return Missing.User;
        }
        if (await Asset.FindAsync(holding, ticker => FindCoinAsync(ticker, cancellationToken)) is not { } asset)
        {
            return Missing.Coin;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var set = await asset.SetAsync(holdings, user.Id, amount, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return set.TryGetValue(out var saved, out var failure) ? new PickedHolding(user, asset, saved) : failure;
    }

    // Admin reads the coins table itself, as other features may: it is the one screen that lists delisted Coins too.
    private async Task<IReadOnlyList<Coin>> EveryCoinAsync(CancellationToken cancellationToken) =>
        await db.Set<Coin>().AsNoTracking().OrderBy(c => c.Id).ToListAsync(cancellationToken);

    private Task<Coin?> FindCoinAsync(string ticker, CancellationToken cancellationToken) =>
        db.Set<Coin>().AsNoTracking().SingleOrDefaultAsync(c => c.Ticker == ticker, cancellationToken);
}
