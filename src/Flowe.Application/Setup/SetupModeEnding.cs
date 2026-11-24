// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Events;
using Flowe.Domain.Settings;

namespace Flowe.Application.Setup;

/// <summary>
/// Leaves setup mode once setup has committed, which also invalidates the setup code. If the
/// commit fails, the app stays in setup mode and the code keeps working.
/// </summary>
internal sealed class SetupModeEnding(SetupMode setupMode) : IAfterCommitEventHandler<SetupCompleted>
{
    public Task HandleAsync(SetupCompleted domainEvent, CancellationToken cancellationToken)
    {
        setupMode.Leave();
        return Task.CompletedTask;
    }
}
