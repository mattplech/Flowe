// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts.SessionAuthentication;
using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Events;
using Flowe.Application.Common.Pipeline;
using Flowe.Application.Common.Requests;
using Flowe.Application.Demo;
using Flowe.Application.Logs;
using Flowe.Application.Projects;
using Flowe.Application.Setup;
using FluentValidation;

namespace Flowe.Web.Composition;

/// <summary>
/// Registers the Application layer: every handler, validator and event handler by scanning, and
/// the pipeline's decorators in the order the Application layer defines (ADR 0002).
/// </summary>
internal static class ApplicationServices
{
    public static IServiceCollection AddFloweApplication(this IServiceCollection services)
    {
        services.Scan(scan => scan.FromAssemblies(Pipeline.Assembly)
            .AddClasses(classes => classes.AssignableToAny(typeof(ICommandHandler<,>), typeof(IQueryHandler<,>)), publicOnly: false)
                .AsImplementedInterfaces(type => type != typeof(IHasPolicy))
                .WithScopedLifetime()
            .AddClasses(classes => classes.AssignableTo(typeof(IValidator<>)), publicOnly: false)
                .AsImplementedInterfaces()
                .WithScopedLifetime()
            .AddClasses(classes => classes.AssignableToAny(typeof(IInTransactionEventHandler<>), typeof(IAfterCommitEventHandler<>)), publicOnly: false)
                .AsImplementedInterfaces()
                .WithScopedLifetime());

        // Scrutor wraps what is registered so far, so the innermost decorator goes first.
        foreach (var decorator in Pipeline.CommandDecorators.Reverse())
        {
            services.Decorate(typeof(ICommandHandler<,>), decorator);
        }

        foreach (var decorator in Pipeline.QueryDecorators.Reverse())
        {
            services.Decorate(typeof(IQueryHandler<,>), decorator);
        }

        services.AddSingleton(PolicyRegistry.FromAssembly(Pipeline.Assembly));
        services.AddScoped<ActorContext>();
        services.AddScoped<IActorContext>(serviceProvider => serviceProvider.GetRequiredService<ActorContext>());
        services.AddScoped<ProjectAccessContext>();
        services.AddScoped<RequestAuthorization>();
        services.AddSingleton<SetupMode>();
        services.AddScoped<SetupStartup>();
        services.AddScoped<DemoStartup>();
        services.AddScoped<SessionAuthenticator>();
        services.AddScoped<AuditRecorder>();
        services.AddScoped<ActivityRecorder>();
        services.AddScoped<ProjectKeys>();
        return services;
    }
}
