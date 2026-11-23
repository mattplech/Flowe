// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;

namespace Flowe.Api;

public static class ApiServiceCollectionExtensions
{
    /// <summary>Each REST API version has its own OpenAPI document, named after the version (ADR 0016).</summary>
    private const string V1 = "v1";

    public static IServiceCollection AddFloweApi(this IServiceCollection services)
    {
        services.AddOpenApi(V1, options => options.AddDocumentTransformer((document, _, _) =>
        {
            document.Info = new OpenApiInfo
            {
                Title = "Flowe API",
                Version = V1,
                License = new OpenApiLicense { Name = "AGPL-3.0-or-later", Identifier = "AGPL-3.0-or-later" },
            };
            return Task.CompletedTask;
        }));

        return services;
    }
}
