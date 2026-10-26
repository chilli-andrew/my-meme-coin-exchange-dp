namespace MemeCoinExchange.Core.Money;

/// <summary>
/// A percentage, held as a whole number of hundredths of a percent so that it sorts and rounds exactly.
/// A whole one is 10000, and 5.88% is 588.
/// </summary>
public readonly record struct Percent : IComparable<Percent>
{
    internal const long HundredthsPerWhole = 10_000;
    private const long HundredthsPerPercent = 100;

    private Percent(long hundredths) => Hundredths = hundredths;

    public static Percent Zero => default;

    public long Hundredths { get; }

    /// <summary>The only way a number of hundredths of a percent becomes a Percent.</summary>
    public static Percent FromHundredths(long hundredths) => new(hundredths);

    /// <summary>
    /// <paramref name="part"/> as a Percent of <paramref name="whole"/>, to a hundredth of a percent. A zero whole
    /// gives zero: unlike an empty Reserve, a Portfolio worth nothing is legitimate.
    /// </summary>
    public static Percent Of(Rand part, Rand whole) => Of(part.Cents, whole.Cents);

    /// <inheritdoc cref="Of(Rand, Rand)"/>
    public static Percent Of(CoinAmount part, CoinAmount whole) => Of(part.Millionths, whole.Millionths);

    /// <inheritdoc cref="Of(Rand, Rand)"/>
    public static Percent Of(Price part, Price whole) => Of(part.Units, whole.Units);

    private static Percent Of(Int128 part, Int128 whole) =>
        whole == 0
            ? Zero
            : new Percent((long)IntegerDivision.RoundingHalfAwayFromZero(part * HundredthsPerWhole, whole));

    public static bool operator <(Percent left, Percent right) => left.Hundredths < right.Hundredths;

    public static bool operator >(Percent left, Percent right) => left.Hundredths > right.Hundredths;

    public static bool operator <=(Percent left, Percent right) => left.Hundredths <= right.Hundredths;

    public static bool operator >=(Percent left, Percent right) => left.Hundredths >= right.Hundredths;

    public int CompareTo(Percent other) => Hundredths.CompareTo(other.Hundredths);

    /// <summary>The Percent to 2 decimal places, e.g. <c>5.88%</c>.</summary>
    public override string ToString()
    {
        var parts = AmountText.Split(Hundredths, HundredthsPerPercent, 2);
        return $"{parts.Sign}{parts.Whole}.{parts.Fraction}%";
    }

    /// <summary>The Percent as a movement, e.g. <c>+12.34%</c> or <c>-5.00%</c>. No movement has no sign: <c>0.00%</c>.</summary>
    public string ToSignedString() => Hundredths > 0 ? $"+{this}" : ToString();
}
