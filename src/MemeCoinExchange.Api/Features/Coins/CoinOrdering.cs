using System.Globalization;
using MemeCoinExchange.Core.Money;

namespace MemeCoinExchange.Features.Coins;

/// <summary>
/// One listed Coin as the Exchange orders it, in exact money. Its change is how far its Price has moved over
/// <see cref="CoinColumn.ChangeRange"/>.
/// </summary>
internal sealed record CoinRow(string Emoji, string Name, string Ticker, Price Price, Percent Change, string Creator);

/// <summary>Which way a column is sorted, as <c>?dir=</c> names it.</summary>
internal enum SortDirection
{
    Ascending,
    Descending,
}

/// <summary>
/// One column of the Exchange: how <c>?sort=</c> names it, how it heads its column, whether its figures line up on
/// the right, and how it compares two Coins. Adding a column is one entry in <see cref="All"/>.
/// </summary>
internal sealed class CoinColumn
{
    /// <summary>The Range the change column covers, so its heading and the history it reads can't drift apart.</summary>
    public static readonly ChartRange ChangeRange = ChartRange.Last24Hours;

    // Like an "en" Intl.Collator with base sensitivity: case and accents don't count.
    private static readonly CompareInfo English = CultureInfo.GetCultureInfo("en").CompareInfo;
    private const CompareOptions BaseLetters =
        CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace | CompareOptions.IgnoreKanaType
        | CompareOptions.IgnoreWidth;

    /// <summary>The column an unknown <c>?sort=</c> falls back to.</summary>
    public static readonly CoinColumn Name = new("name", "Name", false, (a, b) => CompareText(a.Name, b.Name));

    /// <summary>Every column the Exchange shows, in the order it shows them: the sortable set is the shown set.</summary>
    public static readonly IReadOnlyList<CoinColumn> All =
    [
        // Ordinal, because a collator's emoji order is locale data rather than something to rely on.
        new("emoji", "Emoji", false, (a, b) => string.CompareOrdinal(a.Emoji, b.Emoji)),
        Name,
        new("ticker", "Ticker", false, (a, b) => CompareText(a.Ticker, b.Ticker)),
        new("price", "Price", true, (a, b) => a.Price.CompareTo(b.Price)),
        new("change", ChangeRange.Key, true, (a, b) => a.Change.CompareTo(b.Change)),
        new("creator", "Creator", false, (a, b) => CompareText(a.Creator, b.Creator)),
    ];

    private CoinColumn(string sort, string label, bool isNumeric, Comparison<CoinRow> compare)
    {
        Sort = sort;
        Label = label;
        IsNumeric = isNumeric;
        Compare = compare;
    }

    /// <summary>How <c>?sort=</c> names the column.</summary>
    public string Sort { get; }

    /// <summary>How the column is headed.</summary>
    public string Label { get; }

    /// <summary>Whether the column holds figures, which line up on the right.</summary>
    public bool IsNumeric { get; }

    public Comparison<CoinRow> Compare { get; }

    /// <summary>Compares two names, tickers or handles the way a reader would: ignoring case and accents.</summary>
    public static int CompareText(string a, string b) => English.Compare(a, b, BaseLetters);

    public override string ToString() => Sort;
}

/// <summary>The column and direction the Exchange is shown in, from <c>?sort=&lt;column&gt;&amp;dir=asc|desc</c>.</summary>
internal sealed record CoinOrdering(CoinColumn Column, SortDirection Direction)
{
    /// <summary>
    /// The ordering <paramref name="sort"/> and <paramref name="dir"/> ask for, matched exactly. An unknown column
    /// falls back to name ascending, and <paramref name="dir"/> counts only with a known column: anything but
    /// <c>desc</c> is ascending.
    /// </summary>
    public static CoinOrdering Parse(string? sort, string? dir)
    {
        var requested = CoinColumn.All.FirstOrDefault(column => string.Equals(column.Sort, sort, StringComparison.Ordinal));
        if (requested is null)
        {
            return new CoinOrdering(CoinColumn.Name, SortDirection.Ascending);
        }
        var direction = string.Equals(dir, "desc", StringComparison.Ordinal)
            ? SortDirection.Descending
            : SortDirection.Ascending;
        return new CoinOrdering(requested, direction);
    }

    /// <summary>How <c>?dir=</c> names <see cref="Direction"/>.</summary>
    public string Dir => Direction == SortDirection.Ascending ? "asc" : "desc";

    /// <summary>Sorts <paramref name="rows"/> in place by the column, breaking ties by ticker ascending.</summary>
    public void Sort(List<CoinRow> rows)
    {
        var sign = Direction == SortDirection.Ascending ? 1 : -1;
        rows.Sort((a, b) =>
        {
            var byColumn = sign * Column.Compare(a, b);
            return byColumn != 0 ? byColumn : CoinColumn.CompareText(a.Ticker, b.Ticker);
        });
    }
}
