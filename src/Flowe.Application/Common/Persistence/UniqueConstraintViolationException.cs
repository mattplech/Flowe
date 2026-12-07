// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.Persistence;

/// <summary>
/// A unique constraint refused the commit, for a value the use case had checked first, such as a
/// project key that a concurrent request took in the meantime. The constraint is the final arbiter;
/// the pipeline answers with the same error as the friendly check (architecture: Persistence).
/// </summary>
public sealed class UniqueConstraintViolationException : Exception
{
    public UniqueConstraintViolationException()
        : this("A unique constraint refused the change.", "", null)
    {
    }

    public UniqueConstraintViolationException(string message)
        : this(message, "", null)
    {
    }

    public UniqueConstraintViolationException(string message, Exception innerException)
        : this(message, "", innerException)
    {
    }

    public UniqueConstraintViolationException(string message, string errorCode, Exception? innerException)
        : base(message, innerException) =>
        ErrorCode = errorCode;

    /// <summary>The code from the error catalog that the friendly check gives.</summary>
    public string ErrorCode { get; } = "";
}
