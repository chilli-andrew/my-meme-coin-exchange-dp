namespace MemeCoinExchange.Features.Coins;

/// <summary>A Coin as its own page shows it: the Coin, its Creator's handle, and its Reserve as it stands now.</summary>
public sealed record CoinDetail(Coin Coin, string Creator, Reserve Reserve);
