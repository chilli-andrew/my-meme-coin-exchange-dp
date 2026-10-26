using MemeCoinExchange.Core.Money;
using MemeCoinExchange.Core.Results;
using MemeCoinExchange.Features.Coins;
using MemeCoinExchange.Features.Orders;

namespace MemeCoinExchange.Tests.Features.Orders;

/// <summary>The TypeScript app's <c>orders.test.ts</c>, case for case.</summary>
public sealed class ConstantProductTests
{
    /// <summary>R2,000 and 800 Coins: R2.50 a Coin.</summary>
    private static readonly ReserveAmounts Braai = Reserve(200_000, 800_000_000);

    /// <summary>R10bn and 80 Coins: so dear that a cent buys no Coins.</summary>
    private static readonly ReserveAmounts Gold = Reserve(1_000_000_000_000, 80_000_000);

    private static readonly Rand TenThousandRand = Rand.FromCents(1_000_000);

    private static readonly CoinAmount TwoHundredBraai = CoinAmount.FromMillionths(200_000_000);

    private static ReserveAmounts Reserve(long cents, long millionths) =>
        new(Rand.FromCents(cents), CoinAmount.FromMillionths(millionths));

    private static Result<Fill> Buy(string amount, ReserveAmounts? reserve = null) =>
        ConstantProduct.FillOrder(OrderSide.Buy, amount, reserve ?? Braai, TenThousandRand, CoinAmount.Zero, "BRAAI");

    private static Result<Fill> Sell(string amount, CoinAmount? holding = null) =>
        ConstantProduct.FillOrder(OrderSide.Sell, amount, Braai, Rand.Zero, holding ?? TwoHundredBraai, "BRAAI");

    private static Fill Filled(Result<Fill> result)
    {
        var filled = result.TryGetValue(out var fill, out var failure);
        Assert.True(filled, $"Rejected: {string.Join(", ", (failure as Rejection)?.Errors.ToDictionary()["amount"] ?? [])}");
        return fill!;
    }

    private static (int Status, string Message) Rejected(Result<Fill> result)
    {
        Assert.False(result.TryGetValue(out _, out var failure));
        var rejection = Assert.IsType<Rejection>(failure);
        var (field, messages) = Assert.Single(rejection.Errors.ToDictionary());
        Assert.Equal("amount", field);
        return (rejection.Errors.IsMalformed ? 400 : 422, Assert.Single(messages));
    }

    [Theory]
    [InlineData("100", 10_000, 38_095_238, 210_000, 761_904_762)]
    [InlineData("200", 20_000, 72_727_272, 220_000, 727_272_728)]
    public void A_buy_pays_rand_in_and_takes_coins_out_rounded_down(
        string amount, long cents, long millionths, long reserveCents, long reserveMillionths) =>
        Assert.Equal(
            new Fill(Rand.FromCents(cents), CoinAmount.FromMillionths(millionths), Reserve(reserveCents, reserveMillionths)),
            Filled(Buy(amount)));

    [Theory]
    [InlineData("", 400, "Enter a number")]
    [InlineData("lots", 400, "Enter a number")]
    [InlineData("1.005", 400, "Use no more than 2 decimal places")]
    [InlineData("0", 422, "Enter an amount above R0.00")]
    [InlineData("-50", 422, "Enter an amount above R0.00")]
    [InlineData("10000.01", 422, "You only have R10,000.00")]
    [InlineData("100000000000000000000", 422, "You only have R10,000.00")]
    [InlineData("-100000000000000000000", 422, "Enter an amount above R0.00")]
    public void A_buy_rejects_an_amount_the_user_can_fix(string amount, int status, string message) =>
        Assert.Equal((status, message), Rejected(Buy(amount)));

    [Fact]
    public void A_buy_too_small_to_get_any_coins_is_rejected() =>
        Assert.Equal((422, "Too small to get any Coins"), Rejected(Buy("0.01", Gold)));

    [Theory]
    [InlineData("100", 22_222, 100_000_000, 177_778, 900_000_000)]
    [InlineData("1", 249, 1_000_000, 199_751, 801_000_000)]
    public void A_sell_pays_coins_in_and_takes_rand_out_rounded_down(
        string amount, long cents, long millionths, long reserveCents, long reserveMillionths) =>
        Assert.Equal(
            new Fill(Rand.FromCents(cents), CoinAmount.FromMillionths(millionths), Reserve(reserveCents, reserveMillionths)),
            Filled(Sell(amount)));

    [Theory]
    [InlineData("", 400, "Enter a number")]
    [InlineData("lots", 400, "Enter a number")]
    [InlineData("1.0000001", 400, "Use no more than 6 decimal places")]
    [InlineData("0", 422, "Enter an amount above 0 Coins")]
    [InlineData("-50", 422, "Enter an amount above 0 Coins")]
    [InlineData("200.000001", 422, "You only have 200 BRAAI")]
    [InlineData("10000000000000", 422, "You only have 200 BRAAI")]
    [InlineData("-10000000000000", 422, "Enter an amount above 0 Coins")]
    [InlineData("0.000001", 422, "Too small to get any Rand")]
    public void A_sell_rejects_an_amount_the_user_can_fix(string amount, int status, string message) =>
        Assert.Equal((status, message), Rejected(Sell(amount)));

    [Fact]
    public void A_sell_with_no_holding_says_the_user_has_none() =>
        Assert.Equal((422, "You only have 0 BRAAI"), Rejected(Sell("1", CoinAmount.Zero)));

    [Theory]
    [InlineData(OrderSide.Buy, "100")]
    [InlineData(OrderSide.Buy, "0.01")]
    [InlineData(OrderSide.Buy, "9999.99")]
    [InlineData(OrderSide.Sell, "100")]
    [InlineData(OrderSide.Sell, "0.0041")]
    [InlineData(OrderSide.Sell, "199.999999")]
    public void Rand_times_coins_in_the_reserve_never_decreases(OrderSide side, string amount)
    {
        var fill = Filled(ConstantProduct.FillOrder(side, amount, Braai, TenThousandRand, TwoHundredBraai, "BRAAI"));

        Assert.True(
            (Int128)fill.Reserve.Rand.Cents * fill.Reserve.Coins.Millionths
            >= (Int128)Braai.Rand.Cents * Braai.Coins.Millionths);
    }

    [Fact]
    public void An_order_records_the_price_its_reserve_leaves_behind() =>
        Assert.Equal("R2.76", Filled(Buy("100")).RecordedPrice.ToString());

    [Fact]
    public void A_quote_and_the_order_it_becomes_record_the_same_price()
    {
        var quoted = Filled(Sell("100"));
        var placed = new Order(userId: 1, coinId: 1, OrderSide.Sell, quoted, TestExchange.Now);

        Assert.Equal(quoted.RecordedPrice, placed.RecordedPrice);
    }

    [Fact]
    public void A_reserve_holding_no_coins_records_no_price()
    {
        var error = Assert.Throws<InvalidOperationException>(() => Reserve(200_000, 0).Price);

        Assert.Equal("A Reserve holding no Coins has no Price", error.Message);
    }
}
