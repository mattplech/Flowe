// SPDX-License-Identifier: AGPL-3.0-or-later

import { createContext, useContext, type ReactNode } from 'react';
import type { components } from '../api';

export type DateFormat = components['schemas']['DateFormat'];
export type TimeFormat = components['schemas']['TimeFormat'];
export type FirstDayOfWeek = components['schemas']['FirstDayOfWeek'];

/**
 * How the user wants dates and times written (requirements §13.3), and the zone the server writes
 * them in, which tells which year is the current one on the user's clock.
 */
export interface RegionalSettings {
  timeZone: string;
  dateFormat: DateFormat;
  timeFormat: TimeFormat;
  firstDayOfWeek: FirstDayOfWeek;
}

/** Before the session has loaded, and in tests that don't care: the design's formats. */
export const defaultRegionalSettings: RegionalSettings = {
  timeZone: 'UTC',
  dateFormat: 'monthNameDayYear',
  timeFormat: 'twentyFourHour',
  firstDayOfWeek: 'monday',
};

const RegionalContext = createContext<RegionalSettings>(defaultRegionalSettings);

/** Gives the pages below it the signed-in user's regional settings; the app shell provides it. */
export function RegionalSettingsProvider({
  settings,
  children,
}: {
  settings: RegionalSettings;
  children: ReactNode;
}) {
  return <RegionalContext value={settings}>{children}</RegionalContext>;
}

export function useRegionalSettings(): RegionalSettings {
  return useContext(RegionalContext);
}
