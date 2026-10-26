using MemeCoinExchange.Core.Results;
using MemeCoinExchange.Features.Portfolio;
using MemeCoinExchange.Features.Users;
using Microsoft.AspNetCore.Http.HttpResults;

namespace MemeCoinExchange.Features.Coins;

internal static class CoinsEndpoints
{
    public static RouteGroupBuilder MapCoinsEndpoints(this IEndpointRouteBuilder routes)
    {
        var coins = routes.MapGroup("/coins").WithTags("Coins");

        coins.MapGet("/", GetExchange).WithName(nameof(GetExchange));
        coins.MapGet("/new", GetNewCoinForm).WithName(nameof(GetNewCoinForm));
        coins.MapGet("/new/starting-price", PreviewStartingPrice).WithName(nameof(PreviewStartingPrice));
        coins.MapPost("/", CreateCoin).WithName(nameof(CreateCoin)).ProducesRejections();
        coins.MapGet("/{ticker}", GetCoinPage).WithName(nameof(GetCoinPage)).ProducesProblem(StatusCodes.Status404NotFound);

        return coins;
    }

    /// <summary>The Exchange: every listed Coin, in <c>?sort=&lt;column&gt;&amp;dir=asc|desc</c> (name ascending by default).</summary>
    private static async Task<Ok<ExchangeView>> GetExchange(
        string? sort,
        string? dir,
        CoinService coins,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        var ordering = CoinOrdering.Parse(sort, dir);
        var rows = await coins.ListListedAsync(ordering, time.GetUtcNow(), cancellationToken);
        return TypedResults.Ok(ExchangeView.From(ordering, rows));
    }

    private static async Task<Ok<NewCoinFormView>> GetNewCoinForm(
        UserService users,
        HoldingService holdings,
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        var user = await users.GetCurrentAsync(request, cancellationToken);
        var rand = await holdings.GetRandAsync(user.Id, cancellationToken);
        return TypedResults.Ok(new NewCoinFormView(rand.ToString()));
    }

    private static Ok<StartingPriceView> PreviewStartingPrice(string? totalSupply, string? startingLiquidity)
    {
        var price = StartingReserve.PreviewPrice(totalSupply ?? "", startingLiquidity ?? "");
        return TypedResults.Ok(new StartingPriceView(price?.ToString()));
    }

    private static async Task<Results<Created<CreatedCoinView>, ProblemHttpResult>> CreateCoin(
        CreateCoinRequest body,
        UserService users,
        CoinService coins,
        TimeProvider time,
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        var creator = await users.GetCurrentAsync(request, cancellationToken);
        var result = await coins.CreateAsync(body.ToNewCoin(), creator, time.GetUtcNow(), cancellationToken);
        if (!result.TryGetValue(out var coin, out var failure))
        {
            return failure.ToProblem();
        }
        return TypedResults.Created($"/api/coins/{coin.Ticker}", new CreatedCoinView(coin.Ticker));
    }

    /// <summary>The Coin page, its chart over <c>?range=24h|7d|30d|all</c> (7d for anything else).</summary>
    private static async Task<Results<Ok<CoinPageView>, ProblemHttpResult>> GetCoinPage(
        string ticker,
        string? range,
        UserService users,
        CoinService coins,
        TimeProvider time,
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        var viewer = await users.GetCurrentAsync(request, cancellationToken);
        var result = await coins.GetDetailAsync(
            ticker, viewer, ChartRange.Parse(range), time.GetUtcNow(), cancellationToken);
        if (!result.TryGetValue(out var detail, out var failure))
        {
            return failure.ToProblem();
        }
        return TypedResults.Ok(CoinPageView.From(detail));
    }
}
