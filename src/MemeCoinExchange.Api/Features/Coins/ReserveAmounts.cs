using MemeCoinExchange.Core.Money;

namespace MemeCoinExchange.Features.Coins;

/// <summary>
/// The Rand and Coins in a Reserve at one moment: as it stands now (<see cref="Reserve.Amounts"/>), or as an Order
/// left it, which the Order records so its Price is read off the row rather than replayed through the maths.
/// </summary>
public readonly record struct ReserveAmounts(Rand Rand, CoinAmount Coins)
{
    /// <summary>The Price these amounts set. Throws for a Reserve holding no Coins, which would be a bug.</summary>
    public Price Price => Price.Of(Rand, Coins);
}
