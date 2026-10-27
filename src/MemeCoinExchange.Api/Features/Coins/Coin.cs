using System.Diagnostics.CodeAnalysis;
using MemeCoinExchange.Core.Money;

namespace MemeCoinExchange.Features.Coins;

/// <summary>A meme coin a User created, traded against its <see cref="Reserve"/>.</summary>
public sealed class Coin
{
    internal Coin(
        string name,
        string ticker,
        string emoji,
        CoinAmount totalSupply,
        Rand startingLiquidity,
        int creatorId,
        DateTimeOffset createdAt)
    {
        Name = name;
        Ticker = ticker;
        Emoji = emoji;
        TotalSupply = totalSupply;
        StartingLiquidity = startingLiquidity;
        CreatorId = creatorId;
        CreatedAt = createdAt;
    }

    public int Id { get; private set; }

    public string Name { get; private set; }

    /// <summary>Unique across delisted Coins too, so a ticker is never reused.</summary>
    public string Ticker { get; private set; }

    public string Emoji { get; private set; }

    public CoinAmount TotalSupply { get; private set; }

    /// <summary>The Rand the Creator put into the Reserve when creating the Coin.</summary>
    public Rand StartingLiquidity { get; private set; }

    public int CreatorId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>When an Admin delisted the Coin, or null while it is listed.</summary>
    public DateTimeOffset? DelistedAt { get; private set; }

    [MemberNotNullWhen(true, nameof(DelistedAt))]
    public bool IsDelisted => DelistedAt is not null;

    /// <summary>Takes the Coin off the Exchange at <paramref name="at"/>. Delisting it again restamps when.</summary>
    internal void Delist(DateTimeOffset at) => DelistedAt = at;

    /// <summary>Puts the Coin back on the Exchange, by forgetting when it was delisted.</summary>
    internal void Relist() => DelistedAt = null;

    /// <summary>Why a delisted Coin can't be Bought or Sold, as the Quote, the Order and the Order form say it.</summary>
    public string DelistedError => $"{Ticker} is delisted, so it can't be Bought or Sold";
}
