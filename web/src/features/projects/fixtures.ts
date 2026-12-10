// SPDX-License-Identifier: AGPL-3.0-or-later

import type { AccentName, AvatarUser, TagData } from '../../shared/ui';
import type { ProjectInvitationSummary, ProjectSummary } from './model';

/**
 * Made-up projects and invitations for the home page's tests, as the design shows them. The
 * signed-in user owns three of the projects. The app gets its data from the API.
 */

const maya: AvatarUser = { id: 'placeholder-maya', displayName: 'Maya Chen' };
const jonas: AvatarUser = { id: 'placeholder-jonas', displayName: 'Jonas Weber' };
const priya: AvatarUser = { id: 'placeholder-priya', displayName: 'Priya Nair' };
const sam: AvatarUser = { id: 'placeholder-sam', displayName: 'Sam Okafor' };
const lena: AvatarUser = { id: 'placeholder-lena', displayName: 'Lena Fischer' };

let tagNumber = 0;
function tags(...entries: [name: string, color: AccentName][]): TagData[] {
  return entries.map(([name, color]) => ({ id: `tag-${String(++tagNumber)}`, name, color }));
}

function minutesAgo(now: Date, minutes: number): string {
  return new Date(now.getTime() - minutes * 60_000).toISOString();
}

const hour = 60;
const day = 24 * hour;

export function sampleProjects(now: Date, user: AvatarUser): ProjectSummary[] {
  const project = (
    key: string,
    name: string,
    color: AccentName,
    owner: AvatarUser,
    taskCount: number,
    projectTags: TagData[],
    editedMinutesAgo: number,
    favorite = false,
    viewers: AvatarUser[] = [],
  ): ProjectSummary => ({
    id: `project-${key}`,
    key,
    name,
    color,
    owner,
    taskCount,
    tags: projectTags,
    favorite,
    lastEditedAt: minutesAgo(now, editedMinutesAgo),
    viewers,
    // The Owner may manage the project; anyone else here is a Member.
    permissions:
      owner.id === user.id
        ? [
            'view',
            'createTask',
            'updateTask',
            'deleteTask',
            'manageTags',
            'manageColumns',
            'manageMembers',
            'viewActivityLog',
            'purgeTrash',
            'manageProject',
          ]
        : ['view', 'createTask', 'updateTask', 'deleteTask', 'manageTags'],
  });

  return [
    project(
      'WEB',
      'Website Redesign',
      'blue',
      maya,
      32,
      tags(
        ['Design', 'blue'],
        ['Marketing', 'rose'],
        ['Q1', 'teal'],
        ['Frontend', 'violet'],
        ['Launch', 'blue'],
      ),
      5,
      true,
      [maya, jonas, priya],
    ),
    project(
      'MOB',
      'Mobile App 2.0',
      'violet',
      user,
      48,
      tags(['iOS', 'violet'], ['Android', 'green'], ['Sprint 14', 'slate'], ['Beta', 'amber']),
      18,
      true,
      [sam, lena],
    ),
    project(
      'API',
      'API Gateway Migration',
      'teal',
      jonas,
      21,
      tags(['Backend', 'green'], ['Infrastructure', 'slate'], ['Q2', 'teal']),
      hour,
      false,
      [jonas],
    ),
    project(
      'SPR',
      'Spring Campaign',
      'rose',
      priya,
      27,
      tags(['Marketing', 'rose'], ['Content', 'amber'], ['Launch', 'blue'], ['Social', 'violet']),
      3 * hour,
    ),
    project(
      'CO',
      'Customer Onboarding',
      'green',
      sam,
      15,
      tags(['Support', 'green'], ['UX research', 'violet'], ['Q1', 'teal'], ['Docs', 'slate']),
      day,
    ),
    project(
      'BUG',
      'Bug Triage',
      'amber',
      user,
      64,
      tags(['Bugs', 'rose'], ['Backend', 'green'], ['Weekly', 'slate'], ['Ops', 'amber']),
      day + 2 * hour,
      false,
      [maya],
    ),
    project(
      'HP',
      'Hiring Pipeline',
      'slate',
      lena,
      19,
      tags(['People', 'amber'], ['Recruiting', 'violet'], ['Q2', 'teal']),
      2 * day,
    ),
    project(
      'DS',
      'Design System',
      'blue',
      maya,
      41,
      tags(['Design', 'blue'], ['Frontend', 'violet'], ['Tokens', 'green'], ['A11y', 'teal']),
      3 * day,
      true,
    ),
    project(
      'SHD',
      'Self-hosting Docs',
      'teal',
      user,
      23,
      tags(['Docs', 'slate'], ['DevOps', 'green'], ['Release', 'blue']),
      4 * day,
    ),
    project(
      'DW',
      'Data Warehouse',
      'violet',
      jonas,
      36,
      tags(['Data', 'violet'], ['Analytics', 'blue'], ['SQL', 'slate'], ['Q3', 'teal']),
      8 * day,
    ),
    project(
      'OM',
      'Office Move',
      'green',
      lena,
      12,
      tags(['Operations', 'green'], ['Facilities', 'amber'], ['Q2', 'teal']),
      9 * day,
    ),
    project(
      'SEC',
      'Security Audit 2026',
      'rose',
      sam,
      28,
      tags(['Security', 'rose'], ['Compliance', 'amber'], ['External', 'slate'], ['Q4', 'teal']),
      15 * day,
    ),
  ];
}

export function sampleInvitations(): ProjectInvitationSummary[] {
  const invitation = (
    key: string,
    name: string,
    color: AccentName,
    invitedBy: AvatarUser,
    role: ProjectInvitationSummary['role'],
  ): ProjectInvitationSummary => ({
    id: `invitation-${key}`,
    project: {
      id: `project-${key}`,
      key,
      name,
      color,
      tags: tags(
        ['Design', 'blue'],
        ['Frontend', 'violet'],
        ['Q1', 'teal'],
        ['Brand', 'rose'],
        ['2027', 'slate'],
      ),
    },
    invitedBy,
    role,
  });

  return [
    invitation('BR', 'Brand Refresh 2027', 'rose', priya, 'Member'),
    invitation('IR', 'Infrastructure Roadmap', 'teal', jonas, 'Viewer'),
    invitation('PR', 'Partner Portal', 'blue', maya, 'Admin'),
    invitation('ML', 'Machine Learning Pilot', 'violet', sam, 'Member'),
    invitation('EV', 'Company Offsite 2027', 'amber', lena, 'Viewer'),
  ];
}
