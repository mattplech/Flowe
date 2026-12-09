// SPDX-License-Identifier: AGPL-3.0-or-later

import { useQuery } from '@tanstack/react-query';
import clsx from 'clsx';
import { useEffect, useState } from 'react';
import {
  Button as AriaButton,
  ListBox,
  ListBoxItem,
  Menu,
  MenuItem,
  MenuTrigger,
  Popover,
  Separator,
} from 'react-aria-components';
import { timeAgo } from '../../shared/lib';
import {
  accentClass,
  ArrowLeftIcon,
  Avatar,
  Button,
  CheckIcon,
  ChevronDownIcon,
  ChevronRightIcon,
  CircleCheckIcon,
  Dialog,
  DialogButtons,
  DialogStatus,
  Alert,
  IconButton,
  phoneQuery,
  PlusIcon,
  ProjectIcon,
  SearchField,
  Select,
  TrashIcon,
  useMediaQuery,
  type AccentName,
} from '../../shared/ui';
import { ConfirmDialog, messageOf } from './ConfirmDialog';
import {
  canBeAssigned,
  membersQuery,
  projectInvitationsQuery,
  rankOf,
  roleLabels,
  rolesBelow,
  useChangeInvitationRole,
  useChangeMemberRole,
  useInviteeSearch,
  useInviteMember,
  useRemoveMember,
  useRevokeInvitation,
  type Invitee,
  type Member,
  type PendingInvitation,
  type RoleName,
} from './membersApi';
import styles from './MembersDialog.module.css';

export interface MembersDialogProps {
  project: { key: string; name: string; color: AccentName };
  /** The signed-in user, marked "You", whose role decides what they may change (requirements §7.3). */
  currentUserId: string;
  /** ManageMembers: inviting, changing roles, removing, and seeing pending invitations (requirements §7.4). */
  canManage: boolean;
  /** Opens on the invite step, as the board's "Invite" does. */
  startWithInvite?: boolean;
  onClose: () => void;
  /** After a change of membership, for whatever lists the members, such as the board. */
  onChanged: () => void;
}

type Confirmation =
  | { kind: 'remove'; member: Member }
  | { kind: 'viewer'; member: Member }
  | { kind: 'revoke'; invitation: PendingInvitation };

/**
 * The Members dialog (requirements §7.4): the project's members with their roles, highest first,
 * and, for users with ManageMembers, the pending invitations. Their roles can be changed within the
 * rank rules (requirements §7.3); removing a member, making one a Viewer and revoking an invitation
 * ask first (requirements §8.11). "Invite" turns the dialog into the invite step, which searches
 * active users by username or display name. There is no Leave button here.
 */
