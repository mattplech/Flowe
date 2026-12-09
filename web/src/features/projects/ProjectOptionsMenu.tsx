// SPDX-License-Identifier: AGPL-3.0-or-later

import { ActionMenu, LeaveIcon, type Action } from '../../shared/ui';

/**
 * A project's options menu, the same on the board (requirements §8.1) and on the project card
 * (requirements §13.8): "Leave project" for every member but the Owner (requirements §7.4).
 * Project details and Project settings join it with their step. Without any item it isn't shown.
 */
export function ProjectOptionsMenu({
  projectName,
  onLeave,
}: {
  projectName: string;
  /** Without it, the user can't leave: they are the Owner. */
  onLeave?: (() => void) | undefined;
}) {
  const actions: Action[] = [
    ...(onLeave === undefined
      ? []
      : [
          {
            id: 'leave',
            label: 'Leave project',
            icon: <LeaveIcon size={16} aria-hidden />,
            isDanger: true,
          },
        ]),
  ];
  if (actions.length === 0) {
    return null;
  }
  return (
    <ActionMenu
      label={`Options for ${projectName}`}
      actions={actions}
      onAction={(action) => {
        if (action === 'leave') {
          onLeave?.();
        }
      }}
    />
  );
}
