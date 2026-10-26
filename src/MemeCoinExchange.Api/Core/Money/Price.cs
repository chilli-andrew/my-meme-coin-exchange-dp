namespace MemeCoinExchange.Core.Money;

/// <summary>
/// Rand per Coin, held as a whole number of 10^-18 Rand so that even a tiny Price keeps enough digits to show
/// 4 significant figures. That needs an <see cref="Int128"/>: a Price of R10 is already too big for a long.
/// </summary>
public readonly record struct Price : IComparable<Price>
{
    public static readonly Int128 UnitsPerRand = 1_000_000_000_000_000_000;
    private static readonly Int128 UnitsPerCent = UnitsPerRand / Rand.CentsPerRand;
    private const int SignificantFigures = 4;
    private const int FractionDigits = 18;

    private Price(Int128 units) => Units = units;

    public static Price Zero => default;

    /// <summary>The Price in 10^-18 Rand.</summary>
    public Int128 Units { get; }

    /// <summary>The only way a number of 10^-18 Rand becomes a Price.</summary>
    public static Price FromUnits(Int128 units) => new(units);

    /// <summary>
    /// The Price set by a Reserve holding <paramref name="rand"/> and <paramref name="coins"/>. Throws on a Reserve
    /// holding no Coins: that means an invariant broke, and <c>R0.00</c> would hide it.
    /// </summary>
    public static Price Of(Rand rand, CoinAmount coins)
    {
        if (coins.Millionths == 0)
        {
            throw new InvalidOperationException("A Reserve holding no Coins has no Price");
        }
        return new Price(rand.Cents * UnitsPerCent * CoinAmount.MillionthsPerCoin / coins.Millionths);
    }

    public static Price operator -(Price left, Price right) => new(left.Units - right.Units);

    public static bool operator <(Price left, Price right) => left.Units < right.Units;

    public static bool operator >(Price left, Price right) => left.Units > right.Units;

    public static bool operator <=(Price left, Price right) => left.Units <= right.Units;

    public static bool operator >=(Price left, Price right) => left.Units >= right.Units;

    public int CompareTo(Price other) => Units.CompareTo(other.Units);

    /// <summary>
    /// The Price as Rand: to the cent from R1 up (<c>R2.50</c>), and to 4 significant figures below R1
    /// (<c>R0.04167</c>, <c>R0.0005</c>).
    /// </summary>
    public override string ToString()
    {
        if (Units >= UnitsPerRand)
        {
            return Rand.FromCents((long)IntegerDivision.RoundingHalfAwayFromZero(Units, UnitsPerCent)).ToString();
        }
        var dropped = AmountText.Digits(Units).Length - SignificantFigures;
        var unit = dropped > 0 ? IntegerDivision.PowerOfTen(dropped) : Int128.One;
        var rounded = IntegerDivision.RoundingHalfAwayFromZero(Units, unit) * unit;
        if (rounded >= UnitsPerRand)
        {
            return Rand.FromCents(Rand.CentsPerRand).ToString();
        }
        var fraction = AmountText.WithoutTrailingZeros(AmountText.Digits(rounded).PadLeft(FractionDigits, '0'));
        return $"R0.{fraction.PadRight(2, '0')}";
    }
}
