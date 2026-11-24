// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Accounts.GetCurrentSession;

public sealed record CurrentUser(Guid Id, string Username, string DisplayName);
