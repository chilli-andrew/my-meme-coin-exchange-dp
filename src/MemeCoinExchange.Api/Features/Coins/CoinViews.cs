namespace MemeCoinExchange.Features.Coins;

/// <summary>What the Create Coin form shows before anything is typed: the Rand the current User has.</summary>
internal sealed record NewCoinFormView(string Rand);

/// <summary>The starting Price the Create Coin form previews, or null until the amounts typed so far give one.</summary>
internal sealed record StartingPriceView(string? Price);

/// <summary>A Coin as the User typed it into the Create Coin form.</summary>
internal sealed record CreateCoinRequest(
    string Name,
    string Ticker,
    string Emoji,
    string TotalSupply,
    string StartingLiquidity)
{
    public NewCoin ToNewCoin() => new(Name, Ticker, Emoji, TotalSupply, StartingLiquidity);
}

/// <summary>The Coin just created, for the form to go to its page.</summary>
internal sealed record CreatedCoinView(string Ticker);

/// <summary>The Coin page: its header, and its Price now.</summary>
internal sealed record CoinPageView(CoinHeaderView Coin, string Creator, string Price)
{
    public static CoinPageView From(CoinDetail detail) =>
        new(CoinHeaderView.From(detail.Coin), detail.Creator, detail.Reserve.Price.ToString());
}

/// <summary>Who a Coin is, as the top of its page shows it.</summary>
internal sealed record CoinHeaderView(string Emoji, string Name, string Ticker)
{
    public static CoinHeaderView From(Coin coin) => new(coin.Emoji, coin.Name, coin.Ticker);
}
