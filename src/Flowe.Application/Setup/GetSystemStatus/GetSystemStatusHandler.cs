// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Demo;
using Flowe.Application.Registration;

namespace Flowe.Application.Setup.GetSystemStatus;

internal sealed class GetSystemStatusHandler(
    SetupMode setupMode,
    ISourceCodeLink sourceCodeLink,
    IPasswordStrength passwordStrength,
    RegistrationSettings registration,
    DemoSettings demo)
    : IQueryHandler<GetSystemStatus, SystemStatus>, IHasPolicy
{
    public static OperationPolicy Policy { get; } = OperationPolicy.Anonymous().DuringSetup();

    public Task<Result<SystemStatus>> HandleAsync(GetSystemStatus query, CancellationToken cancellationToken) =>
        Task.FromResult<Result<SystemStatus>>(new SystemStatus(
            setupMode.IsActive,
            sourceCodeLink.Url,
            passwordStrength.MinScore,
            sourceCodeLink.Version,
            sourceCodeLink.ChangelogUrl,
            sourceCodeLink.DocumentationUrl,
            registration.Mode,
            demo.Enabled));
}
