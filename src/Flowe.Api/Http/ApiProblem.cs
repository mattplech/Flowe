// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Results;

namespace Flowe.Api.Http;

/// <summary>
/// Every error response: Problem Details (RFC 9457) with Flowe's stable error code, every invalid
/// field, and the trace ID that links an error report to the log (architecture: REST API, Errors).
/// </summary>
/// <param name="Type">The code as a URN: <c>urn:flowe:error:validation.failed</c>.</param>
/// <param name="Title">A sentence for people. Clients decide by <paramref name="Code"/>, never by this text.</param>
/// <param name="Status">The HTTP status code.</param>
/// <param name="Code">The stable error code, from the catalog listed in this document.</param>
/// <param name="Errors">Every invalid field, by its name in the request.</param>
/// <param name="TraceId">Quoted in error reports; the application log has the same ID.</param>
/// <param name="Current">
/// For <c>concurrency.conflict</c>: the entity as it is now, in the shape the endpoint returns it. For
/// <c>column.name_in_trash</c> and <c>tag.name_in_trash</c>: the item in the trash, with its ID and name.
/// </param>
public sealed record ApiProblem(
    string Type,
    string Title,
    int Status,
    string Code,
    IReadOnlyDictionary<string, IReadOnlyList<FieldError>>? Errors,
    string TraceId,
    object? Current);
