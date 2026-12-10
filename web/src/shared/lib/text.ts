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

/** "5 minutes ago", "yesterday", "last week", or "just now" within the last minute. */
export function timeAgo(instant: string, now: Date): string {
  const seconds = Math.max(0, (now.getTime() - new Date(instant).getTime()) / 1000);
  for (const [unit, length] of units) {
    if (seconds >= length) {
      return relative.format(-Math.floor(seconds / length), unit);
    }
  }
  return 'just now';
}

const ahead = new Intl.RelativeTimeFormat('en', { numeric: 'always' });

/** "in 6 days", "in 5 hours", "in 3 minutes": how long until an instant, such as an expiry. */
export function timeUntil(instant: string, now: Date): string {
  const seconds = Math.max(0, (new Date(instant).getTime() - now.getTime()) / 1000);
  for (const [unit, length] of units.filter(([unit]) => unit === 'day' || unit === 'hour')) {
    if (seconds >= length) {
      return ahead.format(Math.floor(seconds / length), unit);
    }
  }
  return ahead.format(Math.max(1, Math.ceil(seconds / 60)), 'minute');
}

/** "1 task", "3 tasks". */
export function count(amount: number, singular: string, plural = `${singular}s`): string {
  return `${String(amount)} ${amount === 1 ? singular : plural}`;
}
