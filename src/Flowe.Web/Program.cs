// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Api;
using Flowe.Application.Demo;
using Flowe.Application.Setup;
using Flowe.Infrastructure;
using Flowe.Web.Cli;
using Flowe.Web.ClientApp;
using Flowe.Web.Composition;
using Flowe.Web.Hosting;
using Flowe.Web.Logging;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

// The same executable runs the CLI subcommands (ADR 0026).
if (Subcommands.IsRequested(args))
{
    return await Subcommands.RunAsync(args);
}

if (OpenApiDocumentGenerator.IsRunning)
{
    OpenApiDocumentGenerator.UseInvariantCulture();
}

var builder = WebApplication.CreateBuilder(args);

builder.AddFloweLogging();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddFloweApplication();
builder.Services.AddFloweInfrastructure(builder.Configuration);
builder.Services.AddFloweApi(builder.Configuration);
builder.Services.AddOptions<SourceCodeOptions>().Bind(builder.Configuration).ValidateDataAnnotations().ValidateOnStart();
builder.Services.AddSingleton<ISourceCodeLink, SourceCodeLink>();
builder.Services.AddOptions<DemoOptions>().Bind(builder.Configuration).ValidateOnStart();
builder.Services.AddSingleton(services => new DemoSettings(services.GetRequiredService<IOptions<DemoOptions>>().Value.Enabled));
builder.Services.AddClientApp();
if (!OpenApiDocumentGenerator.IsRunning)
{
    builder.Services.AddFloweBackgroundJobs();
}

var app = builder.Build();

// The startup sequence of the architecture's Deployment and operations section; background jobs
// and request handling start once it has finished.
if (!OpenApiDocumentGenerator.IsRunning)
{
    DefaultPasswordCheck.Run(app.Services);
    DemoModeCheck.Run(app.Services);
    PlainHttpWarning.Run(app.Services);
    OpenRegistrationWarning.Run(app.Services);
    await app.Services.InitializeDatabaseAsync(CancellationToken.None);
    await using var scope = app.Services.CreateAsyncScope();
    if (app.Services.GetRequiredService<DemoSettings>().Enabled)
    {
        await scope.ServiceProvider.GetRequiredService<DemoStartup>().RunAsync(CancellationToken.None);
    }
    else
    {
        await scope.ServiceProvider.GetRequiredService<SetupStartup>().RunAsync(CancellationToken.None);
    }
}

// The transport protections (ADR 0040): the real client first, so that everything after it,
// the request log included, sees it; then the refusals and redirects, which carry the security
// headers like every other response.
app.UseTrustedProxies();
app.UseFloweRequestLogging();
app.UseExceptionHandler();
app.UseFloweSecurityHeaders();
app.UseHostFilter();
app.UseHttpsRedirect();
app.UseStaticFiles();
app.UseRouting();
app.UseApiCacheControl();
app.UseRateLimiter();
app.UseAuthentication();
app.UseCsrfProtection();
app.UseAuthorization();

app.MapHealthChecks("/health", new HealthCheckOptions
{
    // The status code is the whole answer, under any host name and over plain HTTP, because
    // Compose's health check asks at http://localhost:8080 (architecture: Deployment and operations).
    ResponseWriter = static (_, _) => Task.CompletedTask,
});
app.MapFloweApi();
app.MapClientApp();

await app.RunAsync();
return 0;
