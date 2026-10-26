using System.Net;
using System.Net.Http.Json;
using MemeCoinExchange.Core.Database;
using MemeCoinExchange.Features.Portfolio;
using Microsoft.EntityFrameworkCore;

namespace MemeCoinExchange.Tests.Features.Admin;

/// <summary>What the Admin tests read back: problems, and every Holding row.</summary>
internal static class AdminTesting
{
    public sealed record Problem(int Status, string? Title, Dictionary<string, string[]>? Errors);

    public static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public static async Task<Problem> ReadProblemAsync(HttpResponseMessage response, HttpStatusCode status)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        return (await response.Content.ReadFromJsonAsync<Problem>(Cancellation))!;
    }

    /// <summary>Every Holding as <c>user coin amount</c> (coin blank for Rand), to show a refused edit wrote nothing.</summary>
    public static Task<string[]> HoldingsAsync(TestExchange exchange) =>
        exchange.WithServiceAsync<ExchangeDbContext, string[]>(async db =>
        {
            var holdings = await db.Set<Holding>().AsNoTracking().OrderBy(h => h.Id).ToListAsync(Cancellation);
            return [.. holdings.Select(h => $"{h.UserId} {h.CoinId} {(h.IsRand ? h.Rand.ToString() : h.Coins.ToString())}")];
        });
}