export function MembersDialog({
  project,
  currentUserId,
  canManage,
  startWithInvite = false,
  onClose,
  onChanged,
}: MembersDialogProps) {
  const isPhone = useMediaQuery(phoneQuery);
  const [inviting, setInviting] = useState(startWithInvite && canManage);
  const [confirming, setConfirming] = useState<Confirmation>();
  const members = useQuery(membersQuery(project.key));
  const invitations = useQuery({ ...projectInvitationsQuery(project.key), enabled: canManage });
  const myRole = members.data?.find((member) => member.id === currentUserId)?.role;
  const assignable = canManage && myRole !== undefined ? rolesBelow(myRole) : [];
  const changeRole = useChangeMemberRole(project.key);
  const changeInvitation = useChangeInvitationRole(project.key);
  const [error, setError] = useState<unknown>();

  const canChange = (role: RoleName) =>
    canManage && myRole !== undefined && rankOf(role) < rankOf(myRole);

  const changed = () => {
    setError(undefined);
    onChanged();
  };

  const chooseMemberRole = (member: Member, role: RoleName) => {
    if (role === member.role) {
      return;
    }
    if (canBeAssigned(member.role) && !canBeAssigned(role)) {
      setConfirming({ kind: 'viewer', member });
      return;
    }
    changeRole.mutate({ userId: member.id, role }, { onSuccess: changed, onError: setError });
  };

  if (inviting && myRole !== undefined) {
    return (
      <InviteStep
        project={project}
        roles={assignable}
        onBack={() => {
          setInviting(false);
        }}
        onClose={onClose}
        onInvited={() => {
          setInviting(false);
          changed();
        }}
      />
    );
  }

  const subtitle = (
    <>
      <bdi>{project.name}</bdi> · {project.key}
    </>
  );
  const pending = canManage ? (invitations.data ?? []) : [];

  return (
    <>
      <Dialog
        title="Members"
        subtitle={subtitle}
        leading={<ProjectBadge color={project.color} />}
        headerActions={
          canManage && !isPhone ? (
            <Button
              onPress={() => {
                setInviting(true);
              }}
            >
              <PlusIcon size={16} aria-hidden />
              Invite
            </Button>
          ) : undefined
        }
        isOpen
        onClose={onClose}
        className={clsx(styles.dialog)}
        footer={
          canManage && isPhone ? (
            <Button
              className={clsx(styles.wide)}
              onPress={() => {
                setInviting(true);
              }}
            >
              <PlusIcon size={16} aria-hidden />
              Invite
            </Button>
          ) : error !== undefined ? (
            <DialogStatus>
              <Alert>{messageOf(error)}</Alert>
            </DialogStatus>
          ) : undefined
        }
      >
        {members.isError ? (
          <p className={clsx(styles.empty)} role="alert">
            The members couldn’t be loaded. Try again later.
          </p>
        ) : (
          <section aria-labelledby="members-heading" className={clsx(styles.group)}>
            <h3 id="members-heading" className={clsx(styles.heading)}>
              Members{' '}
              {members.data !== undefined && (
                <span className={clsx(styles.count)}>{members.data.length}</span>
              )}
            </h3>
            <ul className={clsx(styles.list)}>
              {(members.data ?? []).map((member) => (
                <PersonRow
                  key={member.id}
                  person={member}
                  isYou={member.id === currentUserId}
                  detail={`@${member.username}`}
                  role={
                    canChange(member.role) ? (
                      <RoleControl
                        person={member}
                        role={member.role}
                        roles={assignable}
                        removeLabel="Remove from project"
                        onRole={(role) => {
                          chooseMemberRole(member, role);
                        }}
                        onRemove={() => {
                          setConfirming({ kind: 'remove', member });
                        }}
                      />
                    ) : (
                      <span className={clsx(styles.role)}>{roleLabels[member.role]}</span>
                    )
                  }
                />
              ))}
            </ul>
          </section>
        )}
        {pending.length > 0 && (
          <section aria-labelledby="invitations-heading" className={clsx(styles.group)}>
            <h3 id="invitations-heading" className={clsx(styles.heading)}>
              Pending invitations <span className={clsx(styles.count)}>{pending.length}</span>
            </h3>
            <ul className={clsx(styles.list)}>
              {pending.map((invitation) => (
                <PersonRow
                  key={invitation.id}
                  person={invitation.user}
                  detail={
                    <>
                      @{invitation.user.username} · Invited by{' '}
                      <bdi>{invitation.invitedBy.displayName}</bdi>,{' '}
                      {timeAgo(invitation.invitedAt, new Date())}
                    </>
                  }
                  role={
                    canChange(invitation.role) ? (
                      <RoleControl
                        person={invitation.user}
                        role={invitation.role}
                        roles={assignable}
                        removeLabel="Revoke invitation"
                        onRole={(role) => {
                          if (role !== invitation.role) {
                            changeInvitation.mutate(
                              { invitationId: invitation.id, role },
                              { onSuccess: changed, onError: setError },
                            );
                          }
                        }}
                        onRemove={() => {
                          setConfirming({ kind: 'revoke', invitation });
                        }}
                      />
                    ) : (
                      <span className={clsx(styles.role)}>{roleLabels[invitation.role]}</span>
                    )
                  }
                />
              ))}
            </ul>
          </section>
        )}
      </Dialog>
      {confirming !== undefined && (
        <MembershipConfirmation
          confirmation={confirming}
          project={project}
          onClose={() => {
            setConfirming(undefined);
          }}
          onDone={() => {
            setConfirming(undefined);
            changed();
          }}
        />
      )}
    </>
  );
}

