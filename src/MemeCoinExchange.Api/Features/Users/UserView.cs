namespace MemeCoinExchange.Features.Users;

/// <summary>A User as the user switcher shows them.</summary>
internal sealed record UserView(string Handle, bool IsAdmin)
{
    public static UserView From(User user) => new(user.Handle, user.IsAdmin);
}

/// <summary>The User to act as from now on.</summary>
internal sealed record SwitchUserRequest(string Handle);
