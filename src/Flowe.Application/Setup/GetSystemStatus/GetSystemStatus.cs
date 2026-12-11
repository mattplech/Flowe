// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;

namespace Flowe.Application.Setup.GetSystemStatus;

/// <summary>What the web app needs before anyone signs in: whether setup is required, the running version with its source code, changelog and documentation links, the password strength threshold, the registration mode and whether demo mode is on.</summary>
public sealed record GetSystemStatus : IQuery<SystemStatus>, IAnonymousRequest;
