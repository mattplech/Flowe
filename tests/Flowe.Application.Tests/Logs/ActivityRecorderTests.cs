// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Logs;
using Flowe.Application.Tests.Fakes;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;

namespace Flowe.Application.Tests.Logs;

/// <summary>Requirements §10.1: who acted, through which channel, and what changed, except description text.</summary>
public sealed class ActivityRecorderTests
{
    private readonly ActorContext _actorContext = new();
    private readonly IActivityLog _activityLog = Substitute.For<IActivityLog>();
    private readonly ActivityRecorder _recorder;
    private ActivityLogEntry? _entry;

    public ActivityRecorderTests()
    {
        _activityLog.When(log => log.Add(Arg.Any<ActivityLogEntry>())).Do(call => _entry = call.Arg<ActivityLogEntry>());
        _recorder = new ActivityRecorder(_actorContext, _activityLog, new FakeTimeProvider(TestData.Now));
    }

    [Fact]
    public void Records_the_actor_with_the_channel_and_client_name()
    {
        var actor = TestData.BrowserActor(TestData.SuperAdmin()) with { Channel = AccessChannel.Mcp, ClientName = "Claude" };
        _actorContext.Set(actor);
        var projectId = Guid.NewGuid();
        var taskId = Guid.NewGuid();

        _recorder.Record(projectId, "task.moved", new ActivityTarget("task", taskId, "WEB-42"), taskId);

        _entry.ShouldNotBeNull();
        _entry.OccurredAt.ShouldBe(TestData.Now);
        _entry.ProjectId.ShouldBe(projectId);
        _entry.ActorUserId.ShouldBe(actor.UserId);
        _entry.ActorChannel.ShouldBe(AccessChannel.Mcp);
        _entry.ActorClientName.ShouldBe("Claude");
        _entry.TaskId.ShouldBe(taskId);
        _entry.TargetLabel.ShouldBe("WEB-42");
        _entry.Changes.ShouldBeNull();
    }

    [Fact]
    public void Records_changed_fields_but_never_the_text_of_descriptions()
    {
        _actorContext.Set(TestData.BrowserActor(TestData.SuperAdmin()));

        _recorder.Record(
            Guid.NewGuid(),
            "task.updated",
            new ActivityTarget("task", Guid.NewGuid(), "WEB-42"),
            changes: [new FieldChange("title", "Old", "New"), FieldChange.WithoutValues("description")]);

        _entry!.Changes.ShouldBe(
            """[{"field":"title","oldValue":"Old","newValue":"New","valuesOmitted":false},{"field":"description","oldValue":null,"newValue":null,"valuesOmitted":true}]""");
    }

    [Fact]
    public void Project_changes_always_have_an_actor() =>
        Should.Throw<InvalidOperationException>(() =>
            _recorder.Record(Guid.NewGuid(), "task.moved", new ActivityTarget("task", Guid.NewGuid(), "WEB-42")));
}
