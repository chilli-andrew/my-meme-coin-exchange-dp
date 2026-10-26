using System.Text.Json.Serialization;
using MemeCoinExchange.Core.Money;
using MemeCoinExchange.Features.Coins;

namespace MemeCoinExchange.Features.Orders;

/// <summary>Whose Orders an Order history is: one Coin's, or one User's.</summary>
public enum OrderHistoryScope
{
    Coin,
    User,
}

/// <summary>
/// Whom an Order in the Order history names: the other party to its scope. A Coin's history names the User who placed
/// each Order; a User's names the Coin each was placed in. The web app tells them apart by <c>kind</c>.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(PlacedBy), "user")]
[JsonDerivedType(typeof(PlacedIn), "coin")]
public abstract record OrderHistoryIdentity;

/// <summary>The User who placed an Order on a Coin.</summary>
public sealed record PlacedBy(string Handle) : OrderHistoryIdentity;

/// <summary>The Coin a User placed an Order in.</summary>
public sealed record PlacedIn(string Emoji, string Ticker) : OrderHistoryIdentity;

/// <summary>One Order in the Order history, in exact money, as the read hands it back.</summary>
/// <param name="Id">The Order's id, which breaks ties between Orders placed at the same moment.</param>
/// <param name="CreatedAt">When the Order was placed.</param>
/// <param name="Identity">Whom the Order names: the User who placed it, or the Coin it was placed in.</param>
/// <param name="Side">A Buy or a Sell.</param>
/// <param name="RandAmount">Rand spent on a Buy, Rand received on a Sell.</param>
/// <param name="CoinAmount">Coins received on a Buy, Coins given up on a Sell.</param>
/// <param name="Reserve">The Reserve the Order recorded.</param>
public sealed record OrderHistoryEntry(
    int Id,
    DateTimeOffset CreatedAt,
    OrderHistoryIdentity Identity,
    OrderSide Side,
    Rand RandAmount,
    CoinAmount CoinAmount,
    ReserveAmounts Reserve)
{
    /// <summary>The Price the Order recorded, read off its Reserve rather than recomputed.</summary>
    public Price RecordedPrice => Reserve.Price;
}

/// <summary>An Order history: its scope, and its Orders newest first.</summary>
public sealed record OrderHistory(OrderHistoryScope Scope, IReadOnlyList<OrderHistoryEntry> Entries);
