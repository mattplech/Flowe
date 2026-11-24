// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Reflection;

namespace Flowe.Application.Common.Pipeline;

/// <summary>
/// The decorators that wrap every handler, outermost first (architecture: Application core, The
/// pipeline). The composition root registers them in this order; nothing else defines it.
/// </summary>
public static class Pipeline
{
    /// <summary>The assembly with the handlers, validators and event handlers to register.</summary>
    public static Assembly Assembly => typeof(Pipeline).Assembly;

    public static IReadOnlyList<Type> CommandDecorators { get; } =
    [
        typeof(LoggingCommandDecorator<,>),
        typeof(RateLimitingCommandDecorator<,>),
        typeof(AuthorizationCommandDecorator<,>),
        typeof(ValidationCommandDecorator<,>),
        typeof(TransactionDecorator<,>),
    ];

    /// <summary>Queries change nothing, so they need no transaction.</summary>
    public static IReadOnlyList<Type> QueryDecorators { get; } =
    [
        typeof(LoggingQueryDecorator<,>),
        typeof(RateLimitingQueryDecorator<,>),
        typeof(AuthorizationQueryDecorator<,>),
        typeof(ValidationQueryDecorator<,>),
    ];
}
