// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.Authorization;

/// <summary>
/// Which channels may call an operation (requirements §6.10, ADR 0004). Every operation belongs to
/// exactly one; the architecture's operation table lists them.
/// </summary>
public enum OperationCategory
{
    ProjectWork,
    PersonalSettings,
    ReadOnlyAdministration,
    Membership,
    DestructiveAdministrative,
    SignInAndCredentials,
    Anonymous,
    Internal,
}
