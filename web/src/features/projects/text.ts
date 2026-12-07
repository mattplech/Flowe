// SPDX-License-Identifier: AGPL-3.0-or-later

import { count, timeAgo } from '../../shared/lib';

export { count };

/** "Edited 5 minutes ago", "Edited yesterday", "Edited last week". */
export function editedAgo(instant: string, now: Date): string {
  return `Edited ${timeAgo(instant, now)}`;
}

/**
 * The line under the greeting: what is waiting for the user, or, when nothing is, the design's
 * tagline.
 */
export function homeSummary(pendingInvitations: number, tasksDueThisWeek = 0): string {
  const waiting = [
    pendingInvitations > 0 ? count(pendingInvitations, 'pending invitation') : undefined,
    tasksDueThisWeek > 0 ? `${count(tasksDueThisWeek, 'task')} due this week` : undefined,
  ].filter((part) => part !== undefined);
  return waiting.length === 0
    ? 'A little focus. A fresh idea. Let’s make something great.'
    : `You have ${waiting.join(' and ')}.`;
}
