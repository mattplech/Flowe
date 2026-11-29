// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import {
  Input,
  SearchField as AriaSearchField,
  type SearchFieldProps as AriaSearchFieldProps,
} from 'react-aria-components';
import { SearchIcon } from './icons';
import styles from './SearchField.module.css';

export interface SearchFieldProps extends Omit<AriaSearchFieldProps, 'className'> {
  /** The field shows no label, so it needs a name for screen readers. */
  'aria-label': string;
  placeholder?: string | undefined;
  className?: string | undefined;
}

/** A search field with a magnifying glass. Escape clears it. */
export function SearchField({ placeholder, className, ...props }: SearchFieldProps) {
  return (
    <AriaSearchField {...props} className={clsx(styles.field, className)}>
      <SearchIcon size={18} className={styles.icon} />
      <Input className={clsx(styles.input)} placeholder={placeholder ?? ''} />
    </AriaSearchField>
  );
}
