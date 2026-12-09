// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Pipeline;
using Flowe.Application.Common.RateLimiting;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Logs;
using Flowe.Application.Setup;
using Flowe.Application.Tests.Fakes;
using Flowe.Application.Users;
using Flowe.Domain.Projects;
using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using PipelineDefinition = Flowe.Application.Common.Pipeline.Pipeline;

namespace Flowe.Application.Tests.Common.Pipeline;

/// <summary>Each step of the pipeline in isolation, and their order (architecture: The pipeline).</summary>
public sealed class PipelineTests
{
    private static readonly TestCommand ValidCommand = new("name", "abc");

    private readonly ICommandHandler<TestCommand, string> _inner = Substitute.For<ICommandHandler<TestCommand, string>>();
    private readonly PolicyRegistry _policies = PolicyRegistry.FromTypes([typeof(TestCommandHandler)]);
    private readonly ActorContext _actorContext = new();
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly FakeTimeProvider _clock = new(TestData.Now);

    public PipelineTests() =>
        _inner.HandleAsync(Arg.Any<TestCommand>(), Arg.Any<CancellationToken>()).Returns("handled");

    [Fact]
    public void The_decorators_run_in_the_documented_order()
    {
        PipelineDefinition.CommandDecorators.ShouldBe(
        [
            typeof(LoggingCommandDecorator<,>),
            typeof(RateLimitingCommandDecorator<,>),
            typeof(AuthorizationCommandDecorator<,>),
            typeof(ValidationCommandDecorator<,>),
            typeof(TransactionDecorator<,>),
        ]);
        PipelineDefinition.QueryDecorators.ShouldBe(
        [
            typeof(LoggingQueryDecorator<,>),
            typeof(RateLimitingQueryDecorator<,>),
            typeof(AuthorizationQueryDecorator<,>),
            typeof(ValidationQueryDecorator<,>),
        ]);
    }

    [Fact]
    public async Task Logging_passes_the_result_on_unchanged()
    {
        var decorator = new LoggingCommandDecorator<TestCommand, string>(_inner, NullLoggerFactory.Instance, new FakeTimeProvider());

        var result = await decorator.HandleAsync(ValidCommand, TestContext.Current.CancellationToken);

        result.Value.ShouldBe("handled");
    }

