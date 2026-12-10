// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { useState } from 'react';
import {
  Button as AriaButton,
  Dialog as AriaDialog,
  DialogTrigger,
  ListBox,
  ListBoxItem,
  Popover,
} from 'react-aria-components';
import {
  Avatar,
  AvatarStack,
  Button,
  CheckIcon,
  CloseIcon,
  Dialog,
  IconButton,
  phoneQuery,
  PlusIcon,
  SearchField,
  useMediaQuery,
  VisuallyHidden,
} from '../../shared/ui';
import type { Person, ProjectMember } from './api';
import styles from './Assignees.module.css';

export interface AssigneesFieldProps {
  /** The task's assignees, those whose removal waits for its "Undo" popup already left out. */
  assignees: readonly Person[];
  /** The project's members, of whom those whose role can be assigned are offered (requirements §8.3). */
  members: readonly ProjectMember[];
  /** UpdateTask: the remove buttons and "Assign" are shown only with it. */
  canEdit: boolean;
  onAdd: (userId: string) => void;
  onRemove: (userId: string) => void;
}

/**
 * A task's assignees (requirements §8.3): each with its remove button, shown while the row is
 * hovered or focused and always on touch screens, and "Assign" below them, which opens a picker of
 * the members who can be assigned, with a search field. The picker toggles: choosing an assignee
 * removes them. With nobody assigned, only "Assign" is shown, and nothing without it. On phones the
 * assignees are one line of avatars that opens a sheet with the list and "Assign", or "Assign" that
 * opens the picker while nobody is assigned; the picker is a sheet too.
 */
export function AssigneesField(props: AssigneesFieldProps) {
  const isPhone = useMediaQuery(phoneQuery);
  // With nobody assigned and no "Assign", there is nothing to show.
  if (!props.canEdit && props.assignees.length === 0) {
    return null;
  }
  return isPhone ? <PhoneAssignees {...props} /> : <DesktopAssignees {...props} />;
}

function DesktopAssignees({ assignees, members, canEdit, onAdd, onRemove }: AssigneesFieldProps) {
  return (
    <section className={clsx(styles.field)} aria-labelledby="task-assignees">
      <h3 id="task-assignees" className={clsx(styles.headingText)}>
        Assignees
      </h3>
      <AssigneeList assignees={assignees} canEdit={canEdit} onRemove={onRemove} />
      {canEdit && (
        <DialogTrigger>
          <AriaButton className={clsx(styles.assign)}>
            <PlusIcon size={16} aria-hidden />
            Assign
          </AriaButton>
          <Popover className={clsx(styles.popover)} placement="bottom start">
            <AriaDialog className={clsx(styles.pickerDialog)} aria-label="Assign members">
              <AssigneePicker
                assignees={assignees}
                members={members}
                onAdd={onAdd}
                onRemove={onRemove}
              />
            </AriaDialog>
          </Popover>
        </DialogTrigger>
      )}
    </section>
  );
}

function PhoneAssignees({ assignees, members, canEdit, onAdd, onRemove }: AssigneesFieldProps) {
  const [isListOpen, setListOpen] = useState(false);
  const [isPickerOpen, setPickerOpen] = useState(false);
  const names = assignees.map((assignee) => assignee.displayName).join(', ');
  return (
    <div className={clsx(styles.phoneRow)}>
      <span className={clsx(styles.phoneLabel)}>Assignees</span>
      {assignees.length === 0 ? (
        <AriaButton
          className={clsx(styles.assign, styles.phoneAssign)}
          onPress={() => {
            setPickerOpen(true);
          }}
        >
          <PlusIcon size={16} aria-hidden />
          Assign
        </AriaButton>
      ) : (
        // Named by its text rather than aria-label, which would leave out what it shows.
        <AriaButton
          className={clsx(styles.line)}
          onPress={() => {
            setListOpen(true);
          }}
        >
          <VisuallyHidden>Assignees: </VisuallyHidden>
          <AvatarStack users={assignees} max={5} />
          <VisuallyHidden>{names}</VisuallyHidden>
        </AriaButton>
      )}
      <Dialog
        title="Assignees"
        isOpen={isListOpen && !isPickerOpen}
        onClose={() => {
          setListOpen(false);
        }}
        footer={
          canEdit ? (
            <Button
              className={clsx(styles.wide)}
              onPress={() => {
                setPickerOpen(true);
              }}
            >
              <PlusIcon size={16} aria-hidden />
              Assign
            </Button>
          ) : undefined
        }
      >
        {assignees.length === 0 ? (
          <p className={clsx(styles.none)}>Nobody is assigned.</p>
        ) : (
          <AssigneeList assignees={assignees} canEdit={canEdit} onRemove={onRemove} />
        )}
      </Dialog>
      <Dialog
        title="Assign members"
        isOpen={isPickerOpen}
        onClose={() => {
          setPickerOpen(false);
        }}
      >
        <AssigneePicker assignees={assignees} members={members} onAdd={onAdd} onRemove={onRemove} />
      </Dialog>
    </div>
  );
}

