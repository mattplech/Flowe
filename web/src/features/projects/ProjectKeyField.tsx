// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { FieldError, Group, Input, Label, Text, TextField } from 'react-aria-components';
import { limits } from '../../shared/api';
import { AlertIcon, CircleCheckIcon } from '../../shared/ui';
import styles from './CreateProjectDialog.module.css';

export type KeyStatus = 'none' | 'checking' | 'available' | 'unavailable' | 'invalid' | 'unknown';

const statusText: Record<Exclude<KeyStatus, 'none'>, string> = {
  checking: 'Checking…',
  available: 'Available',
  unavailable: 'Not available',
  invalid: 'Not valid',
  unknown: 'Can’t check now',
};

/**
 * The project key of a new project (requirements §7.1): prefilled from the name, editable only
 * while the project is created, with its availability beside it.
 */
export function ProjectKeyField({
  value,
  onChange,
  status,
}: {
  value: string;
  onChange: (value: string) => void;
  status: KeyStatus;
}) {
  const description =
    status === 'invalid'
      ? 'Use 2 to 7 letters A–Z and digits, with at least one letter.'
      : value === ''
        ? 'Tasks are numbered with the key, such as WEB-1. The key can’t be changed later.'
        : `Tasks will be numbered ${value}-1, ${value}-2 and so on. The key can’t be changed later.`;

  return (
    <TextField
      name="key"
      value={value}
      onChange={(text) => {
        onChange(text.toUpperCase());
      }}
      maxLength={limits.CreateProject.key.maxLength}
      className={clsx(styles.field)}
    >
      <Label className={clsx(styles.label)}>Project key</Label>
      <Group className={clsx(styles.keyInput)}>
        <Input className={clsx(styles.input)} autoComplete="off" spellCheck={false} />
        {status !== 'none' && (
          <span className={clsx(styles.keyStatus, styles[status])} role="status" aria-live="polite">
            {status === 'available' && <CircleCheckIcon size={16} />}
            {(status === 'unavailable' || status === 'invalid') && <AlertIcon size={16} />}
            {statusText[status]}
          </span>
        )}
      </Group>
      <Text slot="description" className={clsx(styles.description)}>
        {description}
      </Text>
      <FieldError className={clsx(styles.fieldError)} />
    </TextField>
  );
}
