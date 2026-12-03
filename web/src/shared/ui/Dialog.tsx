// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import type { ReactNode } from 'react';
import { Dialog as AriaDialog, Heading, Modal, ModalOverlay } from 'react-aria-components';
import styles from './Dialog.module.css';
import { IconButton } from './IconButton';
import { CloseIcon } from './icons';

export interface DialogProps {
  title: string;
  isOpen: boolean;
  /** Called by the close button, Esc and a click on the backdrop. */
  onClose: () => void;
  children: ReactNode;
  /** The bar at the bottom: a status on the left and the buttons on the right. */
  footer?: ReactNode;
  /** While true, Esc and the backdrop don't close the dialog, so a slip can't lose its input. */
  isKeyboardDismissDisabled?: boolean;
  className?: string | undefined;
}

/**
 * A modal dialog of the design: a card over a dimmed page, with a title, a close button, a body
 * that scrolls on its own and a footer. On phones it fills the screen as a sheet (requirements §13.5).
 */
export function Dialog({
  title,
  isOpen,
  onClose,
  children,
  footer,
  isKeyboardDismissDisabled = false,
  className,
}: DialogProps) {
  return (
    <ModalOverlay
      isOpen={isOpen}
      onOpenChange={(open) => {
        if (!open) {
          onClose();
        }
      }}
      isDismissable={!isKeyboardDismissDisabled}
      isKeyboardDismissDisabled={isKeyboardDismissDisabled}
      className={clsx(styles.overlay)}
    >
      <Modal className={clsx(styles.modal, className)}>
        <AriaDialog className={clsx(styles.dialog)}>
          <header className={clsx(styles.header)}>
            <Heading slot="title" className={clsx(styles.title)}>
              {title}
            </Heading>
            <IconButton aria-label="Close" onPress={onClose}>
              <CloseIcon size={16} />
            </IconButton>
          </header>
          <div className={clsx(styles.body)}>{children}</div>
          {footer !== undefined && <footer className={clsx(styles.footer)}>{footer}</footer>}
        </AriaDialog>
      </Modal>
    </ModalOverlay>
  );
}

/** The footer's left part: a message about the whole form, such as an error. */
export function DialogStatus({ children }: { children?: ReactNode }) {
  return <div className={clsx(styles.status)}>{children}</div>;
}

/** The footer's buttons, at its right. */
export function DialogButtons({ children }: { children: ReactNode }) {
  return <div className={clsx(styles.buttons)}>{children}</div>;
}

/** Hidden on phones, where the sheet's close button takes its place, such as Cancel. */
export const desktopOnly = clsx(styles.desktopOnly);