/** The assignees, each with its remove button; the list scrolls once it is long (requirements §8.3). */
function AssigneeList({
  assignees,
  canEdit,
  onRemove,
}: {
  assignees: readonly Person[];
  canEdit: boolean;
  onRemove: (userId: string) => void;
}) {
  if (assignees.length === 0) {
    return null;
  }
  return (
    <ul className={clsx(styles.list)}>
      {assignees.map((assignee) => (
        <li key={assignee.id} className={clsx(styles.assignee)}>
          <Avatar user={assignee} />
          <bdi className={clsx(styles.name)}>{assignee.displayName}</bdi>
          {canEdit && (
            <IconButton
              aria-label={`Unassign ${assignee.displayName}`}
              className={clsx(styles.remove)}
              onPress={() => {
                onRemove(assignee.id);
              }}
            >
              <CloseIcon size={16} />
            </IconButton>
          )}
        </li>
      ))}
    </ul>
  );
}

/**
 * The members who can be assigned, with a search field. Those assigned already are marked, and
 * choosing one of them unassigns them (requirements §8.3).
 */
function AssigneePicker({
  assignees,
  members,
  onAdd,
  onRemove,
}: {
  assignees: readonly Person[];
  members: readonly ProjectMember[];
  onAdd: (userId: string) => void;
  onRemove: (userId: string) => void;
}) {
  const [text, setText] = useState('');
  const needle = text.trim().toLocaleLowerCase();
  const assigned = new Set(assignees.map((assignee) => assignee.id));
  const shown = members.filter(
    (member) =>
      (member.canBeAssigned || assigned.has(member.id)) &&
      (needle === '' ||
        member.displayName.toLocaleLowerCase().includes(needle) ||
        member.username.toLocaleLowerCase().includes(needle)),
  );
  return (
    <div className={clsx(styles.picker)}>
      <SearchField
        aria-label="Search members"
        placeholder="Search members"
        value={text}
        onChange={setText}
      />
      {shown.length === 0 ? (
        <p className={clsx(styles.none)}>
          {needle === '' ? 'Nobody in this project can be assigned.' : 'No members match.'}
        </p>
      ) : (
        <ListBox
          aria-label="Members"
          selectionMode="multiple"
          // Escape closes the picker; by default it would clear the selection, unassigning everyone.
          escapeKeyBehavior="none"
          selectedKeys={[...assigned]}
          items={shown}
          className={clsx(styles.options)}
          onSelectionChange={(keys) => {
            const selected = new Set(
              keys === 'all' ? shown.map((member) => member.id) : [...keys].map(String),
            );
            for (const member of shown) {
              if (selected.has(member.id) && !assigned.has(member.id)) {
                onAdd(member.id);
              } else if (!selected.has(member.id) && assigned.has(member.id)) {
                onRemove(member.id);
              }
            }
          }}
        >
          {(member: ProjectMember) => (
            <ListBoxItem
              id={member.id}
              textValue={`${member.displayName} @${member.username}`}
              className={clsx(styles.option)}
            >
              {({ isSelected }) => (
                <>
                  <Avatar user={member} />
                  <span className={clsx(styles.person)}>
                    <bdi className={clsx(styles.name)}>{member.displayName}</bdi>
                    <span className={clsx(styles.username)}>@{member.username}</span>
                  </span>
                  {isSelected && <CheckIcon size={16} className={styles.check} aria-hidden />}
                </>
              )}
            </ListBoxItem>
          )}
        </ListBox>
      )}
    </div>
  );
}