    [Fact]
    public async Task Rate_limiting_counts_every_command_of_a_user_as_a_write()
    {
        var limiter = Substitute.For<IRateLimiter>();
        limiter.TryAcquire(RateLimitClass.Writes, Arg.Any<string>()).Returns(RateLimitDecision.Refused(TimeSpan.FromSeconds(7)));
        _actorContext.Set(TestData.BrowserActor(TestData.SuperAdmin()));
        var decorator = new RateLimitingCommandDecorator<TestCommand, string>(_inner, _actorContext, _policies, limiter);

        var result = await decorator.HandleAsync(ValidCommand, TestContext.Current.CancellationToken);

        result.Error.Code.ShouldBe(Errors.RateLimitExceeded.Code);
        result.Error.RetryAfter.ShouldBe(TimeSpan.FromSeconds(7));
        await _inner.DidNotReceiveWithAnyArgs().HandleAsync(default!, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Rate_limiting_leaves_requests_without_a_user_to_the_HTTP_layer()
    {
        var limiter = Substitute.For<IRateLimiter>();
        var decorator = new RateLimitingCommandDecorator<TestCommand, string>(_inner, _actorContext, _policies, limiter);

        await decorator.HandleAsync(ValidCommand, TestContext.Current.CancellationToken);

        limiter.DidNotReceiveWithAnyArgs().TryAcquire(default, default!);
    }

    [Fact]
    public async Task Authorization_refuses_before_the_handler_runs()
    {
        var decorator = new AuthorizationCommandDecorator<TestCommand, string>(_inner, Authorization(_policies));

        var result = await decorator.HandleAsync(ValidCommand, TestContext.Current.CancellationToken);

        result.Error.ShouldBe(Errors.Unauthenticated);
        await _inner.DidNotReceiveWithAnyArgs().HandleAsync(default!, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task A_project_the_actor_isnt_a_member_of_doesnt_exist_for_them()
    {
        _actorContext.Set(TestData.BrowserActor(TestData.SuperAdmin()));

        var error = await Authorization(ProjectPolicies, access: null).CheckAsync(ProjectCommand, TestContext.Current.CancellationToken);

        error.ShouldBe(Errors.ProjectNotFound);
    }

    [Fact]
    public async Task A_member_without_the_permission_is_forbidden()
    {
        _actorContext.Set(TestData.BrowserActor(TestData.SuperAdmin()));
        var viewer = new ProjectAccess(Guid.NewGuid(), "WEB", ProjectRole.Viewer.Permissions.ToHashSet());

        var error = await Authorization(ProjectPolicies, viewer).CheckAsync(ProjectCommand, TestContext.Current.CancellationToken);

        error.ShouldBe(Errors.Forbidden);
    }

    [Fact]
    public async Task A_member_with_the_permission_passes_their_access_to_the_handler()
    {
        _actorContext.Set(TestData.BrowserActor(TestData.SuperAdmin()));
        var admin = new ProjectAccess(Guid.NewGuid(), "WEB", ProjectRole.Admin.Permissions.ToHashSet());
        var context = new ProjectAccessContext();
        var reader = Substitute.For<IProjectAccessReader>();
        reader.FindAsync(ProjectCommand.Project, Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(admin);
        var authorization = NewAuthorization(ProjectPolicies, reader, context);

        var error = await authorization.CheckAsync(ProjectCommand, TestContext.Current.CancellationToken);

        error.ShouldBeNull();
        context.Access.ShouldBe(admin);
    }

    [Fact]
    public async Task A_project_isnt_looked_up_for_an_actor_who_isnt_signed_in()
    {
        var reader = Substitute.For<IProjectAccessReader>();
        var authorization = NewAuthorization(ProjectPolicies, reader, new ProjectAccessContext());

        var error = await authorization.CheckAsync(ProjectCommand, TestContext.Current.CancellationToken);

        error.ShouldBe(Errors.Unauthenticated);
        await reader.DidNotReceiveWithAnyArgs().FindAsync(default!, default, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task A_system_request_needs_the_system_permission_of_its_policy()
    {
        var user = TestData.RegisteredUser();
        _users.FindAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);
        _actorContext.Set(TestData.BrowserActor(user));

        var error = await Authorization(SystemPolicies).CheckAsync(SystemQuery, TestContext.Current.CancellationToken);

        error.ShouldBe(Errors.SystemPermissionMissing);
        _unitOfWork.DidNotReceiveWithAnyArgs().Record(default!);
    }

    [Fact]
    public async Task A_system_query_records_its_use_of_the_permission_before_it_runs()
    {
        var admin = TestData.SuperAdmin();
        _users.FindAsync(admin.Id, Arg.Any<CancellationToken>()).Returns(admin);
        _actorContext.Set(TestData.BrowserActor(admin));
        _unitOfWork.Open().Returns(Substitute.For<IAsyncDisposable>());

        var error = await Authorization(SystemPolicies).CheckAsync(SystemQuery, TestContext.Current.CancellationToken);

        error.ShouldBeNull();
        _unitOfWork.Received(1).Record(new SystemPermissionUsed("test.listed"));
        await _unitOfWork.Received(1).CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Re_authentication_older_than_15_minutes_is_asked_for_again()
    {
        var admin = TestData.SuperAdmin();
        _users.FindAsync(admin.Id, Arg.Any<CancellationToken>()).Returns(admin);
        _actorContext.Set(TestData.BrowserActor(admin) with { ReauthenticatedAt = TestData.Now - TimeSpan.FromMinutes(15) });

        var error = await Authorization(SystemPolicies).CheckAsync(SystemCommand, TestContext.Current.CancellationToken);

        error.ShouldBe(Errors.ReauthenticationRequired);
    }

    [Fact]
    public async Task Re_authentication_within_15_minutes_counts()
    {
        var admin = TestData.SuperAdmin();
        _users.FindAsync(admin.Id, Arg.Any<CancellationToken>()).Returns(admin);
        _actorContext.Set(TestData.BrowserActor(admin) with { ReauthenticatedAt = TestData.Now - TimeSpan.FromMinutes(14) });

        var error = await Authorization(SystemPolicies).CheckAsync(SystemCommand, TestContext.Current.CancellationToken);

        error.ShouldBeNull();
    }

    [Fact]
    public async Task A_missing_permission_is_reported_before_re_authentication()
    {
        var user = TestData.RegisteredUser();
        _users.FindAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);
        _actorContext.Set(TestData.BrowserActor(user) with { ReauthenticatedAt = TestData.Now - TimeSpan.FromHours(1) });

        var error = await Authorization(SystemPolicies).CheckAsync(SystemCommand, TestContext.Current.CancellationToken);

        error.ShouldBe(Errors.SystemPermissionMissing);
    }

    [Fact]
    public async Task Validation_reports_every_invalid_field_by_its_JSON_name()
    {
        IValidator<TestCommand>[] validators = [new TestCommandValidator()];
        var decorator = new ValidationCommandDecorator<TestCommand, string>(_inner, validators);

        var result = await decorator.HandleAsync(new TestCommand("", "abcd"), TestContext.Current.CancellationToken);

        result.Error.Code.ShouldBe(Errors.ValidationFailed.Code);
        result.Error.FieldErrors.ShouldNotBeNull();
        result.Error.FieldErrors["name"].ShouldBe([new FieldError("required", "Required.")]);
        result.Error.FieldErrors["otherField"].ShouldBe([new FieldError("too_long", "At most 3 characters.")]);
        await _inner.DidNotReceiveWithAnyArgs().HandleAsync(default!, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task The_transaction_step_opens_the_unit_of_work_and_closes_it_afterwards()
    {
        List<string> calls = [];
        var unitOfWork = Substitute.For<IUnitOfWork>();
        unitOfWork.Open().Returns(_ =>
        {
            calls.Add("open");
            return new RecordingScope(calls);
        });
        _inner.HandleAsync(ValidCommand, Arg.Any<CancellationToken>()).Returns(_ =>
        {
            calls.Add("handle");
            return "handled";
        });
        var decorator = new TransactionDecorator<TestCommand, string>(_inner, unitOfWork);

        await decorator.HandleAsync(ValidCommand, TestContext.Current.CancellationToken);

        calls.ShouldBe(["open", "handle", "close"]);
    }

    [Fact]
    public async Task A_busy_server_becomes_an_error_with_a_retry_time()
    {
        var unitOfWork = Substitute.For<IUnitOfWork>();
        unitOfWork.Open().Returns(Substitute.For<IAsyncDisposable>());
        _inner.HandleAsync(Arg.Any<TestCommand>(), Arg.Any<CancellationToken>())
            .Returns<Task<Result<string>>>(_ => throw new ServerBusyException { RetryAfter = TimeSpan.FromSeconds(3) });
        var decorator = new TransactionDecorator<TestCommand, string>(_inner, unitOfWork);

        var result = await decorator.HandleAsync(ValidCommand, TestContext.Current.CancellationToken);

        result.Error.Code.ShouldBe(Errors.ServerBusy.Code);
        result.Error.RetryAfter.ShouldBe(TimeSpan.FromSeconds(3));
    }

    private static readonly TestProjectCommand ProjectCommand = new("WEB");

    private static readonly PolicyRegistry ProjectPolicies = PolicyRegistry.FromTypes([typeof(TestProjectCommandHandler)]);

    private static readonly TestSystemQuery SystemQuery = new();

    private static readonly TestSystemCommand SystemCommand = new();

    private static readonly PolicyRegistry SystemPolicies =
        PolicyRegistry.FromTypes([typeof(TestSystemQueryHandler), typeof(TestSystemCommandHandler)]);

    private RequestAuthorization Authorization(PolicyRegistry policies, ProjectAccess? access = null)
    {
        var reader = Substitute.For<IProjectAccessReader>();
        reader.FindAsync(Arg.Any<ProjectLocator>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(access);
        return NewAuthorization(policies, reader, new ProjectAccessContext());
    }

    private RequestAuthorization NewAuthorization(PolicyRegistry policies, IProjectAccessReader reader, ProjectAccessContext context) =>
        new(policies, _actorContext, new SetupMode(new FakeSecrets()), reader, context, _users, _unitOfWork, _clock);

    private sealed class RecordingScope(List<string> calls) : IAsyncDisposable
    {
        public ValueTask DisposeAsync()
        {
            calls.Add("close");
            return ValueTask.CompletedTask;
        }
    }
}
