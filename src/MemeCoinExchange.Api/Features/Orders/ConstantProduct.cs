using MemeCoinExchange.Core.Money;
using MemeCoinExchange.Core.Results;
using MemeCoinExchange.Features.Coins;

namespace MemeCoinExchange.Features.Orders;

/// <summary>
/// The constant-product maths behind an Order, and every rejection of an amount a User can fix. Pure, so the Quote
/// and the Order share one wording and one result.
/// </summary>
public static class ConstantProduct
{
    /// <summary>The request field an amount's rejection is shown under.</summary>
    public const string AmountField = "amount";

    /// <summary>
    /// What an Order of <paramref name="amount"/>, as the User typed it (Rand for a Buy, Coins for a Sell), would do
    /// to <paramref name="reserve"/> as it stands, or why it is rejected. <paramref name="rand"/> and
    /// <paramref name="coins"/> are the User's two Holdings the Order moves; <paramref name="ticker"/> only names the
    /// Coin in "You only have 200 BRAAI".
    /// </summary>
    /// <remarks>
    /// Each side pays out <c>reserveOut × in / (reserveIn + in)</c>, rounded down: against the User, so Rand × Coins
    /// in the Reserve never decreases.
    /// </remarks>
    public static Result<Fill> FillOrder(
        OrderSide side,
        string amount,
        ReserveAmounts reserve,
        Rand rand,
        CoinAmount coins,
        string ticker) =>
        side == OrderSide.Buy ? FillBuy(amount, reserve, rand) : FillSell(amount, reserve, coins, ticker);

    private static Result<Fill> FillBuy(string amount, ReserveAmounts reserve, Rand holding)
    {
        if (!Rand.TryParse(amount, out var randIn, out var error))
        {
            return Malformed(error);
        }
        if (randIn <= Rand.Zero)
        {
            return Broken("Enter an amount above R0.00");
        }
        if (randIn > holding)
        {
            return Broken($"You only have {holding}");
        }

        var coinsOut = CoinAmount.FromMillionths(PayOut(reserve.Coins.Millionths, randIn.Cents, reserve.Rand.Cents));
        if (coinsOut == CoinAmount.Zero)
        {
            return Broken("Too small to get any Coins");
        }
        return new Fill(randIn, coinsOut, new ReserveAmounts(reserve.Rand + randIn, reserve.Coins - coinsOut));
    }

    private static Result<Fill> FillSell(string amount, ReserveAmounts reserve, CoinAmount holding, string ticker)
    {
        if (!CoinAmount.TryParse(amount, out var coinsIn, out var error))
        {
            return Malformed(error);
        }
        if (coinsIn <= CoinAmount.Zero)
        {
            return Broken("Enter an amount above 0 Coins");
        }
        if (coinsIn > holding)
        {
            return Broken($"You only have {holding} {ticker}");
        }

        var randOut = Rand.FromCents(PayOut(reserve.Rand.Cents, coinsIn.Millionths, reserve.Coins.Millionths));
        if (randOut == Rand.Zero)
        {
            return Broken("Too small to get any Rand");
        }
        return new Fill(randOut, coinsIn, new ReserveAmounts(reserve.Rand - randOut, reserve.Coins + coinsIn));
    }

    /// <summary>
    /// What the Reserve pays out of <paramref name="reserveOut"/> for <paramref name="paidIn"/> added to
    /// <paramref name="reserveIn"/>, rounded down, so the Reserve never gives away more than it should. The product
    /// can pass a long's range, so it is worked out in an Int128.
    /// </summary>
    private static long PayOut(long reserveOut, long paidIn, long reserveIn) =>
        (long)((Int128)reserveOut * paidIn / ((Int128)reserveIn + paidIn));

    private static Rejection Malformed(string message)
    {
        var errors = new FieldErrors();
        errors.AddMalformed(AmountField, message);
        return new Rejection(errors);
    }

    private static Rejection Broken(string message)
    {
        var errors = new FieldErrors();
        errors.AddBrokenRule(AmountField, message);
        return new Rejection(errors);
    }
}
