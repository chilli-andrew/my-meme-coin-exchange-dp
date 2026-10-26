using MemeCoinExchange.Core.Money;

namespace MemeCoinExchange.Tests.Core.Money;

/// <summary>
/// The TypeScript app's <c>money.test.ts</c>, case for case, so both apps show and read amounts identically. Two
/// cases record behaviour that looks wrong and is deliberately kept: <see cref="Price.Of"/> on a Reserve with no
/// Coins throws, and a Price below about 10^-14 Rand prints every digit.
/// </summary>
public sealed class MoneyTests
{
    [Theory]
    [InlineData(0, "R0.00")]
    [InlineData(1, "R0.01")]
    [InlineData(99, "R0.99")]
    [InlineData(123_456, "R1,234.56")]
    [InlineData(100_000_000, "R1,000,000.00")]
    [InlineData(-123_456, "-R1,234.56")]
    public void Rand_shows_as_rand_and_cents(long cents, string shown) =>
        Assert.Equal(shown, Rand.FromCents(cents).ToString());

    [Theory]
    [InlineData(0, "0")]
    [InlineData(1, "0.000001")]
    [InlineData(1_000_000, "1")]
    [InlineData(1_234_500_000, "1,234.5")]
    [InlineData(38_095_238, "38.095238")]
    [InlineData(1_000_000_000_000, "1,000,000")]
    [InlineData(-1_500_000, "-1.5")]
    public void Coins_show_without_trailing_zeros(long millionths, string shown) =>
        Assert.Equal(shown, CoinAmount.FromMillionths(millionths).ToString());

    public static TheoryData<long, long, Int128> PricesOfReserves => new()
    {
        { 100, 1_000_000, 1_000_000_000_000_000_000 },
        { 0, 1_000_000, 0 },
        { 10_000, 200_000_000, 500_000_000_000_000_000 },
        { 128, 200_000_000, 6_400_000_000_000_000 },
        { 100, 250_000_000_000, 4_000_000_000_000 },
    };

    [Theory]
    [MemberData(nameof(PricesOfReserves))]
    public void A_reserve_sets_the_price_of_one_coin(long cents, long millionths, Int128 units) =>
        Assert.Equal(Price.FromUnits(units), Price.Of(Rand.FromCents(cents), CoinAmount.FromMillionths(millionths)));

    [Fact]
    public void A_reserve_holding_no_coins_has_no_price()
    {
        var error = Assert.Throws<InvalidOperationException>(() => Price.Of(Rand.FromCents(100), CoinAmount.Zero));
        Assert.Equal("A Reserve holding no Coins has no Price", error.Message);
    }

    public static TheoryData<Int128, string> ShownPrices => new()
    {
        { 0, "R0.00" },
        { 1_000_000_000_000_000_000, "R1.00" },
        { 2_500_000_000_000_000_000, "R2.50" },
        { 125 * (Int128)1_000_000_000_000_000_000, "R125.00" },
        { 999_999_999_999_999_999, "R1.00" },
        { 22_222_222_222_222_222, "R0.02222" },
        { 333_333_333_333_333, "R0.0003333" },
        { 4_000_000_000_000, "R0.000004" },
        { 9_999, "R0.000000000000009999" },
        { 1, "R0.000000000000000001" },
    };

    [Theory]
    [MemberData(nameof(ShownPrices))]
    public void A_price_shows_to_the_cent_from_R1_and_to_4_significant_figures_below(Int128 units, string shown) =>
        Assert.Equal(shown, Price.FromUnits(units).ToString());

    [Theory]
    [InlineData(0, "0.00")]
    [InlineData(5, "0.05")]
    [InlineData(123_456, "1234.56")]
    [InlineData(100_000_000, "1000000.00")]
    [InlineData(-50, "-0.50")]
    public void Rand_goes_into_a_form_as_a_plain_decimal(long cents, string input) =>
        Assert.Equal(input, Rand.FromCents(cents).ToInput());

    [Theory]
    [InlineData(0, "0")]
    [InlineData(1, "0.000001")]
    [InlineData(1_000_000, "1")]
    [InlineData(1_500_000, "1.5")]
    [InlineData(1_234_500_000, "1234.5")]
    [InlineData(-1_500_000, "-1.5")]
    public void Coins_go_into_a_form_as_a_plain_decimal(long millionths, string input) =>
        Assert.Equal(input, CoinAmount.FromMillionths(millionths).ToInput());

    [Theory]
    [InlineData("12", 1_200)]
    [InlineData("1234.5", 123_450)]
    [InlineData("1234.56", 123_456)]
    [InlineData(".5", 50)]
    [InlineData("1.", 100)]
    [InlineData("  12  ", 1_200)]
    [InlineData("-1.5", -150)]
    public void Typed_rand_parses_to_cents(string input, long cents)
    {
        Assert.True(Rand.TryParse(input, out var rand, out var error), error);
        Assert.Equal(Rand.FromCents(cents), rand);
    }

    [Theory]
    [InlineData("92233720368547758.08")]
    [InlineData("100000000000000000000000")]
    public void Typed_rand_too_large_to_hold_parses_as_the_most_rand_can_be(string input)
    {
        Assert.True(Rand.TryParse(input, out var rand, out var error), error);
        Assert.Equal(Rand.MaxValue, rand);
    }

