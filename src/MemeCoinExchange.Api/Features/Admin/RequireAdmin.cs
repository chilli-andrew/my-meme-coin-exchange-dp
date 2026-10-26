using MemeCoinExchange.Features.Users;

namespace MemeCoinExchange.Features.Admin;

/// <summary>
/// The app's only permission check: a request not acting as an Admin gets a 403 before any Admin endpoint runs.
/// <see cref="AdminEndpoints"/> puts it on the whole Admin route group, so no Admin endpoint can be added without it.
/// </summary>
internal sealed class RequireAdmin : IEndpointFilter
{
    public const string Denied = "Only an Admin can do that";

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        // Resolved per request: UserService is scoped, and the filter outlives any one request.
        var users = http.RequestServices.GetRequiredService<UserService>();
        var user = await users.GetCurrentAsync(http.Request, http.RequestAborted);
        if (!user.IsAdmin)
        {
            return TypedResults.Problem(title: Denied, statusCode: StatusCodes.Status403Forbidden);
        }
        return await next(context);
    }
}
