namespace MemeCoinExchange.Features.Users;

/// <summary>Someone using the exchange. There is no login: the user switcher picks who a request acts as.</summary>
public sealed class User
{
    internal User(string handle, bool isAdmin)
    {
        Handle = handle;
        IsAdmin = isAdmin;
    }

    public int Id { get; private set; }

    /// <summary>The name shown after an @, unique across Users.</summary>
    public string Handle { get; private set; }

    public bool IsAdmin { get; private set; }
}
