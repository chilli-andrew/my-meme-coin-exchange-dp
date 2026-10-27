namespace MemeCoinExchange.Core.Results;

/// <summary>
/// Why a service didn't do what a User asked: something they can cause, so it's a value, not an exception.
/// Endpoints turn it into ProblemDetails with <see cref="ProblemResponses.ToProblem"/>.
/// </summary>
public abstract record Failure;

/// <summary>The request broke rules, listed per field.</summary>
public sealed record Rejection(FieldErrors Errors) : Failure;

/// <summary>
/// The thing the request names doesn't exist: <paramref name="What"/> is <c>"Coin"</c> or <c>"User"</c>, so the
/// problem reads "Coin not found".
/// </summary>
public sealed record Missing(string What) : Failure
{
    public static Missing Coin { get; } = new("Coin");

    public static Missing User { get; } = new("User");
}
