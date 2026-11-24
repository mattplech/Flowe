// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;

namespace Flowe.Application.Common.Authorization;

/// <summary>Who may call an operation at all, declared by a marker interface on its request (ADR 0003).</summary>
public sealed class AuthorizationKind
{
    public static readonly AuthorizationKind Anonymous = new(typeof(IAnonymousRequest));
    public static readonly AuthorizationKind User = new(typeof(IUserRequest));
    public static readonly AuthorizationKind Internal = new(typeof(IInternalRequest));

    private static readonly AuthorizationKind[] Kinds = [Anonymous, User, Internal];

    private AuthorizationKind(Type marker) => Marker = marker;

    public Type Marker { get; }

    /// <summary>The request's one kind, or none when it declares no kind or several.</summary>
    public static AuthorizationKind? Of(Type requestType)
    {
        var kinds = Kinds.Where(kind => kind.Marker.IsAssignableFrom(requestType)).ToArray();
        return kinds.Length == 1 ? kinds[0] : null;
    }

    /// <summary>Anonymous and internal operations have categories of their own; user operations any other.</summary>
    public bool Fits(OperationCategory category) =>
        this == Anonymous ? category == OperationCategory.Anonymous
        : this == Internal ? category == OperationCategory.Internal
        : category is not (OperationCategory.Anonymous or OperationCategory.Internal);

    public override string ToString() => Marker.Name;
}
