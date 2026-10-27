namespace MemeCoinExchange.Features.Portfolio;

/// <summary>The Portfolio page: the User's Rand, each Coin Holding, and the total value, all ready to show.</summary>
internal sealed record PortfolioView(string Rand, PortfolioHoldingView[] Holdings, string Total)
{
    public static PortfolioView From(ValuedPortfolio portfolio) => new(
        portfolio.Rand.ToString(),
        [.. portfolio.Holdings.Select(h => PortfolioHoldingView.From(h, portfolio))],
        portfolio.Total.ToString());
}

/// <summary>One Coin Holding: how many Coins, what they're worth, and their share of the total.</summary>
internal sealed record PortfolioHoldingView(
    string Emoji,
    string Name,
    string Ticker,
    string Amount,
    string Value,
    string Share)
{
    public static PortfolioHoldingView From(ValuedHolding holding, ValuedPortfolio portfolio) => new(
        holding.Coin.Emoji,
        holding.Coin.Name,
        holding.Coin.Ticker,
        holding.Amount.ToString(),
        holding.Value.ToString(),
        portfolio.ShareOf(holding).ToString());
}
