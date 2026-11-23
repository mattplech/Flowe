// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Api;
using Flowe.Infrastructure;
using Flowe.Web.Cli;
using Flowe.Web.ClientApp;
using Flowe.Web.Hosting;
using Flowe.Web.Logging;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

// The same executable runs the CLI subcommands (ADR 0026).
if (Subcommands.IsRequested(args))
{
    return await Subcommands.RunAsync(args);
}

var builder = WebApplication.CreateBuilder(args);

builder.AddFloweLogging();
builder.Services.AddOptions<PublicUrlOptions>().Bind(builder.Configuration).ValidateDataAnnotations();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddFloweInfrastructure(builder.Configuration);
builder.Services.AddFloweApi();
builder.Services.AddClientApp();

var app = builder.Build();

if (!OpenApiDocumentGenerator.IsRunning)
{
    DefaultPasswordCheck.Run(app.Services);
    await app.Services.InitializeDatabaseAsync(CancellationToken.None);
}

app.UseFloweRequestLogging();
app.UseStaticFiles();

app.MapHealthChecks("/health", new HealthCheckOptions
{
    // The status code is the whole answer, under any host name (architecture: Deployment and operations).
    ResponseWriter = static (_, _) => Task.CompletedTask,
});
app.MapClientApp();

await app.RunAsync();
return 0;
