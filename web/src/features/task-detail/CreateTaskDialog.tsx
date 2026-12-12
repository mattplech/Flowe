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
import {
  createTag,
  restoreTag,
  useCreateTask,
  type ProjectMember,
  type TaskDetail,
  type TaskTag,
} from './api';
import { AssigneesField } from './AssigneesField';
import { ColumnLabel, type TaskColumn } from './ColumnLabel';
import { DiscardChangesDialog } from './DiscardChangesDialog';
import { TagsField, type TagInTrash } from './TagsField';
import styles from './TaskDialog.module.css';
import { TaskDialogFrame } from './TaskDialogFrame';
import { differ, dueAtOf, emptyTask, TaskForm, type TaskFormValues } from './TaskForm';

const formId = 'create-task';

/**
 * The create-task dialog (requirements §8.3), opened by a column's "New task". It looks like the
 * task detail dialog in edit mode, with "Create" instead of "Save" and no options menu. Nothing is
 * saved until "Create", assignees and tags included, so removing one takes effect at once, without
 * the "Undo" popup; closing it with anything entered asks first. A tag created from the tag picker
 * is the exception: it is a tag of the project, so it is saved at once.
 */
export function CreateTaskDialog({
  projectKey,
  column,
  members,
  projectTags,
  tagsInTrash,
  onNeedTagsInTrash,
  canManageTags,
  onClose,
  onCreated,
  onTagCreated,
}: {
  projectKey: string;
  /** The column the task is created in, at the top. */
  column: TaskColumn;
  /** The project's members, whom the assignee picker offers. */
  members: readonly ProjectMember[];
  /** The project's tags, which the tag picker offers. */
  projectTags: readonly TaskTag[];
  /** With ManageTags: the project's tags in the trash, which the tag picker offers to restore. */
  tagsInTrash?: readonly TagInTrash[] | undefined;
  /** Asks for `tagsInTrash`, once a search in the tag picker names no tag. */
  onNeedTagsInTrash?: (() => void) | undefined;
  /** ManageTags: the tag picker also creates tags (requirements §8.6). */
  canManageTags: boolean;
  onClose: () => void;
  onCreated: (task: TaskDetail) => void;
  /** A tag created or restored from the tag picker, for the board's tags. */
  onTagCreated: (tag: TaskTag) => void;
}) {
  const isPhone = useMediaQuery(phoneQuery);
  const [values, setValues] = useState<TaskFormValues>(emptyTask);
  const [confirming, setConfirming] = useState(false);
  const [assigneeIds, setAssigneeIds] = useState<readonly string[]>([]);
  const [tagIds, setTagIds] = useState<readonly string[]>([]);
  // Tags created here, until the board's tags include them.
  const [createdTags, setCreatedTags] = useState<readonly TaskTag[]>([]);
  const [tagError, setTagError] = useState<string>();
  const create = useCreateTask(projectKey);
  const isDirty = differ(values, emptyTask) || assigneeIds.length > 0 || tagIds.length > 0;
  const knownTags = [
    ...projectTags,
    ...createdTags.filter((created) => !projectTags.some((tag) => tag.id === created.id)),
  ];
  const tags = tagIds
    .map((id) => knownTags.find((tag) => tag.id === id))
    .filter((tag) => tag !== undefined);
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
        tags: [...tagIds],
      },
      {
        onSuccess: (task) => {
          onCreated(task);
        },
      },
    );
  };

  const error = tagError ?? formErrorOf(create.error);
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
            <>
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
              <TagsField
                tags={tags}
                projectTags={knownTags}
                canEdit
                canCreate={canManageTags}
                onAdd={(tagId) => {
                  setTagIds((ids) => (ids.includes(tagId) ? ids : [...ids, tagId]));
                }}
                onRemove={(tagId) => {
                  setTagIds((ids) => ids.filter((id) => id !== tagId));
                }}
                onCreate={async (name, color) => {
                  setTagError(undefined);
                  try {
                    const created = await createTag(projectKey, { name, color });
                    setCreatedTags((current) => [...current, created]);
                    setTagIds((ids) => [...ids, created.id]);
                    onTagCreated(created);
                    return true;
                  } catch (failure) {
                    setTagError(
                      failure instanceof ApiError
                        ? failure.message
                        : 'Flowe can’t be reached. Check your connection and try again.',
                    );
                    return false;
                  }
                }}
                tagsInTrash={tagsInTrash}
                onNeedTagsInTrash={onNeedTagsInTrash}
                onRestore={async (tagId) => {
                  setTagError(undefined);
                  try {
                    const restored = await restoreTag(projectKey, tagId);
                    setCreatedTags((current) => [...current, restored]);
                    setTagIds((ids) => [...ids, restored.id]);
                    onTagCreated(restored);
                    return true;
                  } catch (failure) {
                    setTagError(
                      failure instanceof ApiError
                        ? failure.message
                        : 'Flowe can’t be reached. Check your connection and try again.',
                    );
                    return false;
                  }
                }}
              />
            </>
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