/** The project's icon in its color, at the start of the dialog's header. */
function ProjectBadge({ color }: { color: AccentName }) {
  return (
    <span className={clsx(styles.projectIcon, accentClass(color))}>
      <ProjectIcon size={16} aria-hidden />
    </span>
  );
}

/** A member or an invited user: avatar, display name, username and more, and their role at the end. */
function PersonRow({
  person,
  isYou = false,
  detail,
  role,
}: {
  person: {
    id: string;
    displayName: string;
    avatar?: { fileId: string; thumbnailFileId: string } | null;
  };
  isYou?: boolean;
  detail: React.ReactNode;
  role: React.ReactNode;
}) {
  return (
    <li className={clsx(styles.row)}>
      <Avatar user={person} size="large" />
      <span className={clsx(styles.person)}>
        <span className={clsx(styles.name)}>
          <bdi>{person.displayName}</bdi>
          {isYou && <span className={clsx(styles.you)}>You</span>}
        </span>
        <span className={clsx(styles.detail)}>{detail}</span>
      </span>
      {role}
    </li>
  );
}

/**
 * The role of someone ranked below the user, as a menu: the roles the user may give, the current
 * one checked, then the removal (requirements §7.3). On phones the menu is a sheet at the bottom.
 */
function RoleControl({
  person,
  role,
  roles,
  removeLabel,
  onRole,
  onRemove,
}: {
  person: {
    id: string;
    displayName: string;
    username: string;
    avatar?: { fileId: string; thumbnailFileId: string } | null;
  };
  role: RoleName;
  roles: readonly RoleName[];
  removeLabel: string;
  onRole: (role: RoleName) => void;
  onRemove: () => void;
}) {
  const isPhone = useMediaQuery(phoneQuery);
  const [isSheetOpen, setSheetOpen] = useState(false);
  const label = `Role of ${person.displayName}: ${roleLabels[role]}`;

  if (isPhone) {
    const choose = (action: () => void) => () => {
      setSheetOpen(false);
      action();
    };
    return (
      <>
        <AriaButton
          className={clsx(styles.roleButton)}
          aria-label={label}
          onPress={() => {
            setSheetOpen(true);
          }}
        >
          {roleLabels[role]}
          <ChevronRightIcon size={16} aria-hidden />
        </AriaButton>
        <Dialog
          title={person.displayName}
          subtitle={`@${person.username} · ${roleLabels[role]}`}
          leading={<Avatar user={person} size="large" />}
          isOpen={isSheetOpen}
          onClose={() => {
            setSheetOpen(false);
          }}
          phoneSheet="bottom"
        >
          <p className={clsx(styles.sheetLabel)}>Role</p>
          <div className={clsx(styles.sheetOptions)}>
            {roles.map((option) => (
              <AriaButton
                key={option}
                className={clsx(styles.sheetOption)}
                data-selected={option === role || undefined}
                onPress={choose(() => {
                  onRole(option);
                })}
              >
                {option === role ? (
                  <CircleCheckIcon size={16} aria-hidden />
                ) : (
                  <span className={styles.iconSpace} />
                )}
                {roleLabels[option]}
              </AriaButton>
            ))}
            <hr className={clsx(styles.separator)} />
            <AriaButton
              className={clsx(styles.sheetOption, styles.danger)}
              onPress={choose(onRemove)}
            >
              <TrashIcon size={16} aria-hidden />
              {removeLabel}
            </AriaButton>
          </div>
        </Dialog>
      </>
    );
  }

  return (
    <MenuTrigger>
      <AriaButton className={clsx(styles.roleButton)} aria-label={label}>
        {roleLabels[role]}
        <ChevronDownIcon size={16} aria-hidden />
      </AriaButton>
      <Popover className={clsx(styles.popover)} placement="bottom end">
        <Menu
          className={clsx(styles.menu)}
          aria-label={`Role of ${person.displayName}`}
          onAction={(key) => {
            if (key === 'remove') {
              onRemove();
            } else {
              onRole(key as RoleName);
            }
          }}
        >
          {roles.map((option) => (
            <MenuItem
              key={option}
              id={option}
              textValue={roleLabels[option]}
              className={clsx(styles.item)}
            >
              {option === role ? (
                <CircleCheckIcon size={16} className={styles.check} aria-label="Current role" />
              ) : (
                <span className={styles.iconSpace} />
              )}
              {roleLabels[option]}
            </MenuItem>
          ))}
          <Separator className={clsx(styles.separator)} />
          <MenuItem
            id="remove"
            textValue={removeLabel}
            className={clsx(styles.item, styles.danger)}
          >
            <TrashIcon size={16} aria-hidden />
            {removeLabel}
          </MenuItem>
        </Menu>
      </Popover>
    </MenuTrigger>
  );
}

