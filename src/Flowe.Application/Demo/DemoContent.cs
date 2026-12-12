// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Contracts;
using static Flowe.Application.Demo.DemoAccounts;

namespace Flowe.Application.Demo;

/// <summary>
/// The sample projects of demo mode (requirements §4.6). Each feature adds what shows it here
/// (requirements §2.5); <see cref="DemoStartup"/> enters it through the users' operations.
/// </summary>
internal static class DemoContent
{
    public const string ToDo = "To Do";
    public const string InProgress = "In Progress";
    public const string Done = "Done";

    public static IReadOnlyList<DemoProject> Projects { get; } =
    [
        new(
            "Website redesign",
            "WEB",
            Color.Blue,
            """
            The public website, rebuilt on the design system the app uses.

            **Goals**

            - Launch before the spring campaign
            - A Lighthouse performance score above 90 on phones
            - WCAG 2.2 AA throughout
            """,
            Owner: John,
            Members: [new(James, RoleName.Admin), new(Priya, RoleName.Member), new(Oliver, RoleName.Member), new(Lena, RoleName.Viewer)],
            Invitations: [],
            AddedColumns: [new("Review", Color.Violet), new("Design review", Color.Rose)],
            ProjectTags: [new("Design", Color.Rose), new("Q1", Color.Blue)],
            Tags:
            [
                new("Content", Color.Green), new("Design", Color.Rose), new("Frontend", Color.Blue), new("Accessibility", Color.Teal),
                new("Performance", Color.Amber), new("Legacy", Color.Slate), new("Experiments", Color.Violet),
            ],
            Tasks:
            [
                new(ToDo, "Write the copy for the pricing page", Priority.High, DueInDays: 5, Assignees: [Priya], Tags: ["Content"]),
                new(
                    ToDo,
                    "Choose an analytics tool that respects privacy",
                    Priority.Normal,
                    DueInDays: 12,
                    Assignees: [James],
                    Tags: ["Performance"],
                    Description: """
                        No cookie banner, so nothing that tracks people across sites.

                        - [x] Plausible
                        - [ ] Matomo, self-hosted
                        - [ ] Umami

                        Decide together with marketing.
                        """),
                new(ToDo, "Add a contact form without cookies", Priority.Low, Assignees: [Oliver], Tags: ["Frontend"]),
                new(ToDo, "Migrate the old blog posts", Priority.Low, Assignees: [Oliver], Tags: ["Content", "Legacy"]),
                new(
                    ToDo,
                    "Plan the content migration",
                    Priority.Normal,
                    Tags: ["Content"],
                    Description: "About 240 pages. List what moves, what is merged and what is retired, with redirects for every old address."),
                new(
                    InProgress,
                    "Build the new navigation header",
                    Priority.High,
                    DueInDays: 2,
                    Assignees: [James],
                    Tags: ["Frontend", "Accessibility"],
                    Description: """
                        **Done when**

                        1. The menu collapses below 768 px
                        2. It works with the keyboard alone
                        3. The current page is marked with `aria-current`
                        """),
                new(InProgress, "Design the blog article layout", Priority.Normal, DueInDays: 7, Assignees: [Priya], Tags: ["Design", "Content"]),
                new(InProgress, "Collapse the navigation into a drawer", Priority.Normal, DueInDays: 3, Assignees: [Oliver], Tags: ["Frontend", "Experiments"]),
                new(
                    InProgress,
                    "Fix the layout shift on the home page",
                    Priority.Critical,
                    DueInDays: -1,
                    Assignees: [Oliver],
                    Tags: ["Performance", "Frontend"],
                    Description: "The hero image has no dimensions, so the text below it jumps once it loads. CLS is 0.31; it should stay under 0.1."),
                new("Review", "Dark theme for the marketing pages", Priority.Normal, DueInDays: 0, Assignees: [James, Priya], Tags: ["Design"]),
                new("Review", "Serve images as AVIF in responsive sizes", Priority.Normal, DueInDays: 1, Assignees: [Oliver], Tags: ["Performance"]),
                new(Done, "Set up the staging environment", Priority.Normal, Assignees: [James]),
                new(Done, "Agree on the color palette and typography", Priority.High, Assignees: [Priya, John], Tags: ["Design"]),
                new(Done, "Set up preview deployments", Priority.Normal, Assignees: [James], Tags: ["Performance"]),
                new("Design review", "Hand off the hero illustration", Priority.Normal, Assignees: [Priya], Tags: ["Design"]),
                new("Design review", "Review the pricing page copy", Priority.High, DueInDays: 2, Assignees: [Priya, John], Tags: ["Content", "Legacy"]),
                new("Design review", "Mock up the 404 page", Priority.Low, Assignees: [James], Tags: ["Design"]),
                new(Done, "Audit the accessibility of the current site", Priority.Normal, Assignees: [Oliver], Tags: ["Accessibility"]),
            ]),
        new(
            "Mobile app",
            "APP",
            Color.Violet,
            "The companion app for iOS and Android. Version 1.0 covers the board, task details and notifications.",
            Owner: James,
            Members: [new(John, RoleName.Admin), new(Priya, RoleName.Member), new(Oliver, RoleName.Member)],
            Invitations: [new(Lena, RoleName.Member)],
            AddedColumns: [new("Testing", Color.Amber)],
            ProjectTags: [new("Mobile", Color.Violet), new("Version 1.0", Color.Teal)],
            Tags: [new("iOS", Color.Slate), new("Android", Color.Green), new("Bug", Color.Rose), new("UX", Color.Violet), new("Beta", Color.Amber)],
            Tasks:
            [
                new(
                    ToDo,
                    "Offline mode for reading boards",
                    Priority.High,
                    DueInDays: 20,
                    Assignees: [Oliver],
                    Tags: ["iOS", "Android"],
                    Description: "Keep the last opened boards on the device, show them read-only without a connection, and say when they were last updated."),
                new(ToDo, "Push notifications for new assignments", Priority.Normal, Assignees: [Priya]),
                new(ToDo, "Widgets for the home screen", Priority.Low, Assignees: [Oliver], Tags: ["iOS", "Beta"]),
                new(ToDo, "Screenshots and description for the app stores", Priority.Low, DueInDays: 25),
                new(InProgress, "Sign-in screen with biometric unlock", Priority.High, DueInDays: 3, Assignees: [James], Tags: ["iOS", "UX"]),
                new(InProgress, "Swipe to move a card to another column", Priority.Normal, Assignees: [Oliver, Priya], Tags: ["UX"]),
                new(
                    "Testing",
                    "Crash when rotating the task detail screen",
                    Priority.Critical,
                    DueInDays: -2,
                    Assignees: [James],
                    Tags: ["Bug", "Android"],
                    Description: """
                        **Steps to reproduce**

                        1. Open any task
                        2. Start editing the description
                        3. Rotate the phone

                        Happens on Android 15 only.
                        """),
                new("Testing", "Pull to refresh on the board", Priority.Low, Assignees: [Priya], Tags: ["UX", "Beta"]),
                new(Done, "Project setup with CI builds for both platforms", Priority.Normal, Assignees: [James]),
                new(Done, "Choose the navigation library", Priority.Low, Assignees: [Oliver]),
            ]),
        new(
            "Product launch",
            "LAUNCH",
            Color.Amber,
            "Everything for the launch of version 2.0: the announcement, the press kit, the webinar and social media.",
            Owner: Priya,
            Members: [new(Oliver, RoleName.Admin), new(John, RoleName.Member), new(Lena, RoleName.Member), new(James, RoleName.Viewer)],
            Invitations: [],
            AddedColumns: [new("Ideas", Color.Teal)],
            ProjectTags: [new("Marketing", Color.Amber), new("Q1", Color.Blue)],
            Tags: [new("Press", Color.Violet), new("Social", Color.Teal), new("Video", Color.Rose)],
            Tasks:
            [
                new(ToDo, "Record the product demo video", Priority.High, DueInDays: 10, Assignees: [Lena], Tags: ["Video"]),
                new(
                    ToDo,
                    "Prepare the press kit",
                    Priority.Normal,
                    DueInDays: 14,
                    Assignees: [Oliver],
                    Tags: ["Press"],
                    Description: """
                        - Logo in light and dark versions
                        - Screenshots of the board and the task dialog
                        - A one-page fact sheet
                        - Contacts for interviews
                        """),
                new(ToDo, "Schedule the social media posts", Priority.Low, Assignees: [Lena], Tags: ["Social"]),
                new(InProgress, "Write the launch announcement", Priority.High, DueInDays: 4, Assignees: [Priya, John], Tags: ["Press", "Social"]),
                new(InProgress, "Organize the launch webinar", Priority.Normal, DueInDays: 18, Assignees: [Oliver], Tags: ["Video"]),
                new("Ideas", "Throw a launch party at the office", Priority.Low, Assignees: [Lena]),
                new("Ideas", "Go on a podcast tour", Priority.Normal, Assignees: [Lena], Tags: ["Press"]),
                new(Done, "Pick the launch date", Priority.Normal, Assignees: [Priya]),
                new(Done, "Collect quotes from customers", Priority.Normal, Assignees: [Lena]),
            ]),
        new(
            "Office move",
            "OFFICE",
            Color.Teal,
            "Moving the team to the new office on the third floor.",
            Owner: Oliver,
            Members: [new(Lena, RoleName.Admin)],
            Invitations: [new(John, RoleName.Member)],
            AddedColumns: [],
            ProjectTags: [new("Internal", Color.Slate)],
            Tags: [new("Furniture", Color.Teal)],
            Tasks:
            [
                new(ToDo, "Order standing desks", Priority.Normal, DueInDays: 6, Assignees: [Lena], Tags: ["Furniture"]),
                new(ToDo, "Book the movers", Priority.High, DueInDays: 2, Assignees: [Oliver]),
                new(InProgress, "Plan the seating", Priority.Low, Assignees: [Lena]),
                new(Done, "Sign the lease", Priority.Critical, Assignees: [Oliver]),
            ]),
    ];

