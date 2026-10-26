using System.Globalization;

namespace MemeCoinExchange.Core.Time;

/// <summary>
/// How the app writes an instant for people: South African time, the only time zone it shows, so every screen
/// and every machine agrees.
/// </summary>
public static class SouthAfricanTime
{
    /// <summary>South Africa keeps UTC+2 all year, with no daylight saving.</summary>
    private static readonly TimeSpan Offset = TimeSpan.FromHours(2);

    // Written out rather than taken from culture data, which differs by platform: en-ZA writes September as "Sept".
    private static readonly string[] Months =
        ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sept", "Oct", "Nov", "Dec"];

    /// <summary>The date and time, e.g. <c>14 Mar 2026, 10:05</c>, as the TypeScript app's <c>formatTime</c>.</summary>
    public static string Format(DateTimeOffset instant)
    {
        var local = instant.ToOffset(Offset);
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{local.Day:00} {Months[local.Month - 1]} {local.Year}, {local.Hour:00}:{local.Minute:00}");
    }

    /// <summary>The time of day alone, e.g. <c>10:05</c>, as a chart's time axis labels a short span.</summary>
    public static string FormatTimeOfDay(DateTimeOffset instant)
    {
        var local = instant.ToOffset(Offset);
        return string.Create(CultureInfo.InvariantCulture, $"{local.Hour:00}:{local.Minute:00}");
    }

    /// <summary>The day and month alone, e.g. <c>05 Mar</c>, as a chart's time axis labels a long span.</summary>
    public static string FormatDay(DateTimeOffset instant)
    {
        var local = instant.ToOffset(Offset);
        return string.Create(CultureInfo.InvariantCulture, $"{local.Day:00} {Months[local.Month - 1]}");
    }

    /// <summary>The midnight in South Africa that begins the day <paramref name="instant"/> falls on.</summary>
    public static DateTimeOffset StartOfDay(DateTimeOffset instant)
    {
        var local = instant.ToOffset(Offset);
        return new DateTimeOffset(local.Date, Offset);
    }
}
