// SPDX-License-Identifier: AGPL-3.0-or-later

import { fromDate } from '@internationalized/date';
import clsx from 'clsx';
import { Fragment, type ReactNode } from 'react';
import { formatDay, formatTimeOfDay, type RegionalSettings } from '../../shared/lib';
import { priorityLabels } from '../../shared/ui';
import type { ActivityChange, ActivityEntry } from './api';
import styles from './Activity.module.css';

export interface EntryTextOptions {
  regional: RegionalSettings;
  now: Date;
  /** In a task's history, the task is "the task": the dialog around it names it already. */
  inTask?: boolean;
  /** Shows a task that can still be opened as a link to it; a deleted task's key stays plain text. */
  taskLink?: ((taskKey: string, children: ReactNode) => ReactNode) | undefined;
}

/**
 * What an entry of the activity log says (requirements §10.1): who did what, such as "Mira Kowalski
 * moved WEB-42 Cookie-free analytics from In progress to Review". People are named by their current
 * display names; everything else as it was when it happened. A change made through a token or an
 * agent names its client: "Tomás Silva (via Claude)" (requirements §5.3).
 */
export function EntryText({ entry, ...options }: { entry: ActivityEntry } & EntryTextOptions) {
  const via = viaOf(entry);
  return (
    <>
      <strong className={clsx(styles.actor)}>
        <bdi>{entry.actor.user?.displayName ?? 'System'}</bdi>
      </strong>
      {via !== undefined && <span className={clsx(styles.via)}> ({via})</span>}{' '}
      {actionOf(entry, options)}
    </>
  );
}

/** The actor's name for screen readers and tests: the display name and, if any, the client. */
export function actorOf(entry: ActivityEntry): string {
  const via = viaOf(entry);
  const name = entry.actor.user?.displayName ?? 'System';
  return via === undefined ? name : `${name} (${via})`;
}

function viaOf({ actor }: ActivityEntry): string | undefined {
  switch (actor.channel) {
    case 'restApi':
      return actor.clientName == null ? 'via the REST API' : `via API token ‘${actor.clientName}’`;
    case 'mcp':
      return `via ${actor.clientName ?? 'MCP'}`;
    case 'browser':
    case 'system':
      return undefined;
    default:
      return actor.channel satisfies never;
  }
}

