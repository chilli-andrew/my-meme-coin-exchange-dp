using MemeCoinExchange.Core.Results;
using MemeCoinExchange.Features.Coins;
using MemeCoinExchange.Features.Users;
using Microsoft.AspNetCore.Http.HttpResults;

namespace MemeCoinExchange.Features.Admin;

internal static class AdminEndpoints
{
    public static RouteGroupBuilder MapAdminEndpoints(this IEndpointRouteBuilder routes)
    {
        // RequireAdmin guards the whole group: every endpoint mapped on `admin` answers 403 to a non-Admin.
        var admin = routes.MapGroup("/admin").WithTags("Admin").AddEndpointFilter<RequireAdmin>();

        admin.MapGet("/", GetAdminPage).WithName(nameof(GetAdminPage)).ProducesProblem(StatusCodes.Status403Forbidden);
        admin.MapPut("/holdings", SetHolding)
            .WithName(nameof(SetHolding))
            .ProducesRejections()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
        admin.MapPost("/coins/{ticker}/delist", DelistCoin)
            .WithName(nameof(DelistCoin))
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
        admin.MapPost("/coins/{ticker}/relist", RelistCoin)
            .WithName(nameof(RelistCoin))
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return admin;
    }

    private static async Task<Ok<AdminPageView>> GetAdminPage(
        string? user,
        string? holding,
        UserService users,
        AdminService moderation,
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        var admin = await users.GetCurrentAsync(request, cancellationToken);
        var page = await moderation.GetPageAsync(admin, user, holding, cancellationToken);
        return TypedResults.Ok(AdminPageView.From(page));
    }

    private static async Task<Results<Ok<SavedHoldingView>, ProblemHttpResult>> SetHolding(
        SetHoldingRequest body,
        AdminService moderation,
        CancellationToken cancellationToken)
    {
        // A field left out of the JSON binds as null; it reads as blank, as an empty form field would.
        var result = await moderation.SetHoldingAsync(
            body.User ?? "", body.Holding ?? "", body.Amount ?? "", cancellationToken);
        if (!result.TryGetValue(out var saved, out var failure))
        {
            return failure.ToProblem();
        }
        return TypedResults.Ok(SavedHoldingView.From(saved));
    }

    private static async Task<Results<Ok<ModeratedCoinView>, ProblemHttpResult>> DelistCoin(
        string ticker,
        CoinService coins,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        var result = await coins.DelistAsync(ticker, time.GetUtcNow(), cancellationToken);
        if (!result.TryGetValue(out var coin, out var failure))
        {
            return failure.ToProblem();
        }
        return TypedResults.Ok(ModeratedCoinView.From(coin));
    }

    private static async Task<Results<Ok<ModeratedCoinView>, ProblemHttpResult>> RelistCoin(
        string ticker,
        CoinService coins,
        CancellationToken cancellationToken)
    {
        var result = await coins.RelistAsync(ticker, cancellationToken);
        if (!result.TryGetValue(out var coin, out var failure))
        {
            return failure.ToProblem();
        }
        return TypedResults.Ok(ModeratedCoinView.From(coin));
    }
}
