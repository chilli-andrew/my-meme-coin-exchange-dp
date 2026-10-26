namespace MemeCoinExchange.Core.Money;

internal static class IntegerDivision
{
    /// <summary>
    /// <paramref name="value"/> / <paramref name="divisor"/>, rounding halves away from zero so a loss rounds as far
    /// as the gain that mirrors it. Assumes a positive divisor.
    /// </summary>
    public static Int128 RoundingHalfAwayFromZero(Int128 value, Int128 divisor)
    {
        var half = divisor / 2;
        return value < 0 ? (value - half) / divisor : (value + half) / divisor;
    }

    public static Int128 PowerOfTen(int exponent)
    {
        var power = Int128.One;
        for (var i = 0; i < exponent; i++)
        {
            power *= 10;
        }
        return power;
    }
}
