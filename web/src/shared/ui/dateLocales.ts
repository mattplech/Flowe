// SPDX-License-Identifier: AGPL-3.0-or-later

import type { DateFormat, FirstDayOfWeek } from '../lib';

/** English locales whose order of day, month and year matches each date format (requirements §13.3). */
export const segmentLocales: Record<DateFormat, string> = {
  monthNameDayYear: 'en-US',
  dayMonthNameYear: 'en-GB',
  dayMonthYearDotted: 'en-GB',
  monthDayYearSlashed: 'en-US',
  iso: 'en-CA',
};

export const weekdays: Record<FirstDayOfWeek, 'mon' | 'sun'> = {
  monday: 'mon',
  sunday: 'sun',
};
