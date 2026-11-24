// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Results;
using Microsoft.AspNetCore.Http;

namespace Flowe.Api.Http;

/// <summary>
/// Errors that ASP.NET Core answers itself, such as a body that isn't JSON or an unhandled
/// exception, get the same shape and codes as the API's own errors, and never internal details.
/// </summary>
internal static class ProblemDetailsSetup
{
    public static void Configure(ProblemDetailsOptions options) =>
        options.CustomizeProblemDetails = context =>
        {
            var error = context.ProblemDetails.Status switch
            {
                StatusCodes.Status400BadRequest => Errors.MalformedRequest,
                >= StatusCodes.Status500InternalServerError => Errors.Unexpected,
                _ => null,
            };
            if (error is null)
            {
                return;
            }

            context.ProblemDetails.Type = ApiResults.TypeOf(error.Code);
            context.ProblemDetails.Title = error.Message;
            context.ProblemDetails.Detail = null;
            context.ProblemDetails.Extensions.Clear();
            context.ProblemDetails.Extensions["code"] = error.Code;
            context.ProblemDetails.Extensions["traceId"] = ApiResults.TraceIdOf(context.HttpContext);
        };
}
