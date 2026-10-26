namespace MemeCoinExchange.Features.Coins;

/// <summary>
/// How far back a Coin's Price history looks: 24h, 7d, 30d, or all of it, which reaches back to the Coin's
/// creation. Everything that differs from one Range to the next lives here, so adding a Range is one line.
/// </summary>
public sealed class ChartRange
{
    public static readonly ChartRange Last24Hours = new("24h", "24H", TimeSpan.FromHours(24));
    public static readonly ChartRange Last7Days = new("7d", "7D", TimeSpan.FromDays(7));
    public static readonly ChartRange Last30Days = new("30d", "30D", TimeSpan.FromDays(30));
    public static readonly ChartRange AllTime = new("all", "All", null);

    private ChartRange(string key, string label, TimeSpan? length)
    {
        Key = key;
        Label = label;
        Length = length;
    }

    /// <summary>Every Range, in the order the Range picker shows them.</summary>
    public static IReadOnlyList<ChartRange> Options { get; } = [Last24Hours, Last7Days, Last30Days, AllTime];

    /// <summary>The Range a chart shows when none is asked for.</summary>
    public static ChartRange Default => Last7Days;

    /// <summary>How the Range reads in <c>?range=</c>.</summary>
    public string Key { get; }

    /// <summary>How the Range reads on the Range picker.</summary>
    public string Label { get; }

    /// <summary>How far back the Range looks, or null for <see cref="AllTime"/>.</summary>
    public TimeSpan? Length { get; }

    /// <summary>The Range <c>?range=</c> names, exactly as written, falling back to 7d when it names none.</summary>
    public static ChartRange Parse(string? value) =>
        Options.FirstOrDefault(range => string.Equals(range.Key, value, StringComparison.Ordinal)) ?? Default;

    /// <summary>
    /// When the Range starts if it ends at <paramref name="now"/>, or null for <see cref="AllTime"/>, which has no
    /// start of its own and begins at the Coin's creation.
    /// </summary>
    public DateTimeOffset? StartBefore(DateTimeOffset now) => Length is { } length ? now - length : null;

    public override string ToString() => Key;
}
