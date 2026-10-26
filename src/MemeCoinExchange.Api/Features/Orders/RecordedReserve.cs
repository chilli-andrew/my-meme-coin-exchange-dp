using MemeCoinExchange.Core.Money;
using MemeCoinExchange.Features.Coins;

namespace MemeCoinExchange.Features.Orders;

/// <summary>The Reserve one Order on a Coin recorded, and when it filled: one step of the Coin's Price history.</summary>
public readonly record struct RecordedReserve(int CoinId, DateTimeOffset At, ReserveAmounts Reserve)
{
    /// <summary>The Price the Order records.</summary>
    public Price Price => Reserve.Price;
}
