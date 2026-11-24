// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text.Json;
using Flowe.Application.Common.Results;
using FluentValidation;
using FluentValidation.Results;

namespace Flowe.Application.Common.Pipeline;

/// <summary>Runs every validator of a request and reports every invalid field at once (requirements §5.5).</summary>
internal static class RequestValidation
{
    public static async Task<Error?> ValidateAsync<TRequest>(
        IEnumerable<IValidator<TRequest>> validators,
        TRequest request,
        CancellationToken cancellationToken)
    {
        var failures = new List<ValidationFailure>();
        foreach (var validator in validators)
        {
            var result = await validator.ValidateAsync(request, cancellationToken);
            failures.AddRange(result.Errors);
        }

        if (failures.Count == 0)
        {
            return null;
        }

        return Errors.Validation(failures
            .GroupBy(failure => JsonName(failure.PropertyName))
            .ToDictionary(
                field => field.Key,
                IReadOnlyList<FieldError> (field) => [.. field.Select(failure => new FieldError(failure.ErrorCode, failure.ErrorMessage))]));
    }

    /// <summary>Fields are reported by the names clients send them under: camelCase JSON.</summary>
    private static string JsonName(string propertyPath) =>
        string.Join('.', propertyPath.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
}
