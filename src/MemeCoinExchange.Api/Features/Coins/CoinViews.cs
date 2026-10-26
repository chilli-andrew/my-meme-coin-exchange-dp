using MemeCoinExchange.Core.Time;
using MemeCoinExchange.Features.Orders;

namespace MemeCoinExchange.Features.Coins;

/// <summary>What the Create Coin form shows before anything is typed: the Rand the current User has.</summary>
internal sealed record NewCoinFormView(string Rand);

/// <summary>The starting Price the Create Coin form previews, or null until the amounts typed so far give one.</summary>
internal sealed record StartingPriceView(string? Price);

/// <summary>A Coin as the User typed it into the Create Coin form.</summary>
internal sealed record CreateCoinRequest(
    string Name,
    string Ticker,
    string Emoji,
    string TotalSupply,
    string StartingLiquidity)
{
    public NewCoin ToNewCoin() => new(Name, Ticker, Emoji, TotalSupply, StartingLiquidity);
}

/// <summary>The Coin just created, for the form to go to its page.</summary>
internal sealed record CreatedCoinView(string Ticker);

/// <summary>
/// The Coin page: its header, its Price now, the viewer's Rand and Holding of the Coin, which the Order form shows
/// beside the amount, its Price chart, and its Recent Orders.
/// </summary>
internal sealed record CoinPageView(
    CoinHeaderView Coin,
    string Creator,
    string Price,
    string Rand,
    string Holding,
    PriceChartView Chart,
    OrderHistoryView History)
{
    public static CoinPageView From(CoinDetail detail) =>
        new(
            CoinHeaderView.From(detail.Coin),
            detail.Creator,
            detail.Reserve.Price.ToString(),
            detail.ViewerRand.ToString(),
            detail.ViewerCoins.ToString(),
            PriceChartView.From(detail.Series, detail.Range, detail.Coin.DelistedAt),
            OrderHistoryView.From(detail.RecentOrders));
}

/// <summary>
/// Who a Coin is, as the top of its page shows it. While the Coin is listed, when it was delisted and its delisted
/// error are both null; once it is delisted, the banner says when (<c>14 Mar 2026, 11:00</c>) and the error says why
/// the Order form is closed.
/// </summary>
internal sealed record CoinHeaderView(
    string Emoji,
    string Name,
    string Ticker,
    string? DelistedAt,
    string? DelistedError)
{
    public static CoinHeaderView From(Coin coin) =>
        new(
            coin.Emoji,
            coin.Name,
            coin.Ticker,
            coin.DelistedAt is { } delistedAt ? SouthAfricanTime.Format(delistedAt) : null,
            coin.IsDelisted ? coin.DelistedError : null);
}

/// <summary>
/// The Exchange: the ordering it is shown in, its columns (which are also what it can be sorted by), and every
/// listed Coin in that order.
/// </summary>
internal sealed record ExchangeView(
    string Sort,
    string Dir,
    IReadOnlyList<ExchangeColumnView> Columns,
    IReadOnlyList<ListedCoinView> Coins)
{
    public static ExchangeView From(CoinOrdering ordering, IReadOnlyList<CoinRow> rows) =>
        new(
            ordering.Column.Sort,
            ordering.Dir,
            [.. CoinColumn.All.Select(column => new ExchangeColumnView(column.Sort, column.Label, column.IsNumeric))],
            [.. rows.Select(ListedCoinView.From)]);
}

/// <summary>One column of the Exchange: what <c>?sort=</c> calls it, its heading, and whether it holds figures.</summary>
internal sealed record ExchangeColumnView(string Sort, string Label, bool Numeric);

/// <summary>One listed Coin on the Exchange, its Price and 24h change formatted.</summary>
internal sealed record ListedCoinView(string Emoji, string Name, string Ticker, string Price, string Change, string Creator)
{
    public static ListedCoinView From(CoinRow row) =>
        new(row.Emoji, row.Name, row.Ticker, row.Price.ToString(), row.Change.ToSignedString(), row.Creator);
}
