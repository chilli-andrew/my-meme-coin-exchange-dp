using MemeCoinExchange.Core.Money;

namespace MemeCoinExchange.Features.Coins;

/// <summary>The Rand and Coins a Coin trades against, one per Coin. Its ratio sets the Coin's Price.</summary>
public sealed class Reserve
{
    internal Reserve(int coinId, Rand rand, CoinAmount coins)
    {
        CoinId = coinId;
        Rand = rand;
        Coins = coins;
    }

    public int CoinId { get; private set; }

    public Rand Rand { get; private set; }

    public CoinAmount Coins { get; private set; }

    public Price Price => Price.Of(Rand, Coins);
}