    [Fact]
    public void Typed_rand_too_negative_to_hold_parses_below_zero()
    {
        Assert.True(Rand.TryParse("-100000000000000000000000", out var rand, out var error), error);
        Assert.True(rand < Rand.Zero);
    }

    [Theory]
    [InlineData("", "Enter a number")]
    [InlineData("abc", "Enter a number")]
    [InlineData("-", "Enter a number")]
    [InlineData("1,234", "Enter a number")]
    [InlineData("1.234", "Use no more than 2 decimal places")]
    public void Typed_rand_that_is_not_an_amount_is_rejected(string input, string message)
    {
        Assert.False(Rand.TryParse(input, out _, out var error));
        Assert.Equal(message, error);
    }

    [Theory]
    [InlineData("12", 12_000_000)]
    [InlineData("12.5", 12_500_000)]
    [InlineData("0.000001", 1)]
    [InlineData(".5", 500_000)]
    [InlineData("  7  ", 7_000_000)]
    [InlineData("-1.5", -1_500_000)]
    public void Typed_coins_parse_to_millionths(string input, long millionths)
    {
        Assert.True(CoinAmount.TryParse(input, out var coins, out var error), error);
        Assert.Equal(CoinAmount.FromMillionths(millionths), coins);
    }

    [Theory]
    [InlineData("9223372036854.775808")]
    [InlineData("10000000000000")]
    public void Typed_coins_too_many_to_hold_parse_as_the_most_coins_can_be(string input)
    {
        Assert.True(CoinAmount.TryParse(input, out var coins, out var error), error);
        Assert.Equal(CoinAmount.MaxValue, coins);
    }

    [Theory]
    [InlineData("", "Enter a number")]
    [InlineData("abc", "Enter a number")]
    [InlineData("1e6", "Enter a number")]
    [InlineData("1.1234567", "Use no more than 6 decimal places")]
    public void Typed_coins_that_are_not_an_amount_are_rejected(string input, string message)
    {
        Assert.False(CoinAmount.TryParse(input, out _, out var error));
        Assert.Equal(message, error);
    }

    [Theory]
    [InlineData(1, 2, 5_000)]
    [InlineData(2, 2, 10_000)]
    [InlineData(0, 2, 0)]
    [InlineData(-1, 2, -5_000)]
    [InlineData(3, 1, 30_000)]
    [InlineData(5, 30_000, 2)]
    [InlineData(-5, 30_000, -2)]
    [InlineData(0, 0, 0)]
    [InlineData(5, 0, 0)]
    public void A_part_is_a_percent_of_its_whole_rounding_halves_away_from_zero(long part, long whole, long hundredths) =>
        Assert.Equal(Percent.FromHundredths(hundredths), Percent.Of(Rand.FromCents(part), Rand.FromCents(whole)));

    [Theory]
    [InlineData(1_000_000, 200_000, 1_000_000_000, 200)] // 1 of 1,000 Coins worth R2,000: R2.00
    [InlineData(38_095_238, 210_000, 761_904_762, 10_499)] // R104.9999..., rounded down to R104.99
    [InlineData(1, 1, 3, 0)] // a third of a cent rounds down to nothing
    [InlineData(2, 1, 3, 0)] // so does two thirds
    [InlineData(800_000_000_000_000, 9_000_000_000_000, 800_000_000_000_000, 9_000_000_000_000)] // past a long's product
    public void Rand_scaled_by_a_share_of_coins_rounds_down_to_the_cent(
        long partMillionths, long cents, long wholeMillionths, long scaledCents) =>
        Assert.Equal(
            Rand.FromCents(scaledCents),
            Rand.FromCents(cents).ScaledBy(CoinAmount.FromMillionths(partMillionths), CoinAmount.FromMillionths(wholeMillionths)));

    [Theory]
    [InlineData(1_000_000_000, 8_000, 800_000_000)]
    [InlineData(1, 8_000, 0)] // 0.8 of a millionth rounds down to nothing
    [InlineData(7, 8_000, 5)] // 5.6 millionths rounds down to 5
    [InlineData(1_000_000_000_000_000, 8_000, 800_000_000_000_000)] // a billion Coins, past a long's product
    public void A_portion_of_coins_rounds_down_to_the_millionth(long millionths, long hundredths, long portion) =>
        Assert.Equal(
            CoinAmount.FromMillionths(portion),
            CoinAmount.FromMillionths(millionths).Portion(Percent.FromHundredths(hundredths)));

    [Theory]
    [InlineData(588, "5.88%")]
    [InlineData(0, "0.00%")]
    [InlineData(10_000, "100.00%")]
    [InlineData(5, "0.05%")]
    [InlineData(-588, "-5.88%")]
    public void A_percent_shows_to_2_decimal_places(long hundredths, string shown) =>
        Assert.Equal(shown, Percent.FromHundredths(hundredths).ToString());

    [Theory]
    [InlineData(5_000, "+50.00%")]
    [InlineData(-5_000, "-50.00%")]
    [InlineData(0, "0.00%")]
    [InlineData(20_000, "+200.00%")]
    [InlineData(2, "+0.02%")]
    public void A_movement_shows_its_sign_unless_there_is_none(long hundredths, string shown) =>
        Assert.Equal(shown, Percent.FromHundredths(hundredths).ToSignedString());
}
