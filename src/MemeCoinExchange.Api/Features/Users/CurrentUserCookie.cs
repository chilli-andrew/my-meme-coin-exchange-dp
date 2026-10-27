namespace MemeCoinExchange.Features.Users;

/// <summary>The user switcher's cookie, holding the handle of the User a browser acts as.</summary>
internal static class CurrentUserCookie
{
    public const string Name = "current-user";

    public static string? Read(HttpRequest request) =>
        request.Cookies.TryGetValue(Name, out var handle) ? handle : null;

    public static void Write(HttpResponse response, string handle) =>
        response.Cookies.Append(Name, handle, new CookieOptions
        {
            Path = "/",
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            MaxAge = TimeSpan.FromDays(365),
        });
}