    /// <summary>
    /// What goes to the trash once the projects are filled, in this order, for the trash view
    /// (requirements §8.8): tasks of several columns, the done column's included, and tags deleted
    /// by Members and Admins; in the Website redesign a column whose tasks went with it, after one
    /// of them was deleted on its own, which only users with ManageColumns see there; a tag that
    /// a task in the trash still carries; and trash in two other projects.
    /// </summary>
    public static IReadOnlyList<DemoDeletion> Trash { get; } =
    [
        new("WEB", Priya, Task: "Migrate the old blog posts"),
        new("WEB", Oliver, Task: "Collapse the navigation into a drawer"),
        new("WEB", James, Task: "Set up preview deployments"),
        new("WEB", Priya, Task: "Mock up the 404 page"),
        new("WEB", Priya, Tag: "Legacy"),
        new("WEB", Oliver, Tag: "Experiments"),
        new("WEB", James, Column: "Design review"),
        new("APP", James, Task: "Widgets for the home screen"),
        new("APP", John, Tag: "Beta"),
        new("LAUNCH", Oliver, Column: "Ideas"),
    ];

    /// <summary>Favorites, recently opened projects and a sorted column, for the home page and the board.</summary>
    public static IReadOnlyList<DemoPersonalSettings> PersonalSettings { get; } =
    [
        new(
            John,
            Favorites: ["WEB", "LAUNCH"],
            Opened: ["LAUNCH", "APP", "WEB"],
            SortModes: [new("WEB", InProgress, SortMode.DueDate)]),
        new(Priya, Favorites: ["LAUNCH"], Opened: ["WEB", "APP", "LAUNCH"], SortModes: []),
    ];
}

