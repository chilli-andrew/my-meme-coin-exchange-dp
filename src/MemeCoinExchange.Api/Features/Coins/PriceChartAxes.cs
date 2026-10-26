using System.Globalization;
using MemeCoinExchange.Core.Money;
using MemeCoinExchange.Core.Time;

namespace MemeCoinExchange.Features.Coins;

/// <summary>
/// Where a Price chart's axes put their ticks and how each reads, worked out here so that the web app plots
/// numbers without doing any Price arithmetic or formatting of its own.
/// </summary>
internal static class PriceChartAxes
{
    private const int PriceIntervals = 4;
    private const int MaxTimeIntervals = 7;
    private const int SignificantFigures = 4;

    private static readonly Int128 UnitsPerCent = Price.UnitsPerRand / Rand.CentsPerRand;

    private static readonly TimeSpan[] TimeSteps =
    [
        TimeSpan.FromHours(1), TimeSpan.FromHours(2), TimeSpan.FromHours(3), TimeSpan.FromHours(4),
        TimeSpan.FromHours(6), TimeSpan.FromHours(12), TimeSpan.FromDays(1), TimeSpan.FromDays(2),
        TimeSpan.FromDays(3), TimeSpan.FromDays(5), TimeSpan.FromDays(7), TimeSpan.FromDays(14),
        TimeSpan.FromDays(30), TimeSpan.FromDays(60), TimeSpan.FromDays(91), TimeSpan.FromDays(182),
        TimeSpan.FromDays(365),
    ];

    /// <summary>
    /// A Price as a number of Rand, for placing it on the chart only. It gives up the Price's exactness, so it is
    /// never used for money: every amount the chart shows is a label made from the exact Price.
    /// </summary>
    public static double Plotted(Price price) => (double)price.Units / (double)Price.UnitsPerRand;

    /// <summary>
    /// Evenly spaced Prices spanning <paramref name="prices"/>, a step of 1, 2 or 5 times a power of ten apart and
    /// never closer than the Price format can tell apart, so no two ticks read the same. A flat line gets a little
    /// room above and below it.
    /// </summary>
    public static IReadOnlyList<AxisTickView> PriceTicks(IReadOnlyCollection<Price> prices)
    {
        var low = prices.Min().Units;
        var high = prices.Max().Units;
        if (low == high)
        {
            var room = Int128.Max(high / 10, Int128.One);
            low = Int128.Max(low - room, Int128.Zero);
            high += room;
        }

        var step = Int128.Max(NiceStepAtLeast((high - low) / PriceIntervals), SmallestReadableStep(high));
        var first = low / step * step;
        var last = (high + step - 1) / step * step;

        var ticks = new List<AxisTickView>();
        for (var units = first; units <= last; units += step)
        {
            var price = Price.FromUnits(units);
            ticks.Add(new AxisTickView(Plotted(price), price.ToString()));
        }
        return ticks;
    }

    /// <summary>
    /// Ticks from <paramref name="start"/> to <paramref name="end"/> on round South African times, no more than
    /// eight of them: times of day on the hour across a day or less, and dates at midnight across anything longer.
    /// </summary>
    public static IReadOnlyList<AxisTickView> TimeTicks(DateTimeOffset start, DateTimeOffset end)
    {
        var span = end - start;
        // Anything longer than a day reads as dates, since times of day alone would repeat.
        var shortest = span > TimeSpan.FromDays(1) ? TimeSpan.FromDays(1) : TimeSpan.Zero;
        var step = TimeSteps.FirstOrDefault(s => s >= shortest && span / s <= MaxTimeIntervals, TimeSteps[^1]);
        var showsDates = step >= TimeSpan.FromDays(1);

        // Count steps from the midnight the span starts in, so hourly ticks land on round hours.
        var tick = SouthAfricanTime.StartOfDay(start);
        if (!showsDates)
        {
            tick += step * Math.Ceiling((start - tick) / step);
        }
        while (tick < start)
        {
            tick += showsDates ? TimeSpan.FromDays(1) : step;
        }

        var ticks = new List<AxisTickView>();
        for (; tick <= end; tick += step)
        {
            var label = showsDates ? SouthAfricanTime.FormatDay(tick) : SouthAfricanTime.FormatTimeOfDay(tick);
            ticks.Add(new AxisTickView(tick.ToUnixTimeMilliseconds(), label));
        }
        return ticks;
    }

    /// <summary>The smallest of 1, 2 or 5 times a power of ten that is at least <paramref name="units"/>.</summary>
    private static Int128 NiceStepAtLeast(Int128 units)
    {
        for (var power = Int128.One; ; power *= 10)
        {
            foreach (var multiple in (int[])[1, 2, 5])
            {
                if (power * multiple >= units)
                {
                    return power * multiple;
                }
            }
        }
    }

    /// <summary>
    /// The finest step the Price format shows apart near <paramref name="high"/>: a cent from R1 up, and the fourth
    /// significant figure below it.
    /// </summary>
    private static Int128 SmallestReadableStep(Int128 high)
    {
        if (high >= Price.UnitsPerRand)
        {
            return UnitsPerCent;
        }
        var dropped = high.ToString(CultureInfo.InvariantCulture).Length - SignificantFigures;
        return dropped > 0 ? IntegerDivision.PowerOfTen(dropped) : Int128.One;
    }
}
