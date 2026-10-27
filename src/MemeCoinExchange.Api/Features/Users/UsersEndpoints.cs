using MemeCoinExchange.Core.Results;
using Microsoft.AspNetCore.Http.HttpResults;

namespace MemeCoinExchange.Features.Users;

internal static class UsersEndpoints
{
    public static RouteGroupBuilder MapUsersEndpoints(this IEndpointRouteBuilder routes)
    {
        var users = routes.MapGroup("/users").WithTags("Users");

        users.MapGet("/", ListUsers).WithName(nameof(ListUsers));
        users.MapGet("/current", GetCurrentUser).WithName(nameof(GetCurrentUser));
        users.MapPut("/current", SwitchUser)
            .WithName(nameof(SwitchUser))
            .ProducesProblem(StatusCodes.Status404NotFound);

        return users;
    }

    private static async Task<Ok<UserView[]>> ListUsers(UserService users, CancellationToken cancellationToken)
    {
        var all = await users.ListAsync(cancellationToken);
        return TypedResults.Ok(all.Select(UserView.From).ToArray());
    }

    private static async Task<Ok<UserView>> GetCurrentUser(
        UserService users,
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        var current = await users.GetCurrentAsync(request, cancellationToken);
        return TypedResults.Ok(UserView.From(current));
    }

    private static async Task<Results<Ok<UserView>, ProblemHttpResult>> SwitchUser(
        SwitchUserRequest body,
        UserService users,
        HttpResponse response,
        CancellationToken cancellationToken)
    {
        var result = await users.SwitchToAsync(body.Handle, response, cancellationToken);
        if (!result.TryGetValue(out var user, out var failure))
        {
            return failure.ToProblem();
        }
        return TypedResults.Ok(UserView.From(user));
    }
}
