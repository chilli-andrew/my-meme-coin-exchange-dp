using System.Diagnostics.CodeAnalysis;
using MemeCoinExchange.Core.Money;
using MemeCoinExchange.Core.Results;
using MemeCoinExchange.Features.Coins;
using MemeCoinExchange.Features.Portfolio;

namespace MemeCoinExchange.Features.Admin;

/// <summary>
/// What a Holding the editor is on is of: Rand, or one Coin. Every place the editor treats the two differently
/// (what the picker sends and shows, which unit the amount is in, which Holding it reads and writes) is here.
/// </summary>
internal abstract record Asset
{
    /// <summary>What the picker sends for Rand. No ticker can look like it: tickers are uppercase.</summary>
    private const string RandValue = "rand";

    private const string ZeroOrMore = "Enter zero or more";

    // Past what a Holding can hold. The TypeScript app has no message for this: its database write fails instead.
    private const string Smaller = "Enter a smaller amount";

    public static Asset Rand { get; } = new RandAsset();

    public static Asset Of(Coin coin) => new CoinAsset(coin);

    /// <summary>
    /// The Asset the picker's <paramref name="value"/> names: Rand, or the Coin <paramref name="findCoin"/> finds by
    /// that ticker. Null when it names no Coin.
    /// </summary>
    public static async Task<Asset?> FindAsync(string value, Func<string, Task<Coin?>> findCoin) =>
        value == RandValue ? Rand : await findCoin(value) is { } coin ? Of(coin) : null;

    /// <summary>What the picker sends for this Asset: <c>rand</c>, or the Coin's ticker.</summary>
    public abstract string Value { get; }

    /// <summary>What the picker shows for this Asset: <c>Rand</c>, or the Coin's emoji and ticker.</summary>
    public abstract string Label { get; }

    /// <summary>What <paramref name="userId"/> holds of this Asset, as the editor's input shows it.</summary>
    public abstract Task<string> ReadAsync(HoldingService holdings, int userId, CancellationToken cancellationToken);

    /// <summary>
    /// Replaces what <paramref name="userId"/> holds of this Asset with the amount <paramref name="typed"/>, in this
    /// Asset's unit, zero or more. Answers the amount now as the editor's input shows it, or why it was refused.
    /// </summary>
    public abstract Task<Result<string>> SetAsync(
        HoldingService holdings,
        int userId,
        string typed,
        CancellationToken cancellationToken);

    private sealed record RandAsset : Asset
    {
        public override string Value => RandValue;

        public override string Label => "Rand";

        public override async Task<string> ReadAsync(
            HoldingService holdings,
            int userId,
            CancellationToken cancellationToken) =>
            (await holdings.GetRandAsync(userId, cancellationToken)).ToInput();

        public override async Task<Result<string>> SetAsync(
            HoldingService holdings,
            int userId,
            string typed,
            CancellationToken cancellationToken)
        {
            var read = ReadAmount<Rand>(typed, Core.Money.Rand.TryParse, Core.Money.Rand.Zero, Core.Money.Rand.MaxValue);
            if (!read.TryGetValue(out var rand, out var failure))
            {
                return failure;
            }
            await holdings.SetRandAsync(userId, rand, cancellationToken);
            return rand.ToInput();
        }
    }

    private sealed record CoinAsset(Coin Coin) : Asset
    {
        public override string Value => Coin.Ticker;

        public override string Label => $"{Coin.Emoji} {Coin.Ticker}";

        public override async Task<string> ReadAsync(
            HoldingService holdings,
            int userId,
            CancellationToken cancellationToken) =>
            (await holdings.GetCoinsAsync(userId, Coin.Id, cancellationToken)).ToInput();

        public override async Task<Result<string>> SetAsync(
            HoldingService holdings,
            int userId,
            string typed,
            CancellationToken cancellationToken)
        {
            var read = ReadAmount<CoinAmount>(typed, CoinAmount.TryParse, CoinAmount.Zero, CoinAmount.MaxValue);
            if (!read.TryGetValue(out var coins, out var failure))
            {
                return failure;
            }
            await holdings.SetCoinsAsync(userId, Coin.Id, coins, cancellationToken);
            return coins.ToInput();
        }
    }

    private delegate bool AmountParser<T>(string input, out T amount, [NotNullWhen(false)] out string? error);

    /// <summary>
    /// The amount typed for a Holding, read with its unit's <paramref name="parse"/>: zero or more, and below
    /// <paramref name="max"/>, the most a Holding can hold.
    /// </summary>
    private static Result<T> ReadAmount<T>(string typed, AmountParser<T> parse, T zero, T max)
        where T : IComparable<T>
    {
        var errors = new FieldErrors();
        if (!parse(typed, out var amount, out var error))
        {
            errors.AddMalformed(HoldingEditor.AmountField, error);
        }
        else if (amount.CompareTo(zero) < 0)
        {
            errors.AddBrokenRule(HoldingEditor.AmountField, ZeroOrMore);
        }
        else if (amount.CompareTo(max) >= 0)
        {
            errors.AddBrokenRule(HoldingEditor.AmountField, Smaller);
        }
        return errors.IsEmpty ? amount : new Rejection(errors);
    }
}
