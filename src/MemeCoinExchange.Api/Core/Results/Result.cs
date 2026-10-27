using System.Diagnostics.CodeAnalysis;

namespace MemeCoinExchange.Core.Results;

/// <summary>
/// What a service hands back for anything a User can cause: the <typeparamref name="T"/> it made or found, or the
/// <see cref="Failure"/> that stopped it. A service returns either one and it converts implicitly.
/// </summary>
public readonly struct Result<T>
{
    private readonly T? _value;
    private readonly Failure? _failure;

    private Result(T? value, Failure? failure)
    {
        _value = value;
        _failure = failure;
    }

    public static implicit operator Result<T>(T value) => new(value, null);

    public static implicit operator Result<T>(Failure failure) => new(default, failure);

    /// <summary>
    /// True with the <paramref name="value"/> on success; false with the <paramref name="failure"/> otherwise:
    /// <c>if (!result.TryGetValue(out var coin, out var failure)) return failure.ToProblem();</c>
    /// </summary>
    public bool TryGetValue([MaybeNullWhen(false)] out T value, [NotNullWhen(false)] out Failure? failure)
    {
        value = _value;
        failure = _failure;
        return failure is null;
    }
}
