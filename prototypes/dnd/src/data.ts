// SPDX-License-Identifier: AGPL-3.0-or-later

import type { AccentName } from '../../../web/src/shared/ui/accent.ts';
import type { AvatarUser } from '../../../web/src/shared/ui/Avatar.tsx';
import type { TagData } from '../../../web/src/shared/ui/Tag.tsx';
import type { ColumnSpec } from './config.ts';

// Synthetic task summaries shaped like the board's (§14.5) and filled like the design's cards:
// titles, previews, tags, due dates, checklists, attachments and assignees vary, so cards have
// different heights and drop positions must use measured heights.

export type Priority = 'low' | 'normal' | 'high' | 'critical';

export interface Due {
  label: string;
  /** Overdue and due within 24 hours are highlighted (§8.3). */
  state: 'overdue' | 'soon' | 'later';
}

export interface Task {
  id: string;
  key: string;
  title: string;
  priority: Priority;
  preview: string;
  tags: TagData[];
  due: Due | null;
  edited: string;
  completed: string;
  checklist: { done: number; total: number } | null;
  attachments: number;
  assignees: AvatarUser[];
}

export interface Column {
  id: string;
  name: string;
  color: AccentName;
  /** A done column: its tasks count as completed, and their cards are compact (§8.3). */
  done: boolean;
  taskIds: string[];
  virtualized: boolean;
}

const words =
  'design review update fix sign in board column card drag drop animation keyboard focus screen reader phone touch scroll theme token server cache query migration test release note invite member role project setting archive filter sort search label due date priority docs image navigation drawer palette build index'.split(
    ' ',
  );
const tags: TagData[] = [
  { id: 'frontend', name: 'Frontend', color: 'blue' },
  { id: 'backend', name: 'Backend', color: 'teal' },
  { id: 'copy', name: 'Copy', color: 'violet' },
  { id: 'accessibility', name: 'Accessibility', color: 'green' },
  { id: 'devops', name: 'DevOps', color: 'slate' },
  { id: 'bug', name: 'Bug', color: 'rose' },
  { id: 'docs', name: 'Documentation', color: 'amber' },
  { id: 'research', name: 'Research', color: 'violet' },
];
const members: AvatarUser[] = [
  { id: 'u1', displayName: 'Mira Kowalski' },
  { id: 'u2', displayName: 'Tomás Rivera' },
  { id: 'u3', displayName: 'Ana Lindqvist' },
  { id: 'u4', displayName: 'Jonah Pike' },
  { id: 'u5', displayName: 'Sven Okafor' },
  { id: 'u6', displayName: 'Alex Morgan' },
];
const priorities: Priority[] = ['low', 'normal', 'normal', 'normal', 'high', 'critical'];
const columnStyles: { name: string; color: AccentName }[] = [
  { name: 'Backlog', color: 'slate' },
  { name: 'To do', color: 'blue' },
  { name: 'In progress', color: 'amber' },
  { name: 'Review', color: 'violet' },
  { name: 'Done', color: 'green' },
];
const edited = [
  'Edited 2 min ago',
  'Edited 12 min ago',
  'Edited 1 h ago',
  'Edited 3 h ago',
  'Edited yesterday',
  'Edited Nov 20',
];
const completed = [
  'Completed 1 h ago',
  'Completed 6 h ago',
  'Completed yesterday',
  'Completed Nov 18',
];
const dues: Due[] = [
  { label: 'Overdue · Nov 27, 18:00', state: 'overdue' },
  { label: 'Today, 23:59', state: 'soon' },
  { label: 'Dec 2, 09:00', state: 'later' },
  { label: 'Dec 12', state: 'later' },
];

// A small seeded generator (mulberry32), so every run of a configuration has the same cards.
function random(seed: number): () => number {
  let state = seed;
  return () => {
    state = (state + 0x6d2b79f5) | 0;
    let t = Math.imul(state ^ (state >>> 15), 1 | state);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

export function generateBoard(
  specs: ColumnSpec[],
  isVirtual: (spec: ColumnSpec) => boolean,
): { tasks: Record<string, Task>; columns: Column[] } {
  const next = random(42);
  const pick = <T>(items: readonly T[]): T => items[Math.floor(next() * items.length)] as T;
  const some = <T>(items: readonly T[], max: number): T[] => {
    const count = Math.floor(next() * (max + 1));
    return Array.from(new Set(Array.from({ length: count }, () => pick(items))));
  };
  const sentence = (min: number, max: number): string => {
    const count = min + Math.floor(next() * (max - min + 1));
    const text = Array.from({ length: count }, () => pick(words)).join(' ');
    return text.charAt(0).toUpperCase() + text.slice(1);
  };

  const all: Record<string, Task> = {};
  let number = 0;
  const columns = specs.map((spec, columnIndex): Column => {
    const taskIds: string[] = [];
    for (let i = 0; i < spec.length; i++) {
      number++;
      const id = `t${String(number)}`;
      const total = 2 + Math.floor(next() * 6);
      all[id] = {
        id,
        key: `WEB-${String(number)}`,
        title: sentence(2, 7),
        priority: pick(priorities),
        preview: next() < 0.25 ? '' : `${sentence(4, 16)}.`,
        tags: some(tags, 4),
        due: next() < 0.5 ? pick(dues) : null,
        edited: pick(edited),
        completed: pick(completed),
        checklist: next() < 0.5 ? { done: Math.floor(next() * (total + 1)), total } : null,
        attachments: next() < 0.35 ? 1 + Math.floor(next() * 4) : 0,
        assignees: some(members, 3),
      };
      taskIds.push(id);
    }
    const style = columnStyles[columnIndex % columnStyles.length] ?? {
      name: 'Column',
      color: 'slate',
    };
    return {
      id: `c${String(columnIndex + 1)}`,
      name: columnIndex < columnStyles.length ? style.name : `Column ${String(columnIndex + 1)}`,
      color: style.color,
      done: style.name === 'Done',
      taskIds,
      virtualized: isVirtual(spec),
    };
  });
  return { tasks: all, columns };
}
