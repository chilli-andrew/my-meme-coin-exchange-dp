using MemeCoinExchange.Core.Money;

namespace MemeCoinExchange.Features.Coins;

/// <summary>
/// A Coin as its own page shows it to a viewer: the Coin, its Creator's handle, its Reserve as it stands now, and
/// the viewer's Rand and Holding of the Coin, which the Order form shows beside the amount, and its Price history over
/// the Range the chart shows.
/// </summary>
public sealed record CoinDetail(
    Coin Coin,
    string Creator,
    Reserve Reserve,
    Rand ViewerRand,
    CoinAmount ViewerCoins,
    ChartRange Range,
    PriceSeries Series);
