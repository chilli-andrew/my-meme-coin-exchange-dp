using MemeCoinExchange.Core.Money;
using MemeCoinExchange.Features.Coins;

namespace MemeCoinExchange.Features.Orders;

/// <summary>What an Order does to the Reserve and to the two Holdings it moves.</summary>
/// <param name="RandAmount">Rand spent on a Buy, Rand received on a Sell.</param>
/// <param name="CoinAmount">Coins received on a Buy, Coins given up on a Sell.</param>
/// <param name="Reserve">The Reserve as the Order leaves it, which the Order records.</param>
public sealed record Fill(Rand RandAmount, CoinAmount CoinAmount, ReserveAmounts Reserve)
{
    /// <summary>
    /// The Price the Order records, read off the Reserve it leaves behind. The Quote shows the same one, because it
    /// comes from the same <see cref="ConstantProduct.FillOrder"/>.
    /// </summary>
    public Price RecordedPrice => Reserve.Price;
}
