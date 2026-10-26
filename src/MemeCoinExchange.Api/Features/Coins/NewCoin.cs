namespace MemeCoinExchange.Features.Coins;

/// <summary>
/// A Coin as a User types it into the Create Coin form, amounts still text. The seed and the tests create Coins
/// this way too, so every Coin passed the same rules a User's would.
/// </summary>
public sealed record NewCoin(string Name, string Ticker, string Emoji, string TotalSupply, string StartingLiquidity);
