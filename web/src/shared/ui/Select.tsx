// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import type { ReactNode } from 'react';
import {
  Button as AriaButton,
  Label,
  ListBox,
  ListBoxItem,
  Popover,
  Select as AriaSelect,
  SelectValue,
  type Key,
} from 'react-aria-components';
import { CheckIcon, ChevronDownIcon } from './icons';
import styles from './Select.module.css';
import { useMediaQuery } from './useMediaQuery';

export interface SelectOption<K extends Key> {
  id: K;
  label: string;
}

export type SelectProps<K extends Key> = SelectOptions<K> &
  (
    | {
        /** A select without a visible label needs a name for screen readers. */
        'aria-label': string;
        label?: never;
      }
    | {
        /** A label above the select, as a form field has; the select then fills the width. */
        label: string;
        'aria-label'?: never;
      }
  );

interface SelectOptions<K extends Key> {
  options: readonly SelectOption<K>[];
  value: K;
  onChange: (value: K) => void;
  /** An icon before the value, such as the sort arrows. */
  icon?: ReactNode;
  className?: string | undefined;
}

/**
 * A select: a button showing the current option, opening a list of the others. Compact beside other
 * controls, or with a label, a field of a form.
 */
export function Select<K extends Key>({
  options,
  value,
  onChange,
  icon,
  className,
  label,
  ...props
}: SelectProps<K>) {
  const isTouch = useMediaQuery('(pointer: coarse)');
  return (
    <AriaSelect
      {...props}
      className={clsx(styles.select, label !== undefined && styles.field, className)}
      value={value}
      onChange={(key) => {
        const option = options.find((candidate) => candidate.id === key);
        if (option !== undefined) {
          onChange(option.id);
        }
      }}
    >
      {label !== undefined && <Label className={clsx(styles.label)}>{label}</Label>}
      <AriaButton className={clsx(styles.button)}>
        {icon}
        <SelectValue className={clsx(styles.value)} />
        <ChevronDownIcon size={16} className={styles.chevron} />
      </AriaButton>
      {/*
       * On touch screens the list stays below the select and scrolls in the room there: flipped
       * above it, React Aria's popover closed again as the tap that opened it ended.
       */}
      <Popover className={clsx(styles.popover)} placement="bottom end" shouldFlip={!isTouch}>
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
