// SPDX-License-Identifier: AGPL-3.0-or-later

import { useSuspenseQuery } from '@tanstack/react-query';
import { useMemo } from 'react';
import { formErrorOf } from '../../shared/api';
import {
  formatDay,
  formatExample,
  type DateFormat,
  type TimeFormat,
  type FirstDayOfWeek,
} from '../../shared/lib';
import { Alert, ComboBoxField, RadioCards, Select, type RadioCard } from '../../shared/ui';
import { sessionQuery } from '../auth';
import { useUpdatePreferences } from './api';
import { SectionHeading, SettingsCard } from './SettingsPage';
import styles from './RegionalSection.module.css';
import { timeZoneOptions } from './timeZones';

/** The design's example day, which shows each format: Tuesday, December 8, 2026, 14:30. */
const exampleDay = { year: 2026, month: 12, day: 8, hour: 14, minute: 30 };

const dateFormats: { id: DateFormat; label: string }[] = (
  [
    'monthNameDayYear',
    'dayMonthNameYear',
    'dayMonthYearDotted',
    'monthDayYearSlashed',
    'iso',
  ] as const
).map((id) => ({ id, label: formatDay(exampleDay, id, true) }));

const timeFormats: RadioCard<TimeFormat>[] = [
  { id: 'twentyFourHour', label: '24-hour', description: '14:30' },
  { id: 'twelveHour', label: '12-hour', description: '2:30 PM' },
];

const weekdays: { id: FirstDayOfWeek; label: string }[] = [
  { id: 'monday', label: 'Monday' },
  { id: 'sunday', label: 'Sunday' },
];

/**
 * Regional (requirements §13.3): the time zone, chosen from a searchable list, the date format,
 * the clock and the first day of the week, with an example. Each choice applies at once.
 */
export function RegionalSection() {
  const { preferences } = useSuspenseQuery(sessionQuery).data.user;
  const update = useUpdatePreferences();
  const error = formErrorOf(update.error);
  const zones = useMemo(() => timeZoneOptions(preferences.timeZone), [preferences.timeZone]);

  return (
    <>
      <SectionHeading
        title="Regional"
        description="How dates and times are shown to you. Changes apply at once."
      />
      {error !== undefined && <Alert>{error}</Alert>}
      <SettingsCard
        title="Time zone"
        description="Dates and times are shown in this zone, also in the REST API and MCP."
      >
        <ComboBoxField
          label="Time zone"
          options={zones}
          value={preferences.timeZone}
          onChange={(timeZone) => {
            update.mutate({ timeZone });
          }}
        />
      </SettingsCard>
      <SettingsCard title="Dates and times">
        <Select
          label="Date format"
          options={dateFormats}
          value={preferences.dateFormat}
          onChange={(dateFormat) => {
            update.mutate({ dateFormat });
          }}
        />
        <RadioCards
          label="Clock"
          hideLabel
          options={timeFormats}
          value={preferences.timeFormat}
          onChange={(timeFormat) => {
            update.mutate({ timeFormat });
          }}
        />
        <Select
          label="First day of the week"
          options={weekdays}
          value={preferences.firstDayOfWeek}
          onChange={(firstDayOfWeek) => {
            update.mutate({ firstDayOfWeek });
          }}
        />
        <p className={styles.example}>
          <span className={styles.exampleLabel}>Example:</span>{' '}
          <span className={styles.exampleValue}>{formatExample(exampleDay, preferences)}</span>
        </p>
      </SettingsCard>
    </>
  );
}
