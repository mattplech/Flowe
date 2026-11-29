// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { ToggleButton, ToggleButtonGroup, type Key } from 'react-aria-components';
import styles from './FilterTabs.module.css';

export interface FilterTab<K extends Key> {
  id: K;
  label: string;
}

/**
 * A row of mutually exclusive filters, exactly one of them on. On a narrow screen the row
 * scrolls sideways rather than wrapping.
 */
export function FilterTabs<K extends Key>({
  tabs,
  value,
  onChange,
  'aria-label': label,
}: {
  tabs: readonly FilterTab<K>[];
  value: K;
  onChange: (value: K) => void;
  'aria-label': string;
}) {
  return (
    <div className={styles.scroller}>
      <ToggleButtonGroup
        aria-label={label}
        className={clsx(styles.tabs)}
        selectionMode="single"
        disallowEmptySelection
        selectedKeys={[value]}
        onSelectionChange={(keys) => {
          const tab = tabs.find((candidate) => keys.has(candidate.id));
          if (tab !== undefined) {
            onChange(tab.id);
          }
        }}
      >
        {tabs.map((tab) => (
          <ToggleButton key={tab.id} id={tab.id} className={clsx(styles.tab)}>
            {tab.label}
          </ToggleButton>
        ))}
      </ToggleButtonGroup>
    </div>
  );
}
