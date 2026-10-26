namespace MemeCoinExchange.Features.Orders;

/// <summary>A Buy or a Sell as the Order form posts it: the side, and the amount as typed.</summary>
internal sealed record PlaceOrderRequest(string Side, string Amount);

/// <summary>
/// A Quote, or the Order just placed: the Rand and Coins it gives and gets, and the Price it leaves behind.
/// </summary>
internal sealed record FillView(string Rand, string Coins, string Price)
{
    public static FillView From(Fill fill) =>
        new(fill.RandAmount.ToString(), fill.CoinAmount.ToString(), fill.RecordedPrice.ToString());
}
