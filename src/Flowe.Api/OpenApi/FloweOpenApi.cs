// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using Flowe.Api.Authentication;
using Flowe.Api.Http;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Flowe.Api.OpenApi;

/// <summary>
/// What the built-in generator can't infer (ADR 0016): the authentication scheme, the catalog of
/// error codes, and which properties are always present, so the generated TypeScript types don't
/// mark every field optional.
/// </summary>
internal static class FloweOpenApi
{
    public const string Version1 = "v1";

    private const string SessionScheme = "session";

    public static void Configure(OpenApiOptions options)
    {
        options.AddDocumentTransformer((document, _, _) =>
        {
            document.Info = new OpenApiInfo
            {
                Title = "Flowe API",
                Version = Version1,
                License = new OpenApiLicense { Name = "AGPL-3.0-or-later", Identifier = "AGPL-3.0-or-later" },
            };

            // At runtime the generator would list the request's Host header as the server. Links
            // are never built from the request (architecture: Security), so the paths stay relative
            // to wherever the document was fetched from, as in the committed document.
            document.Servers = [];
            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            document.Components.SecuritySchemes[SessionScheme] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.ApiKey,
                In = ParameterLocation.Cookie,
                Name = "__Host-flowe_session",
                Description = "The session cookie set by signing in; flowe_session on plain http://localhost. "
                    + $"Requests that change something also send the session's CSRF token in {CsrfProtection.TokenHeader}.",
            };
            document.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(SessionScheme, document)] = [] }];

            // A property whose type has a schema of its own, such as an enumeration, is a $ref that
            // carries the property's description. The generator adds it only after the schema
            // transformers have run, so it is made the same on every platform here. The reference's
            // own description is the one changed: reading Description falls back to the target's.
            foreach (var schema in (document.Components.Schemas ?? new Dictionary<string, IOpenApiSchema>()).Values)
            {
                foreach (var reference in (schema.Properties ?? new Dictionary<string, IOpenApiSchema>()).Values.OfType<OpenApiSchemaReference>())
                {
                    reference.Reference.Description = SameOnEveryPlatform(reference.Reference.Description);
                }
            }

            return Task.CompletedTask;
        });

        options.AddOperationTransformer((operation, context, _) =>
        {
            // Endpoints without a signed-in user (requirements §4.3) need no credential.
            if (context.Description.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any())
            {
                operation.Security = [];
            }

            operation.Summary = SameOnEveryPlatform(operation.Summary);
            operation.Description = SameOnEveryPlatform(operation.Description);
            return Task.CompletedTask;
        });

        options.AddSchemaTransformer((schema, context, _) =>
        {
            schema.Description = SameOnEveryPlatform(schema.Description);
            foreach (var property in (schema.Properties ?? new Dictionary<string, IOpenApiSchema>()).Values.OfType<OpenApiSchema>())
            {
                property.Description = SameOnEveryPlatform(property.Description);
            }

            // Timestamps go through the user's-time-zone converter, whose shape the generator can't see.
            if (context.JsonTypeInfo.Type == typeof(DateTimeOffset) || context.JsonTypeInfo.Type == typeof(DateTimeOffset?))
            {
                schema.Type = context.JsonTypeInfo.Type == typeof(DateTimeOffset)
                    ? JsonSchemaType.String
                    : JsonSchemaType.String | JsonSchemaType.Null;
                schema.Format = "date-time";
            }

            // An enumeration's schema is shared by every use, so it mustn't take null from an optional
            // one, which the generator may meet first; optional uses add null themselves (oneOf).
            if ((Nullable.GetUnderlyingType(context.JsonTypeInfo.Type) ?? context.JsonTypeInfo.Type).IsEnum && schema.Enum is { } members)
            {
                schema.Enum = [.. members.Where(member => member is not null)];
            }

            if (IsPatchValue(context.JsonTypeInfo.Type))
            {
                DescribePatchValue(schema, context.JsonTypeInfo.Type);
            }

            MarkNonNullablePropertiesRequired(schema, context.JsonTypeInfo);
            if (context.JsonTypeInfo.Type == typeof(ApiProblem)
                && schema.Properties?.TryGetValue("code", out var code) == true
                && code is OpenApiSchema codeSchema)
            {
                codeSchema.Enum = [.. Errors.All.Select(error => (JsonNode)JsonValue.Create(error.Code))];

                // Any entity, present only in conflicts.
                schema.Required?.Remove("current");
            }

            return Task.CompletedTask;
        });
    }

    /// <summary>
    /// Records list every property in their constructor, so only properties that may be null may
    /// be missing. Without this, the generated TypeScript types would mark every field optional.
    /// </summary>
    private static void MarkNonNullablePropertiesRequired(OpenApiSchema schema, JsonTypeInfo typeInfo)
    {
        // Nullable value types, such as optional enumerations, become references the type doesn't
        // show; so do the fields of partial updates, which may be left out.
        var nullableValues = typeInfo.Properties
            .Where(property => Nullable.GetUnderlyingType(property.PropertyType) is not null || IsPatchValue(property.PropertyType))
            .Select(property => property.Name)
            .ToHashSet(StringComparer.Ordinal);

        if (schema.Properties is null)
        {
            return;
        }

        schema.Required = new HashSet<string>(schema.Properties
            .Where(property => !nullableValues.Contains(property.Key) && !IsNullable(property.Value))
            .Select(property => property.Key));
    }

    /// <summary>
    /// A field of a partial update (<see cref="PatchValue{T}"/>) reads like its value, which may be
    /// null to clear it. Its properties are never required, so in TypeScript it reads
    /// <c>dueAt?: string | null</c> (architecture: REST API, Partial updates).
    /// </summary>
    private static void DescribePatchValue(OpenApiSchema schema, Type type)
    {
        var valueType = type.GetGenericArguments()[0];
        if (valueType != typeof(DateTimeOffset?))
        {
            throw new NotSupportedException($"Describe PatchValue<{valueType.Name}> in the OpenAPI document before using it.");
        }

        schema.Type = JsonSchemaType.String | JsonSchemaType.Null;
        schema.Format = "date-time";
    }

    private static bool IsPatchValue(Type type) => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(PatchValue<>);

    private static bool IsNullable(IOpenApiSchema schema) => schema.Type is { } type && type.HasFlag(JsonSchemaType.Null);

    /// <summary>
    /// Descriptions come from XML comments, whose line breaks follow the platform that builds. The
    /// committed document must be the same wherever it is generated (ADR 0016).
    /// </summary>
    private static string? SameOnEveryPlatform(string? text) => text?.ReplaceLineEndings("\n");
}
