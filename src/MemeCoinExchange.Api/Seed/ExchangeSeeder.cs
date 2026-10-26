using MemeCoinExchange.Features.Users;

namespace MemeCoinExchange.Seed;

/// <summary>Fills an empty, migrated database with the story, through the app's own services.</summary>
internal sealed class ExchangeSeeder(UserService users)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        foreach (var user in Story.Users)
        {
            await users.CreateAsync(user.Handle, user.IsAdmin, cancellationToken);
        }
    }
}
