// SPDX-License-Identifier: AGPL-3.0-or-later

import { useBlocker } from '@tanstack/react-router';
import clsx from 'clsx';
import { useState } from 'react';
import { ApiError, fieldErrorsOf, formErrorOf } from '../../shared/api';
import {
  AlertIcon,
  Button,
  CloseIcon,
  DialogButtons,
  IconButton,
  phoneQuery,
  useMediaQuery,
} from '../../shared/ui';
import { useCreateTask, type ProjectMember, type TaskDetail } from './api';
import { AssigneesField } from './AssigneesField';
import { ColumnLabel, type TaskColumn } from './ColumnLabel';
import { DiscardChangesDialog } from './DiscardChangesDialog';
import styles from './TaskDialog.module.css';
import { TaskDialogFrame } from './TaskDialogFrame';
import { differ, dueAtOf, emptyTask, TaskForm, type TaskFormValues } from './TaskForm';

const formId = 'create-task';

/**
 * The create-task dialog (requirements §8.3), opened by a column's "New task". It looks like the
 * task detail dialog in edit mode, with "Create" instead of "Save" and no options menu. Nothing is
 * saved until "Create", assignees included, so removing one takes effect at once, without the
 * "Undo" popup; closing it with anything entered asks first.
 */
export function CreateTaskDialog({
  projectKey,
  column,
  members,
  onClose,
  onCreated,
}: {
  projectKey: string;
  /** The column the task is created in, at the top. */
  column: TaskColumn;
  /** The project's members, whom the assignee picker offers. */
  members: readonly ProjectMember[];
  onClose: () => void;
  onCreated: (task: TaskDetail) => void;
}) {
  const isPhone = useMediaQuery(phoneQuery);
  const [values, setValues] = useState<TaskFormValues>(emptyTask);
  const [confirming, setConfirming] = useState(false);
  const [assigneeIds, setAssigneeIds] = useState<readonly string[]>([]);
  const create = useCreateTask(projectKey);
  const isDirty = differ(values, emptyTask) || assigneeIds.length > 0;
  const assignees = assigneeIds
    .map((id) => members.find((member) => member.id === id))
    .filter((member) => member !== undefined);

  // Leaving the board with anything entered asks too, like closing the dialog.
  const blocker = useBlocker({
    shouldBlockFn: () => isDirty && !create.isSuccess,
    enableBeforeUnload: () => isDirty,
    withResolver: true,
  });

  const close = () => {
    if (isDirty) {
      setConfirming(true);
    } else {
      onClose();
    }
  };

  const submit = () => {
    create.mutate(
      {
        columnId: column.id,
        title: values.title,
        description: values.description === '' ? null : values.description,
        priority: values.priority,
        dueAt: dueAtOf(values),
        assignees: [...assigneeIds],
      },
      {
        onSuccess: (task) => {
          onCreated(task);
        },
      },
    );
  };

  const error = formErrorOf(create.error);
  const columnGone = create.error instanceof ApiError && create.error.code === 'column.not_found';

  return (
    <>
      <TaskDialogFrame
        label={`New task in ${column.name}`}
        onDismiss={close}
        header={
          isPhone ? (
            <>
              <Button variant="quiet" onPress={close} className={styles.sheetAction}>
                Cancel
              </Button>
              <h2 className={clsx(styles.sheetTitle)}>New task</h2>
              <Button
                type="submit"
                form={formId}
                isDisabled={create.isPending}
                className={styles.sheetAction}
              >
                Create
              </Button>
            </>
          ) : (
            <>
              <span className={clsx(styles.identity)}>
                <h2 className={clsx(styles.dialogTitle)}>New task</h2>
                <span className={clsx(styles.separatorDot)} aria-hidden>
                  ·
                </span>
                <ColumnLabel column={column} />
              </span>
              <span className={styles.spacer} />
              <IconButton aria-label="Close" onPress={close}>
                <CloseIcon size={16} />
              </IconButton>
            </>
          )
        }
        notice={
          isPhone &&
          error !== undefined && (
            <p className={clsx(styles.error, styles.phoneError)} role="alert">
              <AlertIcon size={16} aria-hidden />
              {columnGone ? 'This column has been deleted in the meantime.' : error}
            </p>
          )
        }
        footer={
          isPhone ? undefined : (
            <>
              <span className={clsx(styles.unsaved)}>
                {error !== undefined && (
                  <span className={clsx(styles.error)} role="alert">
                    <AlertIcon size={16} aria-hidden />
                    {columnGone ? 'This column has been deleted in the meantime.' : error}
                  </span>
                )}
              </span>
              <DialogButtons>
                <Button variant="secondary" onPress={close}>
                  Cancel
                </Button>
                <Button type="submit" form={formId} isDisabled={create.isPending}>
                  Create
                </Button>
              </DialogButtons>
            </>
          )
        }
      >
        <TaskForm
          id={formId}
          values={values}
          onChange={setValues}
          fieldErrors={fieldErrorsOf(create.error)}
          onSubmit={submit}
          properties={
            <AssigneesField
              assignees={assignees}
              members={members}
              canEdit
              onAdd={(userId) => {
                setAssigneeIds((ids) => (ids.includes(userId) ? ids : [...ids, userId]));
              }}
              onRemove={(userId) => {
                setAssigneeIds((ids) => ids.filter((id) => id !== userId));
              }}
            />
          }
        />
      </TaskDialogFrame>
      <DiscardChangesDialog
        isOpen={confirming || blocker.status === 'blocked'}
        onDiscard={() => {
          setConfirming(false);
          if (blocker.status === 'blocked') {
            blocker.proceed();
          } else {
            onClose();
          }
        }}
        onKeepEditing={() => {
          setConfirming(false);
          if (blocker.status === 'blocked') {
            blocker.reset();
          }
        }}
      />
    </>
  );
}