/** The confirmations of requirements §8.11 for removing a member, making one a Viewer and revoking an invitation. */
function MembershipConfirmation({
  confirmation,
  project,
  onClose,
  onDone,
}: {
  confirmation: Confirmation;
  project: { key: string; name: string };
  onClose: () => void;
  onDone: () => void;
}) {
  const remove = useRemoveMember(project.key);
  const changeRole = useChangeMemberRole(project.key);
  const revoke = useRevokeInvitation(project.key);

  switch (confirmation.kind) {
    case 'remove': {
      const { member } = confirmation;
      return (
        <ConfirmDialog
          title={`Remove ${member.displayName} from the project?`}
          confirmLabel="Remove"
          isPending={remove.isPending}
          error={remove.error}
          onClose={onClose}
          onConfirm={() => {
            remove.mutate(member.id, { onSuccess: onDone });
          }}
        >
          <bdi>{member.displayName}</bdi> loses access to <bdi>{project.name}</bdi> and is
          unassigned from its tasks. They can be invited again later.
        </ConfirmDialog>
      );
    }
    case 'viewer': {
      const { member } = confirmation;
      return (
        <ConfirmDialog
          title={`Make ${member.displayName} a Viewer?`}
          confirmLabel="Make Viewer"
          isDanger={false}
          isPending={changeRole.isPending}
          error={changeRole.error}
          onClose={onClose}
          onConfirm={() => {
            changeRole.mutate({ userId: member.id, role: 'viewer' }, { onSuccess: onDone });
          }}
        >
          Viewers can’t be assigned to tasks, so <bdi>{member.displayName}</bdi> is unassigned from
          all tasks in <bdi>{project.name}</bdi>.
        </ConfirmDialog>
      );
    }
    case 'revoke': {
      const { invitation } = confirmation;
      return (
        <ConfirmDialog
          title={`Revoke the invitation for ${invitation.user.displayName}?`}
          confirmLabel="Revoke invitation"
          isPending={revoke.isPending}
          error={revoke.error}
          onClose={onClose}
          onConfirm={() => {
            revoke.mutate(invitation.id, { onSuccess: onDone });
          }}
        >
          <bdi>{invitation.user.displayName}</bdi> can no longer join <bdi>{project.name}</bdi> with
          this invitation. You can invite them again later.
        </ConfirmDialog>
      );
    }
  }
}

/**
 * The invite step (requirements §7.4): search active users by username or display name, choose one,
 * and send the invitation with a role ranked below the user's own, Viewer unless changed. Members
 * and people with a pending invitation are listed but can't be chosen.
 */
