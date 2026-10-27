using System.Diagnostics.CodeAnalysis;

namespace MemeCoinExchange.Core.Money;

/// <summary>An amount of Rand, held as a whole number of cents. Never a floating-point number.</summary>
public readonly record struct Rand : IComparable<Rand>
{
    public const long CentsPerRand = 100;
    private const int Decimals = 2;

    private Rand(long cents) => Cents = cents;

    public static Rand Zero => default;

    /// <summary>
    /// The most a Rand can be. <see cref="TryParse"/> reads any larger typed amount as this, so a rule that the
    /// amount must be below it catches every amount too large to hold.
    /// </summary>
    public static Rand MaxValue => new(long.MaxValue);

    public long Cents { get; }

    /// <summary>The only way a number of cents becomes Rand.</summary>
    public static Rand FromCents(long cents) => new(cents);

    public static Rand operator +(Rand left, Rand right) => new(left.Cents + right.Cents);

    public static Rand operator -(Rand left, Rand right) => new(left.Cents - right.Cents);

    public static Rand operator -(Rand rand) => new(-rand.Cents);

    /// <summary>
    /// This Rand × <paramref name="part"/> ÷ <paramref name="whole"/>, rounded down to the cent: what
    /// <paramref name="part"/> Coins are worth when <paramref name="whole"/> of them are worth this Rand. Worked out
    /// in an <see cref="Int128"/>, so the product can't overflow, and not through a <see cref="Price"/>, which would
    /// round to a Price first.
    /// </summary>
    public Rand ScaledBy(CoinAmount part, CoinAmount whole) =>
        new((long)((Int128)part.Millionths * Cents / whole.Millionths));

    public static bool operator <(Rand left, Rand right) => left.Cents < right.Cents;

    public static bool operator >(Rand left, Rand right) => left.Cents > right.Cents;

    public static bool operator <=(Rand left, Rand right) => left.Cents <= right.Cents;

    public static bool operator >=(Rand left, Rand right) => left.Cents >= right.Cents;

    public int CompareTo(Rand other) => Cents.CompareTo(other.Cents);

    /// <summary>Rand as the exchange shows it, e.g. <c>R1,234.56</c> or <c>-R1,234.56</c>.</summary>
    public override string ToString()
    {
        var parts = AmountText.Split(Cents, CentsPerRand, Decimals);
        return $"{parts.Sign}R{AmountText.GroupThousands(parts.Whole)}.{parts.Fraction}";
    }

    /// <summary>Rand as a plain decimal that <see cref="TryParse"/> reads back, e.g. <c>1234.50</c>.</summary>
    public string ToInput() => AmountText.Split(Cents, CentsPerRand, Decimals).ToString();

    /// <summary>
    /// Reads Rand typed by a User, e.g. <c>1234.5</c>. On failure <paramref name="error"/> says what to fix. Zero and
    /// negative amounts parse: each caller rejects them with its own message. So does an amount too large to hold,
    /// which reads as <see cref="MaxValue"/>, or as the most negative amount when negative.
    /// </summary>
    public static bool TryParse(string input, out Rand rand, [NotNullWhen(false)] out string? error)
    {
        var parsed = AmountText.TryParse(input, Decimals, out var cents, out error);
        rand = new Rand(cents);
        return parsed;
    }
}