function actionOf(entry: ActivityEntry, options: EntryTextOptions): ReactNode {
  const task = <TaskReference entry={entry} options={options} />;
  const label = <bdi>{entry.target.label}</bdi>;
  const person = <bdi>{entry.target.user?.displayName ?? entry.target.label}</bdi>;
  const change = (field: string) => entry.changes.find((candidate) => candidate.field === field);
  const fromTo = (field: string) => {
    const found = change(field);
    return found === undefined ? null : <FromTo change={found} options={options} />;
  };
  // As the design words it: "renamed the column QA to Review".
  const renamed = () => {
    const name = change('name');
    return name === undefined ? (
      label
    ) : (
      <>
        <bdi>{name.oldValue}</bdi> to <bdi>{name.newValue}</bdi>
      </>
    );
  };
  const value = (field: string, which: 'old' | 'new') => {
    const found = change(field);
    return found === undefined ? null : valueOf(found, which, options);
  };

  switch (entry.action) {
    case 'task.created': {
      const column = value('column', 'new');
      return column === null ? (
        <>created {task}</>
      ) : (
        <>
          created {task} in {column}
        </>
      );
    }
    case 'task.updated':
      return <FieldChanges subject={<> of {task}</>} entry={entry} options={options} />;
    case 'task.moved':
      return change('column') === undefined ? (
        <>moved {task} within its column</>
      ) : (
        <>
          moved {task} {fromTo('column')}
        </>
      );
    case 'task.deleted':
      return <>moved {task} to the trash</>;
    case 'task.restored':
      return change('column') === undefined ? (
        <>restored {task} from the trash</>
      ) : (
        <>
          restored {task} from the trash to {value('column', 'new')}
        </>
      );
    case 'task.purged':
      return <>deleted {task} permanently</>;
    case 'task.assignee_added':
      return (
        <>
          added {value('assignees', 'new')} as an assignee of {task}
        </>
      );
    case 'task.assignee_removed':
      return (
        <>
          removed {value('assignees', 'old')} as an assignee of {task}
        </>
      );
    case 'task.tag_added':
      return (
        <>
          added the tag {value('tags', 'new')} to {task}
        </>
      );
    case 'task.tag_removed':
      return (
        <>
          removed the tag {value('tags', 'old')} from {task}
        </>
      );
    case 'column.created':
      return <>added the column {label}</>;
    case 'column.renamed':
      return <>renamed the column {renamed()}</>;
    case 'column.recolored':
      return (
        <>
          changed the color of the column {label} {fromTo('color')}
        </>
      );
    case 'column.moved':
      return <>moved the column {label}</>;
    case 'column.deleted':
      return <>moved the column {label} to the trash</>;
    case 'column.restored':
      return <>restored the column {label} from the trash</>;
    case 'column.purged':
      return <>deleted the column {label} permanently</>;
    case 'tag.created':
      return <>created the tag {label}</>;
    case 'tag.renamed':
      return <>renamed the tag {renamed()}</>;
    case 'tag.recolored':
      return (
        <>
          changed the color of the tag {label} {fromTo('color')}
        </>
      );
    case 'tag.deleted':
      return <>moved the tag {label} to the trash</>;
    case 'tag.restored':
      return <>restored the tag {label} from the trash</>;
    case 'tag.purged':
      return <>deleted the tag {label} permanently</>;
    case 'project.tag_created':
      return <>added the project tag {label}</>;
    case 'project.tag_renamed':
      return <>renamed the project tag {renamed()}</>;
    case 'project.tag_recolored':
      return (
        <>
          changed the color of the project tag {label} {fromTo('color')}
        </>
      );
    case 'project.tag_deleted':
      return <>removed the project tag {label}</>;
    case 'project.created':
      return <>created the project</>;
    case 'project.updated':
      return <FieldChanges subject="the project’s" entry={entry} options={options} />;
    case 'project.ownership_transferred':
      return <>transferred ownership of the project {fromTo('owner')}</>;
    case 'member.invited':
      return (
        <>
          invited {person} as {value('role', 'new')}
        </>
      );
    case 'member.invitation_role_changed':
      return (
        <>
          changed the role {person} is invited as {fromTo('role')}
        </>
      );
    case 'member.invitation_revoked':
      return <>revoked the invitation of {person}</>;
    case 'member.invitation_accepted':
      return <>accepted the invitation as {value('role', 'new')}</>;
    case 'member.invitation_declined':
      return <>declined the invitation</>;
    case 'member.role_changed':
      return (
        <>
          changed {person}’s role {fromTo('role')}
        </>
      );
    case 'member.removed':
      return <>removed {person} from the project</>;
    case 'member.left':
      return <>left the project</>;
    default:
      // Actions added later are named by their code until the viewer learns them.
      return <>made a change ({entry.action})</>;
  }
}

/** The task an entry is about: its key, a link while it can be opened, and its title at the time. */
function TaskReference({ entry, options }: { entry: ActivityEntry; options: EntryTextOptions }) {
  if (options.inTask === true) {
    return <>the task</>;
  }
  const key = entry.task?.key ?? entry.target.label;
  const title = entry.task?.title;
  const keyNode =
    entry.task?.exists === true && options.taskLink !== undefined ? (
      options.taskLink(key, key)
    ) : (
      <strong className={clsx(styles.deletedKey)}>{key}</strong>
    );
  return (
    <>
      {keyNode}
      {title != null && (
        <>
          {' '}
          <bdi>{title}</bdi>
        </>
      )}
    </>
  );
}

