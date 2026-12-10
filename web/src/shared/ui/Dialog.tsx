// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { useLayoutEffect, useRef, type ReactNode } from 'react';
import { Dialog as AriaDialog, Heading, Modal, ModalOverlay } from 'react-aria-components';
import { Button } from './Button';
import styles from './Dialog.module.css';
import { IconButton } from './IconButton';
import { CloseIcon } from './icons';
import { phoneQuery, useMediaQuery } from './useMediaQuery';
import { editable, useOverlayAboveKeyboard } from './useOnScreenKeyboard';

export interface DialogProps {
  title: string;
  /** A line below the title, such as the project a dialog is about. */
  subtitle?: ReactNode;
  /** Before the title, such as an icon or a back button. */
  leading?: ReactNode;
  /** Buttons between the title and the close button, such as "Invite". */
  headerActions?: ReactNode;
  isOpen: boolean;
  /** Called by the close button, Esc and a click on the backdrop. */
  onClose: () => void;
  children: ReactNode;
  /** The bar at the bottom: a status on the left and the buttons on the right. */
  footer?: ReactNode;
  /** While true, Esc and the backdrop don't close the dialog, so a slip can't lose its input. */
  isKeyboardDismissDisabled?: boolean;
  className?: string | undefined;
  /**
   * How the dialog shows on phones: a sheet that fills the screen, or a short one at the bottom,
   * for a question such as a confirmation (requirements §13.5).
   */
  phoneSheet?: 'full' | 'bottom';
  /**
   * The dialog's action in the header of a full-screen sheet on phones, like the task dialogs'
   * (requirements §13.5): "Cancel" at the header's start in place of the close button, the title in
   * the middle and this action at its end. The footer is then left out on phones; `sheetNotice`
   * shows its message below the header instead.
   */
  sheetAction?: ReactNode;
  /** With `sheetAction`, a message between the sheet's header and the body, such as an error. */
  sheetNotice?: ReactNode;
}

/**
 * A modal dialog of the design: a card over a dimmed page, with a title, a close button, a body
 * that scrolls on its own and a footer. On phones it fills the screen as a sheet, or, for a question,
 * slides up from the bottom (requirements §13.5).
 */
export function Dialog({
  title,
  subtitle,
  leading,
  headerActions,
  isOpen,
  onClose,
  children,
  footer,
  isKeyboardDismissDisabled = false,
  className,
  phoneSheet = 'full',
  sheetAction,
  sheetNotice,
}: DialogProps) {
  const isBottomSheet = phoneSheet === 'bottom';
  const isPhone = useMediaQuery(phoneQuery);
  const actionInHeader = isPhone && !isBottomSheet && sheetAction !== undefined;
  const aboveKeyboard = useOverlayAboveKeyboard();
  const dialogRef = useRef<HTMLElement>(null);
  useLayoutEffect(() => {
    // The on-screen keyboard would cover a sheet at the bottom, so it closes: the field typed in
    // loses focus, which returns to it when the dialog closes. A field of the dialog itself, such
    // as a password it asks for, keeps its focus; the sheet then sits above the keyboard.
    if (isOpen && isBottomSheet && document.activeElement instanceof HTMLElement) {
      if (
        document.activeElement.matches(editable) &&
        dialogRef.current?.contains(document.activeElement) !== true
      ) {
        document.activeElement.blur();
      }
    }
  }, [isOpen, isBottomSheet]);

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
      className={clsx(styles.overlay, isBottomSheet && styles.bottomSheet)}
      {...(aboveKeyboard === undefined ? {} : { style: aboveKeyboard })}
    >
      <Modal className={clsx(styles.modal, className)}>
        <AriaDialog ref={dialogRef} className={clsx(styles.dialog)}>
          {actionInHeader ? (
            <header className={clsx(styles.header, styles.sheetHeader)}>
              <Button variant="quiet" onPress={onClose}>
                Cancel
              </Button>
              <Heading slot="title" className={clsx(styles.title, styles.sheetTitle)}>
                {title}
              </Heading>
              {sheetAction}
            </header>
          ) : (
            <header className={clsx(styles.header)}>
              {leading}
              {subtitle === undefined ? (
                <Heading slot="title" className={clsx(styles.title)}>
                  {title}
                </Heading>
              ) : (
                <div className={clsx(styles.titles)}>
                  <Heading slot="title" className={clsx(styles.title)}>
                    {title}
                  </Heading>
                  <p className={clsx(styles.subtitle)}>{subtitle}</p>
                </div>
              )}
              {headerActions}
              <IconButton aria-label="Close" onPress={onClose}>
                <CloseIcon size={16} />
              </IconButton>
            </header>
          )}
          {actionInHeader && sheetNotice}
          <div className={clsx(styles.body)}>{children}</div>
          {footer !== undefined && !actionInHeader && (
            <footer className={clsx(styles.footer)}>{footer}</footer>
          )}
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
