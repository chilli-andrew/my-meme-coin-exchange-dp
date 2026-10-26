using MemeCoinExchange.Core.Money;

namespace MemeCoinExchange.Features.Coins;

/// <summary>How a new Coin's supply is split: 80% into its Reserve with the Starting liquidity, 20% to its Creator.</summary>
public static class StartingReserve
{
    private const long ReserveSharePercent = 80;

    /// <summary>The Coins a new Coin's Reserve starts with: 80% of the supply, rounded down to a millionth.</summary>
    public static CoinAmount CoinsFor(CoinAmount totalSupply) =>
        CoinAmount.FromMillionths((long)((Int128)totalSupply.Millionths * ReserveSharePercent / 100));

    /// <summary>
    /// The Price a Coin would start at, as the Create Coin form previews it while the User types: null until both
    /// amounts read as numbers and leave the Reserve some Rand and some Coins. The range rules are left to
    /// creating the Coin, so 99 Coins still preview. An amount too large to hold reads as the most it can be, which
    /// would preview the wrong Price, so it shows none.
    /// </summary>
    public static Price? PreviewPrice(string totalSupply, string startingLiquidity)
    {
        if (!CoinAmount.TryParse(totalSupply, out var supply, out _)
            || !Rand.TryParse(startingLiquidity, out var liquidity, out _)
            || liquidity <= Rand.Zero
            || supply >= CoinAmount.MaxValue
            || liquidity >= Rand.MaxValue)
        {
            return null;
        }
        var reserveCoins = CoinsFor(supply);
        return reserveCoins <= CoinAmount.Zero ? null : Price.Of(liquidity, reserveCoins);
    }
}
