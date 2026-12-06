// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import type { ReactNode } from 'react';
import { Dialog as AriaDialog, Modal, ModalOverlay } from 'react-aria-components';
import { useOverlayAboveKeyboard } from '../../shared/ui';
import styles from './TaskDialog.module.css';

/**
 * The modal both task dialogs share: a wide card over the board, or a full-screen sheet on phones
 * (requirements §13.5). Esc and a click beside it ask to close, through `onDismiss`; whoever shows
 * it decides whether unsaved changes must be confirmed first.
 */
export function TaskDialogFrame({
  label,
  onDismiss,
  header,
  notice,
  footer,
  children,
}: {
  /** The dialog's accessible name, such as "Task WEB-42". */
  label: string;
  onDismiss: () => void;
  header: ReactNode;
  /** A message above the body, such as a conflict with someone else's change. */
  notice?: ReactNode;
  footer?: ReactNode;
  children: ReactNode;
}) {
  const aboveKeyboard = useOverlayAboveKeyboard();
  return (
    <ModalOverlay
      isOpen
      isDismissable
      onOpenChange={(open) => {
        if (!open) {
          onDismiss();
        }
      }}
      className={clsx(styles.overlay)}
      {...(aboveKeyboard === undefined ? {} : { style: aboveKeyboard })}
    >
      <Modal className={clsx(styles.modal)}>
        <AriaDialog aria-label={label} className={clsx(styles.dialog)}>
          <header className={clsx(styles.header)}>{header}</header>
          {notice}
          <div className={clsx(styles.body)}>{children}</div>
          {footer !== undefined && <footer className={clsx(styles.footer)}>{footer}</footer>}
        </AriaDialog>
      </Modal>
    </ModalOverlay>
  );
}
