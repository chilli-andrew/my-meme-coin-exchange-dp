using MemeCoinExchange.Core.Money;
using MemeCoinExchange.Features.Orders;

namespace MemeCoinExchange.Seed;

/// <summary>
/// The exchange's story as plain data: who is in it, the Coins they create, and the Orders and delist it tells by
/// name. Nothing here touches the database. <see cref="StoryPlan"/> turns it into events and
/// <see cref="ExchangeSeeder"/> replays them through the app's own services, so the seeded numbers are exactly the
/// ones the app would have produced.
/// </summary>
/// <remarks>
/// Times are hours before "now", so the whole story slides with whenever the seed runs and never goes stale.
/// </remarks>
internal static class Story
{
    /// <summary>The fixed seed of the story's <see cref="Random"/>, so two runs make the same choices.</summary>
    // Differs from TS's 20_260_314: under .NET's Random that stream broke "@bob places the most".
    public const int RandomSeed = 20_260_315;

    /// <summary>How long JOL has been listed, which its weekend spikes are counted off.</summary>
    public const int JolLifeHours = 432;

    /// <summary>The Rand every User starts with.</summary>
    public static readonly Rand StartingRand = WholeRand(10_000);

    /// <summary>Nobody except @finn, who never trades, is taken below this much Rand.</summary>
    public static readonly Rand RandFloor = WholeRand(1_000);

    /// <summary>
    /// The six Users, in the order the user switcher lists them. @bob is the heavy one, @chloe and @dave are
    /// Creators who also trade, @alice places a few, @emma is casual, and @finn never trades at all.
    /// </summary>
    public static readonly IReadOnlyList<StoryUser> Users =
    [
        new("alice", Weight: 33, IsAdmin: true),
        new("bob", Weight: 46),
        new("chloe", Weight: 30),
        new("dave", Weight: 40),
        new("emma", Weight: 33),
        new("finn", Weight: 0),
    ];

    /// <summary>
    /// The 18 Coins, oldest first. A Coin's starting Price is its Starting liquidity ÷ 80% of its supply, which puts
    /// every Coin in R0.01–R5 except WOOF, the sub-cent one.
    /// </summary>
    public static readonly IReadOnlyList<StoryCoin> Coins =
    [
        new("Braai Coin", "BRAAI", "🔥", "chloe", Supply: 1_000, StartingLiquidity: 2_000,
            CreatedHoursAgo: 720, BackgroundOrders: 34, Moods.SteadyClimb),
        new("Load Shedding", "LOADS", "🕯️", "dave", Supply: 5_000, StartingLiquidity: 500,
            CreatedHoursAgo: 684, BackgroundOrders: 32, Moods.Crashes,
            // @dave's whole Holding has to still be there for him to crash it.
            KeepOut: ["dave"]),
        new("Rhino Rand", "RHINO", "🦏", "chloe", Supply: 500, StartingLiquidity: 1_500,
            CreatedHoursAgo: 648, BackgroundOrders: 20, Moods.BlueChip),
        new("Vuvuzela", "VUVU", "📯", "bob", Supply: 20_000, StartingLiquidity: 300,
            CreatedHoursAgo: 612, BackgroundOrders: 40, Moods.Loud),
        new("Taxi Hoot", "TAXI", "🚐", "dave", Supply: 10_000, StartingLiquidity: 800,
            CreatedHoursAgo: 576, BackgroundOrders: 50, Moods.BusyAndSmall),
        new("Rug Pull", "RUGPUL", "🧶", "dave", Supply: 3_000, StartingLiquidity: 300,
            CreatedHoursAgo: 540, BackgroundOrders: 30, Moods.RugPull,
            // @dave keeps his Holding for the dump, and @emma keeps her bag.
            KeepOut: ["dave", "emma"]),
        new("Biltong", "BILTNG", "🥩", "chloe", Supply: 1_000, StartingLiquidity: 1_000,
            CreatedHoursAgo: 504, BackgroundOrders: 24, Moods.SlowRise),
        new("Woof", "WOOF", "🐕", "bob", Supply: 250_000, StartingLiquidity: 100,
            CreatedHoursAgo: 468, BackgroundOrders: 24, Moods.SubCent),
        new("Jol", "JOL", "🎉", "emma", Supply: 4_000, StartingLiquidity: 400,
            CreatedHoursAgo: JolLifeHours, BackgroundOrders: 24, Moods.WeekendSpikes),
        new("Protea", "PROTEA", "🌸", "chloe", Supply: 400, StartingLiquidity: 1_200,
            CreatedHoursAgo: 396, BackgroundOrders: 20, Moods.DriftDown),
        new("Robot", "ROBOT", "🚦", "dave", Supply: 2_500, StartingLiquidity: 600,
            CreatedHoursAgo: 360, BackgroundOrders: 26, Moods.UpThenDown),
        new("Meow", "MEOW", "🐈", "alice", Supply: 1_000, StartingLiquidity: 500,
            CreatedHoursAgo: 312, BackgroundOrders: 22, Moods.Noisy),
        new("Froggy", "FROG", "🐸", "chloe", Supply: 7_000, StartingLiquidity: 700,
            CreatedHoursAgo: 264, BackgroundOrders: 26, Moods.Noisy),
        new("Diamond Hands", "HODL", "💎", "bob", Supply: 400, StartingLiquidity: 1_000,
            CreatedHoursAgo: 216, BackgroundOrders: 19, Moods.Rises),
        new("Lekker", "LEKKER", "😎", "alice", Supply: 2_000, StartingLiquidity: 1_000,
            CreatedHoursAgo: 168, BackgroundOrders: 17, Moods.Steady),
        new("Banana", "BANANA", "🍌", "chloe", Supply: 2_000, StartingLiquidity: 400,
            CreatedHoursAgo: 108, BackgroundOrders: 15, Moods.Noisy),
        new("To The Moon", "MOON", "🚀", "dave", Supply: 2_000, StartingLiquidity: 200,
            CreatedHoursAgo: 48, BackgroundOrders: 8, Moods.QuietAndNew,
            // @bob's whale pump is his only MOON Order: a background Sell straight after it would give most of the
            // pump straight back.
            KeepOut: ["bob"]),
        new("Eish", "EISH", "😬", "emma", Supply: 1_000, StartingLiquidity: 100,
            CreatedHoursAgo: 1, BackgroundOrders: 0, Moods.QuietAndNew),
    ];

