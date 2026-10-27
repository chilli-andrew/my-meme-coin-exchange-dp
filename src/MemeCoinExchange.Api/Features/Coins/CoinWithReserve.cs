namespace MemeCoinExchange.Features.Coins;

/// <summary>A Coin as <see cref="CoinService.FindAsync"/> reads it: with its Creator's handle and its Reserve.</summary>
public sealed record CoinWithReserve(Coin Coin, string Creator, Reserve Reserve);
