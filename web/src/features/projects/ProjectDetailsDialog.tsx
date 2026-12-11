// SPDX-License-Identifier: AGPL-3.0-or-later

import { useQuery } from '@tanstack/react-query';
import clsx from 'clsx';
import { useState } from 'react';
import { Button as AriaButton } from 'react-aria-components';
import { ApiError } from '../../shared/api';
import { count, formatDate, timeAgo, useRegionalSettings } from '../../shared/lib';
import {
  Avatar,
  AvatarStack,
  Button,
  Dialog,
  IconButton,
  MarkdownPreview,
  phoneQuery,
  SettingsIcon,
  Tag,
  useMediaQuery,
  type AccentName,
} from '../../shared/ui';
import { canOpenSettings, projectDetailsQuery, type ProjectDetails } from './api';
import { membersQuery } from './membersApi';
import { ProjectBadge } from './ProjectBadge';
import styles from './ProjectDetailsDialog.module.css';

export interface ProjectDetailsDialogProps {
  /** The project, with what is known of it before its details load. */
  project: { key: string; name: string; color: AccentName };
  onClose: () => void;
  /** "Project settings", shown when the user may open them (requirements §7.1). */
  onOpenSettings?: (() => void) | undefined;
  /** The members' count and avatars open the Members dialog; without it they are only shown. */
  onOpenMembers?: (() => void) | undefined;
}

/**
 * Project details (requirements §7.1): a read-only dialog with the project's icon, name and key,
 * its full description, the Owner, the members, the number of tasks, when and by whom the project
 * was created, and when anything in it last changed. Users who can open the project settings see
 * "Project settings" in its header.
 */
export function ProjectDetailsDialog({
  project,
  onClose,
  onOpenSettings,
  onOpenMembers,
}: ProjectDetailsDialogProps) {
  const details = useQuery(projectDetailsQuery(project.key));
  const isPhone = useMediaQuery(phoneQuery);
  const shown = details.data ?? project;
  const showSettings =
    onOpenSettings !== undefined &&
    details.data !== undefined &&
    canOpenSettings(details.data.permissions);

  return (
    <Dialog
      title={shown.name}
      subtitle={shown.key}
      leading={<ProjectBadge color={shown.color} />}
      headerActions={
        showSettings ? (
          isPhone ? (
            <IconButton aria-label="Project settings" onPress={onOpenSettings}>
              <SettingsIcon size={18} />
            </IconButton>
          ) : (
            <Button variant="secondary" onPress={onOpenSettings}>
              <SettingsIcon size={16} aria-hidden />
              Project settings
            </Button>
          )
        ) : undefined
      }
      isOpen
      onClose={onClose}
      className={clsx(styles.dialog)}
    >
      {details.data !== undefined ? (
        <DetailsBody details={details.data} onOpenMembers={onOpenMembers} />
      ) : details.isError ? (
        <p className={clsx(styles.message)} role="alert">
          {details.error instanceof ApiError && details.error.status === 404
            ? 'This project doesn’t exist anymore, or you can no longer view it.'
            : 'The project couldn’t be loaded. Try again later.'}
        </p>
      ) : (
        <p className={clsx(styles.message)}>Loading…</p>
      )}
    </Dialog>
  );
}

function DetailsBody({
  details,
  onOpenMembers,
}: {
  details: ProjectDetails;
  onOpenMembers: (() => void) | undefined;
}) {
  const regional = useRegionalSettings();
  const [now] = useState(() => new Date());
  const members = useQuery(membersQuery(details.key)).data ?? [];
  const membersText = count(details.memberCount, 'member');

  return (
    <div className={clsx(styles.layout)}>
      <section aria-labelledby="project-description" className={clsx(styles.description)}>
        <h3 id="project-description" className={clsx(styles.heading)}>
          Description
        </h3>
        {details.description.trim() === '' ? (
          <p className={clsx(styles.empty)}>No description yet.</p>
        ) : (
          <MarkdownPreview markdown={details.description} />
        )}
      </section>
      <div className={clsx(styles.facts)}>
        <dl className={clsx(styles.factGroup)}>
          {details.tags.length > 0 && (
            <div className={clsx(styles.fact)}>
              <dt>Project tags</dt>
              <dd>
                <ul className={clsx(styles.tags)}>
                  {details.tags.map((tag) => (
                    <li key={tag.id}>
                      <Tag name={tag.name} color={tag.color} />
                    </li>
                  ))}
                </ul>
              </dd>
            </div>
          )}
          <div className={clsx(styles.fact)}>
            <dt>Owner</dt>
            <dd className={clsx(styles.person)}>
              <Avatar user={details.owner} size="small" />
              <bdi>{details.owner.displayName}</bdi>
            </dd>
          </div>
          <div className={clsx(styles.fact)}>
            <dt>Members</dt>
            <dd>
              {onOpenMembers === undefined ? (
                <span className={clsx(styles.person)}>
                  <AvatarStack users={members} max={5} size="small" />
                  {membersText}
                </span>
              ) : (
                <AriaButton className={clsx(styles.membersButton)} onPress={onOpenMembers}>
                  <AvatarStack users={members} max={5} size="small" />
                  <span className={clsx(styles.link)}>{membersText}</span>
                </AriaButton>
              )}
            </dd>
          </div>
        </dl>
        <hr className={clsx(styles.separator)} />
        <dl className={clsx(styles.factGroup)}>
          <div className={clsx(styles.fact)}>
            <dt>Tasks</dt>
            <dd>{details.taskCount}</dd>
          </div>
          <div className={clsx(styles.fact)}>
            <dt>Created</dt>
            <dd>
              {formatDate(details.createdAt, regional)} by{' '}
              <bdi>{details.createdBy.displayName}</bdi>
            </dd>
          </div>
          <div className={clsx(styles.fact)}>
            <dt>Updated</dt>
            <dd>
              <time dateTime={details.lastChangedAt}>{timeAgo(details.lastChangedAt, now)}</time>
            </dd>
          </div>
        </dl>
      </div>
    </div>
  );
}
