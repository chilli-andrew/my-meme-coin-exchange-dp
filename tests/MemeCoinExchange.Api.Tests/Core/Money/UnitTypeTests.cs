using System.Reflection;
using MemeCoinExchange.Core.Money;

namespace MemeCoinExchange.Tests.Core.Money;

/// <summary>
/// The compiler keeps the units apart: <c>Price.Of(coins, rand)</c>, or passing a long where Rand is expected,
/// doesn't compile. That holds only while no unit converts to another or from a number, which this pins.
/// </summary>
public sealed class UnitTypeTests
{
    public static TheoryData<Type> Units => [typeof(Rand), typeof(CoinAmount), typeof(Price), typeof(Percent)];

    [Theory]
    [MemberData(nameof(Units))]
    public void A_unit_has_no_conversions(Type unit)
    {
        var conversions = unit
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Where(method => method.Name is "op_Implicit" or "op_Explicit")
            .Select(method => method.ToString());

        Assert.Empty(conversions);
    }

    [Theory]
    [MemberData(nameof(Units))]
    public void A_number_becomes_a_unit_only_through_its_factory(Type unit)
    {
        var publicConstructors = unit
            .GetConstructors(BindingFlags.Public | BindingFlags.Instance)
            .Select(constructor => constructor.ToString());

        Assert.Empty(publicConstructors);
    }
}
