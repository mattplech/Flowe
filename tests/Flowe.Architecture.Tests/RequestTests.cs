// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Reflection;
using ArchUnitNET.xUnitV3;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Pipeline;
using Flowe.Application.Common.Requests;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Flowe.Architecture.Tests;

/// <summary>
/// The rules every operation follows (ADR 0002, ADR 0003): one request with one authorization
/// kind, one handler with a policy, and public contracts that presentation code can use without
/// seeing Domain.
/// </summary>
public sealed class RequestTests
{
    private static readonly Type[] HandlerInterfaces = [typeof(ICommandHandler<,>), typeof(IQueryHandler<,>)];
    private static readonly Type[] KindMarkers = [typeof(IAnonymousRequest), typeof(IUserRequest), typeof(IProjectRequest), typeof(ISystemRequest), typeof(IInternalRequest)];

    private static readonly Type[] ApplicationTypes = Pipeline.Assembly.GetTypes();

    private static readonly Type[] Requests =
        [.. ApplicationTypes.Where(type => type is { IsClass: true, IsAbstract: false } && ResultTypeOf(type) is not null)];

    /// <summary>The pipeline's decorators implement the handler interfaces too, but for any request: they are generic.</summary>
    private static readonly Type[] Handlers =
        [.. ApplicationTypes.Where(type => type is { IsClass: true, IsAbstract: false, ContainsGenericParameters: false } && RequestTypeOf(type) is not null)];

    [Fact]
    public void There_are_requests_to_check() => Requests.ShouldNotBeEmpty();

    [Fact]
    public void Every_request_declares_exactly_one_authorization_kind() =>
        Requests.Where(request => KindMarkers.Count(marker => marker.IsAssignableFrom(request)) != 1)
            .ShouldBeEmpty("A request implements exactly one of IAnonymousRequest, IUserRequest, IProjectRequest, ISystemRequest and IInternalRequest.");

    [Fact]
    public void Every_request_has_exactly_one_handler() =>
        Requests.Where(request => Handlers.Count(handler => RequestTypeOf(handler) == request) != 1)
            .ShouldBeEmpty();

    [Fact]
    public void Every_handler_declares_a_policy_that_fits_its_request() =>
        PolicyRegistry.FromAssembly(Pipeline.Assembly).All.Keys.Select(request => request.FullName).Order()
            .ShouldBe(Handlers.Select(handler => RequestTypeOf(handler)!.FullName).Order());

    [Fact]
    public void Handlers_are_sealed_and_internal_to_Application() =>
        Handlers.Where(handler => !handler.IsSealed || handler.IsVisible).ShouldBeEmpty();

    [Fact]
    public void Requests_and_their_results_contain_no_Domain_types() =>
        Requests.SelectMany(request => new[] { request, ResultTypeOf(request)! })
            .SelectMany(ContractTypes)
            .Where(type => type.Namespace?.StartsWith("Flowe.Domain", StringComparison.Ordinal) == true)
            .ShouldBeEmpty("Presentation code builds requests and reads results, and can't see Domain (ADR 0001).");

    [Fact]
    public void No_endpoint_hub_or_tool_calls_an_internal_operation()
    {
        var internalOperations = Requests.Where(typeof(IInternalRequest).IsAssignableFrom).ToArray();

        Types().That().ResideInNamespaceOrBelow("Flowe.Api")
            .Or().ResideInNamespaceOrBelow("Flowe.Mcp")
            .Or().ResideInNamespaceOrBelow("Flowe.Web.Cli")
            .Should().NotDependOnAny(internalOperations)
            .WithoutRequiringPositiveResults()
            .Check(FloweArchitecture.Model);
    }

    private static Type? ResultTypeOf(Type request) => request.GetInterfaces()
        .FirstOrDefault(type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IRequest<>))
        ?.GetGenericArguments()[0];

    private static Type? RequestTypeOf(Type handler) => handler.GetInterfaces()
        .Where(type => type.IsGenericType && HandlerInterfaces.Contains(type.GetGenericTypeDefinition()))
        .Select(type => type.GetGenericArguments()[0])
        .FirstOrDefault();

    /// <summary>A type and every type its public properties expose, following Flowe's own types.</summary>
    private static IEnumerable<Type> ContractTypes(Type type)
    {
        var seen = new HashSet<Type>();
        var pending = new Stack<Type>([type]);
        while (pending.TryPop(out var current))
        {
            if (!seen.Add(current))
            {
                continue;
            }

            var related = current.IsGenericType ? current.GetGenericArguments() : [];
            if (current.Namespace?.StartsWith("Flowe", StringComparison.Ordinal) == true)
            {
                related = [.. related, .. current.GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(property => property.PropertyType)];
            }

            foreach (var next in related)
            {
                pending.Push(Nullable.GetUnderlyingType(next) ?? next);
            }
        }

        return seen;
    }
}
