using System.Data.Common;
using MemeCoinExchange.Core.Database;
using Microsoft.EntityFrameworkCore;

namespace MemeCoinExchange.Tests.Seed;

/// <summary>This writes, so it seeds databases of its own rather than sharing <see cref="SeededExchange"/>.</summary>
public sealed class SeedDeterminismTests
{
    private static readonly string[] Tables = ["users", "coins", "reserves", "holdings", "orders"];
    private static readonly string[] TimeColumns = ["created_at", "delisted_at"];

    [Fact]
    public async Task Two_runs_give_the_same_data_with_only_the_timestamps_moved()
    {
        await using var first = await TestExchange.StartAsync();
        await using var second = await TestExchange.StartAsync();
        var later = TestExchange.Now.AddHours(37);

        await SeededExchange.SeedAsync(first, TestExchange.Now);
        await SeededExchange.SeedAsync(second, later);

        // Times are compared as ages, so the same story told at two moments has to line up exactly. A seed that
        // ignored "now" would write the same absolute times twice, and the ages would differ.
        Assert.Equal(await SnapshotAsync(first, TestExchange.Now), await SnapshotAsync(second, later));
    }

    /// <summary>Every row of every table, with each timestamp turned into its age in milliseconds before <paramref name="now"/>.</summary>
    private static Task<List<string>> SnapshotAsync(TestExchange exchange, DateTimeOffset now) =>
        exchange.WithServiceAsync<ExchangeDbContext, List<string>>(async db =>
        {
            var cancellationToken = TestContext.Current.CancellationToken;
            var connection = db.Database.GetDbConnection();
            await connection.OpenAsync(cancellationToken);
            var rows = new List<string>();
            foreach (var table in Tables)
            {
                await using var command = connection.CreateCommand();
                command.CommandText = $"SELECT * FROM {table} ORDER BY rowid";
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                while (await reader.ReadAsync(cancellationToken))
                {
                    rows.Add($"{table}: {string.Join(", ", Columns(reader, now))}");
                }
            }
            return rows;
        });

    private static IEnumerable<string> Columns(DbDataReader reader, DateTimeOffset now)
    {
        for (var column = 0; column < reader.FieldCount; column++)
        {
            var name = reader.GetName(column);
            var value = reader.IsDBNull(column)
                ? "null"
                : TimeColumns.Contains(name)
                    ? $"{now.ToUnixTimeMilliseconds() - reader.GetInt64(column)}ms ago"
                    : Convert.ToString(reader.GetValue(column), System.Globalization.CultureInfo.InvariantCulture);
            yield return $"{name}={value}";
        }
    }
}
