using MemeCoinExchange.Core.Database;
using MemeCoinExchange.Core.Money;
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
        var coin = everyCoin.FirstOrDefault(c => c.Ticker == pickedHolding);
        var amount = coin is null
            ? (await holdings.GetRandAsync(user.Id, cancellationToken)).ToInput()
            : (await holdings.GetCoinsAsync(user.Id, coin.Id, cancellationToken)).ToInput();
        return new AdminPage(everyCoin, everyUser, new PickedHolding(user, coin, amount));
    }

    /// <summary>
    /// Replaces the <paramref name="handle"/>'s Holding of <paramref name="holding"/> (a ticker, or
    /// <see cref="HoldingEditor.Rand"/>) with the <paramref name="amount"/> typed: Rand to the cent, a Coin to a
    /// millionth, zero or more. It's a moderation act, so no Order is recorded, and nor is the edit.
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
        Coin? coin = null;
        if (holding != HoldingEditor.Rand)
        {
            coin = await FindCoinAsync(holding, cancellationToken);
            if (coin is null)
            {
                return Missing.Coin;
            }
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var set = coin is null
            ? await SetRandAsync(user, amount, cancellationToken)
            : await SetCoinsAsync(user, coin, amount, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return set;
    }

    private async Task<Result<PickedHolding>> SetRandAsync(User user, string amount, CancellationToken cancellationToken)
    {
        var errors = new FieldErrors();
        if (!Rand.TryParse(amount, out var rand, out var error))
        {
            errors.AddMalformed(HoldingEditor.AmountField, error);
            return new Rejection(errors);
        }
        if (rand < Rand.Zero)
        {
            errors.AddBrokenRule(HoldingEditor.AmountField, ZeroOrMore);
            return new Rejection(errors);
        }
        if (rand >= Rand.MaxValue)
        {
            errors.AddBrokenRule(HoldingEditor.AmountField, Smaller);
            return new Rejection(errors);
        }
        await holdings.SetRandAsync(user.Id, rand, cancellationToken);
        return new PickedHolding(user, null, rand.ToInput());
    }

    private async Task<Result<PickedHolding>> SetCoinsAsync(
        User user,
        Coin coin,
        string amount,
        CancellationToken cancellationToken)
    {
        var errors = new FieldErrors();
        if (!CoinAmount.TryParse(amount, out var coins, out var error))
        {
            errors.AddMalformed(HoldingEditor.AmountField, error);
            return new Rejection(errors);
        }
        if (coins < CoinAmount.Zero)
        {
            errors.AddBrokenRule(HoldingEditor.AmountField, ZeroOrMore);
            return new Rejection(errors);
        }
        if (coins >= CoinAmount.MaxValue)
        {
            errors.AddBrokenRule(HoldingEditor.AmountField, Smaller);
            return new Rejection(errors);
        }
        await holdings.SetCoinsAsync(user.Id, coin.Id, coins, cancellationToken);
        return new PickedHolding(user, coin, coins.ToInput());
    }

    private const string ZeroOrMore = "Enter zero or more";

    // Past what a Holding can hold. The TypeScript app has no message for this: its database write fails instead.
    private const string Smaller = "Enter a smaller amount";

    // Admin reads the coins table itself, as other features may: it is the one screen that lists delisted Coins too.
    private async Task<IReadOnlyList<Coin>> EveryCoinAsync(CancellationToken cancellationToken) =>
        await db.Set<Coin>().AsNoTracking().OrderBy(c => c.Id).ToListAsync(cancellationToken);

    private Task<Coin?> FindCoinAsync(string ticker, CancellationToken cancellationToken) =>
        db.Set<Coin>().AsNoTracking().SingleOrDefaultAsync(c => c.Ticker == ticker, cancellationToken);
}
