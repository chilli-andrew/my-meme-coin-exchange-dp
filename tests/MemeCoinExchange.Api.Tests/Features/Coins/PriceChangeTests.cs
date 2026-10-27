using MemeCoinExchange.Core.Money;
using MemeCoinExchange.Features.Coins;

namespace MemeCoinExchange.Tests.Features.Coins;

public sealed class PriceChangeTests
{
    /// <summary>A Price of <paramref name="rand"/> Rand per Coin.</summary>
    private static Price PriceOf(long rand) => Price.Of(Rand.FromCents(rand * 100), CoinAmount.FromMillionths(1_000_000));

    [Theory]
    [InlineData(2, 3, 5_000)]
    [InlineData(2, 1, -5_000)]
    [InlineData(2, 2, 0)]
    [InlineData(1, 3, 20_000)]
    public void Measures_the_change_against_where_the_price_started(long from, long to, long hundredths) =>
        Assert.Equal(Percent.FromHundredths(hundredths), PriceChange.Between(PriceOf(from), PriceOf(to)));

    [Fact]
    public void Reads_a_coin_that_started_at_no_price_as_not_having_moved() =>
        Assert.Equal(Percent.Zero, PriceChange.Between(Price.Zero, PriceOf(2)));
}
