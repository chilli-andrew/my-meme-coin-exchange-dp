using MemeCoinExchange.Features.Coins;
using MemeCoinExchange.Features.Users;

namespace MemeCoinExchange.Features.Admin;

/// <summary>The words the Holding editor's pickers and amount use.</summary>
internal static class HoldingEditor
{
    /// <summary>What the Coin or Rand picker sends for Rand. No ticker can look like it: tickers are uppercase.</summary>
    public const string Rand = "rand";

    public const string UserField = "user";

    public const string HoldingField = "holding";

    public const string AmountField = "amount";
}

/// <summary>
/// One User's Holding of one Coin, or of Rand when <see cref="Coin"/> is null, with its amount as the editor's
/// input shows it (<c>8000.00</c>, <c>12.5</c>).
/// </summary>
internal sealed record PickedHolding(User User, Coin? Coin, string Amount);

/// <summary>What the Admin page shows: every Coin, oldest first, and the Holding the editor is on.</summary>
internal sealed record AdminPage(
    IReadOnlyList<Coin> Coins,
    IReadOnlyList<User> Users,
    PickedHolding Holding);
