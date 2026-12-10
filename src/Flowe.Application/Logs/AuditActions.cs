// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Logs;

/// <summary>The actions of audit entries: stable codes, which the audit log viewer will filter by.</summary>
public static class AuditActions
{
    public const string SetupCompleted = "setup.completed";
    public const string SignedIn = "auth.signed_in";
    public const string SignInFailed = "auth.sign_in_failed";
    public const string UserRegistered = "user.registered";
    public const string InviteLinkCreated = "invite.created";
    public const string InviteLinkRevoked = "invite.revoked";
    public const string InvitesListed = "invite.listed";
    public const string ProjectDeleted = "project.deleted";
}
