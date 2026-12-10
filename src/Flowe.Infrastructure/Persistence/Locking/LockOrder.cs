// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Infrastructure.Persistence.Locking;

/// <summary>
/// Records the deepest level a command has locked so far, and refuses a lock above it. A wrong
/// order therefore fails every test that runs the command, long before it could deadlock (ADR 0007).
/// </summary>
public sealed class LockOrder
{
    private LockLevel? _deepest;

    /// <exception cref="InvalidOperationException">The lock would go back up the order.</exception>
    public void Enter(LockLevel level)
    {
        if (_deepest is { } deepest && level < deepest)
        {
            throw new InvalidOperationException(
                $"A {level} lock was requested after a {deepest} lock. Locks are taken in the order "
                + "user → invite link → project → task counter → column → tag → task (ADR 0007).");
        }

        _deepest = level;
    }

    /// <summary>Called when the transaction ends, which releases every lock.</summary>
    public void Reset() => _deepest = null;
}
