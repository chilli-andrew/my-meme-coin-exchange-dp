using System.Diagnostics.CodeAnalysis;

namespace MemeCoinExchange.Core.Money;

/// <summary>
/// An amount of Coins, held as a whole number of millionths of a Coin. Never a floating-point number.
/// </summary>
/// <remarks>
/// TypeScript calls this unit <c>Coins</c>. In C# that name would clash with the <c>Features.Coins</c> namespace:
/// inside any feature, <c>Coins</c> would mean the namespace, not this type.
/// </remarks>
public readonly record struct CoinAmount : IComparable<CoinAmount>
{
    public const long MillionthsPerCoin = 1_000_000;
    private const int Decimals = 6;

    private CoinAmount(long millionths) => Millionths = millionths;

    public static CoinAmount Zero => default;

    /// <summary>
    /// The most a CoinAmount can be. <see cref="TryParse"/> reads any larger typed amount as this, so a rule that the
    /// amount must be below it catches every amount too large to hold.
    /// </summary>
    public static CoinAmount MaxValue => new(long.MaxValue);

    public long Millionths { get; }

    /// <summary>The only way a number of millionths of a Coin becomes a CoinAmount.</summary>
    public static CoinAmount FromMillionths(long millionths) => new(millionths);

    public static CoinAmount operator +(CoinAmount left, CoinAmount right) => new(left.Millionths + right.Millionths);

    public static CoinAmount operator -(CoinAmount left, CoinAmount right) => new(left.Millionths - right.Millionths);

    public static CoinAmount operator -(CoinAmount coins) => new(-coins.Millionths);

    /// <summary><paramref name="share"/> of these Coins, rounded down to a millionth of a Coin.</summary>
    public CoinAmount Portion(Percent share) =>
        new((long)((Int128)Millionths * share.Hundredths / Percent.HundredthsPerWhole));

    public static bool operator <(CoinAmount left, CoinAmount right) => left.Millionths < right.Millionths;

    public static bool operator >(CoinAmount left, CoinAmount right) => left.Millionths > right.Millionths;

    public static bool operator <=(CoinAmount left, CoinAmount right) => left.Millionths <= right.Millionths;

    public static bool operator >=(CoinAmount left, CoinAmount right) => left.Millionths >= right.Millionths;

    public int CompareTo(CoinAmount other) => Millionths.CompareTo(other.Millionths);

    /// <summary>Coins as the exchange shows them, with no trailing zeros, e.g. <c>1,234.5</c> or <c>38.095238</c>.</summary>
    public override string ToString()
    {
        var parts = AmountText.Split(Millionths, MillionthsPerCoin, Decimals);
        return (parts with
        {
            Whole = AmountText.GroupThousands(parts.Whole),
            Fraction = AmountText.WithoutTrailingZeros(parts.Fraction),
        }).ToString();
    }

    /// <summary>Coins as a plain decimal that <see cref="TryParse"/> reads back, e.g. <c>12.5</c>.</summary>
    public string ToInput()
    {
        var parts = AmountText.Split(Millionths, MillionthsPerCoin, Decimals);
        return (parts with { Fraction = AmountText.WithoutTrailingZeros(parts.Fraction) }).ToString();
    }

    /// <summary>
    /// Reads a number of Coins typed by a User, e.g. <c>12.5</c>. On failure <paramref name="error"/> says what to
    /// fix. Zero and negative amounts parse: each caller rejects them with its own message. So does an
    /// amount too large to hold, which reads as <see cref="MaxValue"/>, or as the most negative amount when negative.
    /// </summary>
    public static bool TryParse(string input, out CoinAmount coins, [NotNullWhen(false)] out string? error)
    {
        var parsed = AmountText.TryParse(input, Decimals, out var millionths, out error);
        coins = new CoinAmount(millionths);
        return parsed;
    }
}
