using MemeCoinExchange.Features.Portfolio;
using MemeCoinExchange.Features.Users;

namespace MemeCoinExchange.Seed;

/// <summary>Fills an empty, migrated database with the story, through the app's own services.</summary>
internal sealed class ExchangeSeeder(UserService users, HoldingService holdings)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        foreach (var storyUser in Story.Users)
        {
            var user = await users.CreateAsync(storyUser.Handle, storyUser.IsAdmin, cancellationToken);
            await holdings.ChangeRandAsync(user.Id, Story.StartingRand, cancellationToken);
        }
    }
}
