// SPDX-License-Identifier: AGPL-3.0-or-later

import type { AccentName, AvatarUser, TagData } from '../../shared/ui';
import type { ApiProjectSummary, PermissionCode } from './api';
import { roleLabels, type OwnInvitation } from './membersApi';

/**
 * What the home page shows of a project (requirements §13.8). The members viewing it come from the
 * API with live updates (step 6); until then they are empty.
 */
export interface ProjectSummary {
  id: string;
  key: string;
  name: string;
  /** The project's color (requirements §7.1), which its icon is drawn in. */
  color: AccentName;
  owner: AvatarUser;
  taskCount: number;
  /** The project's own labels (requirements §7.1), not the tags of its tasks. */
  tags: readonly TagData[];
  /** Whether the signed-in user marked the project as a favorite. */
  favorite: boolean;
  /** When anything in the project last changed, as an ISO 8601 instant. */
  lastEditedAt: string;
  /** When the signed-in user last opened its board, as an ISO 8601 instant; never, if absent. */
  lastOpenedAt?: string | undefined;
  /** The members viewing the project right now (requirements §9.4). */
  viewers: readonly AvatarUser[];
  /** The user's permissions in the project, which decide the items of its options menu. */
  permissions: readonly PermissionCode[];
}

export function toProjectSummary(project: ApiProjectSummary): ProjectSummary {
  return {
    id: project.id,
    key: project.key,
    name: project.name,
    color: project.color,
    owner: { id: project.owner.id, displayName: project.owner.displayName },
    taskCount: project.taskCount,
    tags: project.tags.map(toTagData),
    favorite: project.favorite,
    lastEditedAt: project.lastChangedAt,
    lastOpenedAt: project.lastOpenedAt ?? undefined,
    viewers: [],
    permissions: project.permissions,
  };
}

export type ProjectRole = 'Owner' | 'Admin' | 'Member' | 'Viewer';

/** A pending project invitation of the signed-in user (requirements §7.4). */
export interface ProjectInvitationSummary {
  id: string;
  project: Pick<ProjectSummary, 'id' | 'key' | 'name' | 'color' | 'tags'>;
  invitedBy: AvatarUser;
  role: ProjectRole;
}

export function toInvitationSummary(invitation: OwnInvitation): ProjectInvitationSummary {
  return {
    id: invitation.id,
    project: {
      id: invitation.project.id,
      key: invitation.project.key,
      name: invitation.project.name,
      color: invitation.project.color,
      tags: invitation.project.tags.map(toTagData),
    },
    invitedBy: { id: invitation.invitedBy.id, displayName: invitation.invitedBy.displayName },
    role: roleLabels[invitation.role],
  };
}

/** A project tag as the shared tag components draw it. */
export function toTagData(tag: { id: string; name: string; color: AccentName }): TagData {
  return { id: tag.id, name: tag.name, color: tag.color };
}
