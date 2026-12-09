// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Frozen;
using System.Reflection;
using Flowe.Application.Common.Requests;

namespace Flowe.Application.Common.Authorization;

/// <summary>
/// Every handler's policy, by request type, collected once at startup (architecture: Application
/// core). A policy that doesn't fit its request's authorization kind stops the app from starting.
/// </summary>
public sealed class PolicyRegistry
{
    private static readonly Type[] HandlerInterfaces = [typeof(ICommandHandler<,>), typeof(IQueryHandler<,>)];

    private readonly FrozenDictionary<Type, OperationPolicy> _policies;

    private PolicyRegistry(FrozenDictionary<Type, OperationPolicy> policies) => _policies = policies;

    public IReadOnlyDictionary<Type, OperationPolicy> All => _policies;

    public static PolicyRegistry FromAssembly(Assembly assembly) => FromTypes(assembly.GetTypes());

    internal static PolicyRegistry FromTypes(IEnumerable<Type> types)
    {
        var policies = new Dictionary<Type, OperationPolicy>();
        foreach (var handler in types.Where(type => type is { IsClass: true, IsAbstract: false }))
        {
            var requestType = RequestTypeOf(handler);
            if (requestType is null || PolicyOf(handler) is not { } policy)
            {
                continue;
            }

            if (AuthorizationKind.Of(requestType) is not { } kind || !kind.Fits(policy))
            {
                throw new InvalidOperationException(
                    $"{handler.Name} declares the {policy.Category} category, the project permission {policy.Permission?.ToString() ?? "none"} "
                    + $"and the system permission {policy.SystemPermission?.ToString() ?? "none"}, which don't fit the authorization kind of {requestType.Name}.");
            }

            // Every use of a system permission is audited: commands through their domain events,
            // queries through the action their policy names (requirements §6.7).
            var isSystemQuery = kind == AuthorizationKind.System && !IsCommand(requestType);
            if (isSystemQuery != (policy.AuditAction is not null))
            {
                throw new InvalidOperationException(
                    $"{handler.Name} must name an audit action if and only if {requestType.Name} is a system query.");
            }

            policies.Add(requestType, policy);
        }

        return new PolicyRegistry(policies.ToFrozenDictionary());
    }

    /// <summary>Deny by default: a request whose handler declares no policy is a bug, and is never run.</summary>
    public OperationPolicy For(Type requestType) =>
        _policies.TryGetValue(requestType, out var policy)
            ? policy
            : throw new InvalidOperationException($"The handler of {requestType.Name} declares no policy (ADR 0003).");

    internal static Type? RequestTypeOf(Type handler) => handler.GetInterfaces()
        .Where(type => type.IsGenericType && HandlerInterfaces.Contains(type.GetGenericTypeDefinition()))
        .Select(type => type.GetGenericArguments()[0])
        .FirstOrDefault();

    private static bool IsCommand(Type requestType) => requestType.GetInterfaces()
        .Any(type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ICommand<>));

    private static OperationPolicy? PolicyOf(Type handler) =>
        typeof(IHasPolicy).IsAssignableFrom(handler)
            ? handler.GetProperty(nameof(IHasPolicy.Policy), BindingFlags.Public | BindingFlags.Static)?.GetValue(null) as OperationPolicy
            : null;
}
