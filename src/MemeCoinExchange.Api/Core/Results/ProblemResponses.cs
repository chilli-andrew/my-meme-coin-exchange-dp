using System.Diagnostics;
using Microsoft.AspNetCore.Http.HttpResults;

namespace MemeCoinExchange.Core.Results;

/// <summary>Turns a service's <see cref="Failure"/> into the ProblemDetails response an endpoint returns.</summary>
public static class ProblemResponses
{
    /// <summary>
    /// A <see cref="Rejection"/> becomes a <c>ValidationProblem</c> with its messages per field: 400 when a field was
    /// missing or unreadable, otherwise 422, because the request was understood but broke a rule. A
    /// <see cref="Missing"/> becomes a 404 titled "Coin not found" or "User not found".
    /// </summary>
    public static ProblemHttpResult ToProblem(this Failure failure) => failure switch
    {
        Rejection { Errors: var errors } => TypedResults.Problem(new HttpValidationProblemDetails(errors.ToDictionary())
        {
            Status = errors.IsMalformed ? StatusCodes.Status400BadRequest : StatusCodes.Status422UnprocessableEntity,
        }),
        Missing { What: var what } => TypedResults.Problem(
            title: $"{what} not found",
            statusCode: StatusCodes.Status404NotFound),
        _ => throw new UnreachableException($"No response for {failure.GetType().Name}"),
    };

    /// <summary>Declares the 400 and 422 a <see cref="Rejection"/> answers with, for the OpenAPI document.</summary>
    public static RouteHandlerBuilder ProducesRejections(this RouteHandlerBuilder endpoint) =>
        endpoint.ProducesValidationProblem().ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity);
}
