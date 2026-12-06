// SPDX-License-Identifier: AGPL-3.0-or-later

import type { CalendarDateTime } from '@internationalized/date';
import clsx from 'clsx';
import type { ReactNode } from 'react';
import { limits } from '../../shared/api';
import { timestampOf, wallClockOf } from '../../shared/lib';
import {
  DateTimeField,
  Form,
  MarkdownEditor,
  PriorityIcon,
  priorityLabels,
  Select,
  TextField,
} from '../../shared/ui';
import type { Priority, TaskDetail } from './api';
import styles from './TaskDialog.module.css';

/** The fields of a task that users fill in (requirements §8.3); lists join them with their steps. */
export interface TaskFormValues {
  title: string;
  description: string;
  priority: Priority;
  dueAt: CalendarDateTime | null;
}

export const emptyTask: TaskFormValues = {
  title: '',
  description: '',
  priority: 'normal',
  dueAt: null,
};

export function valuesOf(task: TaskDetail): TaskFormValues {
  return {
    title: task.title,
    description: task.description,
    priority: task.priority,
    dueAt: task.dueAt == null ? null : wallClockOf(task.dueAt),
  };
}

/** The due date as the server reads it: a time on the user's clock, or null to clear it. */
export function dueAtOf(values: TaskFormValues): string | null {
  return values.dueAt === null ? null : timestampOf(values.dueAt);
}

/** Whether two sets of values differ in anything the user would lose. */
export function differ(left: TaskFormValues, right: TaskFormValues): boolean {
  return (
    left.title !== right.title ||
    left.description !== right.description ||
    left.priority !== right.priority ||
    dueText(left) !== dueText(right)
  );
}

function dueText(values: TaskFormValues): string {
  return values.dueAt?.toString() ?? '';
}

const priorityOptions = (['low', 'normal', 'high', 'critical'] as const).map((id) => ({
  id,
  label: priorityLabels[id],
}));

/**
 * The form of the create-task dialog and of the task detail dialog's edit mode (requirements
 * §8.3): title and description in the main part; priority and due date beside them, followed by
 * whatever else the dialog shows there. On phones the properties sit between the title and the
 * description, as in view mode.
 */
export function TaskForm({
  id,
  values,
  onChange,
  fieldErrors,
  onSubmit,
  properties,
}: {
  id: string;
  values: TaskFormValues;
  onChange: (values: TaskFormValues) => void;
  fieldErrors: Record<string, string[]>;
  onSubmit: () => void;
  /** More of the properties, such as the task's column and times. */
  properties?: ReactNode;
}) {
  const set = <K extends keyof TaskFormValues>(field: K, value: TaskFormValues[K]) => {
    onChange({ ...values, [field]: value });
  };

  return (
    <Form id={id} fieldErrors={fieldErrors} onSubmit={onSubmit} className={clsx(styles.form)}>
      {/* Not the form itself, which stacks its children: the content lays out its own. */}
      <div className={clsx(styles.content)}>
        <div className={clsx(styles.main)}>
          <div className={clsx(styles.titleField, styles.titleArea)}>
            <TextField
              name="title"
              label="Title"
              compact
              value={values.title}
              onChange={(title) => {
                set('title', title);
              }}
              maxLength={limits.NewTask.title.maxLength}
              isRequired
            />
          </div>
          <div className={clsx(styles.descriptionArea)}>
            <MarkdownEditor
              label="Description"
              name="description"
              value={values.description}
              onChange={(description) => {
                set('description', description);
              }}
              placeholder="Add a description"
              maxLength={limits.NewTask.description.maxLength}
            />
          </div>
        </div>
        <aside className={clsx(styles.properties)} aria-label="Properties">
          <div className={clsx(styles.property)}>
            <span className={clsx(styles.propertyLabel)}>Priority</span>
            <Select
              aria-label="Priority"
              options={priorityOptions}
              value={values.priority}
              onChange={(priority) => {
                set('priority', priority);
              }}
              icon={<PriorityIcon priority={values.priority} />}
            />
          </div>
          <div className={clsx(styles.property, styles.dueField)}>
            <DateTimeField
              label="Due date"
              name="dueAt"
              value={values.dueAt}
              onChange={(dueAt) => {
                set('dueAt', dueAt);
              }}
            />
          </div>
          {properties}
        </aside>
      </div>
    </Form>
  );
}
