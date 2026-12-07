// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Contracts;
using Flowe.Application.Tasks.CreateTask;
using Flowe.Application.Tasks.UpdateTask;

namespace Flowe.Application.Tests.Tasks;

/// <summary>Requirements §8.3 and §5.5: every invalid field of a new or edited task is reported, by its name in the body.</summary>
public sealed class TaskValidatorTests
{
    [Fact]
    public async Task A_new_task_needs_only_a_title() =>
        (await ValidateNew(new NewTask(Guid.NewGuid(), "Pricing page copy", null, null, null))).ShouldBeEmpty();

    [Fact]
    public async Task Every_invalid_field_of_a_new_task_is_reported_at_once() =>
        (await ValidateNew(new NewTask(Guid.NewGuid(), "  ", new string('x', 50_001), (Priority)9, null))).ShouldBe(
        [
            ("Title", "required"),
            ("Description", "too_long"),
            ("Priority", "EnumValidator"),
        ],
        ignoreOrder: true);

    [Fact]
    public async Task A_title_is_a_single_line() =>
        (await ValidateNew(new NewTask(Guid.NewGuid(), "Two\nlines", null, null, null))).ShouldBe([("Title", "invalid_characters")]);

    [Fact]
    public async Task An_edit_may_leave_every_field_out() =>
        (await ValidateEdit(new TaskChanges(null, null, null, default, null))).ShouldBeEmpty();

    [Fact]
    public async Task An_edit_may_clear_the_description_and_the_due_date() =>
        (await ValidateEdit(new TaskChanges(null, "", null, new PatchValue<DateTimeOffset?>(null), 3))).ShouldBeEmpty();

    [Fact]
    public async Task Every_invalid_field_of_an_edit_is_reported_at_once() =>
        (await ValidateEdit(new TaskChanges(new string('x', 201), new string('x', 50_001), (Priority)9, default, 0))).ShouldBe(
        [
            ("Title", "too_long"),
            ("Description", "too_long"),
            ("Priority", "EnumValidator"),
            ("Version", "out_of_range"),
        ],
        ignoreOrder: true);

    private static async Task<(string Field, string Code)[]> ValidateNew(NewTask task)
    {
        var result = await new CreateTaskValidator().ValidateAsync(new CreateTask("WEB", task), TestContext.Current.CancellationToken);
        return [.. result.Errors.Select(error => (error.PropertyName, error.ErrorCode))];
    }

    private static async Task<(string Field, string Code)[]> ValidateEdit(TaskChanges changes)
    {
        var result = await new UpdateTaskValidator().ValidateAsync(new UpdateTask("WEB-1", changes), TestContext.Current.CancellationToken);
        return [.. result.Errors.Select(error => (error.PropertyName, error.ErrorCode))];
    }
}
