namespace DutyRoster.Domain.Common;

/// <summary>
/// The outcome of an operation that returns a value or fails with an expected <see cref="DomainError"/>.
/// </summary>
/// <typeparam name="T">The type of the value.</typeparam>
public sealed class Result<T> : Result
{
    private readonly T? _value;

    internal Result(T? value, DomainError? error)
        : base(error)
    {
        _value = value;
    }

    /// <summary>
    /// Gets the value of a successful operation.
    /// </summary>
    /// <exception cref="InvalidOperationException">The operation failed.</exception>
    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException($"A failed result has no value (error '{Error!.Code}').");
}
