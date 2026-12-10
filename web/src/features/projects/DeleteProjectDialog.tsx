// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { useState } from 'react';
import {
  Alert,
  Button,
  Dialog,
  DialogButtons,
  DialogStatus,
  Form,
  TextField,
} from '../../shared/ui';
import { isReauthenticationCancelled } from '../auth';
import { useDeleteProject } from './api';
import { messageOf } from './ConfirmDialog';
import { count } from '../../shared/lib';
import styles from './ProjectSettingsDialog.module.css';

const formId = 'delete-project';

/**
 * "Delete {name}?" (requirements §7.1, §8.11): deleting is permanent, so the user types the
 * project's name to confirm. The server asks for the password first when the last confirmation is
 * older than 15 minutes (requirements §6.4).
 */
export function DeleteProjectDialog({
  project,
  onClose,
  onDeleted,
}: {
  project: { key: string; name: string; taskCount: number };
  onClose: () => void;
  onDeleted: () => void;
}) {
  const [typed, setTyped] = useState('');
  const remove = useDeleteProject(project.key);
  const error = isReauthenticationCancelled(remove.error) ? undefined : remove.error;
  const matches = typed.trim() === project.name.trim();

  return (
    <Dialog
      title={`Delete ${project.name}?`}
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
              type="submit"
              form={formId}
              variant="danger"
              isDisabled={!matches || remove.isPending}
            >
              Delete project
            </Button>
          </DialogButtons>
        </>
      }
    >
      <p className={clsx(styles.confirmText)}>
        This permanently deletes the project with its {count(project.taskCount, 'task')}, columns,
        files and activity log. It can’t be undone, and the key {project.key} is never used again.
      </p>
      <Form
        id={formId}
        onSubmit={() => {
          if (matches) {
            remove.mutate(undefined, { onSuccess: onDeleted });
          }
        }}
      >
        <TextField
          label={`Type ${project.name} to confirm`}
          compact
          value={typed}
          onChange={setTyped}
          autoComplete="off"
          spellCheck="false"
        />
      </Form>
    </Dialog>
  );
}
