// SPDX-License-Identifier: AGPL-3.0-or-later

import { CalendarDateTime, today } from '@internationalized/date';
import clsx from 'clsx';
import type { KeyboardEvent } from 'react';
import {
  Button as AriaButton,
  Calendar,
  CalendarCell,
  CalendarGrid,
  DateInput,
  DatePicker,
  DateSegment,
  Dialog as AriaDialog,
  FieldError,
  Group,
  Heading,
  I18nProvider,
  Label,
  Popover,
} from 'react-aria-components';
import { useRegionalSettings, type DateFormat, type FirstDayOfWeek } from '../lib';
import styles from './DateTimeField.module.css';
import { IconButton } from './IconButton';
import { CalendarIcon, ChevronLeftIcon, ChevronRightIcon, CloseIcon } from './icons';

export interface DateTimeFieldProps {
  label: string;
  /** The field's name in the request, under which a {@link Form} shows the server's errors. */
  name: string;
  /** A time on the user's clock, or none. */
  value: CalendarDateTime | null;
  onChange: (value: CalendarDateTime | null) => void;
}

/**
 * Enter in a part of the date, such as the month, goes on to the next part, as "Next" on a phone's
 * keyboard does in a form. In the minutes, the last part, it closes the on-screen keyboard; with a
 * mouse and a keyboard, focus stays there.
 */
function moveToNextSegment(event: KeyboardEvent<HTMLDivElement>) {
  const segment = event.target;
  if (
    event.key !== 'Enter' ||
    !(segment instanceof HTMLElement) ||
    segment.getAttribute('role') !== 'spinbutton'
  ) {
    return;
  }
  event.preventDefault();
  event.stopPropagation();
  const segments = Array.from(
    event.currentTarget.querySelectorAll<HTMLElement>('[role="spinbutton"]'),
  );
  const next = segments[segments.indexOf(segment) + 1];
  if (next !== undefined) {
    next.focus();
  } else if (window.matchMedia('(pointer: coarse)').matches) {
    segment.blur();
  }
}

/**
 * A date and a time (requirements §14.4), typed segment by segment or picked in a calendar. A date
 * picked without a time gets 23:59, the end of that day; the time can be changed afterwards. The
 * clear button removes the date. Values are times on the user's clock, which the server reads in
 * the user's time zone. Enter goes from one part of the date to the next.
 *
 * It follows the user's regional settings (requirements §13.3): the parts come in the order of their
 * date format, the hours on their clock, and the calendar's weeks start on their first day.
 */
export function DateTimeField({ label, name, value, onChange }: DateTimeFieldProps) {
  const regional = useRegionalSettings();
  const day = today(regional.timeZone);
  return (
    <I18nProvider locale={segmentLocales[regional.dateFormat]}>
      <DatePicker
        name={name}
        value={value}
        onChange={onChange}
        granularity="minute"
        hourCycle={regional.timeFormat === 'twelveHour' ? 12 : 24}
        firstDayOfWeek={weekdays[regional.firstDayOfWeek]}
        placeholderValue={new CalendarDateTime(day.year, day.month, day.day, 23, 59)}
        className={clsx(styles.field)}
      >
        <Label className={clsx(styles.label)}>{label}</Label>
        <Group className={clsx(styles.group)} onKeyDownCapture={moveToNextSegment}>
          <AriaButton className={clsx(styles.calendarButton)} aria-label="Choose a date">
            <CalendarIcon size={16} aria-hidden />
          </AriaButton>
          <DateInput className={clsx(styles.input)}>
            {(segment) => (
              <DateSegment
                segment={segment}
                className={clsx(styles.segment)}
                // The on-screen keyboard's Enter key says where it goes (see moveToNextSegment).
                ref={(element) => {
                  element?.setAttribute(
                    'enterkeyhint',
                    segment.type === 'minute' ? 'done' : 'next',
                  );
                }}
              />
            )}
          </DateInput>
          {value !== null && (
            <IconButton
              aria-label={`Clear ${label.toLowerCase()}`}
              onPress={() => {
                onChange(null);
              }}
            >
              <CloseIcon size={16} />
            </IconButton>
          )}
        </Group>
        <FieldError className={clsx(styles.error)} />
        <Popover className={clsx(styles.popover)} placement="bottom start">
          <AriaDialog className={clsx(styles.dialog)}>
            <Calendar className={clsx(styles.calendar)}>
              <header className={clsx(styles.calendarHeader)}>
                <AriaButton
                  slot="previous"
                  className={clsx(styles.navButton)}
                  aria-label="Previous month"
                >
                  <ChevronLeftIcon size={16} aria-hidden />
                </AriaButton>
                <Heading className={clsx(styles.month)} />
                <AriaButton slot="next" className={clsx(styles.navButton)} aria-label="Next month">
                  <ChevronRightIcon size={16} aria-hidden />
                </AriaButton>
              </header>
              <CalendarGrid className={clsx(styles.grid)}>
                {(date) => <CalendarCell date={date} className={clsx(styles.cell)} />}
              </CalendarGrid>
            </Calendar>
          </AriaDialog>
        </Popover>
      </DatePicker>
    </I18nProvider>
  );
}

/** English locales whose order of day, month and year matches each date format. */
const segmentLocales: Record<DateFormat, string> = {
  monthNameDayYear: 'en-US',
  dayMonthNameYear: 'en-GB',
  dayMonthYearDotted: 'en-GB',
  monthDayYearSlashed: 'en-US',
  iso: 'en-CA',
};

const weekdays: Record<FirstDayOfWeek, 'mon' | 'sun'> = {
  monday: 'mon',
  sunday: 'sun',
};
