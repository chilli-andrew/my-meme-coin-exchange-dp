using MemeCoinExchange.Core.Time;
using MemeCoinExchange.Features.Coins;

namespace MemeCoinExchange.Features.Admin;

/// <summary>The Admin page: the moderation table's Coins, and the Holding editor.</summary>
internal sealed record AdminPageView(ModeratedCoinView[] Coins, HoldingEditorView Editor)
{
    public static AdminPageView From(AdminPage page) =>
        new([.. page.Coins.Select(ModeratedCoinView.From)], HoldingEditorView.From(page));
}

/// <summary>A Coin as the moderation table shows it: its status reads <c>Listed</c> or <c>Delisted 14 Mar 2026, 11:00</c>.</summary>
internal sealed record ModeratedCoinView(string Emoji, string Name, string Ticker, string Status, bool IsDelisted)
{
    public static ModeratedCoinView From(Coin coin) => new(
        coin.Emoji,
        coin.Name,
        coin.Ticker,
        coin.DelistedAt is { } delistedAt ? $"Delisted {SouthAfricanTime.Format(delistedAt)}" : "Listed",
        coin.DelistedAt is not null);
}

/// <summary>
/// The Holding editor: what each picker offers and is on, and the amount in that Holding, as typed into the input.
/// </summary>
internal sealed record HoldingEditorView(
    string[] Users,
    HoldingOptionView[] Holdings,
    string User,
    string Holding,
    string Amount)
{
    public static HoldingEditorView From(AdminPage page) => new(
        [.. page.Users.Select(u => u.Handle)],
        [HoldingOptionView.From(Asset.Rand), .. page.Coins.Select(c => HoldingOptionView.From(Asset.Of(c)))],
        page.Holding.User.Handle,
        page.Holding.Asset.Value,
        page.Holding.Amount);
}

/// <summary>One choice in the Coin or Rand picker: what it sends, and what it shows.</summary>
internal sealed record HoldingOptionView(string Value, string Label)
{
    public static HoldingOptionView From(Asset asset) => new(asset.Value, asset.Label);
}

/// <summary>Set <see cref="User"/>'s Holding of <see cref="Holding"/> (a ticker, or <c>rand</c>) to the amount typed.</summary>
internal sealed record SetHoldingRequest(string User, string Holding, string Amount);

/// <summary>The Holding just saved, and its amount now.</summary>
internal sealed record SavedHoldingView(string User, string Holding, string Amount)
{
    public static SavedHoldingView From(PickedHolding saved) =>
        new(saved.User.Handle, saved.Asset.Value, saved.Amount);
}
