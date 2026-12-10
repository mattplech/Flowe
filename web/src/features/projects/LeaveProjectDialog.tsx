// SPDX-License-Identifier: AGPL-3.0-or-later

import { ConfirmDialog } from './ConfirmDialog';
import { useLeaveProject } from './membersApi';

/**
 * "Leave project" asks first (requirements §7.4, §8.11). Leaving also unassigns the user from the
 * project's tasks; coming back takes a new invitation.
 */
export function LeaveProjectDialog({
  project,
  onClose,
  onLeft,
}: {
  project: { key: string; name: string };
  onClose: () => void;
  onLeft: () => void;
}) {
  const leave = useLeaveProject();
  return (
    <ConfirmDialog
      title={`Leave ${project.name}?`}
      confirmLabel="Leave project"
      isPending={leave.isPending}
      error={leave.error}
      onClose={onClose}
      onConfirm={() => {
        leave.mutate(project.key, { onSuccess: onLeft });
      }}
    >
      You lose access to its board and tasks and are unassigned from them. To come back, you need a
      new invitation.
    </ConfirmDialog>
  );
}
