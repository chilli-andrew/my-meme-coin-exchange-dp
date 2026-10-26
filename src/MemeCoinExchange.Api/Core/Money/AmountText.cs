using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace MemeCoinExchange.Core.Money;

/// <summary>
/// How the money units are written and read as text. Each unit's <c>ToString</c> and <c>TryParse</c> use these,
/// so every screen writes an amount the same way.
/// </summary>
internal static partial class AmountText
{
    /// <summary>An amount split up for showing: its sign, whole units and fraction.</summary>
    public readonly record struct Parts(string Sign, string Whole, string Fraction)
    {
        /// <summary>Joins the parts, leaving out an empty fraction.</summary>
        public override string ToString() => Fraction.Length == 0 ? $"{Sign}{Whole}" : $"{Sign}{Whole}.{Fraction}";
    }

    public static Parts Split(Int128 value, Int128 perUnit, int decimals)
    {
        var abs = Int128.Abs(value);
        return new Parts(
            value < 0 ? "-" : "",
            Digits(abs / perUnit),
            Digits(abs % perUnit).PadLeft(decimals, '0'));
    }

    public static string Digits(Int128 value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>Puts a comma between every three digits from the right, e.g. <c>1,234,567</c>.</summary>
    public static string GroupThousands(string digits)
    {
        var firstGroup = digits.Length % 3 == 0 ? 3 : digits.Length % 3;
        var grouped = new StringBuilder(digits[..firstGroup]);
        for (var i = firstGroup; i < digits.Length; i += 3)
        {
            grouped.Append(',').Append(digits, i, 3);
        }
        return grouped.ToString();
    }

    public static string WithoutTrailingZeros(string fraction) => fraction.TrimEnd('0');

    /// <summary>
    /// Reads an amount typed by a User, e.g. <c>1234.5</c>, as a whole number of its smallest unit. Negative
    /// amounts and zero parse: each caller rejects them with its own message. An amount with more digits than a
    /// <c>long</c> holds still parses, as <see cref="long.MaxValue"/> (or <see cref="long.MinValue"/> when
    /// negative): far past any amount the exchange allows, so each caller's range rule rejects it with the same
    /// message as any other amount out of range.
    /// </summary>
    public static bool TryParse(string input, int decimals, out long value, out string? error)
    {
        value = 0;
        var match = TypedAmount().Match(input.Trim());
        var whole = match.Groups["whole"].Value;
        var fraction = match.Groups["fraction"].Value;
        if (!match.Success || whole.Length + fraction.Length == 0)
        {
            error = "Enter a number";
            return false;
        }
        if (fraction.Length > decimals)
        {
            error = $"Use no more than {decimals} decimal places";
            return false;
        }
        var negative = match.Groups["sign"].Value == "-";
        if (long.TryParse(whole + fraction.PadRight(decimals, '0'), CultureInfo.InvariantCulture, out var magnitude))
        {
            value = negative ? -magnitude : magnitude;
        }
        else
        {
            value = negative ? long.MinValue : long.MaxValue;
        }
        error = null;
        return true;
    }

    // [0-9], not \d: .NET's \d also matches digits from other scripts.
    [GeneratedRegex(@"^(?<sign>-?)(?<whole>[0-9]*)(?:\.(?<fraction>[0-9]*))?$")]
    private static partial Regex TypedAmount();
}
