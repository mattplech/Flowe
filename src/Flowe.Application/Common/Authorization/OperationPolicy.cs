// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.RateLimiting;

namespace Flowe.Application.Common.Authorization;

/// <summary>
/// How an operation is authorized, declared on its handler (ADR 0003): its category and, as the
/// operations that need them arrive, the permission and re-authentication.
/// </summary>
public sealed record OperationPolicy
{
    private OperationPolicy(OperationCategory category) => Category = category;

    public OperationCategory Category { get; }

    /// <summary>
    /// The per-user limits a request counts against, such as board loads, in the order they are
    /// checked. Every command of a user counts against the write limit anyway (architecture: Rate limiting).
    /// </summary>
    public IReadOnlyList<RateLimitClass> RateLimits { get; private init; } = [];

    /// <summary>While setup is required, every other operation answers <c>setup.required</c> (requirements §6.2).</summary>
    public bool AvailableDuringSetup { get; private init; }

    /// <summary>For <c>IAnonymousRequest</c>s.</summary>
    public static OperationPolicy Anonymous() => new(OperationCategory.Anonymous);

    /// <summary>For <c>IUserRequest</c>s, in any category that a signed-in user's channel can allow.</summary>
    public static OperationPolicy User(OperationCategory category) =>
        category is OperationCategory.Anonymous or OperationCategory.Internal
            ? throw new ArgumentOutOfRangeException(nameof(category), category, "A user request needs an actor's category.")
            : new OperationPolicy(category);

    /// <summary>For <c>IInternalRequest</c>s, which only the System actor runs.</summary>
    public static OperationPolicy Internal() => new(OperationCategory.Internal);

    public OperationPolicy DuringSetup() => this with { AvailableDuringSetup = true };

    public OperationPolicy WithRateLimits(params RateLimitClass[] rateLimits) => this with { RateLimits = rateLimits };
}
