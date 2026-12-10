// SPDX-License-Identifier: AGPL-3.0-or-later

import type { ComboBoxOption } from '../../shared/ui';

/**
 * The IANA time zones the browser knows, each with its current offset: "Europe/Prague (UTC+01:00)".
 * The server checks the choice against its own time-zone database. The user's current zone is
 * always among them, even if the browser doesn't list it.
 */
export function timeZoneOptions(current: string, now: Date = new Date()): ComboBoxOption[] {
  const zones = new Set(Intl.supportedValuesOf('timeZone'));
  zones.add('UTC');
  zones.add(current);
  return [...zones]
    .map((zone) => ({ zone, offset: offsetMinutes(zone, now) }))
    .sort((a, b) => a.offset - b.offset || a.zone.localeCompare(b.zone))
    .map(({ zone, offset }) => ({ id: zone, label: `${zone} (UTC${formatOffset(offset)})` }));
}

/** A zone's offset from UTC at the moment `now`, in minutes; 0 for a zone the browser doesn't know. */
export function offsetMinutes(zone: string, now: Date): number {
  try {
    const name = new Intl.DateTimeFormat('en', { timeZone: zone, timeZoneName: 'longOffset' })
      .formatToParts(now)
      .find((part) => part.type === 'timeZoneName')?.value;
    const match = /GMT([+-])(\d{2}):(\d{2})/u.exec(name ?? '');
    if (match === null) {
      return 0;
    }
    const minutes = Number(match[2]) * 60 + Number(match[3]);
    return match[1] === '-' ? -minutes : minutes;
  } catch {
    return 0;
  }
}

function formatOffset(minutes: number): string {
  const sign = minutes < 0 ? '-' : '+';
  const absolute = Math.abs(minutes);
  return `${sign}${String(Math.floor(absolute / 60)).padStart(2, '0')}:${String(absolute % 60).padStart(2, '0')}`;
}
