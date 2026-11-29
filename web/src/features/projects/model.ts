// SPDX-License-Identifier: AGPL-3.0-or-later

import type { AccentName, AvatarUser, TagData } from '../../shared/ui';

/**
 * What the home page shows of a project (requirements §13.8). The API that returns it arrives with
 * projects in the first demo; until then this is the shape the page is built against.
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
  /** The members viewing the project right now (requirements §9.4). */
  viewers: readonly AvatarUser[];
}

export type ProjectRole = 'Admin' | 'Member' | 'Viewer';

/** A pending project invitation of the signed-in user (requirements §7.4). */
export interface ProjectInvitationSummary {
  id: string;
  project: Pick<ProjectSummary, 'id' | 'key' | 'name' | 'color' | 'tags'>;
  invitedBy: AvatarUser;
  role: ProjectRole;
}
