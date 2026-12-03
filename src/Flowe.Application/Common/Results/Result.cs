// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.Results;

/// <summary>
/// The outcome of an operation: a value, or the <see cref="Results.Error"/> that explains why
/// there is none. Expected failures are results, not exceptions (ADR 0002). Handlers return either
/// one directly; both convert implicitly.
/// </summary>
public sealed class Result<T>
{
    private readonly Error? _error;

    private Result(T value)
    {
        Value = value;
        IsSuccess = true;
    }

    private Result(Error error) => _error = error;

    public bool IsSuccess { get; }

    public T Value => IsSuccess
        ? field!
        : throw new InvalidOperationException($"The operation failed with {_error!.Code}, so it has no value.");

    public Error Error => IsSuccess
        ? throw new InvalidOperationException("The operation succeeded, so it has no error.")
        : _error!;

    public static implicit operator Result<T>(T value) => new(value);

    public static implicit operator Result<T>(Error error) => new(error);
}

/// <summary>Creates results where the implicit conversions can't, such as for values typed as an interface.</summary>
public static class Result
{
    public static Result<T> Success<T>(T value) => value;
}
