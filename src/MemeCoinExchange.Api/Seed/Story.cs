using MemeCoinExchange.Core.Money;

namespace MemeCoinExchange.Seed;

/// <summary>Who the seeded exchange's story is about.</summary>
internal static class Story
{
    /// <summary>The Rand every User starts with.</summary>
    public static readonly Rand StartingRand = Rand.FromCents(10_000 * Rand.CentsPerRand);

    /// <summary>The six Users, in the order the user switcher lists them.</summary>
    public static readonly IReadOnlyList<StoryUser> Users =
    [
        new("alice", IsAdmin: true),
        new("bob"),
        new("chloe"),
        new("dave"),
        new("emma"),
        new("finn"),
    ];
}

internal sealed record StoryUser(string Handle, bool IsAdmin = false);
