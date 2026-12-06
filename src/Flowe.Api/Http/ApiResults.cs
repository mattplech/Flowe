// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Diagnostics;
using System.Globalization;
using Flowe.Application.Common.Results;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;

namespace Flowe.Api.Http;

/// <summary>Turns Application results into HTTP responses (architecture: REST API, Errors).</summary>
internal static class ApiResults
{
    public const string ProblemContentType = "application/problem+json";

    public static IResult ToHttpResult<T>(this Result<T> result, HttpContext http, Func<T, IResult> onSuccess) =>
        result.IsSuccess ? onSuccess(result.Value) : Problem(result.Error, http);

    public static IResult Problem(Error error, HttpContext http)
    {
        if (error.RetryAfter is { } retryAfter)
        {
            http.Response.Headers[HeaderNames.RetryAfter] =
                Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
        }

        var status = StatusOf(error.Kind);
        var problem = new ApiProblem(
            TypeOf(error.Code),
            error.Message,
            status,
            error.Code,
            error.FieldErrors,
            TraceIdOf(http),
            error.Current);
        return Results.Json(problem, options: null, contentType: ProblemContentType, statusCode: status);
    }

    public static string TypeOf(string code) => $"urn:flowe:error:{code}";

    public static string TraceIdOf(HttpContext http) => Activity.Current?.Id ?? http.TraceIdentifier;

    public static int StatusOf(ErrorKind kind) => kind switch
    {
        ErrorKind.Validation => StatusCodes.Status400BadRequest,
        ErrorKind.Unauthenticated => StatusCodes.Status401Unauthorized,
        ErrorKind.Forbidden or ErrorKind.ChannelNotAllowed => StatusCodes.Status403Forbidden,
        ErrorKind.NotFound => StatusCodes.Status404NotFound,
        ErrorKind.Conflict or ErrorKind.ConcurrencyConflict => StatusCodes.Status409Conflict,
        ErrorKind.RateLimited => StatusCodes.Status429TooManyRequests,
        ErrorKind.Busy => StatusCodes.Status503ServiceUnavailable,
        ErrorKind.Unexpected => StatusCodes.Status500InternalServerError,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not an error kind."),
    };

    /// <summary>Declares the error responses an endpoint can give, for the OpenAPI document.</summary>
    public static TBuilder ProducesErrors<TBuilder>(this TBuilder builder, params int[] statusCodes)
        where TBuilder : IEndpointConventionBuilder
    {
        foreach (var statusCode in statusCodes)
        {
            builder.WithMetadata(new ProducesResponseTypeMetadata(statusCode, typeof(ApiProblem), [ProblemContentType]));
        }

        return builder;
    }
}
