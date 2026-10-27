using MemeCoinExchange.Core.Results;
using MemeCoinExchange.Features.Users;
using Microsoft.AspNetCore.Http.HttpResults;

namespace MemeCoinExchange.Features.Orders;

internal static class OrdersEndpoints
{
    public static IEndpointRouteBuilder MapOrdersEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/orders", GetYourOrders).WithTags("Orders").WithName(nameof(GetYourOrders));

        var orders = routes.MapGroup("/coins/{ticker}").WithTags("Orders");

        orders.MapGet("/quote", QuoteOrder)
            .WithName(nameof(QuoteOrder))
            .ProducesRejections()
            .ProducesProblem(StatusCodes.Status404NotFound);
        orders.MapPost("/orders", PlaceOrder)
            .WithName(nameof(PlaceOrder))
            .ProducesRejections()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return routes;
    }

    /// <summary>Every Order the current User has placed, newest first, on one page.</summary>
    private static async Task<Ok<YourOrdersView>> GetYourOrders(
        UserService users,
        OrderHistoryService history,
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        var user = await users.GetCurrentAsync(request, cancellationToken);
        var orders = await history.ReadForUserAsync(user.Id, cancellationToken);
        return TypedResults.Ok(new YourOrdersView(OrderHistoryView.From(orders)));
    }

    /// <summary>The live Quote for <c>?side=buy&amp;amount=Rand</c> or <c>?side=sell&amp;amount=Coins</c>.</summary>
    private static async Task<Results<Ok<FillView>, ProblemHttpResult>> QuoteOrder(
        string ticker,
        string? side,
        string? amount,
        UserService users,
        OrderService orders,
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        if (!OrderSideText.Read(side).TryGetValue(out var orderSide, out var failure))
        {
            return failure.ToProblem();
        }
        var user = await users.GetCurrentAsync(request, cancellationToken);
        var result = await orders.QuoteOrderAsync(user, ticker, orderSide, amount ?? "", cancellationToken);
        if (!result.TryGetValue(out var fill, out failure))
        {
            return failure.ToProblem();
        }
        return TypedResults.Ok(FillView.From(fill));
    }

    private static async Task<Results<Ok<FillView>, ProblemHttpResult>> PlaceOrder(
        string ticker,
        PlaceOrderRequest body,
        UserService users,
        OrderService orders,
        TimeProvider time,
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        if (!OrderSideText.Read(body.Side).TryGetValue(out var side, out var failure))
        {
            return failure.ToProblem();
        }
        var user = await users.GetCurrentAsync(request, cancellationToken);
        var result = await orders.PlaceOrderAsync(
            user, ticker, side, body.Amount ?? "", time.GetUtcNow(), cancellationToken);
        if (!result.TryGetValue(out var fill, out failure))
        {
            return failure.ToProblem();
        }
        return TypedResults.Ok(FillView.From(fill));
    }
}
