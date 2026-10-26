using MemeCoinExchange.Core.Money;
using MemeCoinExchange.Features.Coins;

namespace MemeCoinExchange.Features.Portfolio;

/// <summary>A User's Rand and Coin Holdings, largest value first, with what the lot is worth.</summary>
internal sealed record ValuedPortfolio(Rand Rand, IReadOnlyList<ValuedHolding> Holdings)
{
    /// <summary>The Rand plus every Holding's value.</summary>
    public Rand Total => Holdings.Aggregate(Rand, (sum, holding) => sum + holding.Value);

    /// <summary>What share of the <see cref="Total"/> a Holding is worth. A Portfolio worth nothing gives 0%.</summary>
    public Percent ShareOf(ValuedHolding holding) => Percent.Of(holding.Value, Total);
}

/// <summary>One Coin Holding, valued at the Coin's current Price.</summary>
internal sealed record ValuedHolding(Coin Coin, CoinAmount Amount, Rand Value)
{
    /// <summary>
    /// <paramref name="amount"/> valued against <paramref name="reserve"/>: amount × Reserve Rand ÷ Reserve Coins,
    /// rounded down to the cent. Not via <see cref="Price"/>, which would round to a Price first.
    /// </summary>
    public static ValuedHolding At(Coin coin, CoinAmount amount, ReserveAmounts reserve)
    {
        var cents = (Int128)amount.Millionths * reserve.Rand.Cents / reserve.Coins.Millionths;
        return new ValuedHolding(coin, amount, Rand.FromCents((long)cents));
    }
}
