using MemeCoinExchange.Core.Money;

namespace MemeCoinExchange.Features.Portfolio;

/// <summary>
/// How much of one Asset a User holds: Rand when <see cref="CoinId"/> is null, otherwise that Coin. There is one
/// Holding per User per Asset. The database can't enforce that (SQLite treats null coin ids as distinct), so
/// <see cref="HoldingService"/>, the only code that writes Holdings, does.
/// </summary>
internal sealed class Holding
{
    private Holding(int userId, int? coinId, long amount)
    {
        UserId = userId;
        CoinId = coinId;
        Amount = amount;
    }

    public static Holding OfRand(int userId, Rand rand) => new(userId, null, rand.Cents);

    public static Holding OfCoin(int userId, int coinId, CoinAmount coins) => new(userId, coinId, coins.Millionths);

    /// <summary>
    /// A surrogate key the TypeScript schema doesn't have. Its <c>holdings</c> table has no primary key, but EF
    /// can only track and update rows that have one, and (user_id, coin_id) can't be the key because coin_id is
    /// nullable. An integer id is the plainest key EF supports, and nothing outside this table refers to it.
    /// </summary>
    public int Id { get; private set; }

    public int UserId { get; private set; }

    /// <summary>The Coin held, or null for Rand.</summary>
    public int? CoinId { get; private set; }

    /// <summary>
    /// Cents for Rand, millionths of a Coin for a Coin: one INTEGER column for both, as in the TypeScript schema.
    /// It stays private so no caller sees a bare integer: read it as <see cref="Rand"/> or <see cref="Coins"/>,
    /// which check which Asset this is.
    /// </summary>
    private long Amount { get; set; }

    public bool IsRand => CoinId is null;

    /// <summary>The Rand held. Only a Rand Holding has one.</summary>
    public Rand Rand => IsRand ? Rand.FromCents(Amount) : throw WrongAsset("Rand", "a Coin");

    /// <summary>The Coins held. Only a Coin Holding has them.</summary>
    public CoinAmount Coins => IsRand ? throw WrongAsset("Coins", "Rand") : CoinAmount.FromMillionths(Amount);

    public void Add(Rand change) => Amount = (Rand + change).Cents;

    public void Add(CoinAmount change) => Amount = (Coins + change).Millionths;

    /// <summary>Replaces the Rand held with <paramref name="rand"/>.</summary>
    public void Set(Rand rand) => Amount = IsRand ? rand.Cents : throw WrongAsset("Rand", "a Coin");

    /// <summary>Replaces the Coins held with <paramref name="coins"/>.</summary>
    public void Set(CoinAmount coins) => Amount = IsRand ? throw WrongAsset("Coins", "Rand") : coins.Millionths;

    private InvalidOperationException WrongAsset(string asked, string held) =>
        new($"Holding {Id} is of {held}, so it holds no {asked}");
}
