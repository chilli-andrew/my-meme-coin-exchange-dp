using MemeCoinExchange.Core.Time;

namespace MemeCoinExchange.Features.Orders;

/// <summary>
/// The Order history as a screen renders it: the rows in display strings, and the heading of the one column that
/// moves with the scope. Public, unlike other view models, because the Coin page embeds a Coin's Order history.
/// </summary>
public sealed record OrderHistoryView(string IdentityLabel, IReadOnlyList<OrderHistoryRowView> Rows)
{
    public static OrderHistoryView From(OrderHistory history) =>
        new(
            history.Scope == OrderHistoryScope.Coin ? "User" : "Coin",
            [.. history.Entries.Select(OrderHistoryRowView.From)]);
}

/// <summary>One Order in the Order history, as the screen shows it. Its Price is the one the Order recorded.</summary>
public sealed record OrderHistoryRowView(
    int Id,
    string Time,
    OrderHistoryIdentity Identity,
    string Side,
    string Rand,
    string Coins,
    string Price)
{
    public static OrderHistoryRowView From(OrderHistoryEntry entry) =>
        new(
            entry.Id,
            SouthAfricanTime.Format(entry.CreatedAt),
            entry.Identity,
            entry.Side == OrderSide.Buy ? "Buy" : "Sell",
            entry.RandAmount.ToString(),
            entry.CoinAmount.ToString(),
            entry.RecordedPrice.ToString());
}

/// <summary>Your Orders: every Order the current User has placed, newest first.</summary>
internal sealed record YourOrdersView(OrderHistoryView History);
