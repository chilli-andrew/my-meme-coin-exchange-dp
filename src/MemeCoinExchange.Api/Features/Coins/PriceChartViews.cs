using MemeCoinExchange.Core.Time;

namespace MemeCoinExchange.Features.Coins;

/// <summary>
/// The Coin page's Price chart, ready to plot: the Range picker, each step's position and how its tooltip reads,
/// the ticks on both axes, and where the Delisted marker goes, if anywhere. <c>Range</c> is the Range shown, as
/// <c>?range=</c> names it. <c>DelistedAt</c> is null for a listed Coin and for one delisted before the Range began,
/// whose marker would fall off the axis.
/// </summary>
internal sealed record PriceChartView(
    string Range,
    IReadOnlyList<RangeOptionView> Ranges,
    bool HasOrders,
    IReadOnlyList<PricePointView> Points,
    IReadOnlyList<AxisTickView> TimeTicks,
    IReadOnlyList<AxisTickView> PriceTicks,
    long? DelistedAt)
{
    public static PriceChartView From(PriceSeries series, ChartRange range, DateTimeOffset? delistedAt)
    {
        var start = series.Points[0].At;
        var end = series.Points[^1].At;
        return new PriceChartView(
            range.Key,
            [.. ChartRange.Options.Select(option => new RangeOptionView(option.Key, option.Label))],
            series.HasOrders,
            [.. series.Points.Select(PricePointView.From)],
            PriceChartAxes.TimeTicks(start, end),
            PriceChartAxes.PriceTicks([.. series.Points.Select(point => point.Price)]),
            delistedAt is { } at && at >= start ? at.ToUnixTimeMilliseconds() : null);
    }
}

/// <summary>A Range on the Range picker: what <c>?range=</c> it links to, and how it reads.</summary>
internal sealed record RangeOptionView(string Range, string Label);

/// <summary>
/// One step of the line: when (epoch milliseconds) and the Price as a number of Rand, to plot, and the time and
/// the Price as the tooltip reads them.
/// </summary>
internal sealed record PricePointView(long At, double Rand, string Time, string Price)
{
    public static PricePointView From(PricePoint point) =>
        new(
            point.At.ToUnixTimeMilliseconds(),
            PriceChartAxes.Plotted(point.Price),
            SouthAfricanTime.Format(point.At),
            point.Price.ToString());
}

/// <summary>A tick on one of the chart's axes: where it sits, and how it reads.</summary>
internal sealed record AxisTickView(double Value, string Label);
