// SPDX-License-Identifier: AGPL-3.0-or-later

import type { DateFormat, FirstDayOfWeek, TimeFormat } from '../../shared/lib';

/** What setup and registration send for the new account's regional settings (requirements §13.3). */
export interface BrowserRegion {
  timeZone: string;
  dateFormat: DateFormat;
  timeFormat: TimeFormat;
  firstDayOfWeek?: FirstDayOfWeek;
}

/**
 * The browser's time zone, and the date format, clock and first day of the week of its language.
 * A language whose dates start with the month writes them "Dec 8, 2026"; with the day, "8. 12. 2026"
 * where it separates them with dots and "8 Dec 2026" otherwise; with the year, "2026-12-08". The
 * first day of the week is Monday or Sunday; it is left out where the browser doesn't know it or the
 * language starts weeks on another day, and the server takes Monday.
 */
export function browserRegion(locale: string = navigator.language): BrowserRegion {
  const region: BrowserRegion = {
    timeZone: Intl.DateTimeFormat().resolvedOptions().timeZone,
    dateFormat: dateFormatOf(locale),
    timeFormat: timeFormatOf(locale),
  };
  const firstDayOfWeek = firstDayOf(locale);
  return firstDayOfWeek === undefined ? region : { ...region, firstDayOfWeek };
}

export function dateFormatOf(locale: string): DateFormat {
  const parts = new Intl.DateTimeFormat(locale, {
    year: 'numeric',
    month: 'numeric',
    day: 'numeric',
  }).formatToParts(new Date(Date.UTC(2026, 11, 8)));
  const first = parts.find((part) => part.type !== 'literal')?.type;
  if (first === 'year') {
    return 'iso';
  }
  if (first === 'month') {
    return 'monthNameDayYear';
  }
  return parts.some((part) => part.type === 'literal' && part.value.includes('.'))
    ? 'dayMonthYearDotted'
    : 'dayMonthNameYear';
}

export function timeFormatOf(locale: string): TimeFormat {
  const hourCycle = new Intl.DateTimeFormat(locale, { hour: 'numeric' }).resolvedOptions()
    .hourCycle;
  return hourCycle === 'h11' || hourCycle === 'h12' ? 'twelveHour' : 'twentyFourHour';
}

/** From `Intl.Locale`'s week information (1 is Monday, 7 Sunday), where the browser has it. */
export function firstDayOf(locale: string): FirstDayOfWeek | undefined {
  try {
    const intlLocale = new Intl.Locale(locale) as Intl.Locale & {
      getWeekInfo?: () => { firstDay: number };
      weekInfo?: { firstDay: number };
    };
    const firstDay = (intlLocale.getWeekInfo?.() ?? intlLocale.weekInfo)?.firstDay;
    return firstDay === 1 ? 'monday' : firstDay === 7 ? 'sunday' : undefined;
  } catch {
    return undefined;
  }
}