    /// <summary>The Orders the story tells by name, rather than leaving to the <see cref="Random"/>.</summary>
    public static readonly IReadOnlyList<ScriptedOrder> ScriptedOrders =
    [
        // @emma's bag, bought early so it's still hers when RUGPUL is delisted.
        new("RUGPUL", "emma", OrderSide.Buy, new ExactRand(WholeRand(150)), HoursAgo: 500),
        // The crash: @dave sells his whole LOADS Holding.
        new("LOADS", "dave", OrderSide.Sell, new ShareOfHolding(PerMille: 1_000), HoursAgo: 240),
        // The rug: @dave dumps RUGPUL just before @alice delists it.
        new("RUGPUL", "dave", OrderSide.Sell, new ShareOfHolding(PerMille: 1_000), HoursAgo: 132),
        // The whale pump.
        new("MOON", "bob", OrderSide.Buy, new ExactRand(WholeRand(3_000)), HoursAgo: 12),
    ];

    /// <summary>The Coins an Admin delists, and when.</summary>
    public static readonly IReadOnlyList<ScriptedDelisting> ScriptedDelistings = [new("RUGPUL", HoursAgo: 120)];

    private static Rand WholeRand(long rand) => Rand.FromCents(rand * Rand.CentsPerRand);
}

/// <summary>
/// A User in the story. <c>Weight</c> is how often the story's <see cref="Random"/> picks them for a background
/// Order, relative to the others.
/// </summary>
internal sealed record StoryUser(string Handle, int Weight, bool IsAdmin = false);

/// <summary>
/// A Coin in the story. <c>Creator</c> is a handle, <c>Supply</c> is whole Coins and <c>StartingLiquidity</c> whole
/// Rand. <c>BackgroundOrders</c> is how many Orders the story's <see cref="Random"/> fills in on it, and
/// <c>KeepOut</c> the Users it never picks for them, so that a background Order doesn't quietly undo a scripted one.
/// </summary>
internal sealed record StoryCoin(
    string Name,
    string Ticker,
    string Emoji,
    string Creator,
    long Supply,
    long StartingLiquidity,
    int CreatedHoursAgo,
    int BackgroundOrders,
    Mood Mood,
    IReadOnlyList<string>? KeepOut = null)
{
    public bool KeepsOut(string handle) => KeepOut?.Contains(handle) ?? false;
}

internal sealed record ScriptedOrder(string Ticker, string Handle, OrderSide Side, OrderSize Size, int HoursAgo);

internal sealed record ScriptedDelisting(string Ticker, int HoursAgo);
