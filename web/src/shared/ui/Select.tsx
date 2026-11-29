// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import type { ReactNode } from 'react';
import {
  Button as AriaButton,
  ListBox,
  ListBoxItem,
  Popover,
  Select as AriaSelect,
  SelectValue,
  type Key,
} from 'react-aria-components';
import { CheckIcon, ChevronDownIcon } from './icons';
import styles from './Select.module.css';

export interface SelectOption<K extends Key> {
  id: K;
  label: string;
}

export interface SelectProps<K extends Key> {
  /** The select shows no label, so it needs a name for screen readers. */
  'aria-label': string;
  options: readonly SelectOption<K>[];
  value: K;
  onChange: (value: K) => void;
  /** An icon before the value, such as the sort arrows. */
  icon?: ReactNode;
  className?: string | undefined;
}

/** A compact select: a button showing the current option, opening a list of the others. */
export function Select<K extends Key>({
  options,
  value,
  onChange,
  icon,
  className,
  ...props
}: SelectProps<K>) {
  return (
    <AriaSelect
      {...props}
      className={clsx(styles.select, className)}
      value={value}
      onChange={(key) => {
        const option = options.find((candidate) => candidate.id === key);
        if (option !== undefined) {
          onChange(option.id);
        }
      }}
    >
      <AriaButton className={clsx(styles.button)}>
        {icon}
        <SelectValue className={clsx(styles.value)} />
        <ChevronDownIcon size={16} className={styles.chevron} />
      </AriaButton>
      <Popover className={clsx(styles.popover)} placement="bottom end">
        <ListBox className={clsx(styles.list)} items={options}>
          {(option) => (
            <ListBoxItem id={option.id} textValue={option.label} className={clsx(styles.item)}>
              {({ isSelected }) => (
                <>
                  <span>{option.label}</span>
                  {isSelected && <CheckIcon size={16} />}
                </>
              )}
            </ListBoxItem>
          )}
        </ListBox>
      </Popover>
    </AriaSelect>
  );
}
