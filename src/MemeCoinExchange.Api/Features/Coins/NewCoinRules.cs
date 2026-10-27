using System.Text.RegularExpressions;
using MemeCoinExchange.Core.Money;
using MemeCoinExchange.Core.Results;

namespace MemeCoinExchange.Features.Coins;

/// <summary>
/// Every Create Coin rule that needs only what the User typed. The two that need the database (a ticker nobody has,
/// Starting liquidity the Creator has) are in <see cref="CoinService"/>, which runs them as well, so every broken
/// rule shows at once.
/// </summary>
internal static partial class NewCoinRules
{
    // The request's JSON field names, which the form shows each message under.
    public const string NameField = "name";
    public const string TickerField = "ticker";
    public const string EmojiField = "emoji";
    public const string TotalSupplyField = "totalSupply";
    public const string StartingLiquidityField = "startingLiquidity";

    public static readonly CoinAmount MinSupply = WholeCoins(100);
    public static readonly CoinAmount MaxSupply = WholeCoins(1_000_000_000);
    public static readonly Rand MinStartingLiquidity = Rand.FromCents(100 * Rand.CentsPerRand);

    /// <summary>
    /// Checks <paramref name="typed"/> into <paramref name="errors"/>. The result is trimmed, with each amount that
    /// read as a number, even one out of range, so the database rules can still check it.
    /// </summary>
    public static CheckedCoin Check(NewCoin typed, FieldErrors errors)
    {
        var name = typed.Name.Trim();
        if (name.Length == 0)
        {
            errors.AddMalformed(NameField, "Enter a name");
        }

        var ticker = typed.Ticker.Trim();
        if (!Ticker().IsMatch(ticker))
        {
            AddBlankOrBroken(errors, TickerField, ticker, "Use 3 to 6 uppercase letters");
        }

        var emoji = typed.Emoji.Trim();
        if (!SingleEmoji.IsSingleEmoji(emoji))
        {
            AddBlankOrBroken(errors, EmojiField, emoji, "Pick a single emoji");
        }

        CoinAmount? totalSupply = null;
        if (!CoinAmount.TryParse(typed.TotalSupply, out var supply, out var supplyError))
        {
            errors.AddMalformed(TotalSupplyField, supplyError);
        }
        else
        {
            totalSupply = supply;
            if (supply < MinSupply || supply > MaxSupply)
            {
                errors.AddBrokenRule(TotalSupplyField, "Use from 100 to 1,000,000,000 Coins");
            }
            else if (supply.Millionths % CoinAmount.MillionthsPerCoin != 0)
            {
                errors.AddBrokenRule(TotalSupplyField, "Use a whole number of Coins");
            }
        }

        Rand? startingLiquidity = null;
        if (!Rand.TryParse(typed.StartingLiquidity, out var liquidity, out var liquidityError))
        {
            errors.AddMalformed(StartingLiquidityField, liquidityError);
        }
        else
        {
            startingLiquidity = liquidity;
            if (liquidity < MinStartingLiquidity)
            {
                errors.AddBrokenRule(StartingLiquidityField, $"Use at least {MinStartingLiquidity}");
            }
        }

        return new CheckedCoin(name, ticker, emoji, totalSupply, startingLiquidity);
    }

    private static void AddBlankOrBroken(FieldErrors errors, string field, string value, string message)
    {
        if (value.Length == 0)
        {
            errors.AddMalformed(field, message);
        }
        else
        {
            errors.AddBrokenRule(field, message);
        }
    }

    private static CoinAmount WholeCoins(long coins) => CoinAmount.FromMillionths(coins * CoinAmount.MillionthsPerCoin);

    // [A-Z], not \p{Lu}: only the 26 ASCII capitals make a ticker.
    [GeneratedRegex("^[A-Z]{3,6}$")]
    private static partial Regex Ticker();
}

/// <summary>A new Coin after <see cref="NewCoinRules.Check"/>: trimmed, with the amounts that read as numbers.</summary>
internal sealed record CheckedCoin(
    string Name,
    string Ticker,
    string Emoji,
    CoinAmount? TotalSupply,
    Rand? StartingLiquidity);
