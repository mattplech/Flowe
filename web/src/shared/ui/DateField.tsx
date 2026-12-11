// SPDX-License-Identifier: AGPL-3.0-or-later

import { CalendarDate, today } from '@internationalized/date';
import clsx from 'clsx';
import {
  DateField as AriaDateField,
  DateInput,
  DateSegment,
  I18nProvider,
  Label,
} from 'react-aria-components';
import { useRegionalSettings } from '../lib';
import { segmentLocales } from './dateLocales';
import styles from './DateTimeField.module.css';

/**
 * A day, typed segment by segment in the order of the user's date format (requirements §13.3),
 * such as a day of a date range. Its value is a day on the user's calendar, without a time.
 */
export function DateField({
  label,
  value,
  onChange,
  className,
}: {
  label: string;
  value: CalendarDate | null;
  onChange: (value: CalendarDate | null) => void;
  className?: string | undefined;
}) {
  const regional = useRegionalSettings();
  return (
    <I18nProvider locale={segmentLocales[regional.dateFormat]}>
      <AriaDateField
        value={value}
        onChange={onChange}
        granularity="day"
        placeholderValue={today(regional.timeZone)}
        className={clsx(styles.field, className)}
      >
        <Label className={clsx(styles.label)}>{label}</Label>
        <div className={clsx(styles.group, styles.dateOnly)}>
          <DateInput className={clsx(styles.input)}>
            {(segment) => <DateSegment segment={segment} className={clsx(styles.segment)} />}
          </DateInput>
        </div>
      </AriaDateField>
    </I18nProvider>
  );
}
