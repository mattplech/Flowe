// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import type { ReactNode } from 'react';
import { Menu, MenuItem, MenuTrigger, Popover } from 'react-aria-components';
import styles from './ActionMenu.module.css';
import { IconButton } from './IconButton';
import { MoreIcon } from './icons';

export interface Action {
  id: string;
  label: string;
  icon?: ReactNode;
  /** Destroys something, such as Delete, and is shown in the danger color. */
  isDanger?: boolean;
}

/** An options menu behind a "⋯" button, such as a task's (requirements §8.3). */
export function ActionMenu({
  label,
  actions,
  onAction,
}: {
  /** The button's accessible name, such as "Task options". */
  label: string;
  actions: readonly Action[];
  onAction: (id: string) => void;
}) {
  return (
    <MenuTrigger>
      <IconButton aria-label={label}>
        <MoreIcon size={18} />
      </IconButton>
      <Popover className={clsx(styles.popover)} placement="bottom end">
        <Menu
          className={clsx(styles.menu)}
          items={actions}
          onAction={(key) => {
            onAction(String(key));
          }}
        >
          {(action) => (
            <MenuItem
              id={action.id}
              textValue={action.label}
              className={clsx(styles.item, action.isDanger === true && styles.danger)}
            >
              {action.icon}
              {action.label}
            </MenuItem>
          )}
        </Menu>
      </Popover>
    </MenuTrigger>
  );
}