/// <summary>A sample project, created by its Owner.</summary>
/// <param name="Name">The project's name.</param>
/// <param name="Key">The project key its Owner types.</param>
/// <param name="Color">The project's color.</param>
/// <param name="Description">The description, as Markdown.</param>
/// <param name="Owner">Who creates the project, and so becomes its Owner.</param>
/// <param name="Members">Members who accept their invitation.</param>
/// <param name="Invitations">Invitations left pending.</param>
/// <param name="AddedColumns">Columns added to "To Do", "In Progress" and "Done", in order, before the done column.</param>
/// <param name="ProjectTags">The project tags the project is created with.</param>
/// <param name="Tags">The tags of its tasks, which the Owner creates in this order.</param>
/// <param name="Tasks">The tasks, column by column, each column's from the top.</param>
internal sealed record DemoProject(
    string Name,
    string Key,
    Color Color,
    string Description,
    DemoAccount Owner,
    IReadOnlyList<DemoMember> Members,
    IReadOnlyList<DemoMember> Invitations,
    IReadOnlyList<DemoColumn> AddedColumns,
    IReadOnlyList<DemoTag> ProjectTags,
    IReadOnlyList<DemoTag> Tags,
    IReadOnlyList<DemoTask> Tasks);

/// <summary>
/// What one account has made its own (requirements §8.4, §13.8): the projects it starred, the
/// boards it opened, oldest first, so the last one heads "Pick up where you left off", and its sort
/// modes.
/// </summary>
/// <param name="Account">Whose settings these are; a member of every project they name.</param>
/// <param name="Favorites">The keys of the projects it starred.</param>
/// <param name="Opened">The keys of the projects whose boards it opened, the most recent last.</param>
/// <param name="SortModes">Its columns not in manual order.</param>
internal sealed record DemoPersonalSettings(
    DemoAccount Account,
    IReadOnlyList<string> Favorites,
    IReadOnlyList<string> Opened,
    IReadOnlyList<DemoSortMode> SortModes);

/// <summary>A task, tag or column of a project, by its title or name, that an account moves to the trash.</summary>
internal sealed record DemoDeletion(string ProjectKey, DemoAccount By, string? Task = null, string? Tag = null, string? Column = null);

/// <summary>A column, by its project's key and its name, and how an account sorts it.</summary>
internal sealed record DemoSortMode(string ProjectKey, string Column, SortMode Mode);

internal sealed record DemoMember(DemoAccount Account, RoleName Role);

internal sealed record DemoColumn(string Name, Color Color);

/// <summary>A tag of a project's tasks, or a project tag.</summary>
internal sealed record DemoTag(string Name, Color Color);

/// <summary>
/// A sample task. Its first assignee creates it, or the project's Owner when it has none. A task in
/// the done column is completed as it is created.
/// </summary>
/// <param name="Column">The name of the task's column.</param>
/// <param name="Title">The task's title.</param>
/// <param name="Priority">The task's priority.</param>
/// <param name="DueInDays">Days from the day of the start, at 17:00 in the project Owner's time zone; negative is overdue.</param>
/// <param name="Assignees">The members assigned to it, if any.</param>
/// <param name="Tags">The names of its tags, among the project's.</param>
/// <param name="Description">The description, as Markdown, if any.</param>
internal sealed record DemoTask(
    string Column,
    string Title,
    Priority Priority,
    int? DueInDays = null,
    IReadOnlyList<DemoAccount>? Assignees = null,
    IReadOnlyList<string>? Tags = null,
    string? Description = null);
