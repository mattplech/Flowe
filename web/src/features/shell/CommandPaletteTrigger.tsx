// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { Button } from 'react-aria-components';
import { IconButton, SearchIcon } from '../../shared/ui';
import styles from './CommandPaletteTrigger.module.css';

const isApple = /Mac|iPhone|iPad/u.test(navigator.userAgent);

/**
 * The header's search field, which opens the command palette (requirements §13.7): on larger
 * screens a field with the keyboard shortcut, on phones a search button. The palette arrives with
 * the nice-to-haves; until then both are disabled.
 */
export function CommandPaletteTrigger() {
  return (
    <>
      <Button className={clsx(styles.field)} isDisabled>
        <SearchIcon size={18} className={styles.icon} />
        <span className={styles.placeholder}>Search projects, tasks and people…</span>
        <kbd className={styles.shortcut}>{isApple ? '⌘K' : 'Ctrl K'}</kbd>
      </Button>
      <IconButton aria-label="Search" size="medium" className={styles.button} isDisabled>
        <SearchIcon size={18} />
      </IconButton>
    </>
  );
}
