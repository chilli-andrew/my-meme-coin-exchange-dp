using MemeCoinExchange.Features.Users;
using Microsoft.AspNetCore.Http.HttpResults;

namespace MemeCoinExchange.Features.Portfolio;

internal static class PortfolioEndpoints
{
    public static RouteGroupBuilder MapPortfolioEndpoints(this IEndpointRouteBuilder routes)
    {
        var portfolio = routes.MapGroup("/portfolio").WithTags("Portfolio");

        portfolio.MapGet("/", GetPortfolio).WithName(nameof(GetPortfolio));

        return portfolio;
    }

    private static async Task<Ok<PortfolioView>> GetPortfolio(
        UserService users,
        PortfolioService portfolios,
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        var user = await users.GetCurrentAsync(request, cancellationToken);
        var portfolio = await portfolios.GetAsync(user, cancellationToken);
        return TypedResults.Ok(PortfolioView.From(portfolio));
    }
}
