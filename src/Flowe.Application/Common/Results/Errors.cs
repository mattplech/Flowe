// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Columns;
using Flowe.Domain.Common;
using Flowe.Domain.Invites;
using Flowe.Domain.Projects;
using Flowe.Domain.Settings;
using Flowe.Domain.Tags;
using Flowe.Domain.Tasks;

namespace Flowe.Application.Common.Results;

/// <summary>
/// The catalog of error codes: the one place they are defined, published in the OpenAPI document
/// (architecture: Application core, Results and errors). Codes never change once released.
/// </summary>
public static class Errors
{
    // Declared first: the definitions below add themselves to it as they are initialized.
    private static readonly List<Error> Catalog = [];

    public static Error ValidationFailed { get; } =
        Define("validation.failed", ErrorKind.Validation, "One or more fields are invalid.");

    /// <summary>A body that isn't JSON of the expected shape, so its fields can't even be checked.</summary>
    public static Error MalformedRequest { get; } =
        Define("request.malformed", ErrorKind.Validation, "The request isn't valid JSON of the expected shape.");

    public static Error Unauthenticated { get; } =
        Define("auth.unauthenticated", ErrorKind.Unauthenticated, "Sign in to continue.");

    /// <summary>The one answer to every failed sign-in, so it reveals nothing (requirements §6.4).</summary>
    public static Error SignInFailed { get; } =
        Define("auth.sign_in_failed", ErrorKind.Unauthenticated, "The username or password is wrong.");

    public static Error ChannelNotAllowed { get; } =
        Define("access.channel_not_allowed", ErrorKind.ChannelNotAllowed, "This operation isn't available through this channel.");

    /// <summary>The actor's project role lacks the permission the operation needs (requirements §7.2).</summary>
    public static Error Forbidden { get; } =
        Define("access.forbidden", ErrorKind.Forbidden, "Your role in this project doesn't allow this.");

    /// <summary>The actor's system role lacks the system permission the operation needs (requirements §6.7).</summary>
    public static Error SystemPermissionMissing => Forbidden with { Message = "Your system role doesn't allow this." };

    /// <summary>
    /// The user last confirmed their identity more than 15 minutes ago (requirements §6.4). The web
    /// app asks for the password and sends the request again.
    /// </summary>
    public static Error ReauthenticationRequired { get; } =
        Define("auth.reauthentication_required", ErrorKind.Forbidden, "Confirm it's you: this needs your password.");

    public static Error CsrfTokenInvalid { get; } =
        Define("csrf.token_invalid", ErrorKind.Forbidden, "The request's X-CSRF-Token header is missing or doesn't match the session.");

    public static Error CrossOriginRequest { get; } =
        Define("csrf.cross_origin", ErrorKind.Forbidden, "Requests that change something must come from Flowe's own pages, or carry a token.");

    public static Error SetupRequired { get; } =
        Define("setup.required", ErrorKind.Conflict, "Flowe hasn't been set up yet. Complete setup first.");

    public static Error SetupAlreadyCompleted { get; } = Define(SystemSettings.SetupAlreadyCompleted, ErrorKind.Conflict);

    /// <summary>
    /// The username, or an old username that still works as a sign-in name, belongs to another
    /// account (requirements §6.1). Reported on the field, like any other invalid value.
    /// </summary>
    public static Error UsernameTaken { get; } = DefineFieldError(
        "user.username_taken",
        "username",
        new FieldError("taken", "This username is taken. Try another one."));

    /// <summary>
    /// Registration needs a usable invite link, and there is none. Missing, expired, used and
    /// revoked links get this same answer, so it never tells which (requirements §6.3).
    /// </summary>
    public static Error RegistrationByInvitationOnly { get; } = Define(
        "registration.invitation_only",
        ErrorKind.Forbidden,
        "Registration is by invitation only. To create an account, you need an invite link from someone who manages invites on this Flowe.");

    /// <summary>The invite link doesn't exist: it never did, or it has been revoked.</summary>
    public static Error InviteLinkNotFound { get; } =
        Define("invite.not_found", ErrorKind.NotFound, "There is no such invite link. It may have been revoked.");

    public static Error InviteLinkAlreadyUsed { get; } = Define(InviteLink.AlreadyUsed, ErrorKind.Conflict);

    /// <summary>
    /// The key is in use or was used by a project that has been deleted. It says nothing more, so
    /// checking a key reveals no project (requirements §7.1).
    /// </summary>
    public static Error ProjectKeyUnavailable { get; } =
        Define("project.key_unavailable", ErrorKind.Conflict, "This key isn't available.");