/**
 * The fields of an edit: "changed the priority of WEB-57 from Normal to High", and for several
 * fields "changed the title of WEB-57 from “A” to “B” and the priority from Normal to High". A
 * description is named without its text, which the log doesn't keep (requirements §10.1).
 */
function FieldChanges({
  subject,
  entry,
  options,
}: {
  /** For a task, " of WEB-42", after the first field's name; for the project, "the project’s", before it. */
  subject: ReactNode;
  entry: ActivityEntry;
  options: EntryTextOptions;
}) {
  const isProject = typeof subject === 'string';
  const clauses = entry.changes.map((change, index) => {
    const name = fieldNames[change.field] ?? change.field;
    const rest =
      change.valuesOmitted || change.field === 'description' ? null : (
        <> {<FromTo change={change} options={options} />}</>
      );
    if (index > 0) {
      return (
        <>
          the {name}
          {rest}
        </>
      );
    }
    return isProject ? (
      <>
        {subject} {name}
        {rest}
      </>
    ) : (
      <>
        the {name}
        {subject}
        {rest}
      </>
    );
  });
  if (clauses.length === 0) {
    return <>made a change</>;
  }
  return (
    <>
      changed{' '}
      {clauses.map((clause, index) => (
        <Fragment key={entry.changes[index]?.field ?? index}>
          {index === 0 ? '' : index === clauses.length - 1 ? ' and ' : ', '}
          {clause}
        </Fragment>
      ))}
    </>
  );
}

const fieldNames: Record<string, string> = {
  title: 'title',
  description: 'description',
  priority: 'priority',
  dueAt: 'due date',
  name: 'name',
  color: 'color',
};

/** "from In progress to Review", or only one side when the other was empty: "to Dec 14", "from Dec 10 to none". */
function FromTo({ change, options }: { change: ActivityChange; options: EntryTextOptions }) {
  const before = valueOf(change, 'old', options);
  const after = valueOf(change, 'new', options);
  if (before === null) {
    return <>to {after ?? 'none'}</>;
  }
  return (
    <>
      from {before} to {after ?? 'none'}
    </>
  );
}

/** A value as people read it: a person's current name, a priority's or a role's label, a date in the user's format. */
function valueOf(
  change: ActivityChange,
  which: 'old' | 'new',
  { regional, now }: EntryTextOptions,
): ReactNode {
  const user = which === 'old' ? change.oldUser : change.newUser;
  if (user !== null) {
    return <bdi>{user.displayName}</bdi>;
  }
  const text = which === 'old' ? change.oldValue : change.newValue;
  if (text == null) {
    return null;
  }
  switch (change.field) {
    case 'title':
    case 'tags':
      return (
        <>
          “<bdi>{text}</bdi>”
        </>
      );
    case 'priority':
      return (priorityLabels as Partial<Record<string, string>>)[text] ?? text;
    case 'role':
    case 'color':
      return text.charAt(0).toUpperCase() + text.slice(1);
    case 'dueAt':
      return formatDueDate(text, regional, now);
    default:
      return <bdi>{text}</bdi>;
  }
}

/**
 * A due date the log recorded, as an instant, on the user's clock: "Dec 14", and its time unless
 * it is the end of the day that a date picked without a time gets.
 */
export function formatDueDate(instant: string, regional: RegionalSettings, now: Date): string {
  // The log writes seven decimal places, more than every browser parses.
  const date = new Date(instant.replace(/(\.\d{3})\d+/, '$1'));
  if (Number.isNaN(date.getTime())) {
    return instant;
  }
  const zoned = fromDate(date, regional.timeZone);
  const thisYear = fromDate(now, regional.timeZone).year;
  const day = formatDay(zoned, regional.dateFormat, zoned.year !== thisYear);
  return zoned.hour === 23 && zoned.minute === 59
    ? day
    : `${day}, ${formatTimeOfDay(zoned.hour, zoned.minute, regional.timeFormat)}`;
}
