// SPDX-License-Identifier: AGPL-3.0-or-later

import { Button, Dialog, DialogButtons } from '../../shared/ui';
import styles from './TaskDialog.module.css';

/** Asked before a form with unsaved changes closes, in any way (requirements §8.3, §8.11). */
export function DiscardChangesDialog({
  isOpen,
  onDiscard,
  onKeepEditing,
}: {
  isOpen: boolean;
  onDiscard: () => void;
  onKeepEditing: () => void;
}) {
  return (
    <Dialog
      title="Discard changes?"
      isOpen={isOpen}
      onClose={onKeepEditing}
      phoneSheet="bottom"
      footer={
        <DialogButtons>
          <Button variant="secondary" onPress={onKeepEditing}>
            Keep editing
          </Button>
          <Button variant="danger" onPress={onDiscard}>
            Discard
          </Button>
        </DialogButtons>
      }
    >
      <p className={styles.dialogText}>
        Your changes haven’t been saved. They’ll be lost if you close the task.
      </p>
    </Dialog>
  );
}
