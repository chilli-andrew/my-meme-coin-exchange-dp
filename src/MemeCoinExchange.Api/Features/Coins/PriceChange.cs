using MemeCoinExchange.Core.Money;

namespace MemeCoinExchange.Features.Coins;

/// <summary>How far a Price has moved, such as a Coin's 24h change on the Exchange.</summary>
internal static class PriceChange
{
    /// <summary>
    /// The change from <paramref name="from"/> to <paramref name="to"/>, as a Percent of <paramref name="from"/>:
    /// a change is measured against where the Price started, not where it ended. A zero start reads as no change.
    /// </summary>
    public static Percent Between(Price from, Price to) => Percent.Of(to - from, from);
}
