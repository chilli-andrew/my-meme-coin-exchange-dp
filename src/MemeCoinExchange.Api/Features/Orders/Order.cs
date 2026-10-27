using MemeCoinExchange.Core.Money;
using MemeCoinExchange.Features.Coins;

namespace MemeCoinExchange.Features.Orders;

/// <summary>A filled Buy or Sell of one Coin against its Reserve, with the Reserve as the Order left it.</summary>
internal sealed class Order
{
    internal Order(int userId, int coinId, OrderSide side, Fill fill, DateTimeOffset createdAt)
        : this(userId, coinId, side, fill.RandAmount, fill.CoinAmount, fill.Reserve.Rand, fill.Reserve.Coins, createdAt)
    {
    }

    internal Order(
        int userId,
        int coinId,
        OrderSide side,
        Rand randAmount,
        CoinAmount coinAmount,
        Rand reserveRand,
        CoinAmount reserveCoins,
        DateTimeOffset createdAt)
    {
        UserId = userId;
        CoinId = coinId;
        Side = side;
        RandAmount = randAmount;
        CoinAmount = coinAmount;
        ReserveRand = reserveRand;
        ReserveCoins = reserveCoins;
        CreatedAt = createdAt;
    }

    public int Id { get; private set; }

    public int UserId { get; private set; }

    public int CoinId { get; private set; }

    public OrderSide Side { get; private set; }

    /// <summary>Spent for a Buy, received for a Sell.</summary>
    public Rand RandAmount { get; private set; }

    /// <summary>Received for a Buy, given up for a Sell.</summary>
    public CoinAmount CoinAmount { get; private set; }

    /// <summary>The Rand in the Reserve once the Order filled.</summary>
    public Rand ReserveRand { get; private set; }

    /// <summary>The Coins in the Reserve once the Order filled.</summary>
    public CoinAmount ReserveCoins { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>The Reserve as the Order left it.</summary>
    public ReserveAmounts RecordedReserve => new(ReserveRand, ReserveCoins);

    /// <summary>The Price the Order records, read off <see cref="RecordedReserve"/>.</summary>
    public Price RecordedPrice => RecordedReserve.Price;
}
