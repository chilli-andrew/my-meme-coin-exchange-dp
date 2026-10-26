namespace MemeCoinExchange.Seed;

/// <summary>A Coin's <see cref="Lean"/> at <paramref name="progress"/>, its share (0 to 1) of the way through its life.</summary>
internal delegate Lean Mood(double progress);

/// <summary>How a Coin leans at one point in its life.</summary>
/// <param name="BuyChance">The chance in 100 that the next background Order is a Buy.</param>
/// <param name="Buy">A Buy's size, in tenths of a percent of the Reserve's Rand.</param>
/// <param name="Sell">A Sell's size, in tenths of a percent of the Reserve's Coins.</param>
internal sealed record Lean(int BuyChance, PerMilleRange Buy, PerMilleRange Sell)
{
    public Lean(int buyChance, (int Min, int Max) buy, (int Min, int Max) sell)
        : this(buyChance, new PerMilleRange(buy.Min, buy.Max), new PerMilleRange(sell.Min, sell.Max))
    {
    }
}

/// <summary>Tenths of a percent, from <paramref name="Min"/> to <paramref name="Max"/>, both included.</summary>
internal readonly record struct PerMilleRange(int Min, int Max);

/// <summary>The shapes a Coin's Price history can take.</summary>
internal static class Moods
{
    public static readonly Mood SteadyClimb = _ => new(62, (20, 70), (15, 55));
    public static readonly Mood BlueChip = _ => new(52, (10, 30), (10, 30));
    public static readonly Mood SlowRise = _ => new(55, (15, 50), (14, 46));
    public static readonly Mood DriftDown = _ => new(34, (12, 40), (20, 70));
    public static readonly Mood Noisy = _ => new(50, (25, 110), (25, 110));
    public static readonly Mood Loud = _ => new(50, (30, 130), (30, 130));
    public static readonly Mood BusyAndSmall = _ => new(52, (5, 25), (5, 25));
    public static readonly Mood Rises = _ => new(64, (20, 60), (15, 50));
    public static readonly Mood Steady = _ => new(53, (15, 40), (15, 40));
    public static readonly Mood SubCent = _ => new(53, (20, 80), (20, 80));
    public static readonly Mood QuietAndNew = _ => new(52, (10, 40), (10, 40));

    /// <summary>Climbs while @dave still holds, then sells off after he crashes it.</summary>
    public static readonly Mood Crashes = progress => progress < 0.65
        ? new(60, (20, 60), (15, 50))
        : new(18, (10, 30), (25, 80));

    public static readonly Mood UpThenDown = progress => progress < 0.55
        ? new(70, (20, 70), (15, 50))
        : new(24, (12, 40), (20, 65));

    /// <summary>Buyers pile in, and then @dave's dump and the delist end its life.</summary>
    public static readonly Mood RugPull = progress => progress < 0.45
        ? new(72, (20, 60), (15, 45))
        : new(32, (10, 30), (25, 80));

    /// <summary>
    /// Bursts of buying in the last quarter of every seventh day of the Coin's own life. Counting off the Coin
    /// rather than the calendar keeps the spikes on the same Orders whatever day the seed runs.
    /// </summary>
    public static readonly Mood WeekendSpikes = progress =>
    {
        const double cycles = Story.JolLifeHours / (7.0 * 24);
        return progress * cycles % 1 > 0.75
            ? new(88, (40, 140), (15, 50))
            : new(46, (15, 45), (25, 80));
    };
}