    public static Error ProjectLimitReached { get; } =
        Define("project.limit_reached", ErrorKind.Conflict, "You already own the most projects allowed. Delete one of them or transfer its ownership to create another.");

    /// <summary>
    /// The project doesn't exist, or the actor can't view it: the two look the same, so a request
    /// reveals nothing about projects the actor can't see (requirements §11).
    /// </summary>
    public static Error ProjectNotFound { get; } =
        Define("project.not_found", ErrorKind.NotFound, "There is no such project, or you can't view it.");

    public static Error ColumnNotFound { get; } =
        Define("column.not_found", ErrorKind.NotFound, "The project has no such column. It may have been deleted.");

    public static Error ColumnLimitReached { get; } = Define(ProjectColumns.LimitReached, ErrorKind.Conflict);

    public static Error ColumnNameTaken { get; } = Define(ProjectColumns.NameTaken, ErrorKind.Conflict);

    /// <summary>A column in the trash has the name; the web app offers to restore it (requirements §8.2).</summary>
    public static Error ColumnNameInTrash { get; } = Define(ProjectColumns.NameInTrash, ErrorKind.Conflict);

    public static Error DoneColumnNotDeletable { get; } = Define(Column.DoneColumnNotDeletable, ErrorKind.Conflict);

    public static Error DoneColumnNotMovable { get; } = Define(Column.DoneColumnNotMovable, ErrorKind.Conflict);

    public static Error DoneColumnColorFixed { get; } = Define(Column.DoneColumnColorFixed, ErrorKind.Conflict);

    /// <summary>The project has no such task, or it has been deleted. A task key of another project names that project instead.</summary>
    public static Error TaskNotFound { get; } =
        Define("task.not_found", ErrorKind.NotFound, "The project has no such task. It may have been deleted.");

    /// <summary>
    /// The task's own column is in the trash too, so it can't return there alone: the column is
    /// restored first, or the task goes to another column (requirements §8.8).
    /// </summary>
    public static Error TaskColumnInTrash { get; } = Define(
        "task.column_in_trash",
        ErrorKind.Conflict,
        "The task's column is in the trash too. Restore the column first, or restore the task to a column on the board.");

    /// <summary>The project holds the most tasks allowed, trash included (requirements §14.5).</summary>
    public static Error TaskLimitReached { get; } =
        Define("project.task_limit_reached", ErrorKind.Conflict, "This project has the most tasks allowed. Delete some to add more.");

    /// <summary>The project has no such tag, or it has been deleted.</summary>
    public static Error TagNotFound { get; } =
        Define("tag.not_found", ErrorKind.NotFound, "The project has no such tag. It may have been deleted.");

    public static Error TagNameTaken { get; } = Define(TagCatalog.NameTaken, ErrorKind.Conflict);

    /// <summary>A tag in the trash has the name a tag is renamed to; the web app offers to restore it (requirements §8.6).</summary>
    public static Error TagNameInTrash { get; } = Define(TagCatalog.NameInTrash, ErrorKind.Conflict);

    /// <summary>The project holds the most tags allowed, trash included (architecture: Limits).</summary>
    public static Error TagLimitReached { get; } = Define(TagCatalog.LimitReached, ErrorKind.Conflict);

    /// <summary>The task has the most tags allowed (architecture: Limits).</summary>
    public static Error TaskTagLimitReached { get; } = Define(TaskItem.TagLimitReached, ErrorKind.Conflict);

    public static Error ProjectTagNotFound { get; } = Define(Project.TagNotFound, ErrorKind.NotFound);

    public static Error ProjectTagNameTaken { get; } = Define(Project.TagNameTaken, ErrorKind.Conflict);

    public static Error ProjectTagLimitReached { get; } = Define(Project.TagLimitReached, ErrorKind.Conflict);

    /// <summary>The user isn't a member of the project, or of the project the request is authorized for.</summary>
    public static Error MemberNotFound { get; } = Define(Project.MemberNotFound, ErrorKind.NotFound);

    /// <summary>The invitation doesn't exist, isn't the user's own, or was accepted, declined or revoked meanwhile.</summary>
    public static Error InvitationNotFound { get; } = Define(Project.InvitationNotFound, ErrorKind.NotFound);

    public static Error AlreadyMember { get; } = Define(Project.AlreadyMember, ErrorKind.Conflict);

