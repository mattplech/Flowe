// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import type { ReactNode } from 'react';
import { ApiError } from '../../shared/api';
import { Alert, Button, Dialog, DialogButtons, DialogStatus } from '../../shared/ui';
import styles from './MembersDialog.module.css';

/**
 * A question before a change of membership (requirements §8.11): what happens, Cancel, and the
 * action, in the danger color when it takes something away. On phones it slides up from the bottom.
 */
export function ConfirmDialog({
  title,
  children,
  confirmLabel,
  isDanger = true,
  isPending,
  error,
  onConfirm,
  onClose,
}: {
  title: string;
  children: ReactNode;
  confirmLabel: string;
  isDanger?: boolean;
  isPending: boolean;
  /** Why the last attempt failed, shown beside the buttons. */
  error: unknown;
  onConfirm: () => void;
  onClose: () => void;
}) {
  return (
    <Dialog
      title={title}
      isOpen
      onClose={onClose}
      phoneSheet="bottom"
      className={clsx(styles.confirm)}
      footer={
        <>
          <DialogStatus>{error != null && <Alert>{messageOf(error)}</Alert>}</DialogStatus>
          <DialogButtons>
            <Button variant="secondary" onPress={onClose}>
              Cancel
            </Button>
            <Button
              variant={isDanger ? 'danger' : 'primary'}
              isDisabled={isPending}
              onPress={onConfirm}
            >
              {confirmLabel}
            </Button>
          </DialogButtons>
        </>
      }
    >
      <p className={clsx(styles.confirmText)}>{children}</p>
    </Dialog>
  );
}

export function messageOf(error: unknown): string {
  return error instanceof ApiError
    ? error.message
    : 'Flowe can’t be reached. Check your connection and try again.';
}
