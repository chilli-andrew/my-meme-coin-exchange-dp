using MemeCoinExchange.Core.Database;
using MemeCoinExchange.Core.Results;
using Microsoft.EntityFrameworkCore;

namespace MemeCoinExchange.Features.Users;

/// <summary>Finds Users, and works out which one a request is acting as.</summary>
public sealed class UserService(ExchangeDbContext db)
{
    /// <summary>Who a request acts as when it has no user switcher cookie, or an unknown one.</summary>
    public const string DefaultHandle = "alice";

    /// <summary>Every User, in the order they were created.</summary>
    public async Task<IReadOnlyList<User>> ListAsync(CancellationToken cancellationToken = default) =>
        await db.Set<User>().AsNoTracking().OrderBy(u => u.Id).ToListAsync(cancellationToken);

    public Task<User?> FindAsync(string handle, CancellationToken cancellationToken = default) =>
        db.Set<User>().AsNoTracking().SingleOrDefaultAsync(u => u.Handle == handle, cancellationToken);

    /// <summary>
    /// The User the request is acting as, read from the user switcher cookie.
    /// With no cookie or an unknown one, it is @alice.
    /// </summary>
    public async Task<User> GetCurrentAsync(HttpRequest request, CancellationToken cancellationToken = default)
    {
        var handle = CurrentUserCookie.Read(request);
        var user = (handle is null ? null : await FindAsync(handle, cancellationToken))
            ?? await FindAsync(DefaultHandle, cancellationToken);
        return user ?? throw new InvalidOperationException($"The default User @{DefaultHandle} does not exist.");
    }

    /// <summary>
    /// Makes later requests from this browser act as the User with <paramref name="handle"/>.
    /// Returns that User, or <see cref="Missing.User"/> when no User has that handle.
    /// </summary>
    public async Task<Result<User>> SwitchToAsync(
        string handle,
        HttpResponse response,
        CancellationToken cancellationToken = default)
    {
        var user = await FindAsync(handle, cancellationToken);
        if (user is null)
        {
            return Missing.User;
        }
        CurrentUserCookie.Write(response, user.Handle);
        return user;
    }

    /// <summary>Adds a User. There is no sign-up, so only the seed and tests create Users.</summary>
    public async Task<User> CreateAsync(string handle, bool isAdmin, CancellationToken cancellationToken = default)
    {
        var user = new User(handle, isAdmin);
        db.Add(user);
        await db.SaveChangesAsync(cancellationToken);
        db.Entry(user).State = EntityState.Detached;
        return user;
    }
}
