// SPDX-License-Identifier: AGPL-3.0-or-later

import type { ProjectSummary } from './model';

export type ProjectFilter = 'all' | 'owned' | 'shared' | 'favorites';
export type ProjectSort = 'lastEdited' | 'name';

export interface ProjectListOptions {
  filter: ProjectFilter;
  /** Text the name or the project key must contain; case and accents don't matter. */
  text: string;
  sort: ProjectSort;
  /** The signed-in user, who owns some projects and was invited to the others. */
  userId: string;
}

const collator = new Intl.Collator(undefined, { sensitivity: 'base', numeric: true });

/**
 * The projects of the "All projects" list (requirements §13.8): those matching the filter tab
 * and the filter text, in the chosen order. Every project's data is already loaded, so this
 * happens in the browser.
 */
export function listProjects(
  projects: readonly ProjectSummary[],
  { filter, text, sort, userId }: ProjectListOptions,
): ProjectSummary[] {
  const matches = textMatcher(text);
  return projects
    .filter((project) => matchesFilter(project, filter, userId) && matches(project))
    .toSorted(sort === 'name' ? byName : byLastEdited);
}

/**
 * The projects of the navigation menu (requirements §13.2): those whose name or key contains the
 * filter text, like the home page's filter field, with favorites first, each group by name.
 * `wasFavorite` groups them as they were when the menu opened, so a project starred meanwhile
 * keeps its place; projects it doesn't know are grouped as they are now.
 */
export function listMenuProjects(
  projects: readonly ProjectSummary[],
  text: string,
  wasFavorite: ReadonlyMap<string, boolean> = new Map(),
): ProjectSummary[] {
  const favorite = (project: ProjectSummary) => wasFavorite.get(project.id) ?? project.favorite;
  return projects
    .filter(textMatcher(text))
    .toSorted(
      (first, second) =>
        Number(favorite(second)) - Number(favorite(first)) || byName(first, second),
    );
}

/** How many recently opened projects the home page shows (requirements §13.8). */
export const recentProjectCount = 4;

/**
 * The projects under "Pick up where you left off" (requirements §13.8): the four the user opened
 * most recently, the latest first. Projects never opened aren't among them.
 */
export function listRecentProjects(projects: readonly ProjectSummary[]): ProjectSummary[] {
  return projects
    .filter((project) => project.lastOpenedAt !== undefined)
    .toSorted(
      // Compared as instants: the server writes the user's offset, which changes with summer time.
      (first, second) =>
        Date.parse(second.lastOpenedAt ?? '') - Date.parse(first.lastOpenedAt ?? '') ||
        byName(first, second),
    )
    .slice(0, recentProjectCount);
}

/**
 * The pending invitations of the navigation menu (requirements §13.2), narrowed by the filter text
 * like its projects, by the project's name or key.
 */
export function listMenuInvitations<T extends { project: { name: string; key: string } }>(
  invitations: readonly T[],
  text: string,
): T[] {
  const matches = textMatcher(text);
  return invitations.filter((invitation) => matches(invitation.project));
}

/** Whether the name or the project key contains the text; case and accents don't matter. */
function textMatcher(text: string): (project: { name: string; key: string }) => boolean {
  const needle = normalize(text.trim());
  return (project) =>
    needle === '' ||
    normalize(project.name).includes(needle) ||
    normalize(project.key).includes(needle);
}

function matchesFilter(project: ProjectSummary, filter: ProjectFilter, userId: string): boolean {
  switch (filter) {
    case 'all':
      return true;
    case 'owned':
      return project.owner.id === userId;
    case 'shared':
      return project.owner.id !== userId;
    case 'favorites':
      return project.favorite;
  }
}

/** The most recently edited first; names break ties, so the order never jumps. */
function byLastEdited(first: ProjectSummary, second: ProjectSummary): number {
  return second.lastEditedAt.localeCompare(first.lastEditedAt) || byName(first, second);
}

/** By name, then by project key, since names are not unique (requirements §7.1). */
function byName(first: ProjectSummary, second: ProjectSummary): number {
  return collator.compare(first.name, second.name) || first.key.localeCompare(second.key);
}

function normalize(text: string): string {
  return text
    .normalize('NFD')
    .replace(/\p{Mn}/gu, '')
    .toLocaleLowerCase();
}
