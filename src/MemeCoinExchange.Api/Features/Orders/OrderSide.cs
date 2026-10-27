using MemeCoinExchange.Core.Results;

namespace MemeCoinExchange.Features.Orders;

/// <summary>Whether an Order spends Rand on Coins (a Buy) or Coins for Rand (a Sell).</summary>
public enum OrderSide
{
    Buy,
    Sell,
}

/// <summary>Reads the side of an Order as the web app sends it: exactly <c>buy</c> or <c>sell</c>.</summary>
internal static class OrderSideText
{
    public const string SideField = "side";

    public static Result<OrderSide> Read(string? side) => side switch
    {
        "buy" => OrderSide.Buy,
        "sell" => OrderSide.Sell,
        _ => NotASide(),
    };

    private static Rejection NotASide()
    {
        var errors = new FieldErrors();
        errors.AddMalformed(SideField, "Choose Buy or Sell");
        return new Rejection(errors);
    }
}
