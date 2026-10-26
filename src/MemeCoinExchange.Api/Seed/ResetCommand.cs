using MemeCoinExchange.Core.Database;
using Microsoft.EntityFrameworkCore;

namespace MemeCoinExchange.Seed;

/// <summary>
/// <c>dotnet run -- db-reset</c>: deletes the database, applies every migration and seeds it,
/// using the same services as the running app.
/// </summary>
internal static class ResetCommand
{
    public const string Verb = "db-reset";

    public static async Task<int> RunAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ExchangeDbContext>();
        var file = db.Database.GetDbConnection().DataSource;

        try
        {
            await db.Database.EnsureDeletedAsync();
        }
        catch (IOException)
        {
            await Console.Error.WriteLineAsync(
                $"Couldn't delete {file}: something has it open. Stop the dev server and try again.");
            return 1;
        }

        await db.Database.MigrateAsync();
        var now = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow();
        await scope.ServiceProvider.GetRequiredService<ExchangeSeeder>().SeedAsync(now);

        Console.WriteLine($"Reset {file}: migrated and seeded.");
        return 0;
    }
}
