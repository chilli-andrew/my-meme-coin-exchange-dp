namespace MemeCoinExchange.Features.Portfolio;

/// <summary>
/// How much of one Asset a User holds: Rand when <see cref="CoinId"/> is null, otherwise that Coin. There is one
/// Holding per User per Asset. The database can't enforce that (SQLite treats null coin ids as distinct), so the
/// code that writes Holdings does.
/// </summary>
internal sealed class Holding
{
    internal Holding(int userId, int? coinId, long amount)
    {
        UserId = userId;
        CoinId = coinId;
        Amount = amount;
    }

    /// <summary>
    /// A surrogate key the TypeScript schema doesn't have. Its <c>holdings</c> table has no primary key, but EF
    /// can only track and update rows that have one, and (user_id, coin_id) can't be the key because coin_id is
    /// nullable. An integer id is the plainest key EF supports, and nothing outside this table refers to it.
    /// </summary>
    public int Id { get; private set; }

    public int UserId { get; private set; }

    /// <summary>The Coin held, or null for Rand.</summary>
    public int? CoinId { get; private set; }

    /// <summary>Cents for Rand, millionths of a Coin for a Coin.</summary>
    public long Amount { get; private set; }
}
