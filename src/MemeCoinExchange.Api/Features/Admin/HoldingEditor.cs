using MemeCoinExchange.Features.Coins;
using MemeCoinExchange.Features.Users;

namespace MemeCoinExchange.Features.Admin;

/// <summary>The words the Holding editor's pickers and amount use.</summary>
internal static class HoldingEditor
{
    public const string UserField = "user";

    public const string HoldingField = "holding";

    public const string AmountField = "amount";
}

/// <summary>
/// One User's Holding of one <see cref="Asset"/>, with its amount as the editor's input shows it (<c>8000.00</c>,
/// <c>12.5</c>).
/// </summary>
internal sealed record PickedHolding(User User, Asset Asset, string Amount);

/// <summary>What the Admin page shows: every Coin, oldest first, and the Holding the editor is on.</summary>
internal sealed record AdminPage(
    IReadOnlyList<Coin> Coins,
    IReadOnlyList<User> Users,
    PickedHolding Holding);
