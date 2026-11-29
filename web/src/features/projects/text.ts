// SPDX-License-Identifier: AGPL-3.0-or-later

const relative = new Intl.RelativeTimeFormat('en', { numeric: 'auto' });

const units: [unit: Intl.RelativeTimeFormatUnit, seconds: number][] = [
  ['year', 365 * 24 * 60 * 60],
  ['month', 30 * 24 * 60 * 60],
  ['week', 7 * 24 * 60 * 60],
  ['day', 24 * 60 * 60],
  ['hour', 60 * 60],
  ['minute', 60],
];

/** "Edited 5 minutes ago", "Edited yesterday", "Edited last week". */
export function editedAgo(instant: string, now: Date): string {
  const seconds = Math.max(0, (now.getTime() - new Date(instant).getTime()) / 1000);
  for (const [unit, length] of units) {
    if (seconds >= length) {
      return `Edited ${relative.format(-Math.floor(seconds / length), unit)}`;
    }
  }
  return 'Edited just now';
}

export function count(amount: number, singular: string, plural = `${singular}s`): string {
  return `${String(amount)} ${amount === 1 ? singular : plural}`;
}

/**
 * The line under the greeting: what is waiting for the user, or, when nothing is, the design's
 * tagline.
 */
export function homeSummary(pendingInvitations: number, tasksDueThisWeek: number): string {
  const waiting = [
    pendingInvitations > 0 ? count(pendingInvitations, 'pending invitation') : undefined,
    tasksDueThisWeek > 0 ? `${count(tasksDueThisWeek, 'task')} due this week` : undefined,
  ].filter((part) => part !== undefined);
  return waiting.length === 0
    ? 'A little focus. A fresh idea. Let’s make something great.'
    : `You have ${waiting.join(' and ')}.`;
}
