// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Boards;
using Flowe.Application.Boards.GetBoard;
using Flowe.Application.Columns.CreateColumn;
using Flowe.Application.Columns.DeleteColumn;
using Flowe.Application.Columns.SetSortMode;
using Flowe.Application.Columns.UpdateColumn;
using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Invites.CreateInviteLink;
using Flowe.Application.Members;
using Flowe.Application.Members.AcceptInvitation;
using Flowe.Application.Members.InviteMember;
using Flowe.Application.Projects;
using Flowe.Application.Projects.CreateProject;
using Flowe.Application.Projects.RecordProjectOpened;
using Flowe.Application.Projects.SetFavorite;
using Flowe.Application.Registration.Register;
using Flowe.Application.Setup;
using Flowe.Application.Setup.CompleteSetup;
using Flowe.Application.Tags;
using Flowe.Application.Tags.CreateTag;
using Flowe.Application.Tags.DeleteTag;
using Flowe.Application.Tasks;
using Flowe.Application.Tasks.CreateTask;
using Flowe.Application.Tasks.DeleteTask;
using Flowe.Application.Users;
using Microsoft.Extensions.Logging;

namespace Flowe.Application.Demo;

/// <summary>
/// Step 6 of the startup sequence in demo mode (requirements §4.6, ADR 0046): on an installation
/// that isn't set up yet, completes setup and enters the sample data through the users' own
/// operations, each through the pipeline as the demo user who would have done it. Then, and on
/// every later start, logs the demo accounts.
/// </summary>
public sealed partial class DemoStartup(
    ISystemSettingsRepository settings,
    IUserRepository users,
    SetupMode setupMode,
    IRequestRunner requests,
    TimeProvider timeProvider,
    ILogger<DemoStartup> logger)
{
    private const int InviteLinkDays = 30;
    private static readonly TimeOnly DueTime = new(17, 0);

    private readonly Dictionary<string, Guid> _userIds = [];

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        if (await settings.IsSetupCompletedAsync(cancellationToken))
        {
            LogAlreadySetUp(logger, DemoAccounts.Summary, DemoAccounts.Password);
            return;
        }

        await CreateAccountsAsync(cancellationToken);
        foreach (var project in DemoContent.Projects)
        {
            await CreateProjectAsync(project, cancellationToken);
        }

        foreach (var personal in DemoContent.PersonalSettings)
        {
            await ApplyPersonalSettingsAsync(personal, cancellationToken);
        }

        foreach (var deletion in DemoContent.Trash)
        {
            await DeleteAsync(deletion, cancellationToken);
        }

        LogSampleDataAdded(logger, DemoAccounts.Summary, DemoAccounts.Password);
    }

    /// <summary>
    /// The Super Admin completes setup; the others register with the Super Admin's invite links. One more link
    /// stays unused, for the admin area's Invites section.
    /// </summary>
    private async Task CreateAccountsAsync(CancellationToken cancellationToken)
    {
        var superAdmin = DemoAccounts.John;
        Expect(
            await requests.SendAsync<CompleteSetup, Unit>(
                new CompleteSetup(setupMode.Enter(), superAdmin.Username, superAdmin.DisplayName, DemoAccounts.Password, superAdmin.TimeZone),
                null,
                cancellationToken),
            "Completing setup");
        await RememberIdAsync(superAdmin, cancellationToken);

        foreach (var account in DemoAccounts.All.Skip(1))
        {
            var link = await CreateInviteLinkAsync(cancellationToken);
            Expect(
                await requests.SendAsync<Register, Unit>(
                    new Register(account.Username, account.DisplayName, DemoAccounts.Password, account.TimeZone, link.Token),
                    null,
                    cancellationToken),
                $"Registering {account.Username}");
            await RememberIdAsync(account, cancellationToken);
        }

        await CreateInviteLinkAsync(cancellationToken);
    }

    private async Task<CreatedInviteLink> CreateInviteLinkAsync(CancellationToken cancellationToken) =>
        Expect(
            await requests.SendAsync<CreateInviteLink, CreatedInviteLink>(
                new CreateInviteLink(InviteLinkDays),
                ActorOf(DemoAccounts.John),
                cancellationToken),
            "Creating an invite link");

    private async Task CreateProjectAsync(DemoProject project, CancellationToken cancellationToken)
    {
        var owner = ActorOf(project.Owner);
        Expect(
            await requests.SendAsync<CreateProject, ProjectSummary>(
                new CreateProject(
                    project.Name,
                    project.Key,
                    project.Description,
                    project.Color,
                    [.. project.ProjectTags.Select(tag => new NewProjectTagInput(tag.Name, tag.Color))]),
                owner,
                cancellationToken),
            $"Creating the project {project.Key}");

        foreach (var column in project.AddedColumns)
        {
            var added = Expect(
                await requests.SendAsync<CreateColumn, BoardColumn>(new CreateColumn(project.Key), owner, cancellationToken),
                $"Adding a column to {project.Key}");
            Expect(
                await requests.SendAsync<UpdateColumn, BoardColumn>(
                    new UpdateColumn(project.Key, added.Id, new ColumnChanges(column.Name, column.Color, added.Version)),
                    owner,
                    cancellationToken),
                $"Naming the column {column.Name} of {project.Key}");
        }

        Dictionary<string, Guid> tags = [];
        foreach (var tag in project.Tags)
        {
            var created = Expect(
                await requests.SendAsync<CreateTag, TagSummary>(new CreateTag(project.Key, new NewTag(tag.Name, tag.Color)), owner, cancellationToken),
                $"Creating the tag {tag.Name} in {project.Key}");
            tags[tag.Name] = created.Id;
        }

        foreach (var member in project.Members)
        {
            var invitation = await InviteAsync(project, member, cancellationToken);
            Expect(
                await requests.SendAsync<AcceptInvitation, ProjectSummary>(
                    new AcceptInvitation(invitation.Id),
                    ActorOf(member.Account),
                    cancellationToken),
                $"{member.Account.Username} accepting the invitation to {project.Key}");
        }

        foreach (var invitation in project.Invitations)
        {
            await InviteAsync(project, invitation, cancellationToken);
        }

        var board = Expect(
            await requests.QueryAsync<GetBoard, Board>(new GetBoard(project.Key), owner, cancellationToken),
            $"Opening the board of {project.Key}");
        var columns = board.Columns.ToDictionary(column => column.Name, column => column.Id);

        // Each task is created at the top of its column, so the bottom one goes first.
        foreach (var task in project.Tasks.Reverse())
        {
            await CreateTaskAsync(project, task, columns[task.Column], tags, cancellationToken);
        }
    }

    /// <summary>The boards are opened one after the other, so the last one opened is the most recent.</summary>
    private async Task ApplyPersonalSettingsAsync(DemoPersonalSettings personal, CancellationToken cancellationToken)
    {
        var actor = ActorOf(personal.Account);
        var user = personal.Account.Username;
        foreach (var key in personal.Opened)
        {
            Expect(
                await requests.SendAsync<RecordProjectOpened, Unit>(new RecordProjectOpened(key), actor, cancellationToken),
                $"{user} opening {key}");
        }

        foreach (var key in personal.Favorites)
        {
            Expect(
                await requests.SendAsync<SetFavorite, Unit>(new SetFavorite(key, Favorite: true), actor, cancellationToken),
                $"{user} starring {key}");
        }

        foreach (var sort in personal.SortModes)
        {
            var board = Expect(
                await requests.QueryAsync<GetBoard, Board>(new GetBoard(sort.ProjectKey), actor, cancellationToken),
                $"{user} opening the board of {sort.ProjectKey}");
            var columnId = board.Columns.Single(column => column.Name == sort.Column).Id;
            Expect(
                await requests.SendAsync<SetSortMode, Unit>(new SetSortMode(sort.ProjectKey, columnId, sort.Mode), actor, cancellationToken),
                $"{user} sorting {sort.Column} of {sort.ProjectKey}");
        }
    }

    /// <summary>Moves a task, tag or column to the trash, as its deleter would on the board.</summary>
    private async Task DeleteAsync(DemoDeletion deletion, CancellationToken cancellationToken)
    {
        var actor = ActorOf(deletion.By);
        var step = $"{deletion.By.Username} deleting {deletion.Task ?? deletion.Tag ?? deletion.Column} in {deletion.ProjectKey}";
        var board = Expect(
            await requests.QueryAsync<GetBoard, Board>(new GetBoard(deletion.ProjectKey), actor, cancellationToken),
            step);
        var deleted = deletion switch
        {
            { Task: { } title } => await requests.SendAsync<DeleteTask, Unit>(
                new DeleteTask(board.Tasks.Single(task => task.Title == title).Key),
                actor,
                cancellationToken),
            { Tag: { } name } => await requests.SendAsync<DeleteTag, Unit>(
                new DeleteTag(deletion.ProjectKey, board.Tags.Single(tag => tag.Name == name).Id),
                actor,
                cancellationToken),
            { Column: { } name } => await requests.SendAsync<DeleteColumn, Unit>(
                new DeleteColumn(deletion.ProjectKey, board.Columns.Single(column => column.Name == name).Id),
                actor,
                cancellationToken),
            _ => throw new InvalidOperationException("A deletion names a task, a tag or a column."),
        };
        Expect(deleted, step);
    }

    private async Task<PendingInvitation> InviteAsync(DemoProject project, DemoMember member, CancellationToken cancellationToken) =>
        Expect(
            await requests.SendAsync<InviteMember, PendingInvitation>(
                new InviteMember(project.Key, new NewInvitation(_userIds[member.Account.Username], member.Role)),
                ActorOf(project.Owner),
                cancellationToken),
            $"Inviting {member.Account.Username} to {project.Key}");

    private async Task CreateTaskAsync(
        DemoProject project,
        DemoTask task,
        Guid columnId,
        Dictionary<string, Guid> tags,
        CancellationToken cancellationToken)
    {
        var assignees = task.Assignees ?? [];
        var creator = assignees.Count > 0 ? assignees[0] : project.Owner;
        Expect(
            await requests.SendAsync<CreateTask, TaskDetail>(
                new CreateTask(
                    project.Key,
                    new NewTask(
                        columnId,
                        task.Title,
                        task.Description,
                        task.Priority,
                        task.DueInDays is { } days ? DueAt(days, project.Owner.TimeZone) : null,
                        [.. assignees.Select(assignee => _userIds[assignee.Username])],
                        [.. (task.Tags ?? []).Select(name => tags[name])])),
                ActorOf(creator),
                cancellationToken),
            $"Creating the task \"{task.Title}\" in {project.Key}");
    }

    /// <summary>17:00 in the time zone, the given number of days from today there.</summary>
    private DateTimeOffset DueAt(int days, string timeZone)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(timeZone);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), zone).DateTime);
        var due = today.AddDays(days).ToDateTime(DueTime);
        return new DateTimeOffset(due, zone.GetUtcOffset(due));
    }

    private Actor ActorOf(DemoAccount account) =>
        Actor.DemoUser(_userIds[account.Username], timeProvider.GetUtcNow(), account.TimeZone);

    private async Task RememberIdAsync(DemoAccount account, CancellationToken cancellationToken)
    {
        var user = await users.FindBySignInNameAsync(account.Username, cancellationToken)
            ?? throw new InvalidOperationException($"Demo mode: the account {account.Username} wasn't created.");
        _userIds[account.Username] = user.Id;
    }

    /// <summary>The sample data obeys every rule, so a refusal is a bug in it, and stops the start.</summary>
    private static T Expect<T>(Result<T> result, string step) =>
        result.IsSuccess
            ? result.Value
            : throw new InvalidOperationException($"Demo mode: {step} failed with {result.Error.Code}: {result.Error.Message}");

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "===== DEMO MODE ===== Sample data added. Sign in as {Accounts}, each with the password {Password} =====")]
    private static partial void LogSampleDataAdded(ILogger logger, string accounts, string password);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "===== DEMO MODE ===== This installation was already set up, so no sample data was added. If demo mode set it up, "
            + "sign in as {Accounts}, each with the password {Password} =====")]
    private static partial void LogAlreadySetUp(ILogger logger, string accounts, string password);
}
