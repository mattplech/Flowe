// SPDX-License-Identifier: AGPL-3.0-or-later

import { render } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { defaultRegionalSettings, type RegionalSettings } from '../../shared/lib';
import { EntryText, type EntryTextOptions } from './EntryText';
import { change, entry, tomas } from './fixtures';

const regional: RegionalSettings = { ...defaultRegionalSettings, timeZone: 'Europe/Prague' };
const now = new Date('2026-12-11T15:00:00Z');

function text(options: Partial<EntryTextOptions> & { entry: ReturnType<typeof entry> }) {
  const { container } = render(
    <p>
      <EntryText
        regional={regional}
        now={now}
        taskLink={(key, children) => <a href={`?task=${key}`}>{children}</a>}
        {...options}
      />
    </p>,
  );
  return container;
}

describe('what an activity entry says (requirements §10.1)', () => {
  it('names the actor, the task with its title as it was, and the columns of a move', () => {
    const container = text({
      entry: entry({ action: 'task.moved', changes: [change('column', 'In progress', 'Review')] }),
    });

    expect(container.textContent).toBe(
      'Mira Kowalski moved WEB-42 Cookie-free analytics from In progress to Review',
    );
    expect(container.querySelector('a')?.getAttribute('href')).toBe('?task=WEB-42');
  });

  it('names the client of a change made through an agent or a token (requirements §5.3)', () => {
    const viaClaude = entry({
      action: 'task.updated',
      actor: { user: tomas, channel: 'mcp', clientName: 'Claude' },
      changes: [change('priority', 'normal', 'high')],
    });
    const viaToken = entry({
      action: 'task.deleted',
      actor: { user: tomas, channel: 'restApi', clientName: 'Release bot' },
    });

    expect(text({ entry: viaClaude }).textContent).toBe(
      'Tomás Silva (via Claude) changed the priority of WEB-42 Cookie-free analytics from Normal to High',
    );
    expect(text({ entry: viaToken }).textContent).toBe(
      'Tomás Silva (via API token ‘Release bot’) moved WEB-42 Cookie-free analytics to the trash',
    );
  });

  it('shows the key of a deleted task as plain text', () => {
    const container = text({
      entry: entry({
        action: 'task.deleted',
        task: { id: 'task-29', key: 'WEB-29', title: 'Old blog theme', exists: false },
        target: { type: 'task', id: 'task-29', label: 'WEB-29', user: null },
      }),
    });

    expect(container.textContent).toBe('Mira Kowalski moved WEB-29 Old blog theme to the trash');
    expect(container.querySelector('a')).toBeNull();
  });

  it('tells restoring and deleting permanently apart, with the column a task was restored to', () => {
    const gone = { id: 'task-29', key: 'WEB-29', title: 'Old blog theme', exists: false };
    const target = { type: 'task' as const, id: 'task-29', label: 'WEB-29', user: null };
    const restored = text({
      entry: entry({
        action: 'task.restored',
        task: { ...gone, exists: true },
        target,
        changes: [change('column', 'Review', 'Done')],
      }),
    });
    const purged = text({
      entry: entry({
        action: 'task.purged',
        actor: { user: null, channel: 'system', clientName: 'System' },
        task: gone,
        target,
      }),
    });

    expect(restored.textContent).toBe(
      'Mira Kowalski restored WEB-29 Old blog theme from the trash to Done',
    );
    expect(purged.textContent).toBe('System deleted WEB-29 Old blog theme permanently');
  });

  it('names a description change without its text, and several fields in one sentence', () => {
    const container = text({
      entry: entry({
        action: 'task.updated',
        changes: [
          change('title', 'Analytics', 'Cookie-free analytics'),
          change('description', null, null, { valuesOmitted: true }),
          change('dueAt', '2026-12-10T22:59:00.0000000+00:00', '2026-12-14T13:00:00.0000000+00:00'),
        ],
      }),
    });

    expect(container.textContent).toBe(
      'Mira Kowalski changed the title of WEB-42 Cookie-free analytics from “Analytics” to “Cookie-free analytics”, the description and the due date from Dec 10 to Dec 14, 14:00',
    );
  });

  it('names people by their current names', () => {
    const assigned = entry({
      action: 'task.assignee_added',
      changes: [change('assignees', null, 'tomas', { newUser: tomas })],
    });
    const role = entry({
      action: 'member.role_changed',
      target: { type: 'member', id: 'tomas', label: 'tomas', user: tomas },
      task: null,
      changes: [change('role', 'member', 'admin')],
    });

    expect(text({ entry: assigned }).textContent).toBe(
      'Mira Kowalski added Tomás Silva as an assignee of WEB-42 Cookie-free analytics',
    );
    expect(text({ entry: role }).textContent).toBe(
      'Mira Kowalski changed Tomás Silva’s role from Member to Admin',
    );
  });

  it('calls the task "the task" in its own history', () => {
    const created = entry({ action: 'task.created', changes: [change('column', null, 'Backlog')] });

    expect(text({ entry: created, inTask: true }).textContent).toBe(
      'Mira Kowalski created the task in Backlog',
    );
  });

  it('describes columns, tags and the project', () => {
    const column = entry({
      action: 'column.renamed',
      task: null,
      target: { type: 'column', id: 'column-1', label: 'Review', user: null },
      changes: [change('name', 'QA', 'Review')],
    });
    const project = entry({
      action: 'project.updated',
      task: null,
      target: { type: 'project', id: 'project-1', label: 'Website', user: null },
      changes: [change('name', 'Web', 'Website'), change('color', 'teal', 'blue')],
    });

    expect(text({ entry: column }).textContent).toBe(
      'Mira Kowalski renamed the column QA to Review',
    );
    expect(text({ entry: project }).textContent).toBe(
      'Mira Kowalski changed the project’s name from Web to Website and the color from Teal to Blue',
    );
  });

  it('names an action it doesn’t know by its code', () => {
    expect(text({ entry: entry({ action: 'task.archived' }) }).textContent).toBe(
      'Mira Kowalski made a change (task.archived)',
    );
  });
});
