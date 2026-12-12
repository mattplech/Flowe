// SPDX-License-Identifier: AGPL-3.0-or-later

import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useBlocker } from '@tanstack/react-router';
import clsx from 'clsx';
import { useState } from 'react';
import { ApiError, conflictOf, fieldErrorsOf } from '../../shared/api';
import {
  formatDateTime,
  scheduleRemoval,
  takeBackRemoval,
  timeAgo,
  usePendingItems,
  useRegionalSettings,
} from '../../shared/lib';
import {
  ActionMenu,
  Alert,
  Button,
  CloseIcon,
  ConflictNotice,
  DialogButtons,
  DueDate,
  IconButton,
  MarkdownPreview,
  PencilIcon,
  phoneQuery,
  PriorityIcon,
  priorityLabels,
  TrashIcon,
  useMediaQuery,
  type Action,
} from '../../shared/ui';
import {
  createTag,
  removeAssignee,
  restoreTag,
  removeTag,
  taskQuery,
  useAddAssignee,
  useAddTag,
  useDeleteTask,
  useUpdateTask,
  type ProjectMember,
  type TaskChanges,
  type TaskDetail,
  type TaskTag,
} from './api';
import { TaskHistory } from '../activity';
import { AssigneesField } from './AssigneesField';
import { ColumnLabel, type TaskColumn } from './ColumnLabel';
import { taskConflictChanges } from './conflicts';
import { DiscardChangesDialog } from './DiscardChangesDialog';
import styles from './TaskDialog.module.css';
import { TaskDialogFrame } from './TaskDialogFrame';
import { TagsField, type TagInTrash } from './TagsField';
import { differ, dueAtOf, TaskForm, valuesOf, type TaskFormValues } from './TaskForm';

const formId = 'edit-task';

export interface TaskDetailDialogProps {
  /** The task key from the board's address, such as `WEB-42`. */
  taskKey: string;
  /** The board's columns, for the task's column. */
  columns: readonly TaskColumn[];
  /** The project key, for creating tags. */
  projectKey: string;
  /** The project's members, whom the assignee picker offers. */
  members: readonly ProjectMember[];
  /** The project's tags, which the tag picker offers. */
  projectTags: readonly TaskTag[];
  canEdit: boolean;
  /** ManageTags: the tag picker also creates tags (requirements §8.6). */
  canManageTags: boolean;
  /** With ManageTags: the project's tags in the trash, which the tag picker offers to restore. */
  tagsInTrash?: readonly TagInTrash[] | undefined;
  /** Asks for `tagsInTrash`, once a search in the tag picker names no tag. */
  onNeedTagsInTrash?: (() => void) | undefined;
  /** DeleteTask: "Delete task" moves the task to the trash (requirements §8.8). */
  canDelete: boolean;
  /** ViewActivityLog: the dialog shows the task's history (requirements §8.3, §10.1). */
  canViewHistory?: boolean | undefined;
  now: Date;
  /** Closes the dialog by removing the task from the address, which asks first while there are unsaved changes. */
  onClose: () => void;
  /** The task as the server returned it after a change, for the board's card. */
  onChanged: (task: TaskDetail) => void;
  onDeleted: (task: TaskDetail) => void;
  /** A tag created or restored from the tag picker, for the board's tags. */
  onTagCreated: (tag: TaskTag) => void;
}

/**
 * The task detail dialog (requirements §8.3), opened over the board by `?task=WEB-42`. It opens in
 * view mode; "Edit" in its options menu turns the title, description, priority and due date into
 * a form saved with one "Save". Leaving with unsaved changes, by any way the address can change,
 * asks first. Controls the user's permissions don't allow are hidden.
 *
 * Saving a task someone else changed since the form opened is refused; the form stays, and a
 * notice lists their changes and offers Reload, which drops the user's, or Overwrite, which sends
 * them again with the version the task has now (requirements §9.1).
 *
 * Assignees and tags change in place in both modes, each change saved at once. A removal waits for
 * its "Undo" popup to run out before it is sent, and the item is hidden meanwhile (ADR 0041).
 */