function InviteStep({
  project,
  roles,
  onBack,
  onClose,
  onInvited,
}: {
  project: { key: string; name: string };
  roles: readonly RoleName[];
  onBack: () => void;
  onClose: () => void;
  onInvited: () => void;
}) {
  const isPhone = useMediaQuery(phoneQuery);
  const [text, setText] = useState('');
  const searchText = useDebounced(text, 250);
  const [chosen, setChosen] = useState<string>();
  const [role, setRole] = useState<RoleName>(
    roles.includes('viewer') ? 'viewer' : (roles.at(-1) ?? 'viewer'),
  );
  const search = useInviteeSearch(project.key, searchText);
  const invite = useInviteMember(project.key);
  const found = search.data ?? [];
  const chosenInvitee = found.find(
    (invitee) => invitee.user.id === chosen && invitee.status === 'available',
  );

  const send = () => {
    if (chosenInvitee !== undefined) {
      invite.mutate({ userId: chosenInvitee.user.id, role }, { onSuccess: onInvited });
    }
  };

  const roleOptions = roles.map((option) => ({ id: option, label: roleLabels[option] }));
  const roleSelect = isPhone ? (
    <Select label="Role" options={roleOptions} value={role} onChange={setRole} />
  ) : (
    <span className={clsx(styles.footerRole)}>
      <span aria-hidden>Role</span>
      <Select aria-label="Role" options={roleOptions} value={role} onChange={setRole} />
    </span>
  );
  const sendButton = (
    <Button
      isDisabled={chosenInvitee === undefined || invite.isPending}
      onPress={send}
      className={clsx(isPhone && styles.wide)}
    >
      Send invitation
    </Button>
  );

  return (
    <Dialog
      title={`Invite to ${project.name}`}
      subtitle="Only people with an account can be invited."
      leading={
        <IconButton aria-label="Back to the members" onPress={onBack}>
          <ArrowLeftIcon size={16} />
        </IconButton>
      }
      isOpen
      onClose={onClose}
      className={clsx(styles.dialog)}
      footer={
        isPhone ? (
          <div className={clsx(styles.phoneFooter)}>
            {roleSelect}
            {invite.error != null && <Alert>{messageOf(invite.error)}</Alert>}
            {sendButton}
          </div>
        ) : (
          <>
            <DialogStatus>
              <div className={clsx(styles.footerStatus)}>
                {roleSelect}
                {invite.error != null && <Alert>{messageOf(invite.error)}</Alert>}
              </div>
            </DialogStatus>
            <DialogButtons>
              <Button variant="secondary" onPress={onBack}>
                Cancel
              </Button>
              {sendButton}
            </DialogButtons>
          </>
        )
      }
    >
      <SearchField
        aria-label="Search by name or username"
        placeholder="Search by name or username"
        value={text}
        onChange={(value) => {
          setText(value);
          setChosen(undefined);
        }}
      />
      {searchText.trim() === '' ? (
        <p className={clsx(styles.empty)}>Type a name or username to find people.</p>
      ) : search.isError ? (
        <p className={clsx(styles.empty)} role="alert">
          {messageOf(search.error)}
        </p>
      ) : search.data !== undefined && found.length === 0 ? (
        <p className={clsx(styles.empty)}>
          No active users match “<bdi>{searchText.trim()}</bdi>”.
        </p>
      ) : (
        <ListBox
          aria-label="People"
          selectionMode="single"
          // Escape closes the dialog, rather than clearing the choice first.
          escapeKeyBehavior="none"
          selectedKeys={chosen === undefined ? [] : [chosen]}
          disabledKeys={found
            .filter((invitee) => invitee.status !== 'available')
            .map((invitee) => invitee.user.id)}
          onSelectionChange={(keys) => {
            const [key] = keys === 'all' ? [] : [...keys];
            setChosen(key === undefined ? undefined : String(key));
          }}
          className={clsx(styles.results)}
          items={found}
        >
          {(invitee: Invitee) => (
            <ListBoxItem
              id={invitee.user.id}
              textValue={`${invitee.user.displayName} @${invitee.user.username}`}
              className={clsx(styles.result)}
            >
              {({ isSelected }) => (
                <>
                  <Avatar user={invitee.user} size="large" />
                  <span className={clsx(styles.person)}>
                    <span className={clsx(styles.name)}>
                      <bdi>{invitee.user.displayName}</bdi>
                    </span>
                    <span className={clsx(styles.detail)}>@{invitee.user.username}</span>
                  </span>
                  {invitee.status === 'member' ? (
                    <span className={clsx(styles.status)}>Already a member</span>
                  ) : invitee.status === 'invited' ? (
                    <span className={clsx(styles.status)}>Already invited</span>
                  ) : (
                    isSelected && <CheckIcon size={16} className={styles.check} aria-hidden />
                  )}
                </>
              )}
            </ListBoxItem>
          )}
        </ListBox>
      )}
    </Dialog>
  );
}

/** The value once it has stopped changing for a while, so a search runs when the user pauses typing. */
function useDebounced<T>(value: T, delayMs: number): T {
  const [settled, setSettled] = useState(value);
  useEffect(() => {
    const timer = setTimeout(() => {
      setSettled(value);
    }, delayMs);
    return () => {
      clearTimeout(timer);
    };
  }, [value, delayMs]);
  return settled;
}