    public static Error AlreadyInvited { get; } = Define(Project.AlreadyInvited, ErrorKind.Conflict);

    /// <summary>The rank rules of requirements §7.3 refuse the change.</summary>
    public static Error RankNotAllowed { get; } = Define(Project.RankNotAllowed, ErrorKind.Forbidden);

    public static Error OwnerCannotLeave { get; } = Define(Project.OwnerCannotLeave, ErrorKind.Conflict);

    /// <summary>Ownership can only be transferred to another member (requirements §7.1).</summary>
    public static Error AlreadyOwner { get; } = Define(Project.AlreadyOwner, ErrorKind.Conflict);

    /// <summary>There is no active user with the ID: only active users can be invited (requirements §7.4).</summary>
    public static Error UserNotFound { get; } =
        Define("user.not_found", ErrorKind.NotFound, "There is no active user with this ID.");

    /// <summary>The member's role can't be assigned to tasks, as a Viewer's can't (requirements §8.3).</summary>
    public static Error AssigneeNotAssignable { get; } = Define(TaskItem.NotAssignable, ErrorKind.Conflict);

    public static Error AssigneeLimitReached { get; } = Define(TaskItem.AssigneeLimitReached, ErrorKind.Conflict);

    /// <summary>A field edit made on an older version (requirements §9.1). Answers carry the current state.</summary>
    public static Error ConcurrencyConflict { get; } = Define(Versions.Conflict, ErrorKind.ConcurrencyConflict);

    /// <summary>
    /// There is no such file, or it belongs to nothing the actor may see. Replaced and removed
    /// avatars are gone for good.
    /// </summary>
    public static Error FileNotFound { get; } =
        Define("file.not_found", ErrorKind.NotFound, "There is no such file. It may have been replaced or removed.");

    public static Error RateLimitExceeded { get; } =
        Define("rate_limit.exceeded", ErrorKind.RateLimited, "Too many requests. Try again later.");

    public static Error ServerBusy { get; } =
        Define("server.busy", ErrorKind.Busy, "The server is busy. Try again in a moment.");

    public static Error Unexpected { get; } =
        Define("server.error", ErrorKind.Unexpected, "Something went wrong on the server. Report the trace ID if it happens again.");

    /// <summary>Every code in the catalog, for the OpenAPI document and the tests.</summary>
    public static IReadOnlyList<Error> All => Catalog;

    /// <summary>The catalog's error with the given code.</summary>
    /// <exception cref="InvalidOperationException">No error in the catalog has the code.</exception>
    public static Error WithCode(string code) =>
        Catalog.Find(known => known.Code == code)
            ?? throw new InvalidOperationException($"The code {code} isn't in the error catalog.");

    public static Error Validation(IReadOnlyDictionary<string, IReadOnlyList<FieldError>> fieldErrors) =>
        ValidationFailed with { FieldErrors = fieldErrors };

    public static Error Validation(string field, FieldError fieldError) =>
        Validation(new Dictionary<string, IReadOnlyList<FieldError>> { [field] = [fieldError] });

    public static Error RateLimited(TimeSpan retryAfter) => RateLimitExceeded with { RetryAfter = retryAfter };

    public static Error Busy(TimeSpan retryAfter) => ServerBusy with { RetryAfter = retryAfter };

    public static Error Conflict(object current) => ConcurrencyConflict with { Current = current };

    /// <summary>A rule the domain refused. Its code must be in the catalog, which decides its kind.</summary>
    public static Error FromDomain(DomainError error) =>
        Catalog.Find(known => known.Code == error.Code) is { } known
            ? known with { Message = error.Message }
            : throw new InvalidOperationException($"The domain error {error.Code} isn't in the error catalog.");

    private static Error Define(string code, ErrorKind kind, string message)
    {
        var error = new Error(code, message, kind);
        Catalog.Add(error);
        return error;
    }

    /// <summary>A validation error of its own code, for a field rule a unique constraint is the final arbiter of.</summary>
    private static Error DefineFieldError(string code, string field, FieldError fieldError)
    {
        var error = new Error(code, ValidationFailed.Message, ErrorKind.Validation)
        {
            FieldErrors = new Dictionary<string, IReadOnlyList<FieldError>> { [field] = [fieldError] },
        };
        Catalog.Add(error);
        return error;
    }

    private static Error Define(DomainError domainError, ErrorKind kind) =>
        Define(domainError.Code, kind, domainError.Message);
}
