// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Accounts.SignOut;

/// <summary>Ends the current session (requirements §6.4).</summary>
public sealed record SignOut : ICommand<Unit>, IUserRequest;
