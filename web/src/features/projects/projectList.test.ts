// SPDX-License-Identifier: AGPL-3.0-or-later

import { describe, expect, it } from 'vitest';
import { sampleProjects } from './fixtures';

const alex = { id: 'user-alex', displayName: 'Alex Morgan' };
import { listMenuProjects, listProjects, type ProjectListOptions } from './projectList';

const now = new Date('2026-11-28T12:00:00Z');
const projects = sampleProjects(now, alex);
const defaults: ProjectListOptions = {
  filter: 'all',
  text: '',
  sort: 'lastEdited',
  userId: alex.id,
};

function keys(options: Partial<ProjectListOptions>): string[] {
  return listProjects(projects, { ...defaults, ...options }).map((project) => project.key);
}

describe('listProjects', () => {
  it('lists every project, the most recently edited first', () => {
    expect(keys({})).toEqual([
      'WEB',
      'MOB',
      'API',
      'SPR',
      'CO',
      'BUG',
      'HP',
      'DS',
      'SHD',
      'DW',
      'OM',
      'SEC',
    ]);
  });

  it('sorts by name', () => {
    expect(keys({ sort: 'name' })).toEqual([
      'API',
      'BUG',
      'CO',
      'DW',
      'DS',
      'HP',
      'MOB',
      'OM',
      'SEC',
      'SHD',
      'SPR',
      'WEB',
    ]);
  });

  it('separates the projects the user owns from those shared with them', () => {
    expect(keys({ filter: 'owned' })).toEqual(['MOB', 'BUG', 'SHD']);
    expect(keys({ filter: 'shared' })).not.toContain('MOB');
    expect(keys({ filter: 'shared' })).toHaveLength(9);
  });

  it('shows only favorites', () => {
    expect(keys({ filter: 'favorites' })).toEqual(['WEB', 'MOB', 'DS']);
  });

  it('matches the filter text in the name or the key, ignoring case and accents', () => {
    expect(keys({ text: 'DESIGN' })).toEqual(['WEB', 'DS']);
    expect(keys({ text: 'sec' })).toEqual(['SEC']);
    expect(keys({ text: 'désign' })).toEqual(['WEB', 'DS']);
    expect(keys({ text: '  ' })).toHaveLength(12);
  });

  it('combines the filter tab and the text', () => {
    expect(keys({ filter: 'favorites', text: 'mobile' })).toEqual(['MOB']);
  });
});

describe('listMenuProjects', () => {
  const menuKeys = (text: string) => listMenuProjects(projects, text).map((project) => project.key);

  it('lists favorites first, then the other projects, each group by name', () => {
    expect(menuKeys('')).toEqual([
      'DS',
      'MOB',
      'WEB',
      'API',
      'BUG',
      'CO',
      'DW',
      'HP',
      'OM',
      'SEC',
      'SHD',
      'SPR',
    ]);
  });

  it('matches the filter text in the name or the key, ignoring case and accents', () => {
    expect(menuKeys('DÉSIGN')).toEqual(['DS', 'WEB']);
    expect(menuKeys('sec')).toEqual(['SEC']);
    expect(menuKeys('xyz')).toEqual([]);
  });
});
