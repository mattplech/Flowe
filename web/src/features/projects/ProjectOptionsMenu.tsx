// SPDX-License-Identifier: AGPL-3.0-or-later

import { ActionMenu, InfoIcon, LeaveIcon, SettingsIcon, type Action } from '../../shared/ui';

/**
 * A project's options menu, the same on the board (requirements §8.1) and on the project card
 * (requirements §13.8): "Project details" for every member, "Project settings" for those who may
 * open them (requirements §7.1), and "Leave project" for every member but the Owner
 * (requirements §7.4). An item without its handler isn't shown; without any item, neither is the menu.
 */
export function ProjectOptionsMenu({
  projectName,
  onDetails,
  onSettings,
  onLeave,
}: {
  projectName: string;
  onDetails?: (() => void) | undefined;
  onSettings?: (() => void) | undefined;
  /** Without it, the user can't leave: they are the Owner. */
  onLeave?: (() => void) | undefined;
}) {
  const actions: Action[] = [
    ...(onDetails === undefined
      ? []
      : [{ id: 'details', label: 'Project details', icon: <InfoIcon size={16} aria-hidden /> }]),
    ...(onSettings === undefined
      ? []
      : [
          {
            id: 'settings',
            label: 'Project settings',
            icon: <SettingsIcon size={16} aria-hidden />,
          },
        ]),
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
        if (action === 'details') {
          onDetails?.();
        } else if (action === 'settings') {
          onSettings?.();
        } else if (action === 'leave') {
          onLeave?.();
        }
      }}
    />
  );
}
