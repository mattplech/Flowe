// SPDX-License-Identifier: AGPL-3.0-or-later

import { describe, expect, it } from 'vitest';
import { dateFormatOf, firstDayOf, timeFormatOf } from './browserRegion';

describe('the regional settings a new account starts with', () => {
  it.each([
    ['en-US', 'monthNameDayYear'],
    ['en-GB', 'dayMonthNameYear'],
    ['fr-FR', 'dayMonthNameYear'],
    ['cs-CZ', 'dayMonthYearDotted'],
    ['de-DE', 'dayMonthYearDotted'],
    ['sv-SE', 'iso'],
  ])('%s writes dates as %s', (locale, format) => {
    expect(dateFormatOf(locale)).toBe(format);
  });

  it.each([
    ['en-US', 'twelveHour'],
    ['cs-CZ', 'twentyFourHour'],
    ['en-GB', 'twentyFourHour'],
  ])('%s uses the %s clock', (locale, format) => {
    expect(timeFormatOf(locale)).toBe(format);
  });

  it('starts weeks where the language does, if the runtime knows', () => {
    const czech = firstDayOf('cs-CZ');
    const american = firstDayOf('en-US');
    if (czech !== undefined) {
      expect(czech).toBe('monday');
      expect(american).toBe('sunday');
    }
  });

  it('leaves out a first day other than Monday or Sunday', () => {
    // Egyptian Arabic starts weeks on Saturday; the server then takes Monday.
    expect(firstDayOf('ar-EG')).toBeUndefined();
  });
});