export function TaskDetailDialog(props: TaskDetailDialogProps) {
  const query = useQuery(taskQuery(props.taskKey));

  if (query.data !== undefined) {
    return <LoadedTaskDialog {...props} task={query.data} reload={() => query.refetch()} />;
  }

  const missing = query.error instanceof ApiError && query.error.status === 404;
  return (
    <TaskDialogFrame
      label={`Task ${props.taskKey}`}
      onDismiss={props.onClose}
      header={
        <>
          <span className={styles.taskKey}>{props.taskKey.toUpperCase()}</span>
          <span className={styles.spacer} />
          <IconButton aria-label="Close" onPress={props.onClose}>
            <CloseIcon size={16} />
          </IconButton>
        </>
      }
    >
      <p className={clsx(styles.status)} role={query.isError ? 'alert' : 'status'}>
        {missing
          ? 'This task doesn’t exist, or it has been deleted.'
          : query.isError
            ? 'The task couldn’t be loaded. Check your connection and try again.'
            : 'Loading…'}
      </p>
    </TaskDialogFrame>
  );
}

type Notice = { message: string } | undefined;

function LoadedTaskDialog({
  task,
  reload,
  columns,
  projectKey,
  members,
  projectTags,
  canEdit,
  canManageTags,
  tagsInTrash,
  onNeedTagsInTrash,
  canDelete,
  canViewHistory = false,
  now,
  onClose,
  onChanged,
  onDeleted,
  onTagCreated,
}: TaskDetailDialogProps & {
  task: TaskDetail;
  reload: () => Promise<{ data?: TaskDetail | undefined }>;
}) {
  const regional = useRegionalSettings();
  const isPhone = useMediaQuery(phoneQuery);
  const [editing, setEditing] = useState<{ values: TaskFormValues; base: TaskDetail }>();
  // The task as someone else left it, after a save was refused because of their change.
  const [conflict, setConflict] = useState<TaskDetail>();
  const [notice, setNotice] = useState<Notice>();
  const update = useUpdateTask();
  const remove = useDeleteTask();
  const addAssignee = useAddAssignee();
  const addTag = useAddTag();
  const queryClient = useQueryClient();
  const pendingRemovals = usePendingItems(task.id);
  const assignees = task.assignees.filter((assignee) => !pendingRemovals.has(assignee.id));
  const tags = task.tags.filter((tag) => !pendingRemovals.has(tag.id));
  const column = columns.find((candidate) => candidate.id === task.columnId);
  const isDirty = editing !== undefined && differ(editing.values, valuesOf(editing.base));

  // Closing by any way the address changes asks first (requirements §8.3).
  const blocker = useBlocker({
    shouldBlockFn: () => isDirty,
    enableBeforeUnload: () => isDirty,
    withResolver: true,
  });

  const startEditing = () => {
    update.reset();
    setNotice(undefined);
    setConflict(undefined);
    setEditing({ values: valuesOf(task), base: task });
  };

  const stopEditing = () => {
    update.reset();
    setConflict(undefined);
    setEditing(undefined);
  };

  const reloadAfterConflict = async () => {
    setNotice(undefined);
    stopEditing();
    const { data } = await reload();
    if (data !== undefined) {
      onChanged(data);
    }
  };

  /**
   * Sends the fields the user changed since the form opened. Overwrite sends them with the version
   * of the task as someone else left it, so the fields the user didn't change keep that change.
   */
  const save = (version?: number) => {
    if (editing === undefined) {
      return;
    }
    const before = valuesOf(editing.base);
    const after = editing.values;
    if (!differ(after, before)) {
      stopEditing();
      return;
    }
    const changes: TaskChanges = { version: version ?? editing.base.version };
    if (after.title !== before.title) changes.title = after.title;
    if (after.description !== before.description) changes.description = after.description;
    if (after.priority !== before.priority) changes.priority = after.priority;
    if (dueAtOf(after) !== dueAtOf(before)) changes.dueAt = dueAtOf(after);
    setNotice(undefined);
    update.mutate(
      { taskKey: task.key, changes },
      {
        onSuccess: (saved) => {
          setConflict(undefined);
          setEditing(undefined);
          onChanged(saved);
        },
        onError: (error) => {
          const current = conflictOf(error) as TaskDetail | undefined;
          if (current !== undefined) {
            // Unsaved edits are never replaced silently (requirements §9.1): the form stays.
            setConflict(current);
            return;
          }
          setConflict(undefined);
          if (!(error instanceof ApiError)) {
            setNotice({ message: 'Flowe can’t be reached. Check your connection and try again.' });
          } else if (error.code === 'task.not_found') {
            setNotice({ message: 'This task has been deleted in the meantime.' });
          } else if (error.code !== 'validation.failed') {
            setNotice({ message: error.message });
          }
        },
      },
    );
  };

  /** Moves the task to the trash; the board shows the "Undo" popup that restores it (requirements §8.8). */
  const deleteTask = () => {
    setNotice(undefined);
    remove.mutate(task.key, {
      onSuccess: () => {
        onDeleted(task);
      },
      onError: (error) => {
        setNotice({
          message:
            error instanceof ApiError
              ? error.message
              : 'Flowe can’t be reached. Check your connection and try again.',
        });
      },
    });
  };

  const actions: Action[] = [
    ...(canEdit && editing === undefined
      ? [{ id: 'edit', label: 'Edit', icon: <PencilIcon size={16} aria-hidden /> }]
      : []),
    ...(canDelete
      ? [
          {
            id: 'delete',
            label: 'Delete task',
            icon: <TrashIcon size={16} aria-hidden />,
            isDanger: true,
          },
        ]
      : []),
  ];
  const menu =
    actions.length > 0 ? (
      <ActionMenu
        label="Task options"
        actions={actions}
        onAction={(action) => {
          if (action === 'edit') {
            startEditing();
          } else {
            deleteTask();
          }
        }}
      />
    ) : null;

  const identity = (
    <span className={clsx(styles.identity)}>
      <PriorityIcon priority={task.priority} />
      <span className={clsx(styles.taskKey)}>{task.key}</span>
      <span className={clsx(styles.separatorDot)} aria-hidden>
        ·
      </span>
      <ColumnLabel column={column} />
    </span>
  );

  const header =
    editing !== undefined && isPhone ? (
      <>
        <Button variant="quiet" onPress={stopEditing} className={styles.sheetAction}>
          Cancel
        </Button>
        <h2 className={clsx(styles.sheetTitle)}>Edit {task.key}</h2>
        <Button
          type="submit"
          form={formId}
          isDisabled={update.isPending}
          className={styles.sheetAction}
        >
          Save
        </Button>
      </>
    ) : isPhone ? (
      <>
        <IconButton aria-label="Close" onPress={onClose}>
          <CloseIcon size={16} />
        </IconButton>
        <span className={clsx(styles.sheetTitle)}>{identity}</span>
        {menu ?? <span className={styles.menuPlaceholder} />}
      </>
    ) : (
      <>
        {identity}
        <span className={styles.spacer} />
        {menu}
        <IconButton aria-label="Close" onPress={onClose}>
          <CloseIcon size={16} />
        </IconButton>
      </>
    );

  const reportListError = (error: unknown) => {
    setNotice({
      message:
        error instanceof ApiError
          ? error.message
          : 'Flowe can’t be reached. Check your connection and try again.',
    });
  };

  const assigneesField = (
    <AssigneesField
      assignees={assignees}
      members={members}
      canEdit={canEdit}
      onAdd={(userId) => {
        setNotice(undefined);
        // Choosing someone whose removal still waits for its popup undoes it, as "Undo" does; a
        // removal already sent is answered first, so the assignment arrives after it (ADR 0041).
        void takeBackRemoval(task.id, userId).then((undone) => {
          if (!undone) {
            addAssignee.mutate(
              { taskKey: task.key, userId },
              { onSuccess: onChanged, onError: reportListError },
            );
          }
        });
      }}
      onRemove={(userId) => {
        const assignee = task.assignees.find((candidate) => candidate.id === userId);
        scheduleRemoval({
          message: `${assignee?.displayName ?? 'Someone'} unassigned from ${task.key}`,
          scope: task.id,
          item: userId,
          send: async ({ keepalive }) => {
            const saved = await removeAssignee(task.key, userId, keepalive);
            queryClient.setQueryData(taskQuery(saved.key).queryKey, saved);
            onChanged(saved);
          },
        });
      }}
    />
  );

  const tagsField = (
    <TagsField
      tags={tags}
      projectTags={projectTags}
      canEdit={canEdit}
      canCreate={canManageTags}
      onAdd={(tagId) => {
        setNotice(undefined);
        // As for assignees: choosing a tag whose removal still waits undoes the removal (ADR 0041).
        void takeBackRemoval(task.id, tagId).then((undone) => {
          if (!undone) {
            addTag.mutate(
              { taskKey: task.key, tagId },
              { onSuccess: onChanged, onError: reportListError },
            );
          }
        });
      }}
      onRemove={(tagId) => {
        const tag = task.tags.find((candidate) => candidate.id === tagId);
        scheduleRemoval({
          message: `“${tag?.name ?? 'Tag'}” removed from ${task.key}`,
          scope: task.id,
          item: tagId,
          send: async ({ keepalive }) => {
            const saved = await removeTag(task.key, tagId, keepalive);
            queryClient.setQueryData(taskQuery(saved.key).queryKey, saved);
            onChanged(saved);
          },
        });
      }}
      onCreate={async (name, color) => {
        setNotice(undefined);
        try {
          const created = await createTag(projectKey, { name, color });
          onTagCreated(created);
          const saved = await addTag.mutateAsync({ taskKey: task.key, tagId: created.id });
          onChanged(saved);
          return true;
        } catch (error) {
          reportListError(error);
          return false;
        }
      }}
      tagsInTrash={tagsInTrash}
      onNeedTagsInTrash={onNeedTagsInTrash}
      onRestore={async (tagId) => {
        setNotice(undefined);
        try {
          const restored = await restoreTag(projectKey, tagId);
          onTagCreated(restored);
          const saved = await addTag.mutateAsync({ taskKey: task.key, tagId: restored.id });
          onChanged(saved);
          return true;
        } catch (error) {
          reportListError(error);
          return false;
        }
      }}
    />
  );

  const metadata = (
    <dl className={clsx(styles.metadata)}>
      <div className={clsx(styles.metadataRow)}>
        <dt>Column</dt>
        <dd>
          <bdi>{column?.name}</bdi>
        </dd>
      </div>
      <div className={clsx(styles.metadataRow)}>
        <dt>Created</dt>
        <dd>
          {formatDateTime(task.createdAt, now, regional)} by <bdi>{task.createdBy.displayName}</bdi>
        </dd>
      </div>
      <div className={clsx(styles.metadataRow)}>
        <dt>Updated</dt>
        <dd>
          <time
            dateTime={task.updatedAt}
            title={formatDateTime(task.updatedAt, now, regional, { year: 'always' })}
          >
            {timeAgo(task.updatedAt, now)}
          </time>
        </dd>
      </div>
      {task.completedAt != null && (
        <div className={clsx(styles.metadataRow)}>
          <dt>Completed</dt>
          <dd>{formatDateTime(task.completedAt, now, regional)}</dd>
        </div>
      )}
    </dl>
  );

  return (
    <>
      <TaskDialogFrame
        label={`Task ${task.key}: ${task.title}`}
        onDismiss={onClose}
        header={header}
        notice={
          editing !== undefined && conflict !== undefined ? (
            <div className={clsx(styles.notice)}>
              <ConflictNotice
                subject="this task"
                changes={taskConflictChanges(editing.base, conflict, now, regional)}
                isPending={update.isPending}
                onReload={() => void reloadAfterConflict()}
                onOverwrite={() => {
                  save(conflict.version);
                }}
              />
            </div>
          ) : (
            notice !== undefined && (
              <div className={clsx(styles.notice)}>
                <Alert className={clsx(styles.noticeRow)}>
                  <span className={clsx(styles.noticeText)}>{notice.message}</span>
                </Alert>
              </div>
            )
          )
        }
        footer={
          editing !== undefined && !isPhone ? (
            <>
              <span className={clsx(styles.unsaved)}>
                {isDirty && (
                  <>
                    <span className={clsx(styles.unsavedDot)} aria-hidden />
                    Unsaved changes
                  </>
                )}
              </span>
              <DialogButtons>
                <Button variant="secondary" onPress={stopEditing}>
                  Cancel
                </Button>
                <Button type="submit" form={formId} isDisabled={update.isPending}>
                  Save
                </Button>
              </DialogButtons>
            </>
          ) : undefined
        }
      >
        {editing !== undefined ? (
          <TaskForm
            id={formId}
            values={editing.values}
            onChange={(values) => {
              setEditing({ ...editing, values });
            }}
            fieldErrors={fieldErrorsOf(update.error)}
            onSubmit={() => {
              save();
            }}
            properties={
              <>
                {assigneesField}
                {tagsField}
                <hr className={clsx(styles.divider)} />
                {metadata}
              </>
            }
          />
        ) : (
          <div className={clsx(styles.content)}>
            <div className={clsx(styles.main)}>
              <h2 className={clsx(styles.title, styles.titleArea)}>
                <bdi>{task.title}</bdi>
              </h2>
              <section className={clsx(styles.descriptionArea)} aria-labelledby="task-description">
                <h3 id="task-description" className={clsx(styles.sectionHeading)}>
                  Description
                </h3>
                {task.description === '' ? (
                  <p className={clsx(styles.empty)}>No description.</p>
                ) : (
                  <MarkdownPreview
                    markdown={task.description}
                    className={clsx(styles.description)}
                  />
                )}
              </section>
              {canViewHistory && (
                <div className={clsx(styles.historyArea)}>
                  <TaskHistory taskKey={task.key} changedAt={task.updatedAt} now={now} />
                </div>
              )}
            </div>
            <aside className={clsx(styles.properties)} aria-label="Properties">
              <dl className={clsx(styles.metadata)}>
                <div className={clsx(styles.metadataRow)}>
                  <dt>Priority</dt>
                  <dd className={clsx(styles.priority)}>
                    <PriorityIcon priority={task.priority} />
                    {priorityLabels[task.priority]}
                  </dd>
                </div>
                {task.dueAt != null && (
                  <div className={clsx(styles.metadataRow)}>
                    <dt>Due date</dt>
                    <dd>
                      <DueDate dueAt={task.dueAt} now={now} isCompleted={column?.isDone ?? false} />
                    </dd>
                  </div>
                )}
              </dl>
              {assigneesField}
              {tagsField}
              <hr className={clsx(styles.divider)} />
              {metadata}
            </aside>
          </div>
        )}
      </TaskDialogFrame>
      <DiscardChangesDialog
        isOpen={blocker.status === 'blocked'}
        onDiscard={() => {
          blocker.proceed?.();
        }}
        onKeepEditing={() => {
          blocker.reset?.();
        }}
      />
    </>
  );
}
